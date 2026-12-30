import { Page, expect, test } from '@playwright/test';
import { BASE_URL, openFixture, trackListeners } from './popup.helpers';

// Popup behavior per Blazor render mode (Spec.md §6, R16.7–R16.10). The fixture host runs Static SSR and
// Interactive Server only.
const ROOT = '[data-testid="popup-root"]';

async function log(page: Page): Promise<string> {
    return (await page.locator('#status').getAttribute('data-log')) ?? '';
}

test.describe('Popup render modes', () => {
    test('W-POPUP-113 Static SSR renders the visible surface in normal flow', async ({ page }) => {
        await page.goto(`${BASE_URL}/popup/static`);
        const root = page.locator(ROOT);
        await expect(root).toBeVisible();
        await expect(root).toHaveClass(/e-popup-static/);
        await expect(root).not.toHaveClass(/e-popup-positioning/);
        await expect(root).toHaveCSS('position', 'static');
        await expect(root).toContainText('Static content');
    });

    test('W-POPUP-114 Static SSR loads no popup script and writes no geometry', async ({ page }) => {
        await page.goto(`${BASE_URL}/popup/static`);
        await page.waitForLoadState('networkidle');
        const scripts = await page.evaluate(() => performance.getEntriesByType('resource').map((r) => r.name).filter((n) => n.includes('popup.js')));
        expect(scripts).toEqual([]);
        expect(await page.locator(ROOT).getAttribute('style')).toBeNull();
    });

    test('W-POPUP-115 Interactive Server hydration positions one surface and raises Opened once', async ({ page }) => {
        await openFixture(page, '/popup/destinations?mode=DocumentBody&visible=1');
        const root = page.locator(ROOT);
        await expect(root).toHaveCount(1);
        await expect(root).toBeVisible();
        await expect(root).not.toHaveClass(/e-popup-static|e-popup-positioning/);
        await expect.poll(() => log(page)).toBe('Opened');
    });

    test('W-POPUP-120 the generated id is the same in the prerendered HTML and after hydration', async ({ page, request }) => {
        const html = await (await request.get(`${BASE_URL}/popup/destinations?visible=1`)).text();
        const prerendered = /data-testid="popup-root"[^>]*\bid="([^"]+)"|\bid="([^"]+)"[^>]*data-testid="popup-root"/.exec(html);
        expect(prerendered).not.toBeNull();
        const id = prerendered![1] ?? prerendered![2];
        await openFixture(page, '/popup/destinations?visible=1');
        await expect(page.locator(ROOT)).toHaveAttribute('id', id);
    });

    for (const [id, mode, wrapper] of [['W-POPUP-121', 'DocumentBody', 'body-wrap'], ['W-POPUP-122', 'Host', 'local-wrap']]) {
        test(`${id} ${mode}: one surface at the selected host in prerender and after hydration`, async ({ page, request }) => {
            const html = await (await request.get(`${BASE_URL}/popup/destinations?mode=${mode}&visible=1`)).text();
            expect(html.match(/data-testid="popup-root"/g)?.length).toBe(1);
            expect(html.indexOf('data-testid="popup-root"')).toBeGreaterThan(html.indexOf(`data-testid="${wrapper}"`));
            await openFixture(page, `/popup/destinations?mode=${mode}&visible=1`);
            await expect(page.locator(ROOT)).toHaveCount(1);
            await expect(page.locator(`[data-testid="${wrapper}"] ${ROOT}`)).toBeVisible();
        });
    }

    test('W-POPUP-123 navigation closes the popup with Closed(Navigation) and removes the surface', async ({ page }) => {
        await openFixture(page, '/popup/destinations?mode=DocumentBody');
        await page.click('#open');
        await expect(page.locator(ROOT)).toBeVisible();
        await page.click('#navigate');
        await expect(page.locator(ROOT)).toHaveCount(0);
        await expect.poll(() => log(page)).toContain('Closed:Navigation');
        expect(await log(page)).not.toContain('Closing');
    });

    test('W-POPUP-124 removing the host closes its popup with Closed(Programmatic)', async ({ page }) => {
        await openFixture(page, '/popup/destinations?mode=Host&content=KeepMounted');
        await page.click('#open');
        await expect(page.locator(ROOT)).toBeVisible();
        await page.click('#remove-host');
        await expect(page.locator(ROOT)).toHaveCount(0);
        await expect.poll(() => log(page)).toBe('Opened,Closed:Programmatic');
    });

    test('W-POPUP-125 a burst of scroll and resize events writes the position at most once per frame', async ({ page }) => {
        await openFixture(page, '/popup/destinations?mode=DocumentBody');
        await page.click('#open');
        await expect(page.locator(ROOT)).not.toHaveClass(/e-popup-positioning/);
        // One pass may write several style properties; a burst must cost exactly what a single event costs.
        const writesFor = (events: number, left: string) => page.evaluate(async ({ events, left }) => {
            const root = document.querySelector('[data-testid="popup-root"]')!;
            let count = 0;
            const observer = new MutationObserver((r) => { count += r.length; });
            observer.observe(root, { attributes: true, attributeFilter: ['style'] });
            document.querySelector<HTMLElement>('#anchor')!.style.left = left;
            for (let i = 0; i < events; i++) {
                window.dispatchEvent(new Event('resize'));
                window.dispatchEvent(new Event('scroll'));
            }
            await new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r)));
            await new Promise((r) => setTimeout(r, 0));
            observer.disconnect();
            return count;
        }, { events, left });
        const single = await writesFor(1, '140px');
        const burst = await writesFor(30, '180px');
        expect(single).toBeGreaterThanOrEqual(1);
        expect(burst).toBe(single);
    });

    test('W-POPUP-125 a frame scheduled between attach and the first position request reports nothing', async ({ page }) => {
        // On Interactive Server, attach and position are separate round trips; the resize observer's first callback
        // can schedule a frame in between. That frame has nothing to position and must not report a failure (7108).
        await openFixture(page, '/popup/destinations?mode=DocumentBody');
        const calls = await page.evaluate(async (url) => {
            const engine = await import(url);
            const element = document.createElement('div');
            document.body.appendChild(element);
            const seen: string[] = [];
            const dotnet = { invokeMethodAsync: (name: string) => { seen.push(name); return Promise.resolve(); } };
            engine.attach('w-popup-125-early', element, dotnet);
            window.dispatchEvent(new Event('resize'));
            await new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r)));
            engine.detach('w-popup-125-early');
            element.remove();
            return seen;
        }, `${BASE_URL}/_content/Syncfusion.Blazor.Toolkit/scripts/popup.js`);
        expect(calls).toEqual([]);
    });

    for (const [id, mode] of [['W-POPUP-126', 'Inline'], ['W-POPUP-127', 'DocumentBody'], ['W-POPUP-128', 'Host']]) {
        test(`${id} ${mode}: 100 open and close cycles leave no listener and no extra root`, async ({ page }) => {
            test.setTimeout(120_000);
            await trackListeners(page);
            await openFixture(page, `/popup/destinations?mode=${mode}`);
            const before = await page.evaluate(() => (window as unknown as { __listeners: () => number }).__listeners());
            for (let i = 1; i <= 100; i++) {
                await page.click('#open');
                await expect(page.locator(ROOT)).toHaveCount(1);
                await page.click('#close');
                await expect(page.locator(ROOT)).toHaveCount(0);
            }
            await expect.poll(async () => (await log(page)).split(',').filter((e) => e.startsWith('Closed')).length).toBe(100);
            const after = await page.evaluate(() => (window as unknown as { __listeners: () => number }).__listeners());
            expect(after).toBe(before);
        });
    }
});
