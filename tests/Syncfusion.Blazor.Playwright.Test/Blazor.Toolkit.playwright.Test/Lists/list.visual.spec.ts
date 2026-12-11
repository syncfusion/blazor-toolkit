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
});
