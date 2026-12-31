import { Page, expect, test } from '@playwright/test';
import { openFixture, rectOf } from './popup.helpers';

// Surface styling, size constraints, direction, Forced Colors and CSS isolation in a real browser (Spec.md §11–§12).
const POP = '#pop';

async function open(page: Page, query: string): Promise<void> {
    await openFixture(page, `/popup/theme?${query}`);
    await page.click('#open');
    await expect(page.locator(POP)).toBeVisible();
    await expect(page.locator(POP)).not.toHaveClass(/e-popup-positioning/);
}

async function css(page: Page, selector: string, ...props: string[]): Promise<Record<string, string>> {
    return page.locator(selector).first().evaluate((e, names) => {
        const s = getComputedStyle(e);
        return Object.fromEntries(names.map((n) => [n, s.getPropertyValue(n)]));
    }, props);
}

/** Resolves a theme token the way the page cascade sees it at `selector`. */
async function token(page: Page, selector: string, name: string, property = 'background-color'): Promise<string> {
    return page.locator(selector).first().evaluate((e, [n, p]) => {
        const probe = document.createElement('div');
        probe.style.setProperty(p, `var(${n})`);
        e.parentElement!.appendChild(probe);
        const value = getComputedStyle(probe).getPropertyValue(p);
        probe.remove();
        return value;
    }, [name, property]);
}

async function surface(page: Page): Promise<Record<string, string>> {
    return css(page, POP, 'background-color', 'color', 'border-top-style', 'border-top-width', 'border-top-color', 'box-shadow', 'font-family');
}

test.describe('Popup theme and layout', () => {
    test('W-POPUP-099 Intrinsic width follows the content', async ({ page }) => {
        await open(page, 'width=Intrinsic');
        expect((await rectOf(page, POP)).width).toBeLessThan((await rectOf(page, '#anchor')).width);
        expect(await surface(page)).toMatchObject({ 'border-top-style': 'solid', 'border-top-width': '1px' });
        expect((await surface(page))['box-shadow']).toMatch(/0px 4px 8px.*0px 0px 2px/);
        expect((await surface(page))['background-color']).toBe(await token(page, POP, '--color-sf-flyout-bg-color'));
    });

    test('W-POPUP-100 MatchAnchor width equals the anchor width', async ({ page }) => {
        await open(page, 'width=MatchAnchor');
        expect(Math.round((await rectOf(page, POP)).width)).toBe(Math.round((await rectOf(page, '#anchor')).width));
    });

    test('W-POPUP-101 AtLeastAnchor reaches the anchor width; an explicit Width wins over the mode', async ({ page }) => {
        await open(page, 'width=AtLeastAnchor');
        expect(Math.round((await rectOf(page, POP)).width)).toBe(240);
        await open(page, 'width=AtLeastAnchor&w=150px');
        expect(Math.round((await rectOf(page, POP)).width)).toBe(150);
    });

    test('W-POPUP-102 MinWidth and MaxHeight hold, and the constrained content scrolls', async ({ page }) => {
        await open(page, 'minw=300px&maxh=160px&long=1');
        const rect = await rectOf(page, POP);
        expect(rect.width).toBeGreaterThanOrEqual(300);
        expect(rect.height).toBeLessThanOrEqual(160.5);
        const scroll = await page.locator(`${POP} .e-popup-content`).evaluate((e) => ({ s: e.scrollHeight, c: e.clientHeight, o: getComputedStyle(e).overflowY }));
        expect(scroll.o).toBe('auto');
        expect(scroll.s).toBeGreaterThan(scroll.c);
        await expect(page.locator('#action')).toBeInViewport();
    });

    test('W-POPUP-103 long and mixed-direction content wraps inside the surface', async ({ page }) => {
        await open(page, 'long=1&maxh=300px');
        const pop = await rectOf(page, POP);
        expect(pop.x + pop.width).toBeLessThanOrEqual(1024);
        const overflow = await page.locator('#long').evaluate((e) => e.scrollWidth - e.clientWidth);
        expect(overflow).toBeLessThanOrEqual(0);
    });

    test('W-POPUP-104 at 320 CSS px the surface stays in the viewport and its action is reachable', async ({ page }) => {
        await openFixture(page, '/popup/theme?long=1&maxh=300px');
        await page.setViewportSize({ width: 320, height: 640 });
        await page.click('#open');
        await expect(page.locator(POP)).not.toHaveClass(/e-popup-positioning/);
        const pop = await rectOf(page, POP);
        expect(pop.x).toBeGreaterThanOrEqual(0);
        expect(pop.x + pop.width).toBeLessThanOrEqual(320);
        await page.locator('#action').focus();
        await expect(page.locator('#action')).toBeInViewport();
    });

    test('W-POPUP-105 at 200% zoom the surface stays in the viewport and its action is reachable', async ({ page }) => {
        await openFixture(page, '/popup/theme?long=1&maxh=300px');
        // A 1024 x 768 window at 200% zoom has a 512 x 384 CSS-pixel viewport.
        await page.setViewportSize({ width: 512, height: 384 });
        await page.click('#open');
        await expect(page.locator(POP)).not.toHaveClass(/e-popup-positioning/);
        const pop = await rectOf(page, POP);
        expect(pop.x + pop.width).toBeLessThanOrEqual(512);
        expect(pop.y + pop.height).toBeLessThanOrEqual(384);
        await page.locator('#action').focus();
        await expect(page.locator('#action')).toBeInViewport();
    });

    test('W-POPUP-106 in an RTL context BottomStart aligns the inline-start (right) edges', async ({ page }) => {
        await open(page, 'dir=rtl&w=120px');
        const pop = await rectOf(page, POP);
        const anchor = await rectOf(page, '#anchor');
        expect(Math.round(pop.x + pop.width)).toBe(Math.round(anchor.x + anchor.width));
        expect((await css(page, POP, 'direction')).direction).toBe('rtl');
    });

    test('W-POPUP-107 Forced Colors keeps a system-colour border and drops the decorative shadow', async ({ page }) => {
        await page.emulateMedia({ forcedColors: 'active' });
        await open(page, 'mode=DocumentBody');
        const s = await surface(page);
        expect(s['border-top-style']).toBe('solid');
        expect(parseFloat(s['border-top-width'])).toBeGreaterThanOrEqual(1);
        expect(s['box-shadow']).toBe('none');
        expect(s['border-top-color']).toBe(await token(page, POP, '--e-popup-probe-unused, CanvasText', 'color'));
    });

    test('W-POPUP-108 Forced Colors shows a focus indicator on a focused surface', async ({ page }) => {
        await page.emulateMedia({ forcedColors: 'active' });
        await open(page, 'focus=1');
        await page.locator(POP).evaluate((e) => (e as HTMLElement).focus({ focusVisible: true } as FocusOptions));
        const s = await css(page, POP, 'outline-style', 'outline-width');
        expect(s['outline-style']).not.toBe('none');
        expect(parseFloat(s['outline-width'])).toBeGreaterThanOrEqual(2);
    });

    test('W-POPUP-109 a body-host surface keeps the inline styling and follows the dark token scope', async ({ page }) => {
        await open(page, 'mode=Inline');
        const inline = await surface(page);
        await open(page, 'mode=DocumentBody');
        expect(await surface(page)).toEqual(inline);
        expect(await page.locator(POP).evaluate((e) => !!e.closest('[data-popup-host]'))).toBe(true);

        await page.evaluate(() => document.body.classList.add('e-dark-mode'));
        const dark = await surface(page);
        expect(dark['background-color']).toBe(await token(page, POP, '--color-sf-flyout-bg-color'));
        expect(dark['background-color']).not.toBe(inline['background-color']);
    });

    test('W-POPUP-110 a named-host surface keeps the inline styling', async ({ page }) => {
        await open(page, 'mode=Inline');
        const inline = await surface(page);
        await open(page, 'mode=Host');
        expect(await page.locator(POP).evaluate((e) => !!e.closest('#named-host-wrap'))).toBe(true);
        expect(await surface(page)).toEqual(inline);
    });

    test('W-POPUP-111 an outside element with the root class gets no Popup styling', async ({ page }) => {
        await open(page, '');
        const foreign = await css(page, '#foreign-root', 'position', 'border-top-style', 'box-shadow', 'background-color');
        expect(foreign).toEqual({ position: 'static', 'border-top-style': 'none', 'box-shadow': 'none', 'background-color': 'rgba(0, 0, 0, 0)' });
    });

    test('W-POPUP-112 an outside element with a slot class gets no Popup styling', async ({ page }) => {
        await open(page, 'maxh=100px&long=1');
        const foreign = await css(page, '#foreign-content', 'overflow-y', 'padding-top', 'padding-inline-start');
        expect(foreign).toEqual({ 'overflow-y': 'visible', 'padding-top': '0px', 'padding-inline-start': '0px' });
    });
});
