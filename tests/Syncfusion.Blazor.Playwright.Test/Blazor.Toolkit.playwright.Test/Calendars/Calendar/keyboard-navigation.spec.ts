import { test, expect } from '@playwright/test';

test.describe('SfCalendar - Keyboard Navigation', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('http://localhost:5000/calendar-test');
    await page.waitForLoadState('networkidle');
    await page.locator('#calendar-test').waitFor({ state: 'visible', timeout: 5000 });
  });

  test('arrow keys move focus and Enter selects', async ({ page }) => {
    const calendar = page.locator('#calendar-test');
    const currentMonthCells = calendar.locator('td.e-cell:not(.e-other-month)');
    await currentMonthCells.first().waitFor({ state: 'visible', timeout: 10_000 });
    const initialCell = currentMonthCells.first();
    const initialId = await initialCell.getAttribute('id');
    expect(initialId).toBeTruthy();
    await initialCell.click();
    await expect(initialCell).toHaveAttribute('aria-selected', 'true');

    const table = calendar.locator('table').first();
    await table.focus();
    await expect(table).toBeFocused();
    await page.keyboard.press('ArrowRight');

    await expect
      .poll(async () => {
        const focused = calendar.locator('td.e-focused-date').first();
        if (!(await focused.count())) return null;
        return focused.getAttribute('id');
      }, { timeout: 8_000, intervals: [100, 200, 400] })
      .not.toBe(initialId);

    const focused = calendar.locator('td.e-focused-date').first();
    await expect(focused).toBeVisible();

    const focusedIdBeforeEnter = await focused.getAttribute('id');
    expect(focusedIdBeforeEnter).toBeTruthy();

    await page.keyboard.press('Enter');
    const focusedCell = page.locator(`#calendar-test td[id="${focusedIdBeforeEnter}"]`);
    await expect(focusedCell).toHaveAttribute('aria-selected', 'true', { timeout: 15_000 });
  });
});
