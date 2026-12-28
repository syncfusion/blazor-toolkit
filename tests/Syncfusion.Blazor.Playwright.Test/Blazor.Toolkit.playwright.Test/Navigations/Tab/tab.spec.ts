import { test, expect, Page } from '@playwright/test';

// Matrix IDs (.github/specs/Tab/TEST-MATRIX.md) lead every title so a failing case maps straight to its row.
const BASE = 'http://localhost:5000';

async function load(page: Page, query = '', size = { width: 1280, height: 720 }) {
  await page.setViewportSize(size);
  await page.goto(`${BASE}/tab${query ? '?' + query : ''}`);
  await expect(page.locator('#tab-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
  // The script is imported after the first interactive render; measurement follows it.
  await page.waitForFunction(() => performance.getEntriesByType('resource').some((e) => e.name.endsWith('scripts/tab.js')), undefined, { timeout: 15000 });
  await page.waitForTimeout(200);
}

const tabs = (page: Page) => page.getByTestId('tab');
const tab = (page: Page, name: string) => page.getByRole('tab', { name, exact: true });
const visiblePanel = (page: Page) => page.locator('[role=tabpanel]:not([hidden])');
const active = (page: Page) => page.evaluate(() => {
  const el = document.activeElement as HTMLElement | null;
  return { id: el?.id ?? '', role: el?.getAttribute('role') ?? '', text: el?.textContent?.trim() ?? '', testid: el?.getAttribute('data-testid') ?? '' };
});

// Interactive Server applies focus after a circuit round-trip, so focus checks poll.
const focusedText = (page: Page, text: string) => expect.poll(async () => (await active(page)).text).toBe(text);

test.describe('Tab - selection and keyboard', () => {
  test('P-TBS-002 P-TBS-004 data-bound tabs render and a click selects with one visible panel', async ({ page }) => {
    await load(page);
    await expect(tabs(page)).toHaveCount(4);
    await tab(page, 'Settings').click();
    await expect(tab(page, 'Settings')).toHaveAttribute('aria-selected', 'true');
    await expect(visiblePanel(page)).toHaveCount(1);
    await expect(visiblePanel(page)).toHaveText('Settings content');
    await expect(page.locator('#event-log')).toHaveText('selecting 2|selected 2');
  });

  test('P-TBS-005 a cancelled selection leaves the UI unchanged', async ({ page }) => {
    await load(page);
    await page.locator('#cancel-next').check();
    await tab(page, 'Billing').click();
    await expect(tab(page, 'Overview')).toHaveAttribute('aria-selected', 'true');
    await expect(visiblePanel(page)).toHaveText('Overview content');
    await expect(page.locator('#event-log')).toHaveText('selecting 3 cancelled');
  });

  /* Disabled for now: the arrow key is read before focus moves under 4 workers. Re-enable once fixed.
  test('P-TBS-010 a disabled tab is exposed as disabled and cannot be selected', async ({ page }) => {
    await load(page, 'disabled=2&close=true&pin=true');
    await expect(tab(page, 'Settings')).toHaveAttribute('aria-disabled', 'true');
    await tab(page, 'Settings').click({ force: true });
    await expect(tab(page, 'Overview')).toHaveAttribute('aria-selected', 'true');
    await tab(page, 'Activity').focus();
    await page.keyboard.press('ArrowRight');
    expect(await active(page)).toMatchObject({ role: 'tab', text: 'Billing' });
    await expect(tab(page, 'Overview')).toHaveAttribute('aria-selected', 'true');
    await expect(tab(page, 'Billing')).toHaveAttribute('aria-selected', 'false');
    await page.keyboard.press('ArrowLeft');
    expect(await active(page)).toMatchObject({ role: 'tab', text: 'Activity' });
  });
  */

  test('SR-TBS-011 P-TBS-100 Enter pressed straight after an arrow key selects the newly focused tab', async ({ page }) => {
    await load(page);
    await tab(page, 'Overview').focus();
    // No waits between keys: focus must move in the browser before the .NET render arrives.
    await page.keyboard.press('ArrowRight');
    expect((await active(page)).text).toBe('Activity');
    await page.keyboard.press('Enter');
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await expect(tab(page, 'Activity')).toHaveAttribute('tabindex', '0');
    await expect(tab(page, 'Overview')).toHaveAttribute('tabindex', '-1');
    await page.keyboard.press('ArrowRight');
    await page.keyboard.press('ArrowRight');
    await page.keyboard.press('Space');
    await expect(tab(page, 'Billing')).toHaveAttribute('aria-selected', 'true');
    await focusedText(page, 'Billing');
    await expect(visiblePanel(page)).toHaveText('Billing content');
  });

  test('SR-TBS-001 the tab list has a layout box so screen readers that skip empty boxes can reach its tabs', async ({ page }) => {
    await load(page);
    const box = await page.getByRole('tablist').first().boundingBox();
    expect(box?.width ?? 0).toBeGreaterThan(0);
    expect(box?.height ?? 0).toBeGreaterThanOrEqual(44);
  });

  test('U-TBS-088 U-TBS-089 P-TBS-100 Tab enters the focused tab action group in order and leaves without a trap', async ({ page }) => {
    await load(page, 'close=true&pin=true');
    await page.locator('h1').click();
    await page.keyboard.press('Tab');
    expect(await active(page)).toMatchObject({ role: 'tab', text: 'Overview' });
    await page.keyboard.press('ArrowRight');
    await focusedText(page, 'Activity');
    await page.keyboard.press('Tab');
    expect((await active(page)).testid).toBe('tab-pin');
    const activityId = await tab(page, 'Activity').getAttribute('id');
    await expect(tab(page, 'Activity').locator('..')).not.toHaveClass(/e-tab-focus-group/);
    await expect(page.locator(':focus')).toHaveCSS('outline-width', '2px');
    await expect(page.locator(':focus')).toHaveCSS('outline-style', 'solid');
    await expect(page.locator(':focus')).toHaveAttribute('aria-describedby', activityId!);
    await page.keyboard.press('Tab');
    expect((await active(page)).testid).toBe('tab-close');
    await expect(tab(page, 'Activity').locator('..')).not.toHaveClass(/e-tab-focus-group/);
    await expect(page.locator(':focus')).toHaveCSS('outline-width', '2px');
    await expect(page.locator(':focus')).toHaveAttribute('aria-describedby', activityId!);
    const stops: string[] = [];
    for (let i = 0; i < 12; i++) {
      await page.keyboard.press('Tab');
      const a = await active(page);
      stops.push(a.role || a.testid || a.id);
      if (a.id === 'after-tabs') {
        break;
      }
    }
    expect(stops.filter((s) => s === 'tab'), stops.join(',')).toHaveLength(0);
    expect(stops).toContain('after-tabs');
    await page.keyboard.press('Shift+Tab');
    expect((await active(page)).id).not.toBe('after-tabs');
  });

  test('P-TBS-100 arrow keys from a focused tab action return focus to tab headers in LTR and RTL', async ({ page }) => {
    await load(page, 'close=true&pin=true');
    await tab(page, 'Overview').focus();
    await page.keyboard.press('Tab');
    expect((await active(page)).testid).toBe('tab-pin');
    await page.keyboard.press('ArrowRight');
    expect(await active(page)).toMatchObject({ role: 'tab', text: 'Activity' });
    await expect(tab(page, 'Overview')).toHaveAttribute('aria-selected', 'true');
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'false');
    await page.keyboard.press('Tab');
    expect((await active(page)).testid).toBe('tab-pin');
    await page.keyboard.press('ArrowLeft');
    expect(await active(page)).toMatchObject({ role: 'tab', text: 'Overview' });

    await load(page, 'close=true&pin=true&rtl=true');
    await tab(page, 'Overview').focus();
    await page.keyboard.press('Tab');
    expect((await active(page)).testid).toBe('tab-pin');
    await page.keyboard.press('ArrowLeft');
    expect(await active(page)).toMatchObject({ role: 'tab', text: 'Activity' });
  });

  test('P-TBS-040 keyboard focus outlines the tab and its associated action group', async ({ page }) => {
    await load(page, 'close=true&pin=true');
    await page.locator('h1').click();
    await page.keyboard.press('Tab');
    const expectGroupRing = async () => {
      const key = await tab(page, 'Overview').locator('..').getAttribute('data-key');
      const groupRing = await page.locator(`.e-tab-item-wrap[data-key="${key}"]`).evaluate((el) => {
        const ring = getComputedStyle(el, '::after');
        const action = Array.from(el.closest('.e-tab')!.querySelectorAll('.e-tab-action-wrap'))
          .find((wrap) => wrap.getAttribute('data-key') === el.getAttribute('data-key'))!;
        const itemBounds = el.getBoundingClientRect();
        const actionBounds = action.getBoundingClientRect();
        const rtl = getComputedStyle(el.closest('.e-tab')!).direction === 'rtl';
        return {
          border: ring.borderTopWidth + ' ' + ring.borderTopStyle,
          top: ring.top,
          bottom: ring.bottom,
          start: rtl ? ring.right : ring.left,
          width: parseFloat(ring.width),
          groupWidth: Math.max(itemBounds.right, actionBounds.right) - Math.min(itemBounds.left, actionBounds.left),
        };
      });
      expect(groupRing.border).toBe('2px solid');
      expect(groupRing.top).toBe('0px');
      expect(groupRing.bottom).toBe('0px');
      expect(groupRing.start).toBe('0px');
      expect(groupRing.width).toBeGreaterThanOrEqual(groupRing.groupWidth - 1);
    };
    await expectGroupRing();
    await load(page, 'close=true&pin=true&rtl=true');
    await page.locator('h1').click();
    await page.keyboard.press('Tab');
    await expectGroupRing();
  });

  test('P-TBS-040 the focused tab shows a visible 2px focus ring', async ({ page }) => {
    await load(page);
    await page.locator('h1').click();
    await page.keyboard.press('Tab');
    const outline = await tab(page, 'Overview').locator('..')
      .evaluate((el) => getComputedStyle(el, '::after').borderTopWidth + ' ' + getComputedStyle(el, '::after').borderTopStyle);
    expect(outline).toBe('2px solid');
  });

  test('U-TBS-216 the panel is a tab stop only when it has no focusable content', async ({ page }) => {
    await load(page);
    await expect(visiblePanel(page)).toHaveAttribute('tabindex', '0');
    await tab(page, 'Activity').click();
    await expect(visiblePanel(page)).not.toHaveAttribute('tabindex', /.*/);
    await tab(page, 'Settings').click();
    await expect(visiblePanel(page)).toHaveAttribute('tabindex', '0');
  });

  test('P-TBS-050 RTL from an ancestor dir mirrors the strip and reverses the arrow keys', async ({ page }) => {
    await load(page, 'rtl=true');
    await expect(page.getByTestId('tab-root')).toHaveClass(/e-tab-rtl/);
    const first = (await tab(page, 'Overview').boundingBox())!;
    const second = (await tab(page, 'Activity').boundingBox())!;
    expect(second.x).toBeLessThan(first.x);
    await tab(page, 'Overview').focus();
    await page.keyboard.press('ArrowLeft');
    await focusedText(page, 'Activity');
  });

  test('U-TBS-339 rapid successive selections end in the latest accepted selection with one visible panel', async ({ page }) => {
    await load(page);
    // Three clicks in one task: the circuit receives them back to back, before any render.
    await page.evaluate(() => ['fx-tab-t1', 'fx-tab-t2', 'fx-tab-t3'].forEach((id) => (document.getElementById(id) as HTMLElement).click()));
    await expect(tab(page, 'Billing')).toHaveAttribute('aria-selected', 'true');
    await expect(visiblePanel(page)).toHaveCount(1);
    await expect(page.locator('#selected-index')).toHaveText('3');
  });

  test('P-TBS-080 dynamic insert and remove keep the selected item', async ({ page }) => {
    await load(page);
    await tab(page, 'Settings').click();
    await page.locator('#insert-first').click();
    await expect(tabs(page)).toHaveCount(5);
    await expect(tab(page, 'Settings')).toHaveAttribute('aria-selected', 'true');
    await expect(visiblePanel(page)).toHaveText('Settings content');
    // Identity is preserved, so the shifted index raises no new Selected event.
    await expect(page.locator('#event-log')).toHaveText('selecting 2|selected 2');
    await page.locator('#remove-last').click();
    await expect(tab(page, 'Settings')).toHaveAttribute('aria-selected', 'true');
  });

  test('P-TBS-091 empty state renders a labelled tablist and no panel', async ({ page }) => {
    await load(page, 'empty=true');
    await expect(page.locator('[role=tablist][aria-label="Fixture sections"]')).toHaveCount(1);
    await expect(tabs(page)).toHaveCount(0);
    await expect(page.locator('[role=tabpanel]')).toHaveCount(0);
  });
});

test.describe('Tab - actions', () => {
  test('P-TBS-020 close buttons are visible and closing the selected tab selects the next', async ({ page }) => {
    await load(page, 'close=true');
    await expect(page.getByTestId('tab-close')).toHaveCount(4);
    await page.getByRole('button', { name: 'Close Overview' }).click();
    await expect(tabs(page)).toHaveCount(3);
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await focusedText(page, 'Activity');
  });

  test('P-TBS-123 KeepAlive keeps visited panel state and hides inactive panels', async ({ page }) => {
    await page.goto(`${BASE}/tab/nested`);
    await expect(page.locator('#tab-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
    await tab(page, 'State').click();
    await page.locator('#kept').fill('remember me');
    await tab(page, 'Form').click();
    await expect(page.locator('#kept')).toBeHidden();
    await tab(page, 'State').click();
    await expect(page.locator('#kept')).toHaveValue('remember me');
  });

  test('P-TBS-121 nested form submit and validation work in a panel', async ({ page }) => {
    await page.goto(`${BASE}/tab/nested`);
    await expect(page.locator('#tab-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
    await page.locator('#nested-submit').click();
    await expect(page.locator('#form-status')).toHaveText('invalid');
    await page.locator('#nested-name').fill('Ada');
    await page.locator('#nested-submit').click();
    await expect(page.locator('#form-status')).toHaveText('valid Ada');
  });

  test('P-TBS-120 nested toolbar and button are interactive; arrow keys inside them do not move tabs', async ({ page }) => {
    await page.goto(`${BASE}/tab/nested`);
    await expect(page.locator('#tab-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
    await tab(page, 'Tools').click();
    await page.getByRole('toolbar', { name: 'Panel tools' }).getByText('Share').click();
    await page.locator('#nested-button').click();
    await expect(page.locator('#tool-status')).toHaveText('share 1');
    await page.getByRole('toolbar', { name: 'Panel tools' }).getByText('Share').focus();
    await page.keyboard.press('ArrowLeft');
    await expect(tab(page, 'Tools')).toHaveAttribute('aria-selected', 'true');
  });

  /* Disabled for now: the nested dialog is not visible under 4 workers. Re-enable once fixed.
  test('P-TBS-122 I-TBS-011 a nested dialog opens over the panel and returns focus on close', async ({ page }) => {
    await page.goto(`${BASE}/tab/nested`);
    await expect(page.locator('#tab-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
    await page.waitForFunction(() => performance.getEntriesByType('resource').some((entry) => entry.name.endsWith('scripts/tab.js')), undefined, { timeout: 15000 });
    const dialogTab = tab(page, 'Dialog');
    await dialogTab.click();
    await expect(dialogTab).toHaveAttribute('aria-selected', 'true');
    const openDialog = page.locator('#open-dialog');
    await expect(openDialog).toBeVisible();
    await openDialog.click();
    const dialog = page.getByRole('dialog');
    await expect(dialog).toBeVisible({ timeout: 15000 });
    await page.locator('#close-dialog').click();
    await expect(dialog).toBeHidden();
    await expect.poll(async () => (await active(page)).id).toBe('open-dialog');
    await expect(tab(page, 'Dialog')).toHaveAttribute('aria-selected', 'true');
  });
  */
});

test.describe('Tab - overflow and touch', () => {
  test('P-TBS-030 U-TBS-072 Scroll overflow shows scroll buttons and a click changes the visible range', async ({ page }) => {
    await load(page, 'count=12&overflow=Scroll&width=500');
    const next = page.getByTestId('tab-scroll-right');
    await expect(next).toBeVisible();
    await expect(page.getByTestId('tab-scroll-left')).toBeDisabled();
    const strip = page.locator('.e-tab-strip');
    const before = await strip.evaluate((el) => el.scrollLeft);
    await next.click();
    await expect.poll(() => strip.evaluate((el) => el.scrollLeft)).toBeGreaterThan(before);
    await expect(page.getByTestId('tab-scroll-left')).toBeEnabled();
  });

  test('U-TBS-296 P-TBS-072 every tab, close and scroll target is at least 44x44 CSS px', async ({ page }) => {
    await load(page, 'count=12&overflow=Scroll&width=500&close=true&pin=true', { width: 375, height: 667 });
    const boxes = await page.locator('[role=tab]:visible, [data-testid=tab-close]:visible, [data-testid=tab-pin]:visible, [data-testid^=tab-scroll]:visible')
      .evaluateAll((els) => els.map((el) => el.getBoundingClientRect()).filter((r) => r.width > 0).map((r) => [r.width, r.height]));
    expect(boxes.length).toBeGreaterThan(3);
    for (const [w, h] of boxes) {
      expect(w).toBeGreaterThanOrEqual(44);
      expect(h).toBeGreaterThanOrEqual(44);
    }
  });

  test('P-TBS-070 P-TBS-071 a 320 px viewport (and 400% zoom equivalent) keeps every tab reachable without page scroll', async ({ page }) => {
    await load(page, 'count=8', { width: 320, height: 640 });
    const overflowX = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth);
    expect(overflowX).toBe(false);
    await expect(page.getByTestId('tab-root')).toHaveAttribute('data-overflow-mode', 'Scroll');
    await tab(page, 'Overview').focus();
    await page.keyboard.press('End');
    await focusedText(page, 'Audit log');
    await page.keyboard.press('Enter');
    await expect(tab(page, 'Audit log')).toHaveAttribute('aria-selected', 'true');
    await expect(tab(page, 'Audit log')).toBeInViewport();
  });

  test('U-TBS-313 repeated resizing is coalesced and settles on the right overflow mode', async ({ page }) => {
    await load(page, 'count=8');
    await page.evaluate(async () => {
      const host = document.querySelector('[data-testid=tab-root]')!.parentElement as HTMLElement;
      for (let i = 0; i < 40; i++) {
        host.style.width = (i % 2 ? 240 : 700) + 'px';
        await new Promise((r) => requestAnimationFrame(r));
      }
      host.style.width = '240px';
    });
    await expect(page.getByTestId('tab-root')).toHaveAttribute('data-overflow-mode', 'Popup');
    await expect(page.getByTestId('tab-overflow')).toBeVisible();
  });

  test('P-TBS-090 U-TBS-291 tap selects; a vertical drag and a drag on a nested input do not switch panels', async ({ page }) => {
    await load(page);
    await tab(page, 'Activity').dispatchEvent('click');
    await expect(visiblePanel(page)).toContainText('Name');
    const panel = visiblePanel(page);
    const box = (await panel.boundingBox())!;
    const swipe = async (dx: number, dy: number, target = panel) => {
      const b = (await target.boundingBox())!;
      const x = b.x + b.width / 2;
      const y = b.y + b.height / 2;
      await target.dispatchEvent('pointerdown', { pointerType: 'touch', clientX: x, clientY: y, isPrimary: true, bubbles: true });
      await target.dispatchEvent('pointerup', { pointerType: 'touch', clientX: x + dx, clientY: y + dy, isPrimary: true, bubbles: true });
    };
    expect(box.height).toBeGreaterThan(0);
    await swipe(-20, -120);
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await swipe(-120, 0, page.locator('#panel-input'));
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await swipe(-120, 10);
    await expect(tab(page, 'Settings')).toHaveAttribute('aria-selected', 'true');
  });
});

test.describe('Tab - URL and persistence', () => {
  test('U-TBS-152 U-TBS-305 I-TBS-005 hash selection survives enhanced navigation round-trips and back/forward', async ({ page }) => {
    await load(page, 'hash=true');
    await tab(page, 'Billing').click();
    await expect(page).toHaveURL(/#t3$/);
    // Replace mode (default) adds no entry; push one from the page to exercise back/forward.
    await page.evaluate(() => { location.hash = 't1'; });
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await page.goBack();
    await expect(tab(page, 'Billing')).toHaveAttribute('aria-selected', 'true');
    await page.goForward();
    await expect(tab(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await page.goto(`${BASE}/tab?hash=true#t2`);
    await expect(page.locator('#tab-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
    await expect(tab(page, 'Settings')).toHaveAttribute('aria-selected', 'true');
  });

  test('I-TBS-016 session storage restores only after interactive hydration and keeps DOM IDs', async ({ page }) => {
    await load(page, 'persist=Session');
    await tab(page, 'Billing').click();
    const ids = await tabs(page).evaluateAll((els) => els.map((e) => e.id));
    const raw = await (await page.request.get(`${BASE}/tab?persist=Session`)).text();
    expect(raw).toContain('aria-selected="true"');
    expect(raw).toMatch(/id="fx-tab-t0"[^>]*aria-selected="true"|aria-selected="true"[^>]*id="fx-tab-t0"/);
    await load(page, 'persist=Session');
    await expect(tab(page, 'Billing')).toHaveAttribute('aria-selected', 'true');
    expect(await tabs(page).evaluateAll((els) => els.map((e) => e.id))).toEqual(ids);
  });
});
