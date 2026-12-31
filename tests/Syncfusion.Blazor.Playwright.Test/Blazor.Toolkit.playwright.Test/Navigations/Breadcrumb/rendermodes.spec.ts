import { test, expect, openPage, list, texts, trigger, expectFocus, BASE } from './helpers';

// Render modes and app-owned state (TBC-AC-014; Spec TBC-RM-001 – TBC-RM-003). The Playwright samples app hosts
// Static SSR and Interactive Server only; WebAssembly and Auto ids are reported as unhostable, not tested here.

test.describe('Breadcrumb render modes', () => {
  test('P-TBC-029 Static SSR markup renders nav, list, current item and an inert overflow control', async ({ page }) => {
    const scripts: string[] = [];
    page.on('request', (r) => { if (r.url().includes('breadcrumb.js') || r.url().includes('_blazor')) scripts.push(r.url()); });
    await page.goto(`${BASE}/breadcrumb/static`);
    await expect(page.locator('#static-page')).toBeVisible();
    await expect(page.locator('#bc-static')).toMatchAriaSnapshot(`
      - navigation "Static trail":
        - list:
          - listitem:
            - link "Level 0"
          - listitem:
            - button "Show more breadcrumb items" [expanded=false]
          - listitem: Level 5
    `);
    await expect(page.locator('#bc-static ol.e-breadcrumb-measure')).toHaveCount(0);
    await page.locator('#bc-static-overflow').click();
    await expect(page.locator('#bc-static-overflow')).toHaveAttribute('aria-expanded', 'false');
    await page.keyboard.press('Tab');
    expect(scripts).toEqual([]);
    await page.locator('#bc-static-none-item-0').click();
    await expect(page).toHaveURL(/\/breadcrumb\/target\/home$/);
  });

  test('P-TBC-030 Interactive Server navigation activates a crumb through NavigationManager', async ({ page }) => {
    await openPage(page, '/breadcrumb/state');
    await expect(page.locator('#bc-state [aria-current="page"]')).toHaveText('Cases');
    await page.locator('#bc-state-item-0').focus();
    await expectFocus(page, 'bc-state-item-0');
    await page.keyboard.press('Enter');
    await expect(page.locator('#bc-state [aria-current="page"]')).toHaveText('Home');
    await expect(page).toHaveURL(/active=/);
  });

  test('P-TBC-034 app-owned state restoration: a recreated page restores ActiveItem from app state', async ({ page }) => {
    await openPage(page, '/breadcrumb/state');
    await page.locator('#bc-state-item-1').click();
    await expect(page.locator('#state-active')).toHaveText('Active: /breadcrumb/target/store');
    await expect(page).toHaveURL(/active=%2Fbreadcrumb%2Ftarget%2Fstore/);
    const url = page.url();
    // Recreate the circuit and component from scratch; only app state (the URL) survives.
    await page.goto('about:blank');
    await openPage(page, url.replace(BASE, ''));
    await expect(page.locator('#bc-state [aria-current="page"]')).toHaveText('Store');
    expect(await texts(page, 'bc-state')).toEqual(['Home', 'Store', 'Phones', 'Cases']);
  });

  test('P-TBC-035 no hidden component state assumed: overflow and focus reset after recreation', async ({ page }) => {
    await openPage(page, '/breadcrumb/state');
    await trigger(page, 'bc-state-collapsed').click();
    await expect(trigger(page, 'bc-state-collapsed')).toHaveAttribute('aria-expanded', 'true');
    await page.reload();
    await expect(page.locator('#interactive-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
    await expect(trigger(page, 'bc-state-collapsed')).toHaveAttribute('aria-expanded', 'false');
    expect(await texts(page, 'bc-state-collapsed')).toEqual(['Level 0', 'Level 6']);
    expect(await page.evaluate(() => document.activeElement?.closest('nav')?.id ?? '')).toBe('');
    await expect(list(page, 'bc-state-collapsed').locator('[aria-current="page"]')).toHaveText('Level 6');
  });
});
