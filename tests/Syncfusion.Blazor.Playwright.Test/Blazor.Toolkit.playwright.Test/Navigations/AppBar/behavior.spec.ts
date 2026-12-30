// AppBar browser behavior: overflow menu, contextual focus hand-off and scroll effects.
// Pages live in Blazor.Toolkit.Playwright.Samples under /appbar/*; they are test fixtures, not showcase demos.

import { test, expect, type Page } from '@playwright/test';

const HOST = 'http://localhost:5000';

async function open(page: Page, route: string, width = 1280) {
  await page.setViewportSize({ width, height: 700 });
  await page.goto(`${HOST}${route}`, { waitUntil: 'commit' });
  await expect(page.locator('#appbar-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
  await page.waitForLoadState('networkidle');
}

const toggle = (page: Page) => page.locator('#overflow-bar [data-appbar-overflow-toggle]');
const menu = (page: Page) => page.locator('#overflow-bar-overflow-menu');
const items = (page: Page) => menu(page).locator('[role="menuitem"]');
const focusedText = (page: Page) => page.evaluate(() => document.activeElement?.textContent?.trim() ?? '');

test.describe('AppBar overflow menu @appbar', () => {
  test('P-APPBAR-081 narrow width moves trailing commands into the menu and keeps title and leading content inline', async ({ page }) => {
    await open(page, '/appbar/overflow-menu', 640);
    await expect(toggle(page)).toBeVisible();
    await expect(page.locator('#overflow-bar')).toHaveClass(/e-appbar-overflow-active/);
    await expect(items(page)).toHaveText(['Home', 'Documents', 'Samples', 'Archive', 'Settings', 'Account']);
    await expect(page.getByTestId('appbar-title')).toBeVisible();
    await expect(page.locator('#overflow-bar .e-appbar-leading').getByRole('button', { name: 'Menu' })).toBeVisible();
  });

  test('P-APPBAR-082 toggle opens the menu on the first enabled item and Escape returns focus to it', async ({ page }) => {
    await open(page, '/appbar/overflow-menu', 640);
    await expect(toggle(page)).toHaveAttribute('aria-expanded', 'false');
    await expect(toggle(page)).toHaveAttribute('aria-haspopup', 'menu');
    await expect(toggle(page)).toHaveAttribute('aria-controls', 'overflow-bar-overflow-menu');
    await toggle(page).click();
    await expect(toggle(page)).toHaveAttribute('aria-expanded', 'true');
    await expect(menu(page)).toBeVisible();
    expect(await focusedText(page)).toBe('Home');
    await page.keyboard.press('Escape');
    await expect(menu(page)).toBeHidden();
    await expect(toggle(page)).toHaveAttribute('aria-expanded', 'false');
    await expect(toggle(page)).toBeFocused();
  });

  test('P-APPBAR-083 arrow keys, Home and End move between enabled items and wrap', async ({ page }) => {
    await open(page, '/appbar/overflow-menu', 640);
    await toggle(page).focus();
    await page.keyboard.press('Enter');
    expect(await focusedText(page)).toBe('Home');
    await page.keyboard.press('ArrowUp');
    expect(await focusedText(page)).toBe('Account');
    await page.keyboard.press('ArrowDown');
    expect(await focusedText(page)).toBe('Home');
    await page.keyboard.press('ArrowDown');
    await page.keyboard.press('ArrowDown');
    await page.keyboard.press('ArrowDown');
    expect(await focusedText(page)).toBe('Settings');
    await page.keyboard.press('Home');
    expect(await focusedText(page)).toBe('Home');
    await page.keyboard.press('End');
    expect(await focusedText(page)).toBe('Account');
  });

  test('P-APPBAR-084 activating a menu item runs the original command, closes the menu and returns focus', async ({ page }) => {
    await open(page, '/appbar/overflow-menu', 640);
    await toggle(page).click();
    await items(page).filter({ hasText: 'Settings' }).click();
    await expect(page.locator('#last-action')).toHaveText('Settings');
    await expect(menu(page)).toBeHidden();
    await expect(toggle(page)).toBeFocused();
  });

  test('P-APPBAR-085 a disabled command stays disabled in the menu', async ({ page }) => {
    await open(page, '/appbar/overflow-menu', 640);
    await toggle(page).click();
    await expect(items(page).filter({ hasText: 'Archive' })).toBeDisabled();
    await expect(items(page).filter({ hasText: 'Home' })).toBeEnabled();
  });

  test('P-APPBAR-086 widening the viewport returns every command inline and hides the toggle', async ({ page }) => {
    await open(page, '/appbar/overflow-menu', 640);
    await expect(toggle(page)).toBeVisible();
    await page.setViewportSize({ width: 1280, height: 700 });
    await expect(toggle(page)).toBeHidden();
    await expect(items(page)).toHaveCount(0);
    await expect(page.locator('#overflow-bar .e-appbar-content').getByRole('button', { name: 'Account' })).toBeVisible();
  });
});

test.describe('AppBar contextual focus @appbar', () => {
  test('P-APPBAR-030 showing the companion from outside the bar leaves focus where it was', async ({ page }) => {
    await open(page, '/appbar/contextual');
    await page.locator('#contextual-checkbox').click();
    await expect(page.getByTestId('appbar-contextual-content')).toBeVisible();
    await expect(page.locator('#contextual-checkbox')).toBeFocused();
  });

  test('P-APPBAR-090 hiding the companion while focus is outside the bar does not move focus', async ({ page }) => {
    await open(page, '/appbar/contextual');
    await page.locator('#contextual-checkbox').click();
    await expect(page.getByTestId('appbar-contextual-content')).toBeVisible();
    // Clear the selection from outside the bar: the page owns focus, so the component must not take it.
    await page.locator('#contextual-checkbox').focus();
    await page.evaluate(() => (document.querySelector('#contextual-clear') as HTMLButtonElement).click());
    await expect(page.getByTestId('appbar-contextual-content')).toHaveCount(0);
    await expect(page.locator('#contextual-checkbox')).toBeFocused();
  });

  test('P-APPBAR-032 a swap started from own content moves focus in and returns it on hide', async ({ page }) => {
    await open(page, '/appbar/contextual');
    const selectAll = page.getByTestId('appbar-content').getByRole('button', { name: 'Select all' });
    await selectAll.focus();
    await page.keyboard.press('Enter');
    await expect(page.locator('#contextual-clear')).toBeFocused();
    await page.keyboard.press('Enter');
    await expect(page.getByTestId('appbar-contextual-content')).toHaveCount(0);
    await expect(selectAll).toBeFocused();
  });
});

test.describe('AppBar scroll effects @appbar', () => {
  test('P-APPBAR-046 without ScrollTarget the nearest scrollable ancestor drives hide on scroll', async ({ page }) => {
    await open(page, '/appbar/scroll-ancestor');
    const bar = page.getByTestId('appbar-root').filter({ hasText: 'Nested' });
    await page.locator('#nested-region').evaluate((element) => { element.scrollTop = 300; });
    await expect(bar).toHaveClass(/e-appbar-hidden/, { timeout: 5000 });
    await page.locator('#nested-region').evaluate((element) => { element.scrollTop = 0; });
    await expect(bar).not.toHaveClass(/e-appbar-hidden/, { timeout: 5000 });
  });

  test('P-APPBAR-042 a focused bar does not hide, and a hidden bar shows when focus re-enters', async ({ page }) => {
    await open(page, '/appbar/scroll-ancestor');
    const bar = page.getByTestId('appbar-root').filter({ hasText: 'Nested' });
    const region = page.locator('#nested-region');
    await page.locator('#nested-share').focus();
    await region.evaluate((element) => { element.scrollTop = 300; });
    await page.waitForTimeout(300);
    await expect(bar).not.toHaveClass(/e-appbar-hidden/);

    await page.locator('#after-region').focus();
    await region.evaluate((element) => { element.scrollTop = 700; });
    await expect(bar).toHaveClass(/e-appbar-hidden/, { timeout: 5000 });

    await page.keyboard.press('Shift+Tab');
    await expect(page.locator('#nested-share')).toBeFocused();
    await expect(bar).not.toHaveClass(/e-appbar-hidden/, { timeout: 5000 });
  });
});
