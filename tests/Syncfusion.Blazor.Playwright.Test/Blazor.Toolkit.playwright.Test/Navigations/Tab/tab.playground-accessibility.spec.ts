import { test, expect } from '@playwright/test';

const BASE = 'http://localhost:5000';

test('playground property buttons expose their selected state', async ({ page }) => {
    await page.goto(`${BASE}/navigations/tab`);
    await expect(page.locator('#tab-ready[data-ready="true"]')).toBeAttached();

    const playground = page.locator('.tab-playground-demo');
    await expect(playground).toBeVisible();

    const selectedIndex = playground.getByRole('group', { name: 'Selected tab index' });
    await expect(selectedIndex.getByRole('button', { name: 'Index 0' })).toHaveAttribute('aria-pressed', 'true');
    await selectedIndex.getByRole('button', { name: 'Index 1' }).click();
    await expect(selectedIndex.getByRole('button', { name: 'Index 0' })).toHaveAttribute('aria-pressed', 'false');
    await expect(selectedIndex.getByRole('button', { name: 'Index 1' })).toHaveAttribute('aria-pressed', 'true');

    const headerDisplay = playground.getByRole('group', { name: 'Header display mode' });
    await expect(headerDisplay.getByRole('button', { name: 'Icon + Text' })).toHaveAttribute('aria-pressed', 'true');
    await headerDisplay.getByRole('button', { name: 'Text Only' }).click();
    await expect(headerDisplay.getByRole('button', { name: 'Text Only' })).toHaveAttribute('aria-pressed', 'true');

    const headerStyle = playground.getByRole('group', { name: 'Tab header style' });
    await expect(headerStyle.getByRole('button', { name: 'Default' })).toHaveAttribute('aria-pressed', 'true');

    const overflowMode = playground.getByRole('group', { name: 'Tab overflow mode' });
    await expect(overflowMode.getByRole('button', { name: 'Auto' })).toHaveAttribute('aria-pressed', 'true');
});

test('release time picker has an accessible name', async ({ page }) => {
    await page.goto(`${BASE}/navigations/tab`);
    await expect(page.locator('#tab-ready[data-ready="true"]')).toBeAttached();
    const dashboard = page.getByTestId('tab-templates-demo');
    await expect(dashboard).toBeVisible();
    await dashboard.getByRole('tab', { name: /^Releases(?:\s|$)/ }).click();

    await expect(page.getByRole('combobox', { name: 'Release time' })).toBeVisible();
});
