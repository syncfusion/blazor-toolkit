import { test, expect, type Page } from '@playwright/test';

const BASE = 'http://localhost:5000';

async function openList(page: Page, route: string) {
  await page.goto(BASE + route, { waitUntil: 'commit' });
  await expect(page.locator('#list-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
}

test.describe('List visual structure @list', () => {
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
