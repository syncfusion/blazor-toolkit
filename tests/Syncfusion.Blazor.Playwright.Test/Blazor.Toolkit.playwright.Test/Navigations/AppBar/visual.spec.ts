import { test, expect, type Page } from '@playwright/test';

const HOST = process.env.APPBAR_SAMPLES_URL ?? 'http://localhost:5000';

async function openRoute(page: Page, route: string) {
  await page.goto(`${HOST}${route}`, { waitUntil: 'commit' });
  await expect(page.locator('#appbar-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
}

const shots: { id: string; route: string; selector: string }[] = [
  { id: 'V-AB-002', route: '/appbar/fixed', selector: '[data-testid="appbar-root"].e-appbar-fixed' },
  { id: 'V-AB-003', route: '/appbar/sticky', selector: '[data-testid="appbar-root"].e-appbar-sticky' },
  { id: 'V-AB-014', route: '/appbar/edge', selector: '#edge-empty [data-testid="appbar-root"]' },
];

test.describe('AppBar visual and behavior checks @appbar', () => {
  for (const shot of shots) {
    test(`${shot.id} matches its CI baseline`, async ({ page }) => {
      await openRoute(page, shot.route);
      const target = page.locator(shot.selector).first();
      await expect(target).toBeVisible();
      const platformSuffix = process.platform === 'win32' ? '' : '-chromium-linux';
      await expect(target).toHaveScreenshot(`${shot.id}${platformSuffix}.png`, {
        animations: 'disabled',
        caret: 'hide',
      });
    });
  }

  test('V-AB-001 default AppBar exposes its title and working Save action', async ({ page }) => {
    await openRoute(page, '/appbar/default');
    const bar = page.getByTestId('appbar-root');
    await expect(bar).toBeVisible();
    await expect(bar).toHaveClass(/e-primary/);
    await expect(bar.getByTestId('appbar-title')).toHaveText('Toolkit');
    await expect(bar.getByRole('button', { name: 'Menu' })).toBeVisible();
    await expect(bar.getByRole('button', { name: 'Share' })).toBeVisible();
    await expect(page.locator('#save-count')).toHaveText('0');
    await bar.getByRole('button', { name: 'Save' }).click();
    await expect(page.locator('#save-count')).toHaveText('1');
  });

  test('V-AB-004 bottom AppBar renders as a footer with its action', async ({ page }) => {
    await openRoute(page, '/appbar/fixed-sticky');
    const bar = page.locator('footer[data-testid="appbar-root"]');
    await expect(bar).toBeVisible();
    await expect(bar).toHaveClass(/e-appbar-bottom/);
    await expect(bar.getByTestId('appbar-title')).toHaveText('Bottom');
    await expect(bar.getByRole('button', { name: 'Done' })).toBeVisible();
  });

  test('V-AB-005 dense AppBar applies its compact mode', async ({ page }) => {
    await openRoute(page, '/appbar/dense');
    const bar = page.getByTestId('appbar-root');
    await expect(bar).toHaveClass(/e-appbar-dense/);
    await expect(bar.getByTestId('appbar-title')).toHaveText('Dense');
    await expect(bar).toHaveCSS('--e-appbar-height', '48px');
  });

  test('V-AB-006 navigation AppBar actions update the navigation status', async ({ page }) => {
    await openRoute(page, '/appbar/navigation');
    const bar = page.getByTestId('appbar-root');
    await expect(bar.getByTestId('appbar-title')).toHaveText('Navigate');
    await expect(bar.getByRole('button', { name: 'Menu' })).toBeVisible();
    await bar.getByRole('button', { name: 'Menu' }).click();
    await expect(page.locator('#nav-status')).toHaveText('menu');
  });

  test('V-AB-007 templated AppBar renders its title, leading content, and action', async ({ page }) => {
    await openRoute(page, '/appbar/templates');
    const bar = page.getByTestId('appbar-root');
    await expect(bar.getByTestId('appbar-title')).toHaveText('Templated');
    await expect(bar.locator('.e-appbar-leading')).toContainText('Brand');
    await expect(bar.getByRole('button', { name: 'Action' })).toBeVisible();
  });

  test('V-AB-008 overflow scenario enables wrapped AppBar content', async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await openRoute(page, '/appbar/overflow');
    const bar = page.getByTestId('appbar-root');
    await expect(bar).toHaveClass(/e-appbar-wrap/);
    await expect(bar.getByTestId('appbar-content')).toHaveCSS('flex-wrap', 'wrap');
    await expect(bar.getByRole('button')).toHaveCount(4);
  });

  test('V-AB-009 responsive AppBar fits a narrow viewport without page overflow', async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await openRoute(page, '/appbar/responsive');
    const bar = page.getByTestId('appbar-root');
    await expect(bar.getByTestId('appbar-title')).toHaveText('Responsive');
    await expect(bar.getByRole('button')).toHaveCount(4);
    const overflow = await page.evaluate(() =>
      document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(1);
  });

  test('V-AB-010 states AppBar exposes its state label and actions', async ({ page }) => {
    await openRoute(page, '/appbar/states');
    const bar = page.getByTestId('appbar-root');
    await expect(bar).toHaveAttribute('aria-label', 'States');
    await expect(bar.getByTestId('appbar-title')).toHaveText('States');
    await expect(bar.getByRole('button', { name: 'First' })).toBeVisible();
    await expect(bar.getByRole('button', { name: 'Last' })).toBeVisible();
  });

  test('V-AB-011 RTL AppBar and its host use right-to-left direction', async ({ page }) => {
    await openRoute(page, '/appbar/rtl');
    const host = page.locator('#states-host');
    const bar = page.getByTestId('appbar-root');
    await expect(host).toHaveAttribute('dir', 'rtl');
    await expect(bar).toHaveCSS('direction', 'rtl');
    await expect(bar.getByTestId('appbar-title')).toHaveText('RTL');
  });

  test('V-AB-012 dark theme is applied to the AppBar host and surface', async ({ page }) => {
    await openRoute(page, '/appbar/states?theme=dark');
    const host = page.locator('#states-host');
    const bar = page.getByTestId('appbar-root');
    await expect(host).toHaveClass(/e-dark-mode/);
    await expect(host).toHaveCSS('background-color', 'rgb(27, 27, 27)');
    await expect(host).toHaveCSS('color', 'rgb(255, 255, 255)');
    await expect(bar).toHaveCSS('background-color', 'rgba(0, 0, 0, 0)');
  });

  test('V-AB-013 long-content edge case keeps its AppBar and content rendered', async ({ page }) => {
    await openRoute(page, '/appbar/edge');
    const section = page.locator('#edge-long');
    await expect(section.getByTestId('appbar-root').getByTestId('appbar-title')).toHaveText('Edge');
    await expect(section.getByRole('button', { name: 'Action' })).toBeVisible();
    await expect(section).toContainText('Long content');
    const contentHeight = await section.evaluate((element) => element.scrollHeight);
    expect(contentHeight).toBeGreaterThan(2000);
  });

  test('V-AB-016 one-item edge case renders its single action', async ({ page }) => {
    await openRoute(page, '/appbar/edge');
    const bar = page.locator('#edge-one [data-testid="appbar-root"]');
    await expect(bar.getByTestId('appbar-title')).toHaveText('One item');
    await expect(bar.getByRole('button', { name: 'Action' })).toHaveCount(1);
  });

  test('V-AB-018 fifty-item edge case renders all actions', async ({ page }) => {
    await openRoute(page, '/appbar/edge');
    const bar = page.locator('#edge-fifty [data-testid="appbar-root"]');
    await expect(bar.getByTestId('appbar-title')).toHaveText('Fifty items');
    await expect(bar.getByRole('button', { name: /^Item \d+$/ })).toHaveCount(50);
    await expect(bar.getByRole('button', { name: 'Item 50' })).toBeVisible();
  });

  test('V-AB-019 primary AppBar uses its primary surface and readable content', async ({ page }) => {
    await openRoute(page, '/appbar/default');
    const bar = page.locator('[data-testid="appbar-root"].e-primary');
    await expect(bar).toBeVisible();
    const colors = await bar.evaluate((element) => {
      const style = getComputedStyle(element);
      return { background: style.backgroundColor, foreground: style.color };
    });
    expect(colors.background).not.toBe('rgba(0, 0, 0, 0)');
    expect(colors.foreground).not.toBe('rgba(0, 0, 0, 0)');
    await expect(bar.getByTestId('appbar-title')).toHaveText('Toolkit');
  });

  test('V-AB-020 navigation AppBar exposes Docs and updates its action status', async ({ page }) => {
    await openRoute(page, '/appbar/navigation');
    const bar = page.getByTestId('appbar-root');
    await expect(bar.getByRole('button', { name: 'Docs' })).toBeVisible();
    await expect(bar.getByRole('button', { name: 'Account' })).toBeVisible();
    await bar.getByRole('button', { name: 'Docs' }).click();
    await expect(page.locator('#nav-status')).toHaveText('docs');
  });

  test('V-AB-015 high-contrast emulation applies system colors to the AppBar', async ({ page }) => {
    await page.emulateMedia({ forcedColors: 'active' });
    await openRoute(page, '/appbar/high-contrast');
    expect(await page.evaluate(() => matchMedia('(forced-colors: active)').matches)).toBe(true);
    const bar = page.getByTestId('appbar-root');
    const styles = await bar.evaluate((element) => {
      const style = getComputedStyle(element);
      return {
        forcedColorAdjust: style.forcedColorAdjust,
        background: style.backgroundColor,
        foreground: style.color,
        borderStyle: style.borderTopStyle,
        boxShadow: style.boxShadow,
      };
    });
    expect(styles.forcedColorAdjust).toBe('none');
    expect(styles.background).not.toBe('rgba(0, 0, 0, 0)');
    expect(styles.foreground).not.toBe('rgba(0, 0, 0, 0)');
    expect(styles.borderStyle).not.toBe('none');
    expect(styles.boxShadow).toBe('none');
  });

  test('V-APPBAR-004 primary surface matches its CI baseline', async ({ page }) => {
    await openRoute(page, '/appbar/basic');
    const target = page.getByTestId('appbar-root');
    await expect(target).toBeVisible();
    await expect(target).toHaveScreenshot('V-APPBAR-004.png', {
      animations: 'disabled',
      caret: 'hide',
      maxDiffPixelRatio: 0.01,
    });
  });

  test('V-APPBAR-003 dense bar matches its CI baseline', async ({ page }) => {
    await openRoute(page, '/appbar/modes');
    const target = page.locator('[data-testid="appbar-root"].e-appbar-dense');
    await expect(target).toBeVisible();
    await expect(target).toHaveScreenshot('V-APPBAR-003.png', {
      animations: 'disabled',
      caret: 'hide',
      maxDiffPixelRatio: 0.01,
    });
  });

  test('V-APPBAR-026 keyboard-focused action exposes a visible focus indicator', async ({ page }) => {
    await openRoute(page, '/appbar/basic');
    const menu = page.getByRole('button', { name: 'Menu' });
    const save = page.getByRole('button', { name: 'Save' });
    await menu.focus();
    await page.keyboard.press('Tab');
    await expect(save).toBeFocused();
    const focusStyle = await save.evaluate((element) => ({
      isFocusVisible: element.matches(':focus-visible'),
      boxShadow: getComputedStyle(element).boxShadow,
    }));
    expect(focusStyle.isFocusVisible).toBe(true);
    expect(focusStyle.boxShadow).not.toBe('none');
  });

});
