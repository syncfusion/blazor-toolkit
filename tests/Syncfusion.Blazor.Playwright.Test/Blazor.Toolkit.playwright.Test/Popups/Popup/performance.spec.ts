import { Browser, Page, TestInfo, expect, test } from '@playwright/test';
import { BASE_URL, PX_TOLERANCE } from './popup.helpers';

// Popup performance workloads (Spec.md §15, PU-PERF-010–050). Each timed workload runs 100 warm, hydrated trials on
// /popup/performance: 20 anchored popups, no animation, no backdrop, with a chain of five nested popups open, so the
// probe runs inside a busy stack. A trial runs inside the page: it starts at the input event and ends at the first
// animation frame in which the popup is visible, has a non-zero box and sits at its placement within PX_TOLERANCE.
// Every trial must be <= 200 ms (a hard maximum); no trial is discarded. Raw samples, median, p95 and maximum are
// attached to the test report.
const TRIALS = 100;
const BUDGET_MS = 200;

test.describe.configure({ mode: 'serial', timeout: 300_000 });

type Expect = 'BottomStart' | 'Top';

/** Clicks the button and returns ms until the first frame where #perf-0 is shown and placed; -1 after 2 s. */
async function timeTo(page: Page, button: string, placement: Expect = 'BottomStart'): Promise<number> {
    return page.evaluate(async ([button, placement, tolerance]) => {
        const correct = (): boolean => {
            const root = document.getElementById('perf-0');
            if (!root || root.hidden || root.classList.contains('e-popup-positioning') || getComputedStyle(root).visibility === 'hidden') {
                return false;
            }
            const p = root.getBoundingClientRect();
            const a = document.getElementById('anchor-0')!.getBoundingClientRect();
            if (p.width <= 0 || p.height <= 0) {
                return false;
            }
            return placement === 'Top'
                ? Math.abs(p.bottom - a.top) <= tolerance && Math.abs(p.left + p.width / 2 - (a.left + a.width / 2)) <= tolerance
                : Math.abs(p.top - a.bottom) <= tolerance && Math.abs(p.left - a.left) <= tolerance;
        };
        const start = performance.now();
        (document.querySelector(button as string) as HTMLButtonElement).click();
        return new Promise<number>((resolve) => {
            const tick = () => {
                const now = performance.now();
                if (correct()) {
                    resolve(now - start);
                } else if (now - start > 2000) {
                    resolve(-1);
                } else {
                    requestAnimationFrame(tick);
                }
            };
            requestAnimationFrame(tick);
        });
    }, [button, placement, PX_TOLERANCE] as const);
}

/** Clicks a fixture button from inside the page: open popups may cover the buttons of the grid. */
async function press(page: Page, selector: string): Promise<void> {
    await page.evaluate((s) => (document.querySelector(s) as HTMLButtonElement).click(), selector);
}

async function closeProbe(page: Page): Promise<void> {
    await press(page, '#close-0');
    await expect(page.locator('#perf-0')).toHaveCount(0);
}

async function openPage(page: Page, width = 1280, height = 800): Promise<void> {
    await page.setViewportSize({ width, height });
    await page.goto(`${BASE_URL}/popup/performance`);
    await page.waitForLoadState('networkidle');
    await expect(page.locator('[data-testid="fixture-ready"]')).toHaveAttribute('data-ready', 'true');
    // Busy stack: five nested popups and 19 other popups open; then one warm-up trial that is not counted.
    for (let level = 0; level < 5; level++) {
        await press(page, '#nest');
        await expect(page.locator(`#nest-${level}`)).toBeVisible();
    }
    for (let i = 1; i < 20; i++) {
        await press(page, `#open-${i}`);
    }
    await expect(page.locator('[id^="perf-"]')).toHaveCount(19);
    expect(await timeTo(page, '#open-0')).toBeGreaterThan(0);
    await closeProbe(page);
}

function stats(samples: number[]): { median: number; p95: number; max: number } {
    const sorted = [...samples].sort((a, b) => a - b);
    const at = (q: number) => sorted[Math.min(sorted.length - 1, Math.ceil(q * sorted.length) - 1)];
    return { median: at(0.5), p95: at(0.95), max: sorted[sorted.length - 1] };
}

async function report(info: TestInfo, name: string, samples: number[]): Promise<void> {
    const s = stats(samples);
    await info.attach(`${name}.json`, { body: JSON.stringify({ trials: samples.length, ...s, samples }, null, 2), contentType: 'application/json' });
    console.log(`${name}: n=${samples.length} median=${s.median.toFixed(1)} p95=${s.p95.toFixed(1)} max=${s.max.toFixed(1)} ms`);
    expect(samples.length).toBe(TRIALS);
    const missed = samples.flatMap((t, i) => (t > 0 ? [] : [i]));
    expect(missed, 'trials that never reached a correct frame').toEqual([]);
    expect(s.max).toBeLessThanOrEqual(BUDGET_MS);
}

async function simpleOpen(page: Page, button: string): Promise<number[]> {
    const samples: number[] = [];
    for (let i = 0; i < TRIALS; i++) {
        samples.push(await timeTo(page, button));
        await closeProbe(page);
    }
    return samples;
}

/** Counts getBoundingClientRect reads on #perf-0. One pass reads it twice (size, containing-block origin), a constrained pass three times. */
async function countRootReads(page: Page): Promise<void> {
    await page.addInitScript(() => {
        const read = Element.prototype.getBoundingClientRect;
        const w = window as unknown as { __rootReads: number };
        w.__rootReads = 0;
        Element.prototype.getBoundingClientRect = function () {
            if ((this as Element).id === 'perf-0') {
                w.__rootReads++;
            }
            return read.call(this);
        };
    });
}

async function rootReads(page: Page): Promise<number> {
    return page.evaluate(() => (window as unknown as { __rootReads: number }).__rootReads);
}

async function zoomed(browser: Browser, info: TestInfo): Promise<void> {
    // 200% zoom of a 1280 x 800 window: half the CSS viewport at twice the device pixel ratio.
    const context = await browser.newContext({ viewport: { width: 640, height: 400 }, deviceScaleFactor: 2 });
    const page = await context.newPage();
    await openPage(page, 640, 400);
    await report(info, 'PF-POPUP-005-zoom-200', await simpleOpen(page, '#open-0'));
    await context.close();
}

test.describe('Popup performance', () => {
    test('PF-POPUP-001 simple warm, hydrated, no-animation open is <= 200 ms in every trial', async ({ page }, info) => {
        await openPage(page);
        await report(info, 'PF-POPUP-001', await simpleOpen(page, '#open-0'));
    });

    test('PF-POPUP-002 controlled Visible=true reaches the first correct frame in <= 200 ms in every trial', async ({ page }, info) => {
        await openPage(page);
        await report(info, 'PF-POPUP-002', await simpleOpen(page, '#visible-0'));
    });

    test('PF-POPUP-003 geometry-only updates cause no page rerender or duplicate PositionChanged, at most one pass per frame and two per open', async ({ page }) => {
        await countRootReads(page);
        await openPage(page, 1280, 800);
        expect(await timeTo(page, '#open-0')).toBeGreaterThan(0);
        const renders = Number(await page.locator('#status').getAttribute('data-renders'));
        const changes = Number(await page.locator('#status').getAttribute('data-changes'));

        // 60 scroll and resize events across 30 frames: the placement stays the same.
        const frames = 30;
        const before = await rootReads(page);
        await page.evaluate(async () => {
            for (let i = 0; i < 30; i++) {
                window.dispatchEvent(new Event('scroll'));
                window.dispatchEvent(new Event('resize'));
                await new Promise((r) => requestAnimationFrame(r));
            }
        });
        const perFrame = (await rootReads(page)) - before;
        expect(perFrame).toBeLessThanOrEqual(frames * 2);
        await page.waitForTimeout(200);
        expect(Number(await page.locator('#status').getAttribute('data-renders'))).toBe(renders);
        expect(Number(await page.locator('#status').getAttribute('data-changes'))).toBe(changes);
        await closeProbe(page);

        // Constrained content (wider than the viewport would allow after growth at 320 px): at most two passes per open.
        await page.setViewportSize({ width: 320, height: 640 });
        await press(page, '#grow');
        await page.waitForTimeout(100);
        const start = await rootReads(page);
        expect(await page.evaluate(() => {
            (document.querySelector('#open-0') as HTMLButtonElement).click();
            return true;
        })).toBe(true);
        await expect(page.locator('#perf-0')).toBeVisible();
        await page.waitForTimeout(300);
        expect((await rootReads(page)) - start).toBeLessThanOrEqual(2 * 3);
    });

    test('PF-POPUP-004 placement, collision and content updates are correct in <= 200 ms; unchanged values cause no pass or callback', async ({ page }, info) => {
        await countRootReads(page);
        await openPage(page);
        const placement: number[] = [];
        const content: number[] = [];
        for (let i = 0; i < TRIALS; i++) {
            expect(await timeTo(page, '#open-0')).toBeGreaterThan(0);
            placement.push(await timeTo(page, '#to-top', 'Top'));
            content.push(await page.evaluate(async () => {
                const root = document.getElementById('perf-0')!;
                const width = root.getBoundingClientRect().width;
                const start = performance.now();
                (document.querySelector('#grow') as HTMLButtonElement).click();
                return new Promise<number>((resolve) => {
                    const tick = () => {
                        const p = root.getBoundingClientRect();
                        const a = document.getElementById('anchor-0')!.getBoundingClientRect();
                        if (p.width > width && Math.abs(p.bottom - a.top) <= 1) {
                            resolve(performance.now() - start);
                        } else if (performance.now() - start > 2000) {
                            resolve(-1);
                        } else {
                            requestAnimationFrame(tick);
                        }
                    };
                    requestAnimationFrame(tick);
                });
            }));
            await closeProbe(page);
        }
        await report(info, 'PF-POPUP-004-placement', placement);
        await report(info, 'PF-POPUP-004-content', content);

        // Collision update and an unchanged value: switching collision with room to spare keeps the placement, and a
        // second click on the same value causes no pass and no PositionChanged.
        expect(await timeTo(page, '#open-0')).toBeGreaterThan(0);
        await press(page, '#to-collide');
        await page.waitForTimeout(200);
        const changes = await page.locator('#status').getAttribute('data-changes');
        const reads = await rootReads(page);
        await press(page, '#to-collide');
        await page.waitForTimeout(200);
        expect(await rootReads(page)).toBe(reads);
        expect(await page.locator('#status').getAttribute('data-changes')).toBe(changes);
    });

    for (const [name, width, height] of [['320', 320, 640], ['768', 768, 1024], ['desktop', 1280, 800]] as const) {
        test(`PF-POPUP-005 simple open at ${name} px is <= 200 ms in every trial`, async ({ page }, info) => {
            await openPage(page, width, height);
            await report(info, `PF-POPUP-005-${name}`, await simpleOpen(page, '#open-0'));
        });
    }

    test('PF-POPUP-005 simple open at 200% zoom is <= 200 ms in every trial', async ({ browser }, info) => {
        await zoomed(browser, info);
    });
});
