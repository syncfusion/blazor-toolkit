import { Page, expect, test } from '@playwright/test';
import { openFixture } from './popup.helpers';

// Show and hide motion in a real browser (Spec.md §10). popup.js runs the transition; these tests sample the
// surface during and after it.
const POP = '#pop';

async function log(page: Page): Promise<string> {
    return (await page.locator('#status').getAttribute('data-log')) ?? '';
}

async function motion(page: Page): Promise<string | null> {
    return page.locator(POP).getAttribute('data-e-popup-motion');
}

async function style(page: Page): Promise<{ opacity: number; transform: string; duration: string; easing: string }> {
    return page.locator(POP).evaluate((e) => {
        const s = getComputedStyle(e);
        return { opacity: Number(s.opacity), transform: s.transform, duration: s.transitionDuration, easing: s.transitionTimingFunction };
    });
}

/** Clicks and returns ms until the log contains `entry`. */
async function timeUntil(page: Page, selector: string, entry: string): Promise<number> {
    const start = Date.now();
    await page.click(selector);
    await expect.poll(() => log(page), { intervals: [10] }).toContain(entry);
    return Date.now() - start;
}

const FROM: Record<string, { id: string; opacity: number; transform: boolean }> = {
    Fade: { id: 'W-POPUP-085', opacity: 0, transform: false },
    Scale: { id: 'W-POPUP-086', opacity: 1, transform: true },
    FadeScale: { id: 'W-POPUP-087', opacity: 0, transform: true },
    SlideTop: { id: 'W-POPUP-088', opacity: 0, transform: true },
    SlideBottom: { id: 'W-POPUP-089', opacity: 0, transform: true },
    SlideLeft: { id: 'W-POPUP-090', opacity: 0, transform: true },
    SlideRight: { id: 'W-POPUP-091', opacity: 0, transform: true },
};

test.describe('Popup motion', () => {
    Object.keys(FROM).forEach((effect) => {
        test(`${FROM[effect].id} ${effect} moves on show and hide, then rests`, async ({ page }) => {
            await openFixture(page, `/popup/animation?show=${effect}&hide=${effect}&duration=600`);
            await page.click('#open');
            await expect.poll(() => motion(page), { intervals: [5] }).toBe(`${effect} show`);
            const during = await style(page);
            expect(during.duration).toBe('0.6s');
            expect(during.easing).toBe('ease-out');
            if (FROM[effect].opacity === 0) {
                expect(during.opacity).toBeLessThan(1);
            }
            if (FROM[effect].transform) {
                expect(during.transform).not.toBe('none');
            }
            expect(await log(page)).toBe('');

            await expect.poll(() => log(page)).toBe('Opened');
            const rest = await style(page);
            expect(rest.opacity).toBe(1);
            expect(rest.transform).toBe('none');
            expect(await motion(page)).toBeNull();
            // The pass that positions the surface runs in the show from-state; it must not measure the transform.
            const p = (await page.locator(POP).boundingBox())!;
            const a = (await page.locator('#anchor').boundingBox())!;
            expect(Math.abs(p.y - (a.y + a.height))).toBeLessThanOrEqual(1);
            expect(Math.abs(p.x - a.x)).toBeLessThanOrEqual(1);

            await page.click('#close');
            await expect.poll(() => motion(page), { intervals: [5] }).toBe(`${effect} hide`);
            await expect(page.locator(POP)).toBeVisible();
            expect((await style(page)).easing).toBe('ease-in');
            expect(await log(page)).toBe('Opened');
            await expect.poll(() => log(page)).toBe('Opened,Closed');
            await expect(page.locator(POP)).toHaveCount(0);
        });
    });

    test('W-POPUP-092 duration and delay hold Opened and Closed for their sum', async ({ page }) => {
        await openFixture(page, '/popup/animation?show=Fade&hide=Fade&duration=400&delay=200');
        expect(await timeUntil(page, '#open', 'Opened')).toBeGreaterThanOrEqual(600);
        expect(await timeUntil(page, '#close', 'Closed')).toBeGreaterThanOrEqual(600);
    });

    test('W-POPUP-093 show None with a hide effect: the show is instant, the hide moves', async ({ page }) => {
        await openFixture(page, '/popup/animation?hide=SlideBottom&duration=500');
        expect(await timeUntil(page, '#open', 'Opened')).toBeLessThan(450);
        expect(await motion(page)).toBeNull();
        await page.click('#close');
        await expect.poll(() => motion(page), { intervals: [5] }).toBe('SlideBottom hide');
        await expect.poll(() => log(page)).toBe('Opened,Closed');
    });

    test('W-POPUP-094 reduced motion: the show is instant and Opened still fires', async ({ page }) => {
        await page.emulateMedia({ reducedMotion: 'reduce' });
        await openFixture(page, '/popup/animation?show=FadeScale&hide=FadeScale&duration=2000');
        expect(await timeUntil(page, '#open', 'Opened')).toBeLessThan(1500);
        expect(await motion(page)).toBeNull();
        expect(await style(page)).toMatchObject({ opacity: 1, transform: 'none' });
    });

    test('W-POPUP-095 reduced motion: the hide is instant and Closed still fires after Opened', async ({ page }) => {
        await page.emulateMedia({ reducedMotion: 'reduce' });
        await openFixture(page, '/popup/animation?show=SlideTop&hide=SlideTop&duration=2000');
        await page.click('#open');
        await expect.poll(() => log(page)).toBe('Opened');
        expect(await timeUntil(page, '#close', 'Closed')).toBeLessThan(1500);
        expect(await log(page)).toBe('Opened,Closed');
    });

    test('W-POPUP-096 no transitionend: the hide still completes at its bound', async ({ page }) => {
        await openFixture(page, '/popup/animation?hide=Fade&duration=300');
        await page.click('#open');
        await expect.poll(() => log(page)).toBe('Opened');
        await page.locator(POP).evaluate((e) => e.style.setProperty('transition', 'none', 'important'));
        expect(await timeUntil(page, '#close', 'Closed')).toBeLessThan(2000);
        await expect(page.locator(POP)).toHaveCount(0);
    });

    test('W-POPUP-097 no transitionend: the show still completes at its bound', async ({ page }) => {
        await openFixture(page, '/popup/animation?show=Scale&duration=300&content=KeepMounted');
        await page.locator(POP).evaluate((e) => e.style.setProperty('transition', 'none', 'important'));
        expect(await timeUntil(page, '#open', 'Opened')).toBeLessThan(2000);
        expect(await motion(page)).toBeNull();
    });

    test('W-POPUP-098 a reopen during the hide shows the surface at rest, and a kept-mounted reopen is visible', async ({ page }) => {
        await openFixture(page, '/popup/animation?hide=Fade&duration=1500&content=KeepMounted');
        await page.click('#open');
        await expect.poll(() => log(page)).toBe('Opened');
        await page.click('#close');
        await expect.poll(() => motion(page), { intervals: [5] }).toBe('Fade hide');
        await page.click('#open');
        await page.waitForTimeout(1700);
        expect(await log(page)).not.toContain('Closed');
        await expect(page.locator(POP)).toBeVisible();
        expect(await style(page)).toMatchObject({ opacity: 1 });

        await page.click('#close');
        await expect.poll(() => log(page)).toContain('Closed');
        await expect(page.locator(POP)).toBeHidden();
        await page.click('#open');
        await expect(page.locator(POP)).toBeVisible();
        expect(await style(page)).toMatchObject({ opacity: 1 });
    });
});
