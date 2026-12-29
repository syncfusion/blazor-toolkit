import { test, expect, Page } from '@playwright/test';

// FEAT-0003 R7–R9: Top, Bottom, Left and Right layouts, overflow, keyboard, popup placement and run-time changes.
const BASE = 'http://localhost:5000';

async function load(page: Page, query: string, size = { width: 1000, height: 720 }) {
  await page.setViewportSize(size);
  await page.goto(`${BASE}/tab?${query}`);
  await expect(page.locator('#tab-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
  await page.waitForFunction(() => performance.getEntriesByType('resource').some((e) => e.name.endsWith('scripts/tab.js')), undefined, { timeout: 15000 });
  await page.waitForTimeout(200);
}

const root = (page: Page) => page.getByTestId('tab-root');
const header = (page: Page) => page.locator('[data-testid=tab-root] > .e-tab-header');
const content = (page: Page) => page.locator('[data-testid=tab-root] > .e-tab-content-wrap');
const activeText = (page: Page) => page.evaluate(() => (document.activeElement as HTMLElement | null)?.textContent?.trim() ?? '');
const box = async (page: Page, selector: string) => (await page.locator(selector).first().boundingBox())!;

test.describe('Tab - orientation layout', () => {
  test('R7.1 Bottom places a horizontal header below the panels', async ({ page }) => {
    await load(page, 'orientation=bottom');
    const [h, c] = [(await header(page).boundingBox())!, (await content(page).boundingBox())!];
    expect(h.y).toBeGreaterThanOrEqual(c.y + c.height - 1);
    await expect(page.getByRole('tablist')).toHaveAttribute('aria-orientation', 'horizontal');
  });

  for (const rtl of [false, true]) {
    for (const side of ['left', 'right'] as const) {
      test(`R7.2 ${side} ${rtl ? 'RTL' : 'LTR'} places a vertical header on the expected side`, async ({ page }) => {
        await load(page, `orientation=${side}${rtl ? '&rtl=true' : ''}`);
        const [h, c] = [(await header(page).boundingBox())!, (await content(page).boundingBox())!];
        // Left is the start side: physical left in LTR, physical right in RTL.
        const headerOnLeft = (side === 'left') !== rtl;
        expect(headerOnLeft ? h.x + h.width <= c.x + 1 : h.x >= c.x + c.width - 1).toBe(true);
        await expect(page.getByRole('tablist')).toHaveAttribute('aria-orientation', 'vertical');
        const [a, b] = [await box(page, '#fx-tab-t0'), await box(page, '#fx-tab-t1')];
        expect(b.y).toBeGreaterThanOrEqual(a.y + a.height - 1);
      });
    }
  }

  test('R7.3 Left in Scroll mode scrolls vertically with up and down buttons', async ({ page }) => {
    await load(page, 'orientation=left&count=8&height=260&overflow=Scroll');
    const next = page.getByTestId('tab-scroll-right');
    const previous = page.getByTestId('tab-scroll-left');
    await expect(previous).toBeDisabled();
    await expect(next).toBeEnabled();
    const strip = page.locator('.e-tab-strip');
    await next.click();
    await expect.poll(() => strip.evaluate((el) => el.scrollTop)).toBeGreaterThan(0);
    expect(await strip.evaluate((el) => el.scrollLeft)).toBe(0);
    await expect(previous).toBeEnabled();
  });

  test('R7.3 Right in Popup mode moves the tabs that do not fit into the More tabs menu', async ({ page }) => {
    await load(page, 'orientation=right&count=8&height=260&overflow=Popup');
    await expect(root(page)).toHaveAttribute('data-overflow-mode', 'Popup');
    const more = page.getByRole('button', { name: 'More tabs' });
    await more.click();
    const menu = page.getByRole('menu', { name: 'More tabs' });
    await expect(menu).toBeVisible();
    await expect.poll(() => menu.getByRole('menuitem').count()).toBeGreaterThan(0);
    const [m, t] = [(await menu.boundingBox())!, (await more.boundingBox())!];
    // Right header: the menu opens toward the panels, on the trigger's left.
    expect(m.x + m.width).toBeLessThanOrEqual(t.x + 1);
    await page.keyboard.press('Escape');
    await expect(menu).toHaveCount(0);
    await expect(more).toBeFocused();
  });

  for (const rtl of [false, true]) {
    test(`R7.4 Left ${rtl ? 'RTL' : 'LTR'} opens the More tabs menu toward the panels`, async ({ page }) => {
      await load(page, `orientation=left&count=8&height=260&overflow=Popup${rtl ? '&rtl=true' : ''}`);
      const more = page.getByRole('button', { name: 'More tabs' });
      await more.click();
      const menu = page.getByRole('menu', { name: 'More tabs' });
      await expect(menu).toBeVisible();
      const [m, t] = [(await menu.boundingBox())!, (await more.boundingBox())!];
      expect(rtl ? m.x + m.width <= t.x + 1 : m.x >= t.x + t.width - 1).toBe(true);
    });
  }

  test('R7.4 Bottom opens the More tabs menu above the trigger', async ({ page }) => {
    await load(page, 'orientation=bottom&count=12&overflow=Popup&width=500');
    // Leave room above the strip, so the requested TopEnd placement needs no flip.
    await page.evaluate(() => { document.body.style.paddingBlockStart = '480px'; });
    await root(page).scrollIntoViewIfNeeded();
    const more = page.getByRole('button', { name: 'More tabs' });
    await more.click();
    const menu = page.getByRole('menu', { name: 'More tabs' });
    await expect(menu).toBeVisible();
    const [m, t] = [(await menu.boundingBox())!, (await more.boundingBox())!];
    expect(m.y + m.height).toBeLessThanOrEqual(t.y + 1);
  });
});

test.describe('Tab - orientation keyboard', () => {
  test('R8.2 a vertical tablist moves with ArrowDown/ArrowUp and ignores ArrowRight', async ({ page }) => {
    await load(page, 'orientation=left');
    await page.getByRole('tab', { name: 'Overview' }).focus();
    await page.keyboard.press('ArrowDown');
    await expect.poll(() => activeText(page)).toBe('Activity');
    await page.keyboard.press('ArrowRight');
    await expect.poll(() => activeText(page)).toBe('Activity');
    await page.keyboard.press('ArrowUp');
    await page.keyboard.press('ArrowUp');
    await expect.poll(() => activeText(page)).toBe('Billing');
    await page.keyboard.press('Enter');
    await expect(page.getByRole('tab', { name: 'Billing' })).toHaveAttribute('aria-selected', 'true');
  });

  test('R8.1 Bottom keeps ArrowRight/ArrowLeft', async ({ page }) => {
    await load(page, 'orientation=bottom');
    await page.getByRole('tab', { name: 'Overview' }).focus();
    await page.keyboard.press('ArrowRight');
    await expect.poll(() => activeText(page)).toBe('Activity');
    await page.keyboard.press('Space');
    await expect(page.getByRole('tab', { name: 'Activity' })).toHaveAttribute('aria-selected', 'true');
  });
});

test.describe('Tab - orientation at run time', () => {
  test('R9.1 switching orientation keeps the selected tab and its panel', async ({ page }) => {
    await load(page, 'count=6');
    await page.getByRole('tab', { name: 'Settings' }).click();
    for (const side of ['left', 'bottom', 'right', 'top']) {
      await page.locator(`#orientation-${side}`).click();
      await expect(root(page)).toHaveClass(new RegExp(`e-tab-${side}`));
      await expect(page.getByRole('tab', { name: 'Settings' })).toHaveAttribute('aria-selected', 'true');
      await expect(page.locator('[role=tabpanel]:not([hidden])')).toHaveText('Settings content');
    }
  });
});
