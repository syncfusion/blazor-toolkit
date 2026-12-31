import { expect, test as base, type Locator, type Page } from '@playwright/test';

export const BASE = process.env.BREADCRUMB_PLAYWRIGHT_BASE_URL ?? 'http://localhost:5000';

/**
 * Test fixture that records console errors, page errors and unhandled rejections and fails the test on any of them
 * (TEST-MATRIX "fail on console, page error, unhandled rejection, or runtime exception").
 */
export const test = base.extend<{ errors: string[] }>({
  errors: [
    async ({ page }, use) => {
      const errors: string[] = [];
      page.on('console', (m) => {
        if (m.type() === 'error') {
          errors.push('console: ' + m.text());
        }
      });
      page.on('pageerror', (e) => errors.push('pageerror: ' + e.message));
      await page.addInitScript(() => {
        window.addEventListener('unhandledrejection', (e) => console.error('unhandledrejection: ' + String(e.reason)));
      });
      await use(errors);
      expect(errors, 'no console errors, page errors or unhandled rejections').toEqual([]);
    },
    { auto: true },
  ],
});

export { expect };

/** Opens a breadcrumb host page and waits until the interactive circuit is ready. */
export async function openPage(page: Page, path: string): Promise<void> {
  await page.route('**/_framework/dotnet-browser-tools/hot-reload-settings.json', (route) =>
    route.fulfill({ status: 200, contentType: 'application/json', body: '{}' }));
  await page.goto(`${BASE}${path}`, { waitUntil: 'commit' });
  await expect(page.locator('#interactive-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
}

/** The visible list of a breadcrumb (not the off-screen measuring copy). */
export function list(page: Page, id: string): Locator {
  return page.locator(`#${id} ol.e-breadcrumb-list:not(.e-breadcrumb-measure)`);
}

/** Visible crumb texts in DOM order. */
export async function texts(page: Page, id: string): Promise<string[]> {
  return list(page, id).locator(':scope > li .e-breadcrumb-text').allTextContents();
}

export function trigger(page: Page, id: string): Locator {
  return page.locator(`#${id}-overflow`);
}

export function menu(page: Page, id: string): Locator {
  return page.locator(`#${id}-menu`);
}

/** Lines of the page's event log. */
export async function log(page: Page): Promise<string[]> {
  return page.locator('#log > li').allTextContents();
}

export async function expectLog(page: Page, expected: string[]): Promise<void> {
  await expect.poll(() => log(page), { timeout: 5000 }).toEqual(expected);
}

/** The id of the focused element. */
export async function focusedId(page: Page): Promise<string> {
  return page.evaluate(() => document.activeElement?.id ?? '');
}

export async function expectFocus(page: Page, id: string): Promise<void> {
  await expect.poll(() => focusedId(page), { timeout: 5000, message: `focus should be on "${id}"` }).toBe(id);
}

/** WCAG relative luminance contrast of two CSS rgb() colors. */
export function contrast(fg: string, bg: string): number {
  const lum = (c: string): number => {
    const [r, g, b] = (c.match(/[\d.]+/g) ?? ['0', '0', '0']).slice(0, 3).map(Number).map((v) => {
      const s = v / 255;
      return s <= 0.03928 ? s / 12.92 : Math.pow((s + 0.055) / 1.055, 2.4);
    });
    return 0.2126 * r + 0.7152 * g + 0.0722 * b;
  };
  const [a, b] = [lum(fg), lum(bg)].sort((x, y) => y - x);
  return (a + 0.05) / (b + 0.05);
}

/** Resolves the nearest non-transparent background color of an element. */
export async function backgroundOf(locator: Locator): Promise<string> {
  return locator.evaluate((el) => {
    let node: Element | null = el;
    while (node) {
      const bg = getComputedStyle(node).backgroundColor;
      if (bg && bg !== 'rgba(0, 0, 0, 0)' && bg !== 'transparent') {
        return bg;
      }
      node = node.parentElement;
    }
    return 'rgb(255, 255, 255)';
  });
}

/** Chromium visual baseline of the page region that covers every given locator (for menus portaled outside the host). */
export async function shotRegion(page: Page, locators: Locator[], name: string, margin = 8): Promise<void> {
  await page.evaluate(() => document.fonts.ready);
  const boxes = await Promise.all(locators.map(async (l) => (await l.boundingBox())!));
  const x = Math.max(0, Math.min(...boxes.map((b) => b.x)) - margin);
  const y = Math.max(0, Math.min(...boxes.map((b) => b.y)) - margin);
  const right = Math.max(...boxes.map((b) => b.x + b.width)) + margin;
  const bottom = Math.max(...boxes.map((b) => b.y + b.height)) + margin;
  const vp = page.viewportSize()!;
  const clip = { x, y, width: Math.min(right, vp.width) - x, height: Math.min(bottom, vp.height) - y };
  await expect(page).toHaveScreenshot(name, { clip, animations: 'disabled', caret: 'hide', maxDiffPixelRatio: 0.01 });
}

/** Chromium visual baseline with animations off. */
export async function shot(page: Page, locator: Locator, name: string): Promise<void> {
  await page.evaluate(() => document.fonts.ready);
  await expect(locator).toHaveScreenshot(name, { animations: 'disabled', caret: 'hide', maxDiffPixelRatio: 0.01 });
}
