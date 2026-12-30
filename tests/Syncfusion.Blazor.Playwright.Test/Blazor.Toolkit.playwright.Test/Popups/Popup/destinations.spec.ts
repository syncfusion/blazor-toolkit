import { Page, expect, test } from '@playwright/test';
import { BASE_URL, openFixture } from './popup.helpers';

// DOM destination and content lifetime in a real browser (Spec.md §5; TEST-MATRIX "Destination and lifetime combinations").
const ROOT = '[data-testid="popup-root"]';
const WRAP: Record<string, string> = { Inline: 'inline-parent', DocumentBody: 'body-wrap', Host: 'local-wrap' };

async function open(page: Page, query: Record<string, string | number>): Promise<void> {
    const parts = Object.entries(query).map(([k, v]) => `${k}=${encodeURIComponent(String(v))}`);
    await openFixture(page, `/popup/destinations?${parts.join('&')}`);
}

async function log(page: Page): Promise<string> {
    return (await page.locator('#status').getAttribute('data-log')) ?? '';
}

function rootIn(page: Page, wrapper: string) {
    return page.locator(`[data-testid="${wrapper}"] ${ROOT}`);
}

async function clickOpen(page: Page, opens: number): Promise<void> {
    await page.click('#open');
    await expect.poll(async () => (await log(page)).split(',').filter((e) => e === 'Opened').length).toBe(opens);
}

async function clickClose(page: Page, closes: number): Promise<void> {
    await page.click('#close');
    await expect.poll(async () => (await log(page)).split(',').filter((e) => e.startsWith('Closed')).length).toBe(closes);
}

/** One combination: before the first open, open, closed, reopened, at the selected destination only. */
async function combination(page: Page, mode: string, content: string): Promise<void> {
    await open(page, { mode, content });
    const here = rootIn(page, WRAP[mode]);
    if (content === 'KeepMounted') {
        await expect(here).toHaveCount(1);
        await expect(here).toBeHidden();
    } else {
        await expect(page.locator(ROOT)).toHaveCount(0);
    }

    await clickOpen(page, 1);
    await expect(page.locator(ROOT)).toHaveCount(1);
    await expect(here).toBeVisible();
    await page.fill('#child-input', 'kept');

    await clickClose(page, 1);
    if (content === 'DestroyOnClose') {
        await expect(page.locator(ROOT)).toHaveCount(0);
    } else {
        await expect(here).toHaveCount(1);
        await expect(here).toBeHidden();
        await expect(here).toHaveAttribute('inert', /.*/);
    }

    await clickOpen(page, 2);
    await expect(here).toBeVisible();
    await expect(page.locator('#child-input')).toHaveValue(content === 'DestroyOnClose' ? '' : 'kept');
}

test.describe('Popup destinations', () => {
    const cases: [string, string, string][] = [
        ['W-POPUP-047', 'Inline', 'DestroyOnClose'],
        ['W-POPUP-048', 'Inline', 'KeepMounted'],
        ['W-POPUP-049', 'Inline', 'Lazy'],
        ['W-POPUP-050', 'DocumentBody', 'DestroyOnClose'],
        ['W-POPUP-051', 'DocumentBody', 'KeepMounted'],
        ['W-POPUP-052', 'DocumentBody', 'Lazy'],
        ['W-POPUP-053', 'Host', 'DestroyOnClose'],
        ['W-POPUP-054', 'Host', 'KeepMounted'],
        ['W-POPUP-055', 'Host', 'Lazy'],
    ];
    for (const [id, mode, content] of cases) {
        test(`${id} ${mode} x ${content}`, async ({ page }) => {
            await combination(page, mode, content);
        });
    }

    test('W-POPUP-056 the body host renders the surface; Static SSR without it renders inline', async ({ page }) => {
        await open(page, { mode: 'DocumentBody', visible: 1 });
        await expect(rootIn(page, 'body-wrap')).toBeVisible();
        await expect(rootIn(page, 'inline-parent')).toHaveCount(0);

        await page.goto(`${BASE_URL}/popup/static?mode=DocumentBody`);
        await expect(rootIn(page, 'inline-parent')).toBeVisible();
        await expect(rootIn(page, 'inline-parent')).toHaveClass(/e-popup-static/);
        await page.goto(`${BASE_URL}/popup/static?mode=DocumentBody&bodyhost=1`);
        await expect(rootIn(page, 'body-wrap')).toBeVisible();
        await expect(page.locator(ROOT)).toHaveCount(1);
    });

    test('W-POPUP-057 a named host contains the surface and keeps the popup style scope', async ({ page }) => {
        await open(page, { mode: 'Host' });
        const wrapStyle = await page.locator('[data-testid="local-wrap"]').evaluate((e) => getComputedStyle(e).cssText || getComputedStyle(e).position);
        await clickOpen(page, 1);
        await expect(rootIn(page, 'local-wrap')).toBeVisible();
        await expect(rootIn(page, 'inline-parent')).toHaveCount(0);
        // The surface is authored in SfPopup.razor, so it carries the popup's CSS-isolation scope wherever it renders.
        const scoped = await page.locator(ROOT).evaluate((e) => e.getAttributeNames().some((n) => /^b-[a-z0-9]+$/.test(n)));
        expect(scoped).toBe(true);
        await expect(page.locator(ROOT)).toHaveCSS('position', 'fixed');
        expect(await page.locator('[data-testid="local-wrap"]').evaluate((e) => getComputedStyle(e).cssText || getComputedStyle(e).position)).toBe(wrapStyle);
    });

    test('W-POPUP-058 a missing or duplicate host keeps the popup closed', async ({ page }) => {
        await open(page, { mode: 'Host', host: 'missing' });
        await page.click('#open');
        await page.waitForTimeout(300);
        await expect(page.locator(ROOT)).toHaveCount(0);
        expect(await log(page)).not.toContain('Opened');

        await open(page, { mode: 'Host', dup: 1 });
        await page.click('#open');
        await page.waitForTimeout(300);
        await expect(page.locator(ROOT)).toHaveCount(0);
        expect(await log(page)).not.toContain('Opened');
    });

    for (const [id, content] of [['W-POPUP-059', 'KeepMounted'], ['W-POPUP-060', 'Lazy']]) {
        test(`${id} ${content} retains child state across close and reopen in a host`, async ({ page }) => {
            await open(page, { mode: 'Host', content });
            await clickOpen(page, 1);
            await page.fill('#child-input', 'draft');
            await page.click('#child-bump');
            await expect(page.locator('#child-clicks')).toHaveText('1');
            await clickClose(page, 1);
            await clickOpen(page, 2);
            await expect(page.locator('#child-input')).toHaveValue('draft');
            await expect(page.locator('#child-clicks')).toHaveText('1');
        });
    }

    test('W-POPUP-061 DestroyOnClose disposes child state', async ({ page }) => {
        await open(page, { mode: 'DocumentBody' });
        await clickOpen(page, 1);
        await page.click('#child-bump');
        await clickClose(page, 1);
        await expect(page.locator('#child-clicks')).toHaveCount(0);
        await clickOpen(page, 2);
        await expect(page.locator('#child-clicks')).toHaveText('0');
    });

    for (const [id, mode] of [['W-POPUP-062', 'Inline'], ['W-POPUP-063', 'DocumentBody'], ['W-POPUP-064', 'Host']]) {
        test(`${id} ${mode}: one root per open, never removed or reinserted while open`, async ({ page }) => {
            await open(page, { mode });
            await page.evaluate(() => {
                const w = window as unknown as { __moved: number };
                w.__moved = 0;
                new MutationObserver((records) => {
                    for (const r of records) {
                        r.removedNodes.forEach((n) => {
                            if (n instanceof Element && n.matches('[data-testid="popup-root"]') && n.isConnected) {
                                w.__moved++;
                            }
                        });
                        r.addedNodes.forEach((n) => {
                            if (n instanceof Element && n.matches('[data-testid="popup-root"]') && (n as unknown as { __seen?: boolean }).__seen) {
                                w.__moved++;
                            }
                        });
                    }
                }).observe(document.body, { childList: true, subtree: true });
            });
            await clickOpen(page, 1);
            await page.locator(ROOT).evaluate((e) => { (e as unknown as { __seen: boolean }).__seen = true; });
            for (let i = 1; i <= 3; i++) {
                await page.click('#child-bump');
                await expect(page.locator('#child-clicks')).toHaveText(String(i));
            }
            await expect(page.locator(ROOT)).toHaveCount(1);
            expect(await page.locator(ROOT).evaluate((e) => (e as unknown as { __seen?: boolean }).__seen === true)).toBe(true);
            expect(await page.evaluate(() => (window as unknown as { __moved: number }).__moved)).toBe(0);
            expect(await page.locator('[id^="sf-popup-"]').count()).toBe(1);
        });
    }
});
