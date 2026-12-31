import { expect, test } from '@playwright/test';
import { liveListeners, openFixture, trackListeners } from './popup.helpers';

// Input safety, listener lifetime and content wrapping in a real browser (Spec.md §16–§17, PU-SEC-010/030/050,
// PU-LOC-030).
const ROOT = '[data-testid="popup-root"]';

test.describe('Popup security and content', () => {
    for (const [id, selector] of [
        ['W-POPUP-236', '#anchor, <img src=x onerror="window.__pwned=1">'],
        ['W-POPUP-237', '");window.__pwned=1;//'],
    ] as const) {
        test(`${id} a script-like selector is not evaluated and the popup stays closed`, async ({ page }) => {
            const errors: string[] = [];
            page.on('pageerror', (e) => errors.push(e.message));
            await openFixture(page, `/popup/positioning?anchor=selector&selector=${encodeURIComponent(selector)}`);
            await page.waitForTimeout(300);
            expect(await page.evaluate(() => (window as unknown as { __pwned?: number }).__pwned)).toBeUndefined();
            await expect(page.locator('img')).toHaveCount(0);
            await expect(page.locator(ROOT)).toHaveCount(0);
            expect(errors).toEqual([]);
        });
    }

    test('W-POPUP-238 a rejected CSS length adds no declaration to the computed style', async ({ page }) => {
        await openFixture(page, `/popup/positioning?w=${encodeURIComponent('10px; position: static; color: red')}&h=auto`);
        const root = page.locator(ROOT);
        await expect(root).toBeVisible();
        const style = await root.getAttribute('style');
        expect(style ?? '').not.toContain('width');
        expect(style ?? '').not.toContain('red');
        const computed = await root.evaluate((e) => ({ position: getComputedStyle(e).position, color: getComputedStyle(e).color }));
        expect(computed.position).not.toBe('static');
        expect(computed.color).not.toBe('rgb(255, 0, 0)');
    });

    test('W-POPUP-239 no document or window listener remains after close', async ({ page }) => {
        await trackListeners(page);
        await openFixture(page, '/popup/destinations?mode=Inline&escape=1');
        const before = await liveListeners(page);
        await page.click('#open');
        await expect(page.locator(ROOT)).toHaveCount(1);
        expect(await liveListeners(page)).toBeGreaterThanOrEqual(before);
        await page.click('#close');
        await expect(page.locator(ROOT)).toHaveCount(0);
        await expect.poll(() => liveListeners(page)).toBe(before);
    });

    test('W-POPUP-240 no document or window listener remains after the popup is disposed while open', async ({ page }) => {
        await trackListeners(page);
        await openFixture(page, '/popup/destinations?mode=DocumentBody');
        const before = await liveListeners(page);
        await page.click('#open');
        await expect(page.locator(ROOT)).toHaveCount(1);
        await page.click('#remove-popup');
        await expect(page.locator(ROOT)).toHaveCount(0);
        await expect.poll(() => liveListeners(page)).toBe(before);
    });

    test('W-POPUP-241 long translated and bidirectional content wraps without clipping', async ({ page }) => {
        const text = 'Die Einstellungen wurden erfolgreich gespeichert und werden beim nächsten Start übernommen. '
            + 'تم حفظ الإعدادات بنجاح وسيتم تطبيقها عند التشغيل التالي. Donaudampfschifffahrtsgesellschaftskapitänsmütze';
        await openFixture(page, `/popup/positioning?w=200px&h=auto&text=${encodeURIComponent(text)}`);
        const root = page.locator(ROOT);
        await expect(root).toBeVisible();
        const m = await root.evaluate((e) => ({ sw: e.scrollWidth, cw: e.clientWidth, sh: e.scrollHeight, ch: e.clientHeight }));
        expect(m.sw).toBeLessThanOrEqual(m.cw);
        expect(m.sh).toBeLessThanOrEqual(m.ch);
        const lines = await page.locator('#popup-text').evaluate((e) => e.getClientRects().length);
        expect(lines).toBeGreaterThan(1);
        const box = await root.boundingBox();
        const vp = page.viewportSize();
        expect(box && vp && box.x >= 0 && box.x + box.width <= vp.width).toBe(true);
    });
});
