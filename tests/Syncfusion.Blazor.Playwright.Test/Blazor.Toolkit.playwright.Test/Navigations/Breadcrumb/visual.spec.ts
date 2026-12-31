import { test, expect, openPage, list, texts, trigger, menu, expectFocus, shot, shotRegion } from './helpers';

// Visual baselines V-TBC-001 – V-TBC-041 that are not in themes.spec.ts (TBC-AC-006 – TBC-AC-016).
// Each screenshot is paired with a DOM assertion so the baseline is of the state the id describes.

const links = (id: string) => `#${id} ol.e-breadcrumb-list:not(.e-breadcrumb-measure) a`;

async function openVisualMenu(page: import('@playwright/test').Page, id = 'bc-vis-menu'): Promise<void> {
  await trigger(page, id).click();
  await expect(menu(page, id)).toBeVisible();
  await expect(trigger(page, id)).toHaveAttribute('aria-expanded', 'true');
}

// The SfPopup surface that holds the menu; placement aligns this box, not the padded inner list.
function surface(page: import('@playwright/test').Page, id: string): import('@playwright/test').Locator {
  return page.locator('.e-popup-breadcrumb').filter({ has: menu(page, id) });
}

function inViewport(box: { x: number; y: number; width: number; height: number }, vp: { width: number; height: number }): boolean {
  return box.x >= 0 && box.y >= 0 && box.x + box.width <= vp.width + 0.5 && box.y + box.height <= vp.height + 0.5;
}

test.describe('Breadcrumb visual', () => {
  test.beforeEach(async ({ page }) => {
    await openPage(page, '/breadcrumb/visual');
  });

  test('V-TBC-001 default three-item trail, light', async ({ page }) => {
    expect(await texts(page, 'bc-vis-default')).toEqual(['Home', 'Library', 'Book']);
    await shot(page, page.locator('#vis-default'), 'v-tbc-001-default-light.png');
  });

  test('V-TBC-002 default three-item trail, dark', async ({ page }) => {
    expect(await texts(page, 'bc-vis-default-dark')).toEqual(['Home', 'Library', 'Book']);
    await shot(page, page.locator('#vis-default-dark'), 'v-tbc-002-default-dark.png');
  });

  test('V-TBC-003 active item emphasis is not color-only', async ({ page }) => {
    const current = page.locator('#bc-vis-default [aria-current="page"]');
    const ancestor = page.locator(links('bc-vis-default')).first();
    const weight = async (l: typeof current) => Number(await l.evaluate((e) => getComputedStyle(e).fontWeight));
    expect(await weight(current)).toBeGreaterThan(await weight(ancestor));
    await shot(page, page.locator('#vis-default'), 'v-tbc-003-active-emphasis.png');
  });

  test('V-TBC-004 keyboard focus on ancestor link', async ({ page }) => {
    await page.locator('#vis-rtl').focus();
    await page.keyboard.press('Tab');
    await page.keyboard.press('Tab');
    await expectFocus(page, 'bc-vis-default-item-0');
    expect(await page.locator('#bc-vis-default-item-0').evaluate((e) => e.matches(':focus-visible'))).toBe(true);
    await shot(page, page.locator('#vis-default'), 'v-tbc-004-focus-ancestor.png');
  });

  test('V-TBC-005 keyboard focus on overflow control', async ({ page }) => {
    await page.locator('#bc-vis-collapsed-item-0').focus();
    await page.keyboard.press('Tab');
    await expectFocus(page, 'bc-vis-collapsed-overflow');
    expect(await trigger(page, 'bc-vis-collapsed').evaluate((e) => e.matches(':focus-visible'))).toBe(true);
    await shot(page, page.locator('#vis-collapsed'), 'v-tbc-005-focus-overflow.png');
  });

  test('V-TBC-006 icon plus text alignment', async ({ page }) => {
    const first = list(page, 'bc-vis-icons').locator('li').first();
    const icon = await first.locator('.e-breadcrumb-icon').boundingBox();
    const text = await first.locator('.e-breadcrumb-text').boundingBox();
    expect(icon && text).toBeTruthy();
    // Vertically centred on one line: centres within 2 px, icon before text in LTR.
    expect(Math.abs((icon!.y + icon!.height / 2) - (text!.y + text!.height / 2))).toBeLessThanOrEqual(2);
    expect(icon!.x).toBeLessThan(text!.x);
    await shot(page, page.locator('#vis-icons'), 'v-tbc-006-icon-text.png');
  });

  test('V-TBC-008 EmptyTemplate', async ({ page }) => {
    await expect(page.locator('#vis-empty-text')).toHaveText('No location');
    await expect(page.locator('#bc-vis-empty ol')).toHaveCount(0);
    await shot(page, page.locator('#vis-empty'), 'v-tbc-008-empty.png');
  });

  test('V-TBC-009 Collapsed overflow closed', async ({ page }) => {
    await expect(trigger(page, 'bc-vis-collapsed')).toHaveAttribute('aria-expanded', 'false');
    expect(await texts(page, 'bc-vis-collapsed')).toEqual(['Level 0', 'Level 6']);
    await shot(page, page.locator('#vis-collapsed'), 'v-tbc-009-collapsed-closed.png');
  });

  test('V-TBC-010 Collapsed overflow expanded', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await trigger(page, 'bc-vis-collapsed').click();
    await expect(page.locator('#bc-vis-collapsed')).toHaveAttribute('data-overflow-open', 'true');
    await expect(trigger(page, 'bc-vis-collapsed')).toHaveCount(0);
    expect(await texts(page, 'bc-vis-collapsed')).toHaveLength(7);
    await page.mouse.move(0, 0);
    await page.locator('body').evaluate(() => (document.activeElement as HTMLElement | null)?.blur());
    await shot(page, page.locator('#vis-collapsed'), 'v-tbc-010-collapsed-expanded.png');
  });

  test('V-TBC-011 Menu overflow open', async ({ page }) => {
    await openVisualMenu(page);
    // Seven items, MaxItems 3: first, last two visible, Level 1 – Level 4 in the menu (Level 2 disabled).
    await expect(menu(page, 'bc-vis-menu').getByRole('menuitem')).toHaveCount(4);
    await expect(menu(page, 'bc-vis-menu').getByRole('menuitem', { name: 'Level 2' })).toBeDisabled();
    await shotRegion(page, [page.locator('#bc-vis-menu'), menu(page, 'bc-vis-menu')], 'v-tbc-011-menu-open.png');
  });

  test('V-TBC-012 Wrap mode', async ({ page }) => {
    const ys = await list(page, 'bc-vis-wrap').locator(':scope > li').evaluateAll((els) => new Set(els.map((e) => Math.round(e.getBoundingClientRect().y))).size);
    expect(ys).toBeGreaterThan(1);
    await shot(page, page.locator('#vis-wrap'), 'v-tbc-012-wrap.png');
  });

  test('V-TBC-013 Scroll mode', async ({ page }) => {
    const region = page.locator('#bc-vis-scroll .e-breadcrumb-scroll');
    await expect(region).toHaveAttribute('role', 'region');
    expect(await region.evaluate((e) => e.scrollWidth > e.clientWidth)).toBe(true);
    await shot(page, page.locator('#vis-scroll'), 'v-tbc-013-scroll.png');
  });

  test('V-TBC-016 400% zoom', async ({ page }) => {
    // 400% of a 1280 px viewport is a 320 CSS px layout viewport (WCAG 1.4.10 reflow).
    // The fixture sections have fixed demo widths; make them fluid so only component layout is under test.
    await page.addStyleTag({ content: 'section.shot, #vis-clip { width: auto !important; max-width: 100%; }' });
    await page.setViewportSize({ width: 320, height: 256 });
    await page.evaluate(() => window.scrollTo(0, 0));
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
    const box = (await page.locator('#bc-vis-collapsed').boundingBox())!;
    expect(box.x + box.width).toBeLessThanOrEqual(320);
    await shot(page, page.locator('#vis-collapsed'), 'v-tbc-016-zoom-400.png');
  });

  test('V-TBC-018 Forced Colors focus visible', async ({ page }) => {
    await page.emulateMedia({ forcedColors: 'active' });
    await page.locator('#vis-rtl').focus();
    await page.keyboard.press('Tab');
    await page.keyboard.press('Tab');
    await expectFocus(page, 'bc-vis-default-item-0');
    const outline = await page.locator('#bc-vis-default-item-0').evaluate((e) => getComputedStyle(e).outlineStyle);
    expect(outline).not.toBe('none');
    await shot(page, page.locator('#vis-default'), 'v-tbc-018-forced-focus.png');
  });

  test('V-TBC-019 High Contrast open', async ({ page }) => {
    await page.emulateMedia({ forcedColors: 'active' });
    await openVisualMenu(page);
    const border = await surface(page, 'bc-vis-menu').evaluate((e) => getComputedStyle(e).borderTopStyle);
    expect(border).not.toBe('none');
    await shotRegion(page, [page.locator('#bc-vis-menu'), menu(page, 'bc-vis-menu')], 'v-tbc-019-hc-open.png');
  });

  test('V-TBC-020 Reduced-motion overflow', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await trigger(page, 'bc-vis-collapsed').click();
    const revealed = list(page, 'bc-vis-collapsed').locator('.e-breadcrumb-revealed').first();
    await expect(revealed).toBeVisible();
    expect(await revealed.evaluate((e) => getComputedStyle(e).animationName)).toBe('none');
    await page.locator('body').evaluate(() => (document.activeElement as HTMLElement | null)?.blur());
    await shot(page, page.locator('#vis-collapsed'), 'v-tbc-020-reduced-motion.png');
  });

  test('V-TBC-021 long label truncation and accessible name', async ({ page }) => {
    const label = 'An exceptionally long category label that cannot fit on one narrow line';
    const link = page.locator('#bc-vis-long-label').getByRole('link', { name: label });
    await expect(link).toBeVisible();
    const text = link.locator('.e-breadcrumb-text');
    await expect.poll(() => text.evaluate((e) => e.scrollWidth > e.clientWidth)).toBe(true);
    const box = (await page.locator('#bc-vis-long-label').boundingBox())!;
    const linkBox = (await link.boundingBox())!;
    expect(linkBox.x + linkBox.width).toBeLessThanOrEqual(box.x + box.width + 0.5);
    await shot(page, page.locator('#vis-long-label'), 'v-tbc-021-long-label.png');
  });

  test('V-TBC-022 long trail with internal overflow', async ({ page }) => {
    // Width measurement runs after the first interactive render.
    await expect.poll(async () => (await texts(page, 'bc-vis-hidden')).length).toBeLessThan(9);
    const shown = await texts(page, 'bc-vis-hidden');
    expect(shown.length).toBeGreaterThan(0);
    expect(shown).toEqual(['Category level 0', 'Category level 7', 'Category level 8']);
    await expect(page.locator('#bc-vis-hidden-overflow')).toHaveCount(0);
    const indicatorSize = await page.locator('#bc-vis-hidden .e-breadcrumb-hidden-indicator').evaluate((e) => parseFloat(getComputedStyle(e).fontSize));
    const separatorSize = await page.locator('#bc-vis-default .e-breadcrumb-separator').first().evaluate((e) => parseFloat(getComputedStyle(e).fontSize));
    expect(indicatorSize).toBeGreaterThan(separatorSize);
    await shot(page, page.locator('#vis-hidden'), 'v-tbc-022-long-trail.png');
  });

  test('V-TBC-023 44x44 touch targets', async ({ page }) => {
    for (const sel of [links('bc-vis-collapsed'), '#bc-vis-collapsed-overflow']) {
      for (const box of await page.locator(sel).evaluateAll((els) => els.map((e) => e.getBoundingClientRect().toJSON()))) {
        expect(box.width).toBeGreaterThanOrEqual(44);
        expect(box.height).toBeGreaterThanOrEqual(44);
      }
    }
    await page.addStyleTag({ content: '#bc-vis-collapsed a, #bc-vis-collapsed button { outline: 1px dashed #d13438 !important; }' });
    await shot(page, page.locator('#vis-collapsed'), 'v-tbc-023-touch-targets.png');
  });

  test('V-TBC-024 runtime LTR-to-RTL switch', async ({ page }) => {
    await page.click('#vis-rtl');
    await expect(page.locator('#bc-vis-runtime')).toHaveAttribute('dir', 'rtl');
    const xs = await list(page, 'bc-vis-runtime').locator(':scope > li').evaluateAll((els) => els.map((e) => e.getBoundingClientRect().x));
    expect(xs[0]).toBeGreaterThan(xs[xs.length - 1]);
    await page.locator('body').evaluate(() => (document.activeElement as HTMLElement | null)?.blur());
    await page.mouse.move(0, 0);
    await shot(page, page.locator('#vis-runtime'), 'v-tbc-024-runtime-rtl.png');
  });

  test('V-TBC-025 runtime light-to-dark switch', async ({ page }) => {
    // Ghost appearance leaves the fill transparent; the inherited semantic text color changes with the theme.
    const color = () => page.locator(links('bc-vis-runtime')).first().evaluate((e) => getComputedStyle(e).color);
    const before = await color();
    await page.click('#vis-dark');
    await expect(page.locator('#bc-vis-runtime')).toHaveClass(/e-dark-mode/);
    await expect.poll(color).not.toBe(before);
    await page.locator('body').evaluate(() => (document.activeElement as HTMLElement | null)?.blur());
    await page.mouse.move(0, 0);
    await shot(page, page.locator('#vis-runtime'), 'v-tbc-025-runtime-dark.png');
  });

  test('V-TBC-026 component-only default without sample-shell CSS', async ({ page }) => {
    // Remove every sample-shell stylesheet; only the Toolkit theme and the CSS-isolation bundle remain.
    await page.evaluate(() => {
      for (const link of Array.from(document.querySelectorAll('link[rel="stylesheet"]')) as HTMLLinkElement[]) {
        if (!link.href.includes('_content/Syncfusion.Blazor.Toolkit/')) {
          link.remove();
        }
      }
    });
    await expect(page.locator('link[href="app.css"]')).toHaveCount(0);
    const ol = list(page, 'bc-vis-default');
    expect(await ol.evaluate((e) => getComputedStyle(e).display)).toBe('flex');
    expect(await ol.evaluate((e) => getComputedStyle(e).listStyleType)).toBe('none');
    await shot(page, page.locator('#vis-default'), 'v-tbc-026-component-only.png');
  });

  test('V-TBC-027 menu focus ring without clipping', async ({ page }) => {
    await trigger(page, 'bc-vis-menu').focus();
    await page.keyboard.press('Enter');
    await expect(menu(page, 'bc-vis-menu')).toBeVisible();
    await expectFocus(page, 'bc-vis-menu-menuitem-1');
    const item = page.locator('#bc-vis-menu-menuitem-1');
    expect(await item.evaluate((e) => e.matches(':focus-visible'))).toBe(true);
    const ring = await item.evaluate((e) => {
      const s = getComputedStyle(e);
      const r = e.getBoundingClientRect();
      const grow = parseFloat(s.outlineWidth) + parseFloat(s.outlineOffset);
      const m = e.closest('.e-breadcrumb-menu')!.getBoundingClientRect();
      return { left: r.left - grow, right: r.right + grow, top: r.top - grow, bottom: r.bottom + grow, m: m.toJSON() };
    });
    // The menu box clips its content (overflow-y:auto), so the ring must stay inside it.
    expect(ring.left).toBeGreaterThanOrEqual(ring.m.left);
    expect(ring.right).toBeLessThanOrEqual(ring.m.right);
    expect(ring.top).toBeGreaterThanOrEqual(ring.m.top);
    await shotRegion(page, [menu(page, 'bc-vis-menu')], 'v-tbc-027-menu-focus.png');
  });

  test('V-TBC-028 tablet landscape', async ({ page }) => {
    await page.setViewportSize({ width: 1024, height: 768 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(1024);
    expect(await texts(page, 'bc-vis-default')).toEqual(['Home', 'Library', 'Book']);
    await shot(page, page.locator('#vis-default'), 'v-tbc-028-tablet-landscape.png');
  });

  test('V-TBC-029 Forced Colors: open Menu overflow with focused menu item', async ({ page }) => {
    await page.emulateMedia({ forcedColors: 'active' });
    await trigger(page, 'bc-vis-menu').focus();
    await page.keyboard.press('Enter');
    await expectFocus(page, 'bc-vis-menu-menuitem-1');
    expect(await page.locator('#bc-vis-menu-menuitem-1').evaluate((e) => getComputedStyle(e).outlineStyle)).not.toBe('none');
    await shotRegion(page, [page.locator('#bc-vis-menu'), menu(page, 'bc-vis-menu')], 'v-tbc-029-forced-menu-focus.png');
  });

  test('V-TBC-030 Menu uses SfPopup default placement and stays in the viewport', async ({ page }) => {
    await expect(page.locator('#vis-placements')).toHaveCount(0);
    await page.locator('#vis-menu').scrollIntoViewIfNeeded();
    await openVisualMenu(page);
    const vp = page.viewportSize()!;
    await expect.poll(async () => inViewport((await surface(page, 'bc-vis-menu').boundingBox())!, vp)).toBe(true);
    await shotRegion(page, [trigger(page, 'bc-vis-menu'), menu(page, 'bc-vis-menu')], 'v-tbc-030-default-popup.png');
  });

  test('V-TBC-042 Menu uses one compact content-sized SfPopup surface without horizontal scrolling', async ({ page }) => {
    const id = 'bc-vis-menu-compact';
    await page.locator('#vis-menu-compact').scrollIntoViewIfNeeded();
    await openVisualMenu(page, id);
    await expect(menu(page, id).getByRole('menuitem')).toHaveCount(3);

    const layout = await surface(page, id).evaluate((popup, triggerId) => {
      const content = popup.querySelector(':scope > .e-popup-content')!;
      const list = popup.querySelector('.e-breadcrumb-menu')!;
      const popupStyle = getComputedStyle(popup);
      const contentStyle = getComputedStyle(content);
      const listStyle = getComputedStyle(list);
      const popupBox = popup.getBoundingClientRect();
      const listBox = list.getBoundingClientRect();
      const rows = Array.from(list.querySelectorAll(':scope > li')).map((row) => row.getBoundingClientRect());
      const triggerBox = document.getElementById(triggerId)!.getBoundingClientRect();
      return {
        nestedSurfaces: popup.querySelectorAll('.e-popup').length + 1,
        popupBackground: popupStyle.backgroundColor,
        popupShadow: popupStyle.boxShadow,
        listBackground: listStyle.backgroundColor,
        listBorder: listStyle.borderStyle,
        listShadow: listStyle.boxShadow,
        popupWidth: popupBox.width,
        listWidth: listBox.width,
        popupHeight: popupBox.height,
        contentPadding: contentStyle.padding,
        contentOverflowX: contentStyle.overflowX,
        contentHasHorizontalOverflow: content.scrollWidth > content.clientWidth,
        listOverflowX: listStyle.overflowX,
        listHasHorizontalOverflow: list.scrollWidth > list.clientWidth,
        rowGaps: rows.slice(1).map((row, i) => row.top - rows[i].bottom),
        popupLeft: popupBox.left,
        popupTop: popupBox.top,
        triggerLeft: triggerBox.left,
        triggerBottom: triggerBox.bottom,
      };
    }, `${id}-overflow`);

    expect(layout.nestedSurfaces).toBe(1);
    expect(layout.popupBackground).not.toBe('rgba(0, 0, 0, 0)');
    expect(layout.popupShadow).not.toBe('none');
    expect(layout.listBackground).toBe('rgba(0, 0, 0, 0)');
    expect(layout.listBorder).toBe('none');
    expect(layout.listShadow).toBe('none');
    expect(layout.popupWidth).toBeLessThan(160);
    expect(layout.popupWidth).toBeLessThanOrEqual(layout.listWidth + 4);
    expect(layout.popupHeight).toBeLessThanOrEqual(148);
    expect(layout.contentPadding).toBe('0px');
    expect(layout.contentOverflowX).toBe('hidden');
    expect(layout.contentHasHorizontalOverflow).toBe(false);
    expect(layout.listOverflowX).toBe('hidden');
    expect(layout.listHasHorizontalOverflow).toBe(false);
    expect(layout.rowGaps.every((gap) => Math.abs(gap) <= 0.5)).toBe(true);
    expect(Math.abs(layout.popupLeft - layout.triggerLeft)).toBeLessThanOrEqual(1);
    expect(layout.popupTop).toBeGreaterThanOrEqual(layout.triggerBottom - 0.5);
  });

  test('V-TBC-043 long Menu entries wrap without horizontal scrolling at a narrow viewport', async ({ page }) => {
    const id = 'bc-vis-menu-long';
    await page.setViewportSize({ width: 320, height: 480 });
    await page.addStyleTag({ content: 'section.shot, #vis-clip { width:auto !important; max-width:100%; }' });
    await page.locator('#vis-menu-long').scrollIntoViewIfNeeded();
    await openVisualMenu(page, id);
    await expect(menu(page, id).getByRole('menuitem')).toHaveCount(4);

    const layout = await surface(page, id).evaluate((popup) => {
      const content = popup.querySelector(':scope > .e-popup-content')!;
      const list = popup.querySelector('.e-breadcrumb-menu')!;
      const popupBox = popup.getBoundingClientRect();
      const firstItem = list.querySelector(':scope > li > :first-child')!;
      return {
        viewportWidth: document.documentElement.clientWidth,
        popupWidth: popupBox.width,
        popupLeft: popupBox.left,
        popupRight: popupBox.right,
        firstItemHeight: firstItem.getBoundingClientRect().height,
        contentScrollsHorizontally: content.scrollWidth > content.clientWidth,
        menuScrollsHorizontally: list.scrollWidth > list.clientWidth,
        menuOverflowX: getComputedStyle(list).overflowX,
        menuWhiteSpace: getComputedStyle(list).whiteSpace,
      };
    });

    expect(layout.popupWidth).toBeLessThanOrEqual(layout.viewportWidth);
    expect(layout.popupLeft).toBeGreaterThanOrEqual(0);
    expect(layout.popupRight).toBeLessThanOrEqual(layout.viewportWidth);
    expect(layout.firstItemHeight).toBeGreaterThan(44);
    expect(layout.contentScrollsHorizontally).toBe(false);
    expect(layout.menuScrollsHorizontally).toBe(false);
    expect(layout.menuOverflowX).toBe('hidden');
    expect(layout.menuWhiteSpace).toBe('normal');
  });

  test('V-TBC-031 menu flips and shifts at viewport edges without clipping', async ({ page }) => {
    await page.setViewportSize({ width: 420, height: 360 });
    await page.locator('#vis-menu').evaluate((e) => { e.style.position = 'fixed'; e.style.bottom = '0'; e.style.insetInlineEnd = '0'; e.style.height = 'auto'; e.style.width = 'auto'; e.style.background = 'white'; });
    await openVisualMenu(page);
    const vp = page.viewportSize()!;
    await expect.poll(async () => inViewport((await menu(page, 'bc-vis-menu').boundingBox())!, vp)).toBe(true);
    const t = (await trigger(page, 'bc-vis-menu').boundingBox())!;
    const m = (await menu(page, 'bc-vis-menu').boundingBox())!;
    expect(m.y + m.height).toBeLessThanOrEqual(t.y + 1);
    await shotRegion(page, [trigger(page, 'bc-vis-menu'), menu(page, 'bc-vis-menu')], 'v-tbc-031-flip-shift.png');
  });

  test('V-TBC-032 menu constrained height with vertical scrolling in a short viewport', async ({ page }) => {
    await page.setViewportSize({ width: 600, height: 180 });
    await page.locator('#vis-menu').scrollIntoViewIfNeeded();
    await openVisualMenu(page);
    const vp = page.viewportSize()!;
    await expect.poll(async () => inViewport((await menu(page, 'bc-vis-menu').boundingBox())!, vp)).toBe(true);
    expect(await menu(page, 'bc-vis-menu').evaluate((e) => e.scrollHeight > e.clientHeight)).toBe(true);
    expect(await menu(page, 'bc-vis-menu').evaluate((e) => getComputedStyle(e).overflowY)).toBe('auto');
    await shotRegion(page, [menu(page, 'bc-vis-menu')], 'v-tbc-032-short-viewport.png');
  });

  test('V-TBC-033 menu inside an overflow-hidden panel remains visible', async ({ page }) => {
    await page.locator('#vis-clip').scrollIntoViewIfNeeded();
    await openVisualMenu(page, 'bc-vis-clip');
    const clip = (await page.locator('#vis-clip').boundingBox())!;
    const m = (await menu(page, 'bc-vis-clip').boundingBox())!;
    expect(m.y + m.height).toBeGreaterThan(clip.y + clip.height);
    // The menu is portaled out of the clipping panel, so its last item is hit-testable below the panel.
    const last = menu(page, 'bc-vis-clip').getByRole('menuitem').last();
    const lb = (await last.boundingBox())!;
    expect(await page.evaluate(([x, y]) => document.elementFromPoint(x, y)?.closest('.e-breadcrumb-menu')?.id ?? '', [lb.x + lb.width / 2, lb.y + lb.height / 2])).toBe('bc-vis-clip-menu');
    await shotRegion(page, [page.locator('#vis-clip'), menu(page, 'bc-vis-clip')], 'v-tbc-033-clip-panel.png');
  });

  test('V-TBC-034 Collapsed expanded state with focus on first revealed item', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await trigger(page, 'bc-vis-collapsed').focus();
    await page.keyboard.press('Enter');
    await expect(page.locator('#bc-vis-collapsed')).toHaveAttribute('data-overflow-open', 'true');
    await expect(trigger(page, 'bc-vis-collapsed')).toHaveCount(0);
    await expectFocus(page, 'bc-vis-collapsed-item-1');
    expect(await page.locator('#bc-vis-collapsed-item-1').evaluate((e) => e.matches(':focus-visible'))).toBe(true);
    await shot(page, page.locator('#vis-collapsed'), 'v-tbc-034-collapsed-focus.png');
  });

  test('V-TBC-035 reduced-motion open/close state without transition', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await trigger(page, 'bc-vis-menu').click();
    // With reduced motion the popup is fully opaque immediately; no fade frames to wait for.
    await expect(menu(page, 'bc-vis-menu')).toBeVisible();
    const opacity = await menu(page, 'bc-vis-menu').evaluate((e) => {
      let n: Element | null = e;
      let o = 1;
      while (n) { o *= Number(getComputedStyle(n).opacity); n = n.parentElement; }
      return o;
    });
    expect(opacity).toBe(1);
    await shotRegion(page, [page.locator('#bc-vis-menu'), menu(page, 'bc-vis-menu')], 'v-tbc-035-reduced-open.png');
    await page.keyboard.press('Escape');
    await expect(menu(page, 'bc-vis-menu')).toBeHidden();
    await page.locator('body').evaluate(() => (document.activeElement as HTMLElement | null)?.blur());
    await shot(page, page.locator('#vis-menu'), 'v-tbc-035-reduced-closed.png');
  });

  test('V-TBC-036 RTL menu uses SfPopup defaults and stays in the viewport', async ({ page }) => {
    await page.locator('#vis-rtl-menu').scrollIntoViewIfNeeded();
    await openVisualMenu(page, 'bc-vis-rtl-menu');
    const vp = page.viewportSize()!;
    await expect.poll(async () => inViewport((await surface(page, 'bc-vis-rtl-menu').boundingBox())!, vp)).toBe(true);
    await shotRegion(page, [page.locator('#bc-vis-rtl-menu'), menu(page, 'bc-vis-rtl-menu')], 'v-tbc-036-rtl-menu.png');
  });

  test('V-TBC-041 semantic appearance and focus treatment under Forced Colors', async ({ page }) => {
    await page.emulateMedia({ forcedColors: 'active' });
    const first = page.locator(links('bc-vis-fc-solid')).first();
    await first.focus();
    await page.keyboard.press('Shift+Tab');
    await page.keyboard.press('Tab');
    expect(await first.evaluate((e) => e.matches(':focus-visible'))).toBe(true);
    expect(await first.evaluate((e) => getComputedStyle(e).outlineStyle)).not.toBe('none');
    await expect(page.locator('#vis-semantic-forced nav.e-breadcrumb-theme-danger')).toHaveCount(4);
    await shot(page, page.locator('#vis-semantic-forced'), 'v-tbc-041-forced-semantic.png');
  });
});
