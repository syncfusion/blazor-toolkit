import { Page, expect, test } from '@playwright/test';
import { PX_TOLERANCE, openFixture, rectOf } from './popup.helpers';

// Real-browser geometry of the popup.js engine (Spec.md §3, §8.1). Viewport 1024 x 768 (openFixture).
const POPUP = '[data-testid="popup-root"]';
const VIEWPORT = { w: 1024, h: 768 };

type Box = { x: number; y: number; width: number; height: number };
type Query = Record<string, string | number>;

function route(query: Query): string {
    const parts = Object.entries(query).map(([k, v]) => `${k}=${encodeURIComponent(String(v))}`);
    return `/popup/positioning?${parts.join('&')}`;
}

async function open(page: Page, query: Query): Promise<void> {
    await openFixture(page, route(query));
}

async function positioned(page: Page): Promise<Box> {
    const popup = page.locator(POPUP);
    await expect(popup).toBeVisible();
    await expect(popup).not.toHaveClass(/e-popup-positioning/);
    return rectOf(page, POPUP);
}

function near(actual: number, expected: number, what: string): void {
    expect(Math.abs(actual - expected), `${what}: ${actual} vs ${expected}`).toBeLessThanOrEqual(PX_TOLERANCE);
}

async function resolved(page: Page): Promise<string | null> {
    return page.locator('#status').getAttribute('data-resolved');
}

async function clippingContentBox(page: Page): Promise<Box> {
    return page.locator('#clipper').evaluate((el) => {
        const r = el.getBoundingClientRect();
        return { x: r.left + el.clientLeft, y: r.top + el.clientTop, width: el.clientWidth, height: el.clientHeight };
    });
}

/** Spec.md §8.1 table, before collision. */
function expected(placement: string, a: Box, p: { w: number; h: number }, rtl = false): { x: number; y: number } {
    const side = ['Top', 'Bottom', 'Left', 'Right'].find((s) => placement.startsWith(s)) ?? 'Center';
    if (side === 'Center') {
        return { x: a.x + (a.width - p.w) / 2, y: a.y + (a.height - p.h) / 2 };
    }
    let align = placement.slice(side.length);
    if (rtl && (side === 'Top' || side === 'Bottom') && align) {
        align = align === 'Start' ? 'End' : 'Start';
    }
    if (side === 'Top' || side === 'Bottom') {
        const x = align === 'Start' ? a.x : align === 'End' ? a.x + a.width - p.w : a.x + (a.width - p.w) / 2;
        return { x, y: side === 'Top' ? a.y - p.h : a.y + a.height };
    }
    const y = align === 'Start' ? a.y : align === 'End' ? a.y + a.height - p.h : a.y + (a.height - p.h) / 2;
    return { x: side === 'Left' ? a.x - p.w : a.x + a.width, y };
}

async function assertPlacement(page: Page, placement: string, rtl = false): Promise<void> {
    await open(page, { placement, collision: 'None', dir: rtl ? 'rtl' : 'ltr' });
    const p = await positioned(page);
    const a = await rectOf(page, '#anchor');
    const e = expected(placement, a, { w: p.width, h: p.height }, rtl);
    near(p.x, e.x, `${placement} x`);
    near(p.y, e.y, `${placement} y`);
    expect(await resolved(page)).toBe(placement);
}

test.describe('Popup positioning', () => {
    // W-POPUP-001..005: each anchor kind at its documented target point.

    test('W-POPUP-001 element anchor: Auto opens BottomStart at the anchor edge', async ({ page }) => {
        await open(page, {});
        const p = await positioned(page);
        const a = await rectOf(page, '#anchor');
        near(p.x, a.x, 'x');
        near(p.y, a.y + a.height, 'y');
        expect(await resolved(page)).toBe('BottomStart');
        expect(await page.locator('#status').getAttribute('data-requested')).toBe('Auto');
    });

    test('W-POPUP-002 selector anchor resolves the single match', async ({ page }) => {
        await open(page, { anchor: 'selector', selector: '#anchor' });
        const p = await positioned(page);
        const a = await rectOf(page, '#anchor');
        near(p.x, a.x, 'x');
        near(p.y, a.y + a.height, 'y');
    });

    test('W-POPUP-003 client point anchor uses client-space CSS pixels', async ({ page }) => {
        await open(page, { anchor: 'point', px0: 200, py0: 150 });
        const p = await positioned(page);
        near(p.x, 200, 'x');
        near(p.y, 150, 'y');
    });

    test('W-POPUP-004 virtual rectangle anchor places below the rectangle', async ({ page }) => {
        await open(page, { anchor: 'rect', px0: 220, py0: 160, aw: 120, placement: 'Bottom', collision: 'None' });
        const p = await positioned(page);
        near(p.x, 220 + (120 - p.width) / 2, 'x');
        near(p.y, 160, 'y');
    });

    test('W-POPUP-005 viewport anchor centers in the viewport', async ({ page }) => {
        await open(page, { anchor: 'viewport' });
        const p = await positioned(page);
        near(p.x, (VIEWPORT.w - p.width) / 2, 'x');
        near(p.y, (VIEWPORT.h - p.height) / 2, 'y');
        expect(await resolved(page)).toBe('Center');
    });

    test('viewport center uses clipping ancestors when that boundary is selected', async ({ page }) => {
        await open(page, { anchor: 'viewport', clip: 1, boundary: 'ClippingAncestors', placement: 'Center', collision: 'None' });
        const p = await positioned(page);
        const c = await page.locator('#clipper').evaluate((el) => {
            const r = el.getBoundingClientRect();
            return { x: r.left, y: r.top, width: r.width, height: r.height };
        });
        near(p.x, c.x + (c.width - p.width) / 2, 'x');
        near(p.y, c.y + (c.height - p.height) / 2, 'y');
        expect(await resolved(page)).toBe('Center');
    });

    test('viewport Top placement remains at the viewport top with collision None', async ({ page }) => {
        await open(page, { anchor: 'viewport', placement: 'Top', collision: 'None' });
        const p = await positioned(page);
        near(p.x, (VIEWPORT.w - p.width) / 2, 'x');
        near(p.y, 0, 'y');
        expect(await resolved(page)).toBe('Top');
    });

    test('viewport Bottom placement remains at the viewport bottom with collision None', async ({ page }) => {
        await open(page, { anchor: 'viewport', placement: 'Bottom', collision: 'None' });
        const p = await positioned(page);
        near(p.x, (VIEWPORT.w - p.width) / 2, 'x');
        near(p.y, VIEWPORT.h - p.height, 'y');
        expect(await resolved(page)).toBe('Bottom');
    });

    test('viewport Left placement remains at the viewport left with collision None', async ({ page }) => {
        await open(page, { anchor: 'viewport', placement: 'Left', collision: 'None' });
        const p = await positioned(page);
        near(p.x, 0, 'x');
        near(p.y, (VIEWPORT.h - p.height) / 2, 'y');
        expect(await resolved(page)).toBe('Left');
    });

    test('viewport Right placement remains at the viewport right with collision None', async ({ page }) => {
        await open(page, { anchor: 'viewport', placement: 'Right', collision: 'None' });
        const p = await positioned(page);
        near(p.x, VIEWPORT.w - p.width, 'x');
        near(p.y, (VIEWPORT.h - p.height) / 2, 'y');
        expect(await resolved(page)).toBe('Right');
    });

    // W-POPUP-006..008: selector ambiguity in the browser.

    test('W-POPUP-006 a selector with more than one match keeps the popup closed', async ({ page }) => {
        await open(page, { anchor: 'selector', selector: '.dup', dup: 1 });
        await expect(page.locator(POPUP)).toHaveCount(0);
        expect(await resolved(page)).toBe('');
    });

    test('W-POPUP-007 an invalid selector keeps the popup closed without a page error', async ({ page }) => {
        const errors: string[] = [];
        page.on('pageerror', (e) => errors.push(e.message));
        await open(page, { anchor: 'selector', selector: '[[' });
        await expect(page.locator(POPUP)).toHaveCount(0);
        expect(errors).toEqual([]);
    });

    test('W-POPUP-008 id, attribute and :not() selectors are accepted', async ({ page }) => {
        await open(page, { anchor: 'selector', selector: 'button[id="anchor"]:not(.missing)' });
        const p = await positioned(page);
        const a = await rectOf(page, '#anchor');
        near(p.y, a.y + a.height, 'y');
    });

    // W-POPUP-009..011: responsive movement and anchor replacement.

    test('W-POPUP-009 a viewport resize refits the popup inside the boundary', async ({ page }) => {
        await open(page, { ax: 860 });
        await positioned(page);
        await page.setViewportSize({ width: 900, height: 768 });
        await expect.poll(async () => (await rectOf(page, POPUP)).x + (await rectOf(page, POPUP)).width).toBeLessThanOrEqual(900 + PX_TOLERANCE);
    });

    test('W-POPUP-010 page scroll moves the popup with its anchor', async ({ page }) => {
        await open(page, { tall: 1 });
        await positioned(page);
        await page.mouse.wheel(0, 120);
        await expect.poll(async () => {
            const a = await rectOf(page, '#anchor');
            return Math.abs((await rectOf(page, POPUP)).y - (a.y + a.height));
        }).toBeLessThanOrEqual(PX_TOLERANCE);
    });

    test('W-POPUP-011 replacing the anchor moves the popup to the new anchor', async ({ page }) => {
        await open(page, {});
        await positioned(page);
        await page.click('#swap-anchor');
        await expect.poll(async () => {
            const a = await rectOf(page, '#anchor-2');
            return Math.abs((await rectOf(page, POPUP)).x - a.x);
        }).toBeLessThanOrEqual(PX_TOLERANCE);
    });

    test('W-POPUP-012 a client point is not scaled by the device pixel ratio', async ({ browser }) => {
        const context = await browser.newContext({ deviceScaleFactor: 2 });
        const page = await context.newPage();
        await open(page, { anchor: 'point', px0: 300, py0: 200 });
        const p = await positioned(page);
        near(p.x, 300, 'x');
        near(p.y, 200, 'y');
        await context.close();
    });

    test('W-POPUP-013 a zero-size caret rectangle places the popup at the caret', async ({ page }) => {
        await open(page, { anchor: 'rect', px0: 250, py0: 180, aw: 0 });
        const p = await positioned(page);
        near(p.x, 250, 'x');
        near(p.y, 180, 'y');
    });

    // W-POPUP-014..026: the 13 explicit placements, collision None.

    test('W-POPUP-014 placement Top', async ({ page }) => { await assertPlacement(page, 'Top'); });
    test('W-POPUP-015 placement TopStart, mirrored in RTL', async ({ page }) => {
        await assertPlacement(page, 'TopStart');
        await assertPlacement(page, 'TopStart', true);
    });
    test('W-POPUP-016 placement TopEnd', async ({ page }) => { await assertPlacement(page, 'TopEnd'); });
    test('W-POPUP-017 placement Bottom', async ({ page }) => { await assertPlacement(page, 'Bottom'); });
    test('W-POPUP-018 placement BottomStart', async ({ page }) => { await assertPlacement(page, 'BottomStart'); });
    test('W-POPUP-019 placement BottomEnd, mirrored in RTL', async ({ page }) => {
        await assertPlacement(page, 'BottomEnd');
        await assertPlacement(page, 'BottomEnd', true);
    });
    test('W-POPUP-020 placement Left', async ({ page }) => { await assertPlacement(page, 'Left'); });
    test('W-POPUP-021 placement LeftStart, not mirrored in RTL', async ({ page }) => {
        await assertPlacement(page, 'LeftStart');
        await assertPlacement(page, 'LeftStart', true);
    });
    test('W-POPUP-022 placement LeftEnd', async ({ page }) => { await assertPlacement(page, 'LeftEnd'); });
    test('W-POPUP-023 placement Right', async ({ page }) => { await assertPlacement(page, 'Right'); });
    test('W-POPUP-024 placement RightStart', async ({ page }) => { await assertPlacement(page, 'RightStart'); });
    test('W-POPUP-025 placement RightEnd', async ({ page }) => { await assertPlacement(page, 'RightEnd'); });
    test('W-POPUP-026 placement Center centers over its anchor', async ({ page }) => { await assertPlacement(page, 'Center'); });

    // W-POPUP-027..034: collision mode x overflow axis against the viewport.
    // Vertical: anchor near the bottom edge, placement Bottom. Horizontal: anchor near the right edge, placement Right.

    const vertical = { ay: 640, placement: 'Bottom' };
    const horizontal = { ax: 880, placement: 'Right' };

    async function bottomOverflow(page: Page, collision: string): Promise<{ p: Box; a: Box }> {
        await open(page, { ...vertical, collision });
        return { p: await positioned(page), a: await rectOf(page, '#anchor') };
    }

    async function rightOverflow(page: Page, collision: string): Promise<{ p: Box; a: Box }> {
        await open(page, { ...horizontal, collision });
        return { p: await positioned(page), a: await rectOf(page, '#anchor') };
    }

    test('W-POPUP-027 viewport, vertical, None keeps the overflow', async ({ page }) => {
        const { p, a } = await bottomOverflow(page, 'None');
        near(p.y, a.y + a.height, 'y');
        expect(p.y + p.height).toBeGreaterThan(VIEWPORT.h);
    });

    test('W-POPUP-028 viewport, vertical, Flip moves to the top side', async ({ page }) => {
        const { p, a } = await bottomOverflow(page, 'Flip');
        near(p.y, a.y - p.height, 'y');
        expect(await resolved(page)).toBe('Top');
    });

    test('W-POPUP-251 positive Bottom distance composes with physical offsets', async ({ page }) => {
        await open(page, { placement: 'Bottom', collision: 'None', distance: 8, ox: -3, oy: 2 });
        const p = await positioned(page);
        const a = await rectOf(page, '#anchor');
        near(p.x, a.x + (a.width - p.width) / 2 - 3, 'x');
        near(p.y, a.y + a.height + 10, 'y');
    });

    test('W-POPUP-252 positive distance is preserved when Bottom flips to Top', async ({ page }) => {
        await open(page, { ay: 650, placement: 'Bottom', collision: 'FlipFit', distance: 8 });
        const p = await positioned(page);
        const a = await rectOf(page, '#anchor');
        near(p.y + p.height, a.y - 8, 'top-side gap');
        expect(await resolved(page)).toBe('Top');
    });

    test('W-POPUP-253 positive horizontal distance moves Right away from its anchor', async ({ page }) => {
        await open(page, { placement: 'Right', collision: 'None', distance: 6, ox: 2, oy: -4 });
        const p = await positioned(page);
        const a = await rectOf(page, '#anchor');
        near(p.x, a.x + a.width + 8, 'right-side gap and offset');
        near(p.y, a.y + (a.height - p.height) / 2 - 4, 'physical vertical offset');
    });

    test('W-POPUP-254 positive distance is preserved when Right flips to Left', async ({ page }) => {
        await open(page, { ax: 880, placement: 'Right', collision: 'FlipFit', distance: 6 });
        const p = await positioned(page);
        const a = await rectOf(page, '#anchor');
        near(p.x + p.width, a.x - 6, 'left-side gap');
        expect(await resolved(page)).toBe('Left');
    });

    test('W-POPUP-255 Center ignores placement-relative distance', async ({ page }) => {
        await open(page, { placement: 'Center', collision: 'None', distance: 18 });
        const p = await positioned(page);
        const a = await rectOf(page, '#anchor');
        near(p.x, a.x + (a.width - p.width) / 2, 'x');
        near(p.y, a.y + (a.height - p.height) / 2, 'y');
    });

    test('W-POPUP-256 negative Bottom distance moves toward the anchor', async ({ page }) => {
        await open(page, { placement: 'Bottom', collision: 'None', distance: -6 });
        const p = await positioned(page);
        const a = await rectOf(page, '#anchor');
        near(p.y, a.y + a.height - 6, 'y');
    });

    test('W-POPUP-029 viewport, vertical, Fit clamps inside the bottom edge', async ({ page }) => {
        const { p } = await bottomOverflow(page, 'Fit');
        near(p.y + p.height, VIEWPORT.h, 'bottom');
        expect(await resolved(page)).toBe('Bottom');
    });

    test('W-POPUP-030 viewport, vertical, FlipFit flips first', async ({ page }) => {
        const { p, a } = await bottomOverflow(page, 'FlipFit');
        near(p.y, a.y - p.height, 'y');
        expect(await resolved(page)).toBe('Top');
    });

    test('W-POPUP-031 viewport, horizontal, None keeps the overflow', async ({ page }) => {
        const { p, a } = await rightOverflow(page, 'None');
        near(p.x, a.x + a.width, 'x');
        expect(p.x + p.width).toBeGreaterThan(VIEWPORT.w);
    });

    test('W-POPUP-032 viewport, horizontal, Flip moves to the left side', async ({ page }) => {
        const { p, a } = await rightOverflow(page, 'Flip');
        near(p.x, a.x - p.width, 'x');
        expect(await resolved(page)).toBe('Left');
    });

    test('W-POPUP-033 viewport, horizontal, Fit clamps inside the right edge', async ({ page }) => {
        const { p } = await rightOverflow(page, 'Fit');
        near(p.x + p.width, VIEWPORT.w, 'right');
    });

    test('W-POPUP-034 viewport, horizontal, FlipFit flips first', async ({ page }) => {
        const { p, a } = await rightOverflow(page, 'FlipFit');
        near(p.x, a.x - p.width, 'x');
        expect(await resolved(page)).toBe('Left');
    });

    // W-POPUP-035..042: the same matrix inside a 300 x 200 clipping ancestor (boundary ClippingAncestors).

    async function clipped(page: Page, collision: string, axis: 'v' | 'h'): Promise<{ p: Box; a: Box; c: Box }> {
        const geometry = axis === 'v'
            ? { ax: 50, ay: 120, ah: 30, placement: 'Bottom' }
            : { ax: 160, ay: 20, aw: 60, placement: 'Right' };
        await open(page, { clip: 1, boundary: 'ClippingAncestors', collision, ...geometry });
        const p = await positioned(page);
        const a = await rectOf(page, '#anchor');
        const c = await clippingContentBox(page);
        return { p, a, c };
    }

    test('W-POPUP-035 clipping ancestor, vertical, None keeps the overflow', async ({ page }) => {
        const { p, a, c } = await clipped(page, 'None', 'v');
        near(p.y, a.y + a.height, 'y');
        expect(p.y + p.height).toBeGreaterThan(c.y + c.height);
    });

    test('W-POPUP-036 clipping ancestor, vertical, Flip moves to the top side', async ({ page }) => {
        const { p, a } = await clipped(page, 'Flip', 'v');
        near(p.y, a.y - p.height, 'y');
    });

    test('W-POPUP-037 clipping ancestor, vertical, Fit clamps inside the ancestor', async ({ page }) => {
        const { p, c } = await clipped(page, 'Fit', 'v');
        near(p.y + p.height, c.y + c.height, 'bottom');
    });

    test('W-POPUP-038 clipping ancestor, vertical, FlipFit flips first', async ({ page }) => {
        const { p, a } = await clipped(page, 'FlipFit', 'v');
        near(p.y, a.y - p.height, 'y');
    });

    test('W-POPUP-039 clipping ancestor, horizontal, None keeps the overflow', async ({ page }) => {
        const { p, a, c } = await clipped(page, 'None', 'h');
        near(p.x, a.x + a.width, 'x');
        expect(p.x + p.width).toBeGreaterThan(c.x + c.width);
    });

    test('W-POPUP-040 clipping ancestor, horizontal, Flip moves to the left side', async ({ page }) => {
        const { p, a } = await clipped(page, 'Flip', 'h');
        near(p.x, a.x - p.width, 'x');
    });

    test('W-POPUP-041 clipping ancestor, horizontal, Fit clamps inside the ancestor', async ({ page }) => {
        const { p, c } = await clipped(page, 'Fit', 'h');
        near(p.x + p.width, c.x + c.width, 'right');
    });

    test('W-POPUP-042 clipping ancestor, horizontal, FlipFit flips first', async ({ page }) => {
        const { p, a } = await clipped(page, 'FlipFit', 'h');
        near(p.x, a.x - p.width, 'x');
    });

    test('Flip changes placement without constraining popup size', async ({ page }) => {
        await open(page, {
            clip: 1,
            ax: 50,
            boundary: 'ClippingAncestors',
            collision: 'Flip',
            placement: 'Bottom',
            ay: 50,
            ph: 400,
        });
        const popup = page.locator(POPUP);
        const p = await positioned(page);
        expect(p.height).toBeGreaterThan(300);
        await expect(popup).toHaveCSS('max-height', 'none');
        await expect(popup).not.toHaveCSS('overflow', 'auto');
    });

    test('a reference clipped by its scroll ancestor is hidden until it becomes visible', async ({ page }) => {
        await open(page, {
            clip: 1,
            ax: 50,
            boundary: 'ClippingAncestors',
            collision: 'Fit',
            ay: 300,
        });
        const popup = page.locator(POPUP);
        await expect(popup).toHaveCount(1);
        await expect(popup).toBeHidden();

        await page.locator('#clipper').evaluate((element) => { (element as HTMLElement).scrollTop = 150; });
        await expect(popup).toBeVisible();
        const p = await rectOf(page, POPUP);
        const c = await clippingContentBox(page);
        expect(p.x).toBeGreaterThanOrEqual(c.x - PX_TOLERANCE);
        expect(p.y).toBeGreaterThanOrEqual(c.y - PX_TOLERANCE);
        expect(p.x + p.width).toBeLessThanOrEqual(c.x + c.width + PX_TOLERANCE);
        near(p.y + p.height, c.y + c.height, 'bottom after reference becomes visible');
        expect(await resolved(page)).toBe('BottomStart');
    });

    for (const collision of ['None', 'Flip', 'Fit', 'FlipFit']) {
        test(`${collision} hides and restores the popup when its clipping ancestor scrolls above the viewport`, async ({ page }) => {
            await open(page, {
                clip: 1,
                tall: 1,
                ax: 50,
                boundary: 'ClippingAncestors',
                collision,
                placement: 'Bottom',
                ay: 120,
            });
            const popup = page.locator(POPUP);
            await expect(popup).toHaveCount(1);
            await positioned(page);
            const initialHeight = await popup.evaluate((element) => getComputedStyle(element).height);

            await page.evaluate(() => window.scrollTo(0, 1000));
            await expect(popup).toBeHidden();
            await expect(popup).toHaveCount(1);
            expect(await popup.evaluate((element) => getComputedStyle(element).height)).toBe(initialHeight);

            await page.evaluate(() => window.scrollTo(0, 0));
            await expect(popup).toBeVisible();
            const p = await rectOf(page, POPUP);
            const a = await rectOf(page, '#anchor');
            switch (collision) {
                case 'None':
                    near(p.y, a.y + a.height, 'y after clipping ancestor returns');
                    break;
                case 'Flip':
                    expect(await resolved(page)).toBe('Top');
                    near(p.y + p.height, a.y, 'bottom after clipping ancestor returns');
                    break;
                case 'Fit': {
                    const c = await clippingContentBox(page);
                    expect(await resolved(page)).toBe('Bottom');
                    near(p.y + p.height, c.y + c.height, 'bottom after clipping ancestor returns');
                    break;
                }
                case 'FlipFit':
                    expect(await resolved(page)).toBe('Top');
                    near(p.y + p.height, a.y, 'bottom after clipping ancestor returns');
                    break;
            }
        });

        test(`${collision} keeps the popup mounted and hidden when its clipping ancestor is below the viewport`, async ({ page }) => {
            await open(page, {
                clip: 1,
                tall: 1,
                ax: 50,
                cy: 1200,
                boundary: 'ClippingAncestors',
                collision,
                placement: 'Bottom',
                ay: 120,
            });
            const popup = page.locator(POPUP);
            await expect(popup).toHaveCount(1);
            await expect(popup).toBeHidden();

            await page.evaluate(() => window.scrollTo(0, 1000));
            await expect(popup).toBeVisible();
            await page.evaluate(() => window.scrollTo(0, 0));
            await expect(popup).toBeHidden();
            await expect(popup).toHaveCount(1);
        });
    }

    test('W-POPUP-043 an oversize popup is constrained to the boundary and scrolls', async ({ page }) => {
        await open(page, { ph: 1200 });
        const p = await positioned(page);
        expect(p.height).toBeLessThanOrEqual(VIEWPORT.h + PX_TOLERANCE);
        near(p.y, 0, 'y');
        expect(await page.locator(POPUP).evaluate((el) => getComputedStyle(el).overflow)).toBe('auto');
    });

    test('T-029 Flip does not resize or add scrolling for an oversize popup', async ({ page }) => {
        await open(page, { placement: 'Bottom', collision: 'Flip', ph: 1200 });
        const p = await positioned(page);
        expect(p.height).toBeGreaterThan(VIEWPORT.h);
        expect(await page.locator(POPUP).evaluate((el) => getComputedStyle(el).overflow)).not.toBe('auto');
        expect(await page.locator(POPUP).evaluate((el) => getComputedStyle(el).maxHeight)).toBe('none');
    });

    test('T-029 ClippingAncestors hides fully clipped reference and restores it', async ({ page }) => {
        await open(page, { clip: 1, cx: 300, cy: 200, ax: 50, boundary: 'ClippingAncestors', placement: 'Bottom', collision: 'FlipFit', ay: 120, ah: 30 });
        await positioned(page);

        await page.locator('#clipper').evaluate((el) => {
            el.scrollTop = el.scrollHeight;
        });
        await expect(page.locator(POPUP)).toBeHidden();
        expect(await page.locator(POPUP).evaluate((el) => getComputedStyle(el).overflow)).not.toBe('auto');

        await page.locator('#clipper').evaluate((el) => {
            el.scrollTop = 0;
        });
        await positioned(page);
    });

    test('T-029 ClippingAncestors hides when the clipper is entirely below the viewport and restores after resize', async ({ page }) => {
        await open(page, { clip: 1, cx: 300, cy: 800, ax: 50, boundary: 'ClippingAncestors', placement: 'Bottom', collision: 'Fit', ay: 120, ah: 30 });
        await expect(page.locator(POPUP)).toBeHidden();

        await page.locator('#clipper').evaluate((el) => {
            el.style.top = '200px';
        });
        await page.evaluate(() => window.dispatchEvent(new Event('resize')));
        await positioned(page);
    });

    test('W-POPUP-044 equal room on both sides keeps the requested side, also after later passes', async ({ page }) => {
        await open(page, { anchor: 'point', px0: 300, py0: VIEWPORT.h / 2, ph: 500, placement: 'Bottom', collision: 'Flip' });
        const p = await positioned(page);
        near(p.y, VIEWPORT.h / 2, 'y');
        expect(await resolved(page)).toBe('Bottom');
        // Later passes with unchanged geometry start again from the requested side: no flip-flop.
        for (let i = 0; i < 3; i++) {
            await page.evaluate(() => window.dispatchEvent(new Event('resize')));
            await page.evaluate(() => new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r))));
        }
        near((await rectOf(page, POPUP)).y, VIEWPORT.h / 2, 'y after passes');
        expect(await resolved(page)).toBe('Bottom');
        expect(await page.locator('#status').getAttribute('data-changes')).toBe('1');
    });

    test('W-POPUP-045 a clipping, transformed ancestor clips an inline popup but not one in the document-body host', async ({ page }) => {
        // #clipper is overflow: hidden with a transform, so it is the containing block of a fixed inline popup.
        const hitsPopup = () => page.evaluate(() => {
            const r = document.querySelector('[data-testid="popup-root"]')!.getBoundingClientRect();
            const hit = document.elementFromPoint(r.left + r.width - 4, r.top + r.height - 4);
            return !!hit?.closest('[data-testid="popup-root"]');
        });

        await openFixture(page, '/popup/destinations?mode=Inline&clip=1&visible=1');
        await expect(page.locator(POPUP)).not.toHaveClass(/e-popup-positioning/);
        expect(await hitsPopup()).toBe(false);

        await openFixture(page, '/popup/destinations?mode=DocumentBody&clip=1&visible=1');
        await expect(page.locator(POPUP)).not.toHaveClass(/e-popup-positioning/);
        await expect(page.locator(`[data-testid="body-wrap"] ${POPUP}`)).toBeVisible();
        expect(await hitsPopup()).toBe(true);
        const p = await rectOf(page, POPUP);
        const a = await rectOf(page, '#anchor');
        near(p.x, a.x, 'x');
        near(p.y, a.y + a.height, 'y');
    });

    test('W-POPUP-046 scroll and resize keep the popup on its anchor without new PositionChanged', async ({ page }) => {
        await open(page, { tall: 1, ay: 200 });
        await positioned(page);
        await page.mouse.wheel(0, 80);
        await page.setViewportSize({ width: 1000, height: 700 });
        await expect.poll(async () => {
            const a = await rectOf(page, '#anchor');
            const p = await rectOf(page, POPUP);
            return Math.abs(p.y - (a.y + a.height)) + Math.abs(p.x - a.x);
        }).toBeLessThanOrEqual(2 * PX_TOLERANCE);
        expect(await page.locator('#status').getAttribute('data-changes')).toBe('1');
    });
});
