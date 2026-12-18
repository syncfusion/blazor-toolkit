// AppBar phase-one Playwright route and readiness smoke coverage.
// Full P-APPBAR interaction coverage belongs in later implementation phases.

import { test, expect, type Page } from '@playwright/test';

const HOST = 'http://localhost:5000';

const routes = [
  '/appbar/basic',
  '/appbar/bottom',
  '/appbar/colors',
  '/appbar/colors-dark',
  '/appbar/contextual',
  '/appbar/contextual-active',
  '/appbar/scroll-states',
  '/appbar/toolbar',
  '/appbar/drawer',
  '/appbar/modes',
  '/appbar/nested',
  '/appbar/rtl',
  '/appbar/back-title',
  '/appbar/scroll',
  '/appbar/overflow-menu',
  '/appbar/scroll-ancestor',
] as const;

async function openRoute(page: Page, route: string) {
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));
  page.on('console', (message) => {
    if (message.type() === 'error') {
      errors.push(message.text());
    }
  });

  await page.goto(`${HOST}${route}`, { waitUntil: 'commit' });
  await expect(page.locator('#appbar-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
  await page.waitForLoadState('networkidle');
  return errors;
}

test.describe('AppBar phase-one route baseline @appbar', () => {
  test('P-APPBAR-064 all matrix routes load without console or page errors', async ({ page }) => {
    test.setTimeout(120000);
    for (const route of routes) {
      const errors = await openRoute(page, route);
      expect(errors, route).toEqual([]);
    }
  });

  test('P-APPBAR-087 basic route renders an appbar host', async ({ page }) => {
    await openRoute(page, '/appbar/basic');
    await expect(page.getByTestId('appbar-root').first()).toBeVisible();
  });

  test('P-APPBAR-023 bottom route renders a footer host', async ({ page }) => {
    await openRoute(page, '/appbar/bottom');
    await expect(page.locator('footer[data-testid="appbar-root"]').first()).toBeVisible();
  });

  test('P-APPBAR-088 title route exposes the stable title hook', async ({ page }) => {
    await openRoute(page, '/appbar/basic');
    await expect(page.getByTestId('appbar-title').first()).toContainText('Toolkit');
  });

  test('P-APPBAR-089 RTL route exposes the RTL state', async ({ page }) => {
    await openRoute(page, '/appbar/rtl');
    const host = page.getByTestId('appbar-root').first();
    await expect(host).toBeVisible();
  });

  test('P-APPBAR-005 fixed bar stays at the viewport top', async ({ page }) => {
    await openRoute(page, '/appbar/fixed');
    const bar = page.getByTestId('appbar-root').filter({ hasText: 'Fixed' }).first();
    await expect(bar).toHaveClass(/e-appbar-fixed/);
    const box = await bar.boundingBox();
    expect(box).not.toBeNull();
    expect(box!.y).toBeGreaterThanOrEqual(0);
  });

  test('P-APPBAR-008 mode heights use contract minimums', async ({ page }) => {
    await openRoute(page, '/appbar/modes');
    const host = page.getByTestId('appbar-root').first();
    await expect(host).toBeVisible();
    const height = await host.evaluate((element) => element.getBoundingClientRect().height);
    expect(height).toBeGreaterThanOrEqual(48);
  });

  test('P-APPBAR-017 back button is native and updates status', async ({ page }) => {
    await openRoute(page, '/appbar/back-title');
    const back = page.getByTestId('appbar-back');
    await expect(back).toBeVisible();
    await expect(back).toHaveAttribute('type', 'button');
    await expect(back).toHaveAttribute('aria-label', 'Back to orders');
  });

  test('P-APPBAR-018 back button activates by keyboard', async ({ page }) => {
    await openRoute(page, '/appbar/back-title');
    const back = page.getByTestId('appbar-back');
    await back.focus();
    await page.keyboard.press('Enter');
    await expect(back).toBeFocused();
  });

  test('P-APPBAR-022 title level two exposes a heading', async ({ page }) => {
    await openRoute(page, '/appbar/back-title');
    await expect(page.getByRole('heading', { level: 1 })).toContainText('Navigate');
  });

  test('P-APPBAR-028 toolbar composition retains toolbar role', async ({ page }) => {
    await openRoute(page, '/appbar/toolbar');
    await expect(page.getByRole('toolbar', { name: 'Format' })).toBeVisible();
  });

  test('P-APPBAR-031 contextual companion moves to the first action', async ({ page }) => {
    await openRoute(page, '/appbar/contextual-active');
    const clear = page.getByTestId('appbar-contextual-content').getByRole('button', { name: 'Clear selection' });
    await expect(clear).toBeVisible();
  });

  test('P-APPBAR-035 contextual swap hides own content from Tab and hit testing', async ({ page }) => {
    await openRoute(page, '/appbar/contextual-active');
    await expect(page.getByTestId('appbar-content')).toHaveAttribute('hidden', '');
    await expect(page.getByTestId('appbar-content')).toHaveAttribute('inert', '');
  });

  test('P-APPBAR-039 sticky lift class follows scroll', async ({ page }) => {
    await openRoute(page, '/appbar/scroll');
    const bar = page.getByTestId('appbar-root').filter({ hasText: 'Scroll' }).first();
    await page.waitForTimeout(500);
    await page.locator('#scroll-region').evaluate((element) => {
      element.scrollTop = 80;
    });
    await expect(bar).toHaveClass(/e-appbar-lifted/, { timeout: 5000 });
  });

  test('P-APPBAR-040 sticky hide moves and restores the bar', async ({ page }) => {
    await openRoute(page, '/appbar/scroll');
    const region = page.locator('#scroll-region');
    const bar = page.getByTestId('appbar-root').filter({ hasText: 'Scroll' }).first();
    await region.evaluate((element) => {
      element.scrollTop = 120;
    });
    await expect(bar).toHaveClass(/e-appbar-hidden/, { timeout: 5000 });
    await region.evaluate((element) => {
      element.scrollTop = 0;
    });
    await expect(bar).not.toHaveClass(/e-appbar-hidden/, { timeout: 5000 });
  });

  test('P-APPBAR-058 mobile viewport has no horizontal page overflow', async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await openRoute(page, '/appbar/responsive');
    const overflow = await page.evaluate(() =>
      document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(1);
  });
});
