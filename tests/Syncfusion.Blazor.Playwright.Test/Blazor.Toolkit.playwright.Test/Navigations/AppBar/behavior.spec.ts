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

function contrastRatio(foreground: string, background: string) {
  const luminance = (color: string) => {
    const channels = color.match(/[\d.]+/g);
    if (!channels || channels.length < 3) {
      throw new Error(`Expected a computed RGB color, received "${color}".`);
    }

    const linear = channels.slice(0, 3).map((channel) => {
      const value = Number(channel) / 255;
      return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
    });
    return 0.2126 * linear[0] + 0.7152 * linear[1] + 0.0722 * linear[2];
  };
  const foregroundLuminance = luminance(foreground);
  const backgroundLuminance = luminance(background);
  return (Math.max(foregroundLuminance, backgroundLuminance) + 0.05)
    / (Math.min(foregroundLuminance, backgroundLuminance) + 0.05);
}

async function keyboardFocusProjectedButton(page: Page, route: string, name: string) {
  await open(page, route);
  const button = page.locator('.e-appbar').getByRole('button', { name });
  await page.keyboard.press('Tab');
  await expect(button).toBeFocused();
  expect(await button.evaluate((element) => element.matches(':focus-visible'))).toBe(true);
  return button;
}

async function readFocusIndicator(button: ReturnType<Page['locator']>) {
  return button.evaluate((element) => {
    const host = element.closest('.e-appbar');
    if (!host) {
      throw new Error('The projected button must be inside an AppBar host.');
    }

    const style = getComputedStyle(element);
    const hostStyle = getComputedStyle(host);
    const buttonBounds = element.getBoundingClientRect();
    const outlineWidth = Number.parseFloat(style.outlineWidth);
    const outlineOffset = Number.parseFloat(style.outlineOffset) || 0;
    const extent = Math.max(0, outlineWidth + outlineOffset);
    return {
      outlineStyle: style.outlineStyle,
      outlineWidth,
      outlineColor: style.outlineColor,
      hostBackground: hostStyle.backgroundColor,
      hostOverflow: hostStyle.overflow,
      bounds: {
        left: buttonBounds.left - extent,
        top: buttonBounds.top - extent,
        right: buttonBounds.right + extent,
        bottom: buttonBounds.bottom + extent,
      },
      viewport: { width: window.innerWidth, height: window.innerHeight },
    };
  });
}

const toggle = (page: Page) => page.locator('#overflow-bar [data-appbar-overflow-toggle]');
const menu = (page: Page) => page.locator('#overflow-bar-overflow-menu');
const items = (page: Page) => menu(page).locator('[role="menuitem"]');
const focusedText = (page: Page) => page.evaluate(() => document.activeElement?.textContent?.trim() ?? '');

test.describe('AppBar projected-button focus indicator @appbar', () => {
  test('P-APPBAR-029 keyboard focus has a contrasting, unclipped outline', async ({ page }) => {
    for (const [route, name] of [['/appbar/basic', 'Menu'], ['/appbar/colors-dark', 'First']] as const) {
      const button = await keyboardFocusProjectedButton(page, route, name);
      const indicator = await readFocusIndicator(button);

      expect(indicator.outlineStyle).toBe('solid');
      expect(indicator.outlineWidth).toBeGreaterThanOrEqual(2);
      expect(contrastRatio(indicator.outlineColor, indicator.hostBackground)).toBeGreaterThanOrEqual(3);
      expect(indicator.hostOverflow).toBe('visible');
      expect(indicator.bounds.left).toBeGreaterThanOrEqual(0);
      expect(indicator.bounds.top).toBeGreaterThanOrEqual(0);
      expect(indicator.bounds.right).toBeLessThanOrEqual(indicator.viewport.width);
      expect(indicator.bounds.bottom).toBeLessThanOrEqual(indicator.viewport.height);
    }

    await page.emulateMedia({ forcedColors: 'active' });
    const button = await keyboardFocusProjectedButton(page, '/appbar/basic', 'Menu');
    const indicator = await readFocusIndicator(button);
    const highlight = await page.evaluate(() => {
      const probe = document.createElement('span');
      probe.style.color = 'Highlight';
      document.body.append(probe);
      const color = getComputedStyle(probe).color;
      probe.remove();
      return color;
    });

    expect(indicator.outlineStyle).toBe('solid');
    expect(indicator.outlineWidth).toBeGreaterThanOrEqual(2);
    expect(indicator.outlineColor).toBe(highlight);
    expect(contrastRatio(indicator.outlineColor, indicator.hostBackground)).toBeGreaterThanOrEqual(3);
    expect(indicator.hostOverflow).toBe('visible');
    expect(indicator.bounds.left).toBeGreaterThanOrEqual(0);
    expect(indicator.bounds.top).toBeGreaterThanOrEqual(0);
    expect(indicator.bounds.right).toBeLessThanOrEqual(indicator.viewport.width);
    expect(indicator.bounds.bottom).toBeLessThanOrEqual(indicator.viewport.height);
  });
});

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
    await expect.poll(() => focusedText(page)).toBe('Home');
    await expect(items(page).filter({ hasText: 'Home' })).toHaveAttribute('tabindex', '0');
    await expect(items(page).filter({ hasText: 'Documents' })).toHaveAttribute('tabindex', '-1');
    await page.keyboard.press('Escape');
    await expect(menu(page)).toBeHidden();
    await expect(toggle(page)).toHaveAttribute('aria-expanded', 'false');
    await expect(toggle(page)).toBeFocused();
  });

  test('P-APPBAR-083 arrow keys, Home and End move between enabled items and wrap', async ({ page }) => {
    await open(page, '/appbar/overflow-menu', 640);
    await toggle(page).focus();
    await page.keyboard.press('Enter');
    // FEAT-0003: focus moves in once SfPopup reports the surface is shown and positioned.
    await expect.poll(() => focusedText(page)).toBe('Home');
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
    await expect(items(page).filter({ hasText: 'Account' })).toHaveAttribute('tabindex', '0');
    await expect(menu(page).locator('[role="menuitem"][tabindex="0"]')).toHaveCount(1);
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

test.describe('AppBar overflow menu in SfPopup (FEAT-0003) @appbar', () => {
  test('R3.1 promoting an open script-only menu transfers visibility and focus to the popup host', async ({ page }) => {
    await page.setViewportSize({ width: 640, height: 700 });
    await page.goto(`${HOST}/appbar/overflow-menu-static`);
    await expect(toggle(page)).toBeVisible();
    await expect(items(page)).toHaveText(['Home', 'Documents', 'Samples', 'Archive', 'Settings', 'Account']);
    await toggle(page).click();
    await expect(menu(page)).toBeVisible();

    const promotion = await page.evaluate(async (moduleUrl) => {
      const appbar = await import(moduleUrl);
      const root = document.querySelector('#overflow-bar');
      const oldMenu = document.querySelector('#overflow-bar-overflow-menu');
      const oldLayer = root?.querySelector('[data-appbar-overflow-layer]');
      if (!root || !oldMenu || !oldLayer) {
        throw new Error('Expected the script-only overflow menu to be mounted.');
      }

      const popupRoot = document.createElement('div');
      popupRoot.className = 'e-popup e-appbar-overflow-popup';
      popupRoot.dataset.testid = 'popup-root';
      const content = document.createElement('div');
      content.className = 'e-popup-content';
      const menu = document.createElement('div');
      menu.id = 'overflow-bar-overflow-menu';
      menu.className = 'e-appbar-overflow-menu';
      menu.setAttribute('data-appbar-overflow-menu', '');
      menu.setAttribute('role', 'menu');
      content.append(menu);
      popupRoot.append(content);
      oldLayer.replaceWith(popupRoot);

      const hostCalls: Array<[string, ...unknown[]]> = [];
      await appbar.initializeOverflow(root, {}, {
        invokeMethodAsync: async (method: string, ...args: unknown[]) => {
          hostCalls.push([method, ...args]);
        },
      });
      appbar.focusOverflowMenu(root);

      return {
        hostCalls,
        expanded: root.querySelector('[data-appbar-overflow-toggle]')?.getAttribute('aria-expanded'),
        menuCount: root.querySelectorAll('#overflow-bar-overflow-menu').length,
        oldMenuConnected: oldMenu.isConnected,
        focusedItem: document.activeElement?.getAttribute('aria-label'),
        eligibleTabStops: root.querySelectorAll('#overflow-bar-overflow-menu [role="menuitem"][tabindex="0"]').length,
      };
    }, `${HOST}/_content/Syncfusion.Blazor.Toolkit/scripts/appbar.js`);

    expect(promotion.hostCalls).toContainEqual(['SetOverflowOpen', true]);
    expect(promotion.expanded).toBe('true');
    expect(promotion.menuCount).toBe(1);
    expect(promotion.oldMenuConnected).toBe(false);
    expect(promotion.focusedItem).toBe('Home');
    expect(promotion.eligibleTabStops).toBe(1);
  });
  
  test('R3.1 interactive menu opens inside the SfPopup root, below the toggle', async ({ page }) => {
    await open(page, '/appbar/overflow-menu', 640);
    await toggle(page).click();
    await expect(menu(page)).toBeVisible();
    const popupRoot = page.locator('#overflow-bar [data-testid="popup-root"]');
    await expect(popupRoot).toHaveCSS('position', 'fixed');
    await expect(popupRoot.locator('#overflow-bar-overflow-menu')).toHaveCount(1);
    const t = await toggle(page).boundingBox();
    const m = await menu(page).boundingBox();
    expect(m!.y).toBeGreaterThanOrEqual(t!.y + t!.height - 1);
  });

  test('R3.4 an outside press closes the menu', async ({ page }) => {
    await open(page, '/appbar/overflow-menu', 640);
    await toggle(page).click();
    await expect(menu(page)).toBeVisible();
    await page.mouse.click(5, 650);
    await expect(menu(page)).toBeHidden();
    await expect(toggle(page)).toHaveAttribute('aria-expanded', 'false');
  });

  test('R5.2 static SSR keeps the script-only menu without SfPopup', async ({ page }) => {
    await page.setViewportSize({ width: 640, height: 700 });
    await page.goto(`${HOST}/appbar/overflow-menu-static`);
    await expect(page.locator('#overflow-bar [data-testid="popup-root"]')).toHaveCount(0);
    await expect(toggle(page)).toBeVisible();
    await toggle(page).click();
    await expect(menu(page)).toBeVisible();
    expect(await focusedText(page)).toBe('Home');
    await page.keyboard.press('Escape');
    await expect(menu(page)).toBeHidden();
    await expect(toggle(page)).toBeFocused();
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
  test('P-APPBAR-091 a 300px upward wheel scroll reveals a hidden bar before reaching the scroll origin', async ({ page }) => {
    await open(page, '/appbar/scroll-ancestor');
    const bar = page.getByTestId('appbar-root').filter({ hasText: 'Nested' });
    const region = page.locator('#nested-region');
    const bounds = await region.boundingBox();
    if (!bounds) {
      throw new Error('The nested scroll region must have a visible bounding box.');
    }
    await page.mouse.move(bounds.x + bounds.width / 2, bounds.y + bounds.height - 16);

    await page.mouse.wheel(0, 500);
    await expect.poll(() => region.evaluate((element) => element.scrollTop)).toBeGreaterThan(400);
    await expect(bar).toHaveClass(/e-appbar-hidden/);
    const scrollTopBeforeUp = await region.evaluate((element) => element.scrollTop);

    await page.mouse.wheel(0, -300);

    await expect.poll(() => region.evaluate((element) => element.scrollTop)).toBeLessThan(scrollTopBeforeUp);
    await expect.poll(() => region.evaluate((element) => element.scrollTop)).toBeGreaterThan(0);
    await expect(bar).not.toHaveClass(/e-appbar-hidden/);
  });

  test('P-APPBAR-092 tabbing into a hidden bar reveals the focused button in the viewport', async ({ page }) => {
    await open(page, '/appbar/scroll-ancestor');
    const bar = page.getByTestId('appbar-root').filter({ hasText: 'Nested' });
    const region = page.locator('#nested-region');
    const bounds = await region.boundingBox();
    if (!bounds) {
      throw new Error('The nested scroll region must have a visible bounding box.');
    }

    await page.locator('#before-bar').focus();
    await page.mouse.move(bounds.x + bounds.width / 2, bounds.y + bounds.height - 16);
    await page.mouse.wheel(0, 500);
    await expect(bar).toHaveClass(/e-appbar-hidden/);

    await page.keyboard.press('Tab');

    const button = page.locator('#nested-share');
    await expect(button).toBeFocused();
    await expect(bar).not.toHaveClass(/e-appbar-hidden/);
    await expect(button).toBeInViewport();
  });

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
