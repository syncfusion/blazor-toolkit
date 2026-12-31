import { Page, expect, test } from '@playwright/test';
import { openFixture } from './popup.helpers';

// Dismissal, backdrop, nesting and the shared layer coordinator in a real browser (Spec.md §9, §9.1).
const PARENT = '#parent';
const CHILD = '#child';

async function open(page: Page, query: Record<string, number> = {}): Promise<void> {
    const parts = Object.entries(query).map(([k, v]) => `${k}=${v}`);
    await openFixture(page, `/popup/layering?${parts.join('&')}`);
}

async function log(page: Page): Promise<string> {
    return (await page.locator('#status').getAttribute('data-log')) ?? '';
}

/** Presses a fixture control without a pointer event, which would itself be an outside press. */
async function press(page: Page, selector: string): Promise<void> {
    await page.locator(selector).evaluate((e) => (e as HTMLElement).click());
}

async function openParent(page: Page): Promise<void> {
    await page.locator('#open').focus();
    await press(page, '#open');
    await expect(page.locator(PARENT)).toBeVisible();
    await expect(page.locator(PARENT)).not.toHaveClass(/e-popup-positioning/);
    await press(page, '#clear');
    await expect.poll(() => log(page)).toBe('');
}

async function zIndexOf(page: Page, selector: string): Promise<number> {
    return page.locator(selector).first().evaluate((e) => Number(getComputedStyle(e).zIndex));
}

/** Waits long enough for a dismissal round trip that should not happen. */
async function settle(page: Page): Promise<void> {
    await page.waitForTimeout(300);
}

test.describe('Popup layering and dismissal', () => {
    test('W-POPUP-139 Automatic non-modal focus falls back to the first descendant and close restores the invoker', async ({ page }) => {
        await open(page, { escape: 1 });
        await openParent(page);
        await expect(page.locator('#inside')).toBeFocused();
        await page.keyboard.press('Escape');
        await expect(page.locator(PARENT)).toHaveCount(0);
        await expect(page.locator('#open')).toBeFocused();
    });

    test('W-POPUP-136 None preserves current focus even when a valid initial target is configured', async ({ page }) => {
        await open(page, { focus: 'none' });
        await openParent(page);
        await page.locator('#inside').click();
        await expect(page.locator('#child')).toBeVisible();
        await expect(page.locator('#inside')).toBeFocused();
        await expect(page.locator('#child-inside')).not.toBeFocused();
    });

    for (const [id, target] of [['W-POPUP-137', 'external'], ['W-POPUP-138', 'disconnected']] as const) {
        test(`${id} Automatic ignores a ${target} target and focuses the first descendant`, async ({ page }) => {
            await open(page, { target });
            await openParent(page);
            await expect(page.locator('#inside')).toBeFocused();
            if (target === 'external') {
                await expect(page.locator('#external-focus')).not.toBeFocused();
            }
        });
    }

    test('W-POPUP-134 ShowBackdrop contains forward and reverse Tab in the active modal scope', async ({ page }) => {
        await open(page, { escape: 1, backdrop: 1 });
        await openParent(page);
        await expect(page.locator(PARENT)).toHaveAttribute('aria-modal', 'true');
        await expect(page.locator('#inside')).toBeFocused();
        await page.keyboard.press('Tab');
        await expect(page.locator('#inside')).toBeFocused();
        await page.keyboard.press('Shift+Tab');
        await expect(page.locator('#inside')).toBeFocused();
        await expect(page.locator('#controls')).toHaveAttribute('inert');
    });

    test('W-POPUP-135 nested close preserves the parent scope and restores to the child invoker', async ({ page }) => {
        await open(page, { escape: 1, backdrop: 1, childescape: 1 });
        await openParent(page);
        await expect(page.locator(PARENT)).toHaveAttribute('role', 'dialog');
        await expect(page.locator(PARENT)).toHaveAttribute('aria-label', 'Parent popup');
        await expect(page.locator('#controls')).toHaveAttribute('inert');
        await page.click('#inside');
        await expect(page.locator(CHILD)).toBeVisible();
        await expect(page.locator(CHILD)).toHaveAttribute('role', 'dialog');
        await expect(page.locator(CHILD)).toHaveAttribute('aria-label', 'Child popup');
        await expect(page.locator(PARENT)).toHaveAttribute('aria-modal', 'true');
        await expect(page.locator('#child-inside')).toBeFocused();
        await page.keyboard.press('Tab');
        await expect(page.locator('#inside')).toBeFocused();
        await page.keyboard.press('Shift+Tab');
        await expect(page.locator('#child-inside')).toBeFocused();
        await page.keyboard.press('Escape');
        await expect(page.locator(CHILD)).toHaveCount(0);
        await expect(page.locator(PARENT)).toBeVisible();
        await expect(page.locator('#inside')).toBeFocused();
        await page.keyboard.press('Escape');
        await expect(page.locator(PARENT)).toHaveCount(0);
        await expect(page.locator('#open')).toBeFocused();
    });

    for (const [id, escape, outside] of [['W-POPUP-065', 0, 0], ['W-POPUP-066', 1, 0], ['W-POPUP-067', 0, 1], ['W-POPUP-068', 1, 1]] as const) {
        test(`${id} Escape ${escape ? 'on' : 'off'}, outside ${outside ? 'on' : 'off'}`, async ({ page }) => {
            await open(page, { escape, outside });
            await openParent(page);
            await page.keyboard.press('Escape');
            if (escape) {
                await expect(page.locator(PARENT)).toHaveCount(0);
                await expect.poll(() => log(page)).toBe('parent:Closing:Escape,parent:Closed:Escape');
                await openParent(page);
            } else {
                await settle(page);
                await expect(page.locator(PARENT)).toBeVisible();
            }
            await page.mouse.click(930, 680);
            if (outside) {
                await expect(page.locator(PARENT)).toHaveCount(0);
                await expect.poll(() => log(page)).toBe('parent:Closing:OutsideClick,parent:Closed:OutsideClick');
            } else {
                await settle(page);
                await expect(page.locator(PARENT)).toBeVisible();
                expect(await log(page)).toBe('');
            }
        });
    }

    test('W-POPUP-069 a backdrop press closes with BackdropClick when outside dismissal is on', async ({ page }) => {
        await open(page, { backdrop: 1, outside: 1 });
        await openParent(page);
        const backdrop = page.locator('[data-testid="popup-backdrop"]');
        await expect(backdrop).toBeVisible();
        await expect.poll(() => zIndexOf(page, '[data-testid="popup-backdrop"]')).toBe((await zIndexOf(page, PARENT)) - 1);
        await page.mouse.click(930, 680);
        await expect.poll(() => log(page)).toBe('parent:Closing:BackdropClick,parent:Closed:BackdropClick');
        await expect(backdrop).toHaveCount(0);
    });

    test('W-POPUP-070 with outside dismissal off the backdrop stays modal and closes nothing', async ({ page }) => {
        await open(page, { backdrop: 1 });
        await openParent(page);
        await page.mouse.click(930, 680);
        await settle(page);
        await expect(page.locator('[data-testid="popup-backdrop"]')).toBeVisible();
        await expect(page.locator(PARENT)).toBeVisible();
        expect(await page.locator('[data-testid="popup-backdrop"]').getAttribute('role')).toBeNull();
        await expect(page.locator(PARENT)).toHaveAttribute('aria-modal', 'true');
    });

    test('W-POPUP-071 presses on the anchor and the surface count as inside', async ({ page }) => {
        await open(page, { outside: 1 });
        await openParent(page);
        await page.click('#anchor');
        await page.locator(PARENT).click({ position: { x: 240, y: 5 } });
        await settle(page);
        await expect(page.locator(PARENT)).toBeVisible();
        expect(await log(page)).toBe('');
    });

    test('W-POPUP-072 a press inside the child closes neither the child nor the parent', async ({ page }) => {
        await open(page, { outside: 1 });
        await openParent(page);
        await page.click('#inside');
        await expect(page.locator(CHILD)).toBeVisible();
        await page.click('#child-inside');
        await settle(page);
        await expect(page.locator(CHILD)).toBeVisible();
        await expect(page.locator(PARENT)).toBeVisible();
        expect(await zIndexOf(page, CHILD)).toBeGreaterThan(await zIndexOf(page, PARENT));
    });

    test('W-POPUP-073 Escape closes only the child; the parent stays open', async ({ page }) => {
        await open(page, { escape: 1 });
        await openParent(page);
        await page.click('#inside');
        await expect(page.locator(CHILD)).toBeVisible();
        await page.keyboard.press('Escape');
        await expect(page.locator(CHILD)).toHaveCount(0);
        await settle(page);
        await expect(page.locator(PARENT)).toBeVisible();
        expect(await log(page)).toBe('child:Closing:Escape,child:Closed:Escape');
    });

    test('W-POPUP-074 closing the parent closes the child first with ParentClosed and leaves no surface', async ({ page }) => {
        await open(page, { escape: 1 });
        await openParent(page);
        await page.click('#inside');
        await expect(page.locator(CHILD)).toBeVisible();
        await press(page, '#clear');
        await press(page, '#toggle');
        await expect(page.locator(PARENT)).toHaveCount(0);
        await expect(page.locator(CHILD)).toHaveCount(0);
        await expect.poll(() => log(page)).toBe('parent:Closing:Programmatic,child:Closed:ParentClosed,parent:Closed:Programmatic');
    });

    test('W-POPUP-075 SfPopup opens above an open Dialog, Tooltip and DatePicker with ZIndex 2000, one level per open', async ({ page }) => {
        await openFixture(page, '/popup/stack-mixed');
        await expect(page.locator('#dlg')).toBeVisible();
        await page.click('#tip-target');
        await expect(page.locator('.e-tooltip-wrap')).toBeVisible();
        // Controls are pressed without pointer events, which the tooltip and picker would treat as outside presses.
        await press(page, '#open-date');
        await expect(page.locator('#dp_popup')).toBeVisible();
        expect(await zIndexOf(page, '#dp_popup')).toBe(2000);

        await press(page, '#open-first');
        await expect(page.locator('#first')).not.toHaveClass(/e-popup-positioning/);
        const first = await zIndexOf(page, '#first');
        for (const below of ['#dlg', '.e-tooltip-wrap', '#dp_popup']) {
            expect(first, below).toBeGreaterThan(await zIndexOf(page, below));
        }

        await press(page, '#open-first');
        await page.waitForTimeout(200);
        expect(await zIndexOf(page, '#first')).toBe(first);

        await press(page, '#open-second');
        await expect(page.locator('#second')).not.toHaveClass(/e-popup-positioning/);
        const second = await zIndexOf(page, '#second');
        expect(second).toBeGreaterThan(first);
        await press(page, '#close-first');
        await expect(page.locator('#first')).toHaveCount(0);
        expect(await zIndexOf(page, '#second')).toBe(second);
    });

    test('W-POPUP-076 a top entry with Escape off blocks Escape for the popups below it', async ({ page }) => {
        await open(page, { escape: 1, childescape: 0 });
        await openParent(page);
        await page.click('#inside');
        await expect(page.locator(CHILD)).toBeVisible();
        await page.keyboard.press('Escape');
        await settle(page);
        await expect(page.locator(CHILD)).toBeVisible();
        await expect(page.locator(PARENT)).toBeVisible();
        expect(await log(page)).toBe('');
    });

    test('W-POPUP-077 a cancelled Escape close keeps the popup open', async ({ page }) => {
        await open(page, { escape: 1, cancel: 1 });
        await openParent(page);
        await page.keyboard.press('Escape');
        await expect.poll(() => log(page)).toBe('parent:Closing:Escape');
        await settle(page);
        await expect(page.locator(PARENT)).toBeVisible();
    });

    test('W-POPUP-078 a cancelled outside close keeps the popup open and still dismissible', async ({ page }) => {
        await open(page, { outside: 1, cancel: 1 });
        await openParent(page);
        await page.mouse.click(930, 680);
        await expect.poll(() => log(page)).toBe('parent:Closing:OutsideClick');
        await page.mouse.click(930, 680);
        await expect.poll(() => log(page)).toBe('parent:Closing:OutsideClick,parent:Closing:OutsideClick');
        await expect(page.locator(PARENT)).toBeVisible();
    });

    test('W-POPUP-079 bound: Escape asks the parent, which applies it', async ({ page }) => {
        await open(page, { escape: 1, bound: 1 });
        await openParent(page);
        await page.keyboard.press('Escape');
        await expect(page.locator(PARENT)).toHaveCount(0);
        await expect.poll(() => log(page)).toBe('parent:Closing:Escape,parent:VisibleChanged:False,parent:Closed:Escape');
    });

    test('W-POPUP-080 bound: a parent that ignores the request keeps the popup open with no Closed', async ({ page }) => {
        await open(page, { escape: 1, bound: 1, apply: 0 });
        await press(page, '#open');
        await settle(page);
        await expect(page.locator(PARENT)).toHaveCount(0);
        expect(await log(page)).toBe('parent:VisibleChanged:True');
    });

    for (const [id, reason, ui, method] of [
        ['W-POPUP-081', 'Escape', async (p: Page) => p.keyboard.press('Escape'), '#hide-escape'],
        ['W-POPUP-082', 'OutsideClick', async (p: Page) => p.mouse.click(930, 680), '#hide-outside'],
        ['W-POPUP-083', 'BackdropClick', async (p: Page) => p.mouse.click(930, 680), '#hide-backdrop'],
        ['W-POPUP-084', 'Programmatic', async (p: Page) => press(p, '#toggle'), '#toggle'],
    ] as const) {
        test(`${id} ${reason}: the UI close and the method close raise the same events`, async ({ page }) => {
            await open(page, { escape: 1, outside: 1, backdrop: reason === 'BackdropClick' ? 1 : 0 });
            await openParent(page);
            await ui(page);
            await expect(page.locator(PARENT)).toHaveCount(0);
            await expect.poll(() => log(page)).toContain('Closed');
            const fromUi = await log(page);

            await openParent(page);
            await press(page, method);
            await expect(page.locator(PARENT)).toHaveCount(0);
            await expect.poll(() => log(page)).toContain('Closed');
            expect(await log(page)).toBe(fromUi);
            expect(fromUi).toBe(`parent:Closing:${reason},parent:Closed:${reason}`);
        });
    }

    test('W-POPUP-085 the default ZIndex keeps the current levels: surface 1001, backdrop 1000', async ({ page }) => {
        await open(page, { backdrop: 1 });
        await openParent(page);
        expect(await zIndexOf(page, PARENT)).toBe(1001);
        await expect.poll(() => zIndexOf(page, '[data-testid="popup-backdrop"]')).toBe(1000);
    });

    test('W-POPUP-086 ZIndex 2000 gives the surface at least 2000 and the backdrop one level below it', async ({ page }) => {
        await open(page, { backdrop: 1, zindex: 2000 });
        await openParent(page);
        const surface = await zIndexOf(page, PARENT);
        expect(surface).toBeGreaterThanOrEqual(2000);
        await expect.poll(() => zIndexOf(page, '[data-testid="popup-backdrop"]')).toBe(surface - 1);
    });

    test('W-POPUP-087 a popup opened later with the default ZIndex stays above an earlier one requesting 2000', async ({ page }) => {
        await open(page, { zindex: 2000 });
        await openParent(page);
        const parent = await zIndexOf(page, PARENT);
        expect(parent).toBeGreaterThanOrEqual(2000);
        await press(page, '#open-sibling');
        await expect(page.locator('#sibling')).toBeVisible();
        await expect(page.locator('#sibling')).not.toHaveClass(/e-popup-positioning/);
        expect(await zIndexOf(page, '#sibling')).toBeGreaterThan(parent);
    });

    test('W-POPUP-088 a nested popup stays above a parent that requests ZIndex 2000', async ({ page }) => {
        await open(page, { zindex: 2000 });
        await openParent(page);
        await press(page, '#inside');
        await expect(page.locator(CHILD)).toBeVisible();
        await expect(page.locator(CHILD)).not.toHaveClass(/e-popup-positioning/);
        expect(await zIndexOf(page, CHILD)).toBeGreaterThan(await zIndexOf(page, PARENT));
    });

    test('W-POPUP-089 a ZIndex raised while open takes effect at once, with no close, reopen or lifecycle event', async ({ page }) => {
        await open(page);
        await openParent(page);
        expect(await zIndexOf(page, PARENT)).toBe(1001);
        await press(page, '#raise-z');
        await expect.poll(() => zIndexOf(page, PARENT)).toBeGreaterThanOrEqual(2000);
        await expect(page.locator(PARENT)).toBeVisible();
        expect(await log(page)).toBe('');
    });

    test('W-POPUP-090 after its parent is raised live, an open child stays above the parent', async ({ page }) => {
        await open(page);
        await openParent(page);
        await press(page, '#inside');
        await expect(page.locator(CHILD)).toBeVisible();
        await press(page, '#raise-z');
        await expect.poll(() => zIndexOf(page, PARENT)).toBeGreaterThanOrEqual(2000);
        await expect.poll(async () => (await zIndexOf(page, CHILD)) > (await zIndexOf(page, PARENT))).toBe(true);
    });

    test('W-POPUP-091 reopening with a custom ZIndex reassigns levels without growth', async ({ page }) => {
        await open(page, { zindex: 2000 });
        const levels: number[] = [];
        for (let i = 0; i < 3; i++) {
            await openParent(page);
            levels.push(await zIndexOf(page, PARENT));
            await press(page, '#toggle');
            await expect(page.locator(PARENT)).toHaveCount(0);
        }
        expect(levels[0]).toBeGreaterThanOrEqual(2000);
        expect(levels).toEqual([levels[0], levels[0], levels[0]]);
    });

    test('W-POPUP-092 inside a transformed ancestor the surface and backdrop share the ancestor and keep the requested minimum', async ({ page }) => {
        await open(page, { backdrop: 1, zindex: 2000, transformed: 1 });
        await openParent(page);
        expect(await page.locator('#xform').evaluate((e) => getComputedStyle(e).transform)).not.toBe('none');
        await expect(page.locator('#xform #parent')).toHaveCount(1);
        await expect(page.locator('#xform [data-testid="popup-backdrop"]')).toHaveCount(1);
        const surface = await zIndexOf(page, PARENT);
        expect(surface).toBeGreaterThanOrEqual(2000);
        await expect.poll(() => zIndexOf(page, '[data-testid="popup-backdrop"]')).toBe(surface - 1);
    });
});
