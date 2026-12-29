import { test, expect, Page, Locator } from '@playwright/test';

// Matrix IDs (.github/specs/Tab/TEST-MATRIX.md) lead every title so a failing case maps straight to its row.
const BASE = 'http://localhost:5000';

async function load(page: Page, query = '', size = { width: 1280, height: 720 }, hash = '') {
  await page.setViewportSize(size);
  await page.goto(`${BASE}/tab${query ? '?' + query : ''}${hash}`);
  await expect(page.locator('#tab-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
  await page.waitForFunction(() => performance.getEntriesByType('resource').some((e) => e.name.endsWith('scripts/tab.js')), undefined, { timeout: 15000 });
  await page.waitForTimeout(200);
}

const tab = (page: Page, name: string) => page.getByRole('tab', { name, exact: true });
const tabs = (page: Page) => page.getByTestId('tab');
const visiblePanel = (page: Page) => page.locator('[role=tabpanel]:not([hidden])');
const headerTexts = (page: Page) => tabs(page).evaluateAll((els) => els.map((e) => e.textContent!.trim()));
const activeText = (page: Page) => page.evaluate(() => (document.activeElement as HTMLElement | null)?.textContent?.trim() ?? '');
const activeTestId = (page: Page) => page.evaluate(() => document.activeElement?.getAttribute('data-testid') ?? '');
const focused = (page: Page, text: string) => expect.poll(() => activeText(page)).toBe(text);

// Native HTML5 drag: a real mouse press and move starts Chromium's drag session with a DataTransfer.
async function dragOver(page: Page, source: Locator, target: Locator) {
  await source.hover();
  await page.mouse.down();
  await target.hover();
  await target.hover({ position: { x: 5, y: 5 } });
}

async function swipe(target: Locator, dx: number, dy: number) {
  await expect(target).toBeVisible();
  const b = (await target.boundingBox())!;
  const x = b.x + b.width / 2;
  const y = b.y + b.height / 2;
  await target.dispatchEvent('pointerdown', { pointerType: 'touch', clientX: x, clientY: y, isPrimary: true, bubbles: true });
  await target.dispatchEvent('pointerup', { pointerType: 'touch', clientX: x + dx, clientY: y + dy, isPrimary: true, bubbles: true });
}

test.describe('Tab - overflow', () => {
  test('P-TBS-240 Scroll overflow auto-scrolls the selected tab into view', async ({ page }) => {
    await load(page, 'count=12&overflow=Scroll&width=500');
    await tab(page, 'Overview').focus();
    await page.keyboard.press('End');
    await focused(page, 'Tab 11');
    await page.keyboard.press('Enter');
    await expect(tab(page, 'Tab 11')).toHaveAttribute('aria-selected', 'true');
    // 0.99 allows sub-pixel layout rounding only; a partly clipped tab would be far below it.
    await expect(tab(page, 'Tab 11')).toBeInViewport({ ratio: 0.99 });
    await expect(page.getByTestId('tab-scroll-right')).toBeDisabled();
  });

  test('P-TBS-241 P-TBS-330 Popup menu opens, Up/Down move, Escape returns to the trigger, Enter selects', async ({ page }) => {
    await load(page, 'count=8&overflow=Popup&width=420');
    const trigger = page.getByTestId('tab-overflow');
    await expect(trigger).toBeVisible();
    await trigger.focus();
    await page.keyboard.press('Enter');
    await expect(page.getByTestId('tab-overflow-menu')).toBeVisible();
    await expect(trigger).toHaveAttribute('aria-expanded', 'true');
    const items = page.getByRole('menuitem');
    const count = await items.count();
    expect(count).toBeGreaterThan(1);
    await expect.poll(() => page.evaluate(() => document.activeElement?.getAttribute('role'))).toBe('menuitem');
    const first = await activeText(page);
    await page.keyboard.press('ArrowDown');
    await expect.poll(() => activeText(page)).not.toBe(first);
    await page.keyboard.press('ArrowUp');
    await focused(page, first);
    await page.keyboard.press('ArrowUp');
    await expect.poll(() => activeText(page)).toBe((await items.last().textContent())!.trim());
    await page.keyboard.press('Escape');
    await expect(page.getByTestId('tab-overflow-menu')).toHaveCount(0);
    await expect.poll(() => activeTestId(page)).toBe('tab-overflow');
    await expect(tab(page, 'Overview')).toHaveAttribute('aria-selected', 'true');
    await page.keyboard.press('Enter');
    await expect.poll(() => page.evaluate(() => document.activeElement?.getAttribute('role'))).toBe('menuitem');
    const chosen = await activeText(page);
    await page.keyboard.press('Enter');
    await expect(tab(page, chosen)).toHaveAttribute('aria-selected', 'true');
    await expect(tab(page, chosen)).toBeVisible();
    await focused(page, chosen);
  });

  for (const [headerWidth, rootWidth, mode] of [[255, 257, 'Popup'], [256, 258, 'Scroll']] as const) {
    test(`P-TBS-242 Auto uses ${mode} at ${headerWidth} px of header width`, async ({ page }) => {
      await load(page, `count=8&width=${rootWidth}`);
      await expect(page.locator('.e-tab-header')).toHaveJSProperty('clientWidth', headerWidth);
      await expect(page.getByTestId('tab-root')).toHaveAttribute('data-overflow-mode', mode);
    });
  }

  test('P-TBS-243 under RTL the scroll controls and popup trigger stay at the mirrored boundaries', async ({ page }) => {
    await load(page, 'count=12&overflow=Scroll&width=500&rtl=true');
    const root = (await page.getByTestId('tab-root').boundingBox())!;
    const back = (await page.getByTestId('tab-scroll-left').boundingBox())!;
    const forward = (await page.getByTestId('tab-scroll-right').boundingBox())!;
    expect(back.x).toBeGreaterThan(forward.x);
    expect(back.x + back.width).toBeLessThanOrEqual(root.x + root.width + 1);
    expect(forward.x).toBeGreaterThanOrEqual(root.x - 1);
    await page.getByTestId('tab-scroll-right').click();
    await expect(page.getByTestId('tab-scroll-left')).toBeEnabled();

    await load(page, 'count=8&overflow=Popup&width=420&rtl=true');
    const popupRoot = (await page.getByTestId('tab-root').boundingBox())!;
    const trigger = (await page.getByTestId('tab-overflow').boundingBox())!;
    expect(trigger.x - popupRoot.x).toBeLessThan(popupRoot.width / 2);
  });
});

test.describe('Tab - reorder and pin', () => {
  test('P-TBS-250 pointer drag reorders and shows a visible drop target', async ({ page }) => {
    await load(page, 'reorder=true');
    const source = page.locator('.e-tab-item-wrap[data-key=t0]');
    const target = page.locator('.e-tab-item-wrap[data-key=t2]');
    await dragOver(page, source, target);
    await expect(target).toHaveClass(/e-tab-drop-target/);
    const bar = await target.evaluate((el) => {
      const s = getComputedStyle(el, '::before');
      return { content: s.content, width: parseFloat(s.width), bg: s.backgroundColor };
    });
    expect(bar.content).not.toBe('none');
    expect(bar.width).toBeGreaterThanOrEqual(4);
    expect(bar.bg).not.toBe('rgba(0, 0, 0, 0)');
    await page.mouse.up();
    await expect.poll(() => headerTexts(page)).toEqual(['Activity', 'Settings', 'Overview', 'Billing']);
  });

  test('P-TBS-251 keyboard reorder works in LTR and follows visual order in RTL', async ({ page }) => {
    await load(page, 'reorder=true');
    await tab(page, 'Activity').focus();
    await page.keyboard.press('Alt+Shift+ArrowRight');
    await expect.poll(() => headerTexts(page)).toEqual(['Overview', 'Settings', 'Activity', 'Billing']);
    await focused(page, 'Activity');
    await load(page, 'reorder=true&rtl=true');
    await tab(page, 'Activity').focus();
    await page.keyboard.press('Alt+Shift+ArrowLeft');
    await expect.poll(() => headerTexts(page)).toEqual(['Overview', 'Settings', 'Activity', 'Billing']);
    await focused(page, 'Activity');
  });

  test('P-TBS-252 a drop across the pin boundary is rejected and keyboard focus stays put', async ({ page }) => {
    await load(page, 'reorder=true&pin=true');
    await page.getByRole('button', { name: 'Pin Billing' }).click();
    await expect.poll(() => headerTexts(page)).toEqual(['Billing', 'Overview', 'Activity', 'Settings']);
    const pinned = page.locator('.e-tab-item-wrap[data-key=t3]');
    const unpinned = page.locator('.e-tab-item-wrap[data-key=t1]');
    await dragOver(page, unpinned, pinned);
    await expect(pinned).toHaveClass(/e-tab-drop-invalid/);
    await page.mouse.up();
    await expect.poll(() => headerTexts(page)).toEqual(['Billing', 'Overview', 'Activity', 'Settings']);
    await tab(page, 'Overview').focus();
    await page.keyboard.press('Alt+Shift+ArrowLeft');
    await expect.poll(() => headerTexts(page)).toEqual(['Billing', 'Overview', 'Activity', 'Settings']);
    await focused(page, 'Overview');
  });

  test('P-TBS-260 P-TBS-262 pin moves a tab to the leading group, shows the pinned state, and the named pin button works by keyboard', async ({ page }) => {
    await load(page, 'pin=true');
    const pin = page.getByRole('button', { name: 'Pin Settings' });
    await expect(pin).toHaveAttribute('aria-pressed', 'false');
    await pin.focus();
    await page.keyboard.press('Enter');
    await expect.poll(() => headerTexts(page)).toEqual(['Settings', 'Overview', 'Activity', 'Billing']);
    const unpin = page.getByRole('button', { name: 'Unpin Settings' });
    await expect(unpin).toHaveAttribute('aria-pressed', 'true');
    // Only the pin button shows the state: no second pin icon inside the header.
    await expect(page.locator('[role=tab] .e-tab-pinned-marker')).toHaveCount(0);
    await unpin.focus();
    await page.keyboard.press('Space');
    await expect.poll(() => headerTexts(page)).toEqual(['Overview', 'Activity', 'Settings', 'Billing']);
  });
});

test.describe('Tab - URL and persistence', () => {
  test('P-TBS-270 P-TBS-273 hash and query deep links load the tab; query mode keeps other values and the fragment', async ({ page }) => {
    await load(page, 'hash=true', undefined, '#t2');
    await expect(tab(page, 'Settings')).toHaveAttribute('aria-selected', 'true');
    await load(page, 'query=true&tab=t3&keep=1', undefined, '#section');
    await expect(tab(page, 'Billing')).toHaveAttribute('aria-selected', 'true');
    await tab(page, 'Activity').click();
    await expect(page).toHaveURL(`${BASE}/tab?query=true&keep=1&tab=t1#section`);
  });

  test('P-TBS-271 back/forward follow the URL and an invalid identity normalizes to the first enabled tab', async ({ page }) => {
    await load(page, 'hash=true&push=true');
    await tab(page, 'Settings').click();
    await expect(page).toHaveURL(/#t2$/);
    await tab(page, 'Billing').click();
    await expect(page).toHaveURL(/#t3$/);
    await page.goBack();
    await expect(tab(page, 'Settings')).toHaveAttribute('aria-selected', 'true');
    await page.goForward();
    await expect(tab(page, 'Billing')).toHaveAttribute('aria-selected', 'true');
    await load(page, 'hash=true&disabled=0', undefined, '#nope');
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await expect(page).toHaveURL(/#t1$/);
  });

  test('P-TBS-272 Replace mode adds no history entry; Push mode adds one', async ({ page }) => {
    await load(page, 'hash=true');
    const start = await page.evaluate(() => history.length);
    await tab(page, 'Settings').click();
    await expect(page).toHaveURL(/#t2$/);
    expect(await page.evaluate(() => history.length)).toBe(start);
    await load(page, 'hash=true&push=true');
    const before = await page.evaluate(() => history.length);
    await tab(page, 'Settings').click();
    await expect(page).toHaveURL(/#t2$/);
    expect(await page.evaluate(() => history.length)).toBe(before + 1);
  });

  test('P-TBS-280 session and local persistence survive a reload', async ({ page }) => {
    for (const mode of ['Session', 'Local']) {
      await load(page, `persist=${mode}`);
      await tab(page, 'Billing').click();
      await expect.poll(() => page.evaluate((m) => (m === 'Local' ? localStorage : sessionStorage).getItem('sftab:fixture'), mode)).toBe('t3');
      await page.reload();
      await expect(page.locator('#tab-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
      await expect(tab(page, 'Billing')).toHaveAttribute('aria-selected', 'true');
      await page.evaluate(() => { sessionStorage.clear(); localStorage.clear(); });
    }
  });

  test('P-TBS-281 controlled selection overrides stored selection and writes nothing', async ({ page }) => {
    await page.addInitScript(() => sessionStorage.setItem('sftab:fixture', 't3'));
    await load(page, 'persist=Session&controlled=true&start=1');
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await tab(page, 'Settings').click();
    await expect(tab(page, 'Settings')).toHaveAttribute('aria-selected', 'true');
    expect(await page.evaluate(() => sessionStorage.getItem('sftab:fixture'))).toBe('t3');
  });

  test('P-TBS-282 a storage failure is reported and the accepted selection is kept', async ({ page }) => {
    await page.addInitScript(() => {
      Storage.prototype.setItem = () => { throw new DOMException('Quota exceeded', 'QuotaExceededError'); };
    });
    await load(page, 'persist=Local');
    await tab(page, 'Settings').click();
    await expect(tab(page, 'Settings')).toHaveAttribute('aria-selected', 'true');
    await expect(page.locator('#event-log')).toContainText('persistence-failed write');
    await expect(visiblePanel(page)).toHaveText('Settings content');
  });
});

test.describe('Tab - touch', () => {
  test('T-TBS-001 T-TBS-002 T-TBS-007 tap selects an enabled tab, does nothing on a disabled tab, and mouse and touch interoperate', async ({ browser }) => {
    const context = await browser.newContext({ hasTouch: true, viewport: { width: 400, height: 800 } });
    const page = await context.newPage();
    await load(page, 'disabled=2', { width: 400, height: 800 });
    await tab(page, 'Activity').tap();
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await tab(page, 'Settings').tap({ force: true });
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await tab(page, 'Billing').click();
    await expect(tab(page, 'Billing')).toHaveAttribute('aria-selected', 'true');
    await tab(page, 'Overview').tap();
    await expect(tab(page, 'Overview')).toHaveAttribute('aria-selected', 'true');
    await context.close();
  });

  test('T-TBS-003 T-TBS-004 T-TBS-005 scroll buttons work by tap; tabs and close buttons are at least 44x44 CSS px', async ({ browser }) => {
    const context = await browser.newContext({ hasTouch: true, viewport: { width: 400, height: 800 } });
    const page = await context.newPage();
    await load(page, 'count=12&overflow=Scroll&close=true', { width: 400, height: 800 });
    const strip = page.locator('.e-tab-strip');
    const before = await strip.evaluate((el) => el.scrollLeft);
    await page.getByTestId('tab-scroll-right').tap();
    await expect.poll(() => strip.evaluate((el) => el.scrollLeft)).toBeGreaterThan(before);
    for (const selector of ['[role=tab]', '[data-testid=tab-close]']) {
      const sizes = await page.locator(selector).evaluateAll((els) => els.map((e) => e.getBoundingClientRect()).map((r) => Math.min(r.width, r.height)));
      expect(Math.min(...sizes)).toBeGreaterThanOrEqual(44);
    }
    await context.close();
  });

  test('T-TBS-006 P-TBS-290 P-TBS-292 a short or vertical swipe, or a swipe on nested editable content, never switches panels', async ({ page }) => {
    await load(page);
    await tab(page, 'Activity').click();
    await expect(visiblePanel(page)).toContainText('Name');
    const panel = visiblePanel(page);
    await swipe(panel, -40, 0);
    await swipe(panel, -60, -90);
    await swipe(page.locator('#panel-input'), -120, 0);
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await page.locator('#panel-input').fill('still editable');
    await expect(page.locator('#panel-input')).toHaveValue('still editable');
    await swipe(panel, -60, 0);
    await expect(tab(page, 'Settings')).toHaveAttribute('aria-selected', 'true');
  });

  test('P-TBS-291 under RTL a right-to-left swipe moves to the previous tab and focus does not move into the strip', async ({ page }) => {
    await load(page, 'rtl=true');
    await tab(page, 'Settings').click();
    await page.locator('h1').click();
    await swipe(visiblePanel(page), -80, 0);
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await swipe(visiblePanel(page), 80, 0);
    await expect(tab(page, 'Settings')).toHaveAttribute('aria-selected', 'true');
    expect(await page.evaluate(() => document.activeElement?.getAttribute('role'))).not.toBe('tab');
  });

  test('P-TBS-331 swiping past the first or last enabled tab does not wrap', async ({ page }) => {
    await load(page);
    await swipe(visiblePanel(page), 80, 0);
    await expect(tab(page, 'Overview')).toHaveAttribute('aria-selected', 'true');
    await tab(page, 'Billing').click();
    await expect(visiblePanel(page)).toHaveText('Billing content');
    await swipe(visiblePanel(page), -80, 0);
    await expect(tab(page, 'Billing')).toHaveAttribute('aria-selected', 'true');
  });

  test('T-TBS-008 a tab focused after touch interaction shows a visible focus ring', async ({ browser }) => {
    const context = await browser.newContext({ hasTouch: true });
    const page = await context.newPage();
    await load(page);
    await tab(page, 'Activity').tap();
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await focused(page, 'Activity');
    await page.keyboard.press('ArrowRight');
    await focused(page, 'Settings');
    const ring = await tab(page, 'Settings').locator('..').evaluate((el) => {
      const style = getComputedStyle(el, '::after');
      return `${style.borderTopStyle} ${style.borderTopWidth}`;
    });
    expect(ring).toBe('solid 2px');
    await context.close();
  });
});

test.describe('Tab - templates, themes and localization', () => {
  test('P-TBS-003 header and content templates render in the tab and the selected panel', async ({ page }) => {
    await load(page, 'templates=true');
    await expect(tab(page, 'Overview').locator('.fx-header-tpl')).toHaveText('Overview');
    await expect(visiblePanel(page).locator('.fx-content-tpl')).toHaveText('Template for Overview');
    await tab(page, 'Billing').click();
    await expect(visiblePanel(page).locator('.fx-content-tpl')).toHaveText('Template for Billing');
  });

  test('P-TBS-320 light and dark themes apply through scoped CSS tokens and consumer variables override them', async ({ page }) => {
    await load(page);
    const light = await page.getByTestId('tab-root').evaluate((el) => getComputedStyle(el).backgroundColor);
    await load(page, 'dark=true');
    const root = page.getByTestId('tab-root');
    const dark = await root.evaluate((el) => getComputedStyle(el).backgroundColor);
    expect(dark).not.toBe(light);
    await root.evaluate((el) => (el as HTMLElement).style.setProperty('--e-tab-bg', 'rgb(1, 2, 3)'));
    expect(await root.evaluate((el) => getComputedStyle(el).backgroundColor)).toBe('rgb(1, 2, 3)');
    const scoped = await tab(page, 'Overview').evaluate((el) => [...el.attributes].some((a) => /^b-[a-z0-9]{10}$/.test(a.name)));
    expect(scoped).toBe(true);
  });

  test('P-TBS-110 reduced motion removes indicator and panel transitions', async ({ browser }) => {
    const context = await browser.newContext({ reducedMotion: 'reduce' });
    const page = await context.newPage();
    await load(page);
    expect(await page.evaluate(() => matchMedia('(prefers-reduced-motion: reduce)').matches)).toBe(true);
    const durations = await page.locator('.e-tab-item, .e-tab-content').evaluateAll((elements) =>
      elements.map((element) =>
        getComputedStyle(element).transitionDuration.split(',').map((duration) => parseFloat(duration)),
      ),
    );
    expect(durations.flat().every((duration) => duration === 0)).toBe(true);
    await context.close();
  });
});

test.describe('Tab - menu placement', () => {
  for (const rtl of [false, true]) {
    test(`P-TBS-241 ${rtl ? 'RTL' : 'LTR'}: the More tabs menu is fixed above the content, lines up with the trigger's end edge and stays in the viewport`, async ({ page }) => {
      await load(page, `count=12&overflow=Popup&width=500${rtl ? '&rtl=true' : ''}`);
      const more = page.getByRole('button', { name: 'More tabs' });
      await more.click();
      const menu = page.getByRole('menu', { name: 'More tabs' });
      await expect(menu).toBeVisible();
      const [m, t] = await Promise.all([menu.boundingBox(), more.boundingBox()]);
      // FEAT-0003: the menu is hosted by SfPopup, whose root is the fixed surface; below is read from geometry.
      expect(await menu.evaluate((el) => getComputedStyle(el.closest('[data-testid="popup-root"]')!).position)).toBe('fixed');
      expect(m!.y).toBeGreaterThanOrEqual(t!.y + t!.height - 1);
      // End edge: right in LTR, left in RTL.
      expect(Math.abs(rtl ? m!.x - t!.x : (m!.x + m!.width) - (t!.x + t!.width))).toBeLessThan(2);
      expect(m!.x).toBeGreaterThanOrEqual(0);
      expect(m!.x + m!.width).toBeLessThanOrEqual(1280);
      const hit = await page.evaluate(([x, y]) => document.elementFromPoint(x, y)?.closest('[role=menu]') !== null, [m!.x + m!.width / 2, m!.y + m!.height - 6]);
      expect(hit).toBe(true);
      await page.keyboard.press('Escape');
      await expect(menu).toHaveCount(0);
      await expect(more).toBeFocused();
    });
  }

  test('P-TBS-241 a short viewport opens the menu above the trigger and caps its height to the room there', async ({ page }) => {
    await load(page, 'count=12&overflow=Popup&width=500', { width: 1280, height: 720 });
    // Put the strip near the bottom of the viewport.
    await page.evaluate(() => { document.body.style.paddingBlockStart = `${innerHeight - 120}px`; });
    await page.getByTestId('tab-root').scrollIntoViewIfNeeded();
    const more = page.getByRole('button', { name: 'More tabs' });
    await more.click();
    const menu = page.getByRole('menu', { name: 'More tabs' });
    // FEAT-0003: SfPopup flips the menu above; the geometry checks below prove it.
    await expect(menu).toBeVisible();
    const [m, t] = await Promise.all([menu.boundingBox(), more.boundingBox()]);
    expect(m!.y).toBeGreaterThanOrEqual(0);
    expect(t!.y - (m!.y + m!.height)).toBeGreaterThanOrEqual(0);
    expect(t!.y - (m!.y + m!.height)).toBeLessThan(10);
  });

  test('P-TBS-252 the Shift+F10 actions menu opens under its own tab', async ({ page }) => {
    await load(page, 'reorder=true&pin=true');
    await tab(page, 'Activity').focus();
    await page.keyboard.press('Shift+F10');
    const menu = page.getByRole('menu', { name: 'Tab actions for Activity' });
    await expect(menu).toBeVisible();
    const [m, t] = await Promise.all([menu.boundingBox(), tab(page, 'Activity').boundingBox()]);
    expect(Math.abs(m!.x - t!.x)).toBeLessThan(2);
    expect(m!.y - (t!.y + t!.height)).toBeGreaterThanOrEqual(0);
    expect(m!.y - (t!.y + t!.height)).toBeLessThan(10);
    await page.keyboard.press('Escape');
    await focused(page, 'Activity');
  });
});

test.describe('Tab - reorder cancellation', () => {
  test('P-TBS-253 a cancelled Reordering keeps the original order for drag and keyboard', async ({ page }) => {
    await load(page, 'reorder=true&cancelreorder=true');
    const before = await headerTexts(page);
    await dragOver(page, page.locator('.e-tab-item-wrap[data-key=t0]'), page.locator('.e-tab-item-wrap[data-key=t2]'));
    await page.mouse.up();
    await expect(page.locator('#event-log')).toContainText('cancelled');
    expect(await headerTexts(page)).toEqual(before);
    await tab(page, 'Activity').focus();
    await page.keyboard.press('Alt+Shift+ArrowRight');
    await expect.poll(() => page.locator('#event-log').textContent()).toMatch(/reordering t1 1>2 cancelled/);
    expect(await headerTexts(page)).toEqual(before);
    // Focus stays on the tab whose move was refused.
    await focused(page, 'Activity');
    await expect(page.locator('.e-tab-drop-target, .e-tab-dragging')).toHaveCount(0);
  });
});

// Tracks every event listener and observer that tab.js creates, with its target. `listeners` and
// `observers` count the live ones on the fixture tab (#fx); `leaked` counts live ones whose target
// has left the page, which is what a missed dispose looks like.
type TabResources = { listeners: number; observers: number; leaked: number };

async function trackTabResources(page: Page) {
  await page.addInitScript(() => {
    type Entry = { target: Node | null };
    const entries = new Set<Entry>();
    const byListener = new Map<string, Entry>();
    const ids = new WeakMap<object, number>();
    let next = 0;
    const id = (o: object) => { if (!ids.has(o)) { ids.set(o, next++); } return ids.get(o)!; };
    const fromTab = () => (new Error().stack ?? '').includes('scripts/tab');
    const capture = (o?: boolean | EventListenerOptions) => (typeof o === 'object' ? !!o.capture : !!o);
    const add = EventTarget.prototype.addEventListener;
    const remove = EventTarget.prototype.removeEventListener;
    EventTarget.prototype.addEventListener = function (type, fn, options) {
      if (fn && fromTab()) {
        const key = `${id(this)}|${type}|${id(fn)}|${capture(options)}`;
        if (!byListener.has(key)) {
          const entry = { target: this instanceof Node ? this : null };
          byListener.set(key, entry);
          entries.add(entry);
        }
      }
      return add.call(this, type, fn, options);
    };
    EventTarget.prototype.removeEventListener = function (type, fn, options) {
      if (fn) {
        const key = `${id(this)}|${type}|${id(fn)}|${capture(options)}`;
        const entry = byListener.get(key);
        if (entry) {
          byListener.delete(key);
          entries.delete(entry);
        }
      }
      return remove.call(this, type, fn, options);
    };
    const observed = new Map<object, Entry>();
    for (const Ctor of [ResizeObserver, MutationObserver] as const) {
      const proto = Ctor.prototype as { observe: (target: Node, ...a: unknown[]) => void; disconnect: () => void };
      const observe = proto.observe;
      const disconnect = proto.disconnect;
      proto.observe = function (this: object, target: Node, ...args: unknown[]) {
        if (!observed.has(this) && fromTab()) {
          const entry = { target, observer: true } as Entry;
          observed.set(this, entry);
          entries.add(entry);
        }
        return observe.call(this, target, ...args);
      };
      proto.disconnect = function (this: object) {
        const entry = observed.get(this);
        if (entry) {
          observed.delete(this);
          entries.delete(entry);
        }
        return disconnect.call(this);
      };
    }
    (window as unknown as { __tabRes: () => unknown }).__tabRes = () => {
      const fixture = document.getElementById('fx');
      let listeners = 0;
      let observers = 0;
      let leaked = 0;
      for (const entry of entries) {
        const isObserver = (entry as { observer?: boolean }).observer === true;
        if (entry.target && !entry.target.isConnected) {
          leaked++;
        } else if (fixture && entry.target && fixture.contains(entry.target)) {
          if (isObserver) { observers++; } else { listeners++; }
        }
      }
      return { listeners, observers, leaked };
    };
  });
  return () => page.evaluate(() => (window as unknown as { __tabRes: () => TabResources }).__tabRes());
}

test.describe('Tab - lifecycle resources', () => {
  test('P-TBS-302 enhanced navigation away and back rebinds the listeners exactly once', async ({ page }) => {
    const live = await trackTabResources(page);
    await load(page);
    const once = await live();
    expect(once.listeners).toBeGreaterThan(0);
    expect(once.observers).toBe(3);
    expect(once.leaked).toBe(0);
    await page.evaluate(() => { (window as unknown as { __marker: boolean }).__marker = true; });
    for (let i = 0; i < 3; i++) {
      await page.locator('#leave-tab').click();
      await expect(page).toHaveURL(/\/tab\/nested$/);
      await expect.poll(async () => (await live()).leaked).toBe(0);
      await page.locator('#back-to-tab').click();
      await expect(page).toHaveURL(/\/tab$/);
      await expect(page.getByRole('tablist', { name: 'Fixture sections' })).toBeVisible();
      await expect.poll(live).toEqual(once);
      // Keyboard still works after rebinding, and one press moves exactly one tab.
      await tab(page, 'Overview').focus();
      await page.keyboard.press('ArrowRight');
      await focused(page, 'Activity');
    }
    // The window object survived every round trip, so the navigations were enhanced, not reloads.
    expect(await page.evaluate(() => (window as unknown as { __marker?: boolean }).__marker)).toBe(true);
  });

  test('P-TBS-311 repeated mount, reorder, resize, close and dispose return tab resources to baseline', async ({ page }) => {
    const live = await trackTabResources(page);
    await load(page, 'reorder=true&close=true');
    const mounted = await live();
    expect(mounted.observers).toBe(3);
    for (let i = 0; i < 10; i++) {
      await tab(page, 'Activity').focus();
      await page.keyboard.press('Alt+Shift+ArrowRight');
      await page.setViewportSize({ width: i % 2 ? 1280 : 420, height: 720 });
      await page.locator('#insert-first').click();
      await page.getByRole('button', { name: `Close New ${i}` }).click();
      await expect(page.getByRole('tab', { name: `New ${i}`, exact: true })).toHaveCount(0);
      await expect.poll(live).toEqual(mounted);
    }
    // Disposal: leaving the page releases everything the fixture tab owned.
    await page.locator('#leave-tab').click();
    await expect(page).toHaveURL(/\/tab\/nested$/);
    await expect.poll(live).toEqual({ listeners: 0, observers: 0, leaked: 0 });
  });
});
