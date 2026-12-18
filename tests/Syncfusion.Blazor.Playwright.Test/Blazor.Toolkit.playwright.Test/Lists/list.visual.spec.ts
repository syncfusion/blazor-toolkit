import { test, expect, type Page } from '@playwright/test';

const BASE = 'http://localhost:5000';

async function openList(page: Page, route: string) {
  await page.goto(BASE + route, { waitUntil: 'commit' });
  await expect(page.locator('#list-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
}

test.describe('List visual structure @list', () => {
  const shots = [
    ['LIST-V-001', '/list/basic', 'list-basic'],
    ['LIST-V-002', '/list/single', 'list-single-selected'],
    ['LIST-V-003', '/list/multiple', 'list-multiple-selected'],
    ['LIST-V-004', '/list/check', 'list-check-multiple'],
    ['LIST-V-005', '/list/themes', 'list-dense-theme'],
    ['LIST-V-006', '/list/rtl', 'list-rtl'],
    ['LIST-V-007', '/list/nested', 'list-nested-template'],
    ['LIST-V-008', '/list/opt-in', 'list-filter-sorted'],
  ] as const;

  for (const [id, route, name] of shots) {
    test(`${id} ${name} matches baseline`, async ({ page }) => {
      await openList(page, route);
      const root = page.locator('[data-testid="list-root"]').first();
      await expect(root).toBeVisible();

      if (route === '/list/single') {
        await root.locator('[data-testid="list-item"]').nth(1).click();
        await expect(root.locator('[data-testid="list-item"]').nth(1)).toHaveAttribute('aria-selected', 'true');
      } else if (route === '/list/multiple') {
        await root.locator('[data-testid="list-item"]').nth(1).click();
        await root.locator('[data-testid="list-item"]').nth(3).click();
        await expect(root.locator('[data-testid="list-item"]').nth(1)).toHaveAttribute('aria-selected', 'true');
        await expect(root.locator('[data-testid="list-item"]').nth(3)).toHaveAttribute('aria-selected', 'true');
      } else if (route === '/list/check') {
        await root.locator('[data-testid="list-checkbox"]').nth(0).check();
        await root.locator('[data-testid="list-checkbox"]').nth(2).check();
        await expect(root.locator('[data-testid="list-checkbox"]').nth(0)).toBeChecked();
        await expect(root.locator('[data-testid="list-checkbox"]').nth(2)).toBeChecked();
      } else if (route === '/list/opt-in') {
        await page.locator('#enable-filter').check();
        await expect(root.locator('[data-testid="list-filter"]')).toBeVisible();
        await root.locator('[data-testid="list-filter"]').fill('Beta');
        await page.locator('#enable-sort').check();
        await expect(root.locator('[data-testid="list-item"]')).toHaveCount(1);
      }

      await expect(root).toHaveScreenshot(`${name}.png`, {
        animations: 'disabled',
        caret: 'hide',
        maxDiffPixelRatio: 0.01,
      });
    });
  }

  test('basic list has a bordered rounded panel and nine rows', async ({ page }) => {
    await openList(page, '/list/basic');
    const root = page.locator('[data-testid="list-root"]');
    await expect(root).toBeVisible();
    await expect(page.locator('[data-testid="list-item"]')).toHaveCount(9);
    const box = await root.evaluate((element) => {
      const style = getComputedStyle(element);
      return {
        borderTopWidth: style.borderTopWidth,
        borderTopStyle: style.borderTopStyle,
        radius: style.borderTopLeftRadius,
        background: style.backgroundColor
      };
    });
    expect(box.borderTopStyle).not.toBe('none');
    expect(box.borderTopWidth).not.toBe('0px');
    expect(box.radius).not.toBe('0px');
    expect(box.background).not.toBe('rgba(0, 0, 0, 0)');
    await page.screenshot({ path: 'test-results/list-basic-data.png', fullPage: true });
  });

  test('disabled list item stays transparent on hover while enabled items retain hover styles', async ({ page }) => {
    await openList(page, '/list/basic');
    const rows = page.locator('[data-testid="list-item"]');
    await expect(rows).toHaveCount(9);

    const disabledRow = rows.nth(0);
    await disabledRow.evaluate((element) => element.classList.add('e-list-item-disabled'));
    await disabledRow.hover();
    const disabledStyles = await disabledRow.evaluate((element) => {
      const style = getComputedStyle(element);
      return { background: style.backgroundColor, cursor: style.cursor };
    });
    expect(disabledStyles.background).toBe('rgba(0, 0, 0, 0)');
    expect(disabledStyles.cursor).toBe('default');

    const enabledRow = rows.nth(1);
    await enabledRow.hover();
    const enabledStyles = await enabledRow.evaluate((element) => {
      const style = getComputedStyle(element);
      return { background: style.backgroundColor, cursor: style.cursor };
    });
    expect(enabledStyles.background).not.toBe('rgba(0, 0, 0, 0)');
    expect(enabledStyles.cursor).toBe('pointer');
  });
});
