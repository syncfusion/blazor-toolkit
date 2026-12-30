import { Page, expect, test } from '@playwright/test';

/** Base URL of the Playwright sample host (see playwright.config.ts webServer). */
export const BASE_URL = 'http://localhost:5000';

/** Popup tests never retry: a flaky test is fixed, not retried (FEAT-0001 R19.2). */
test.describe.configure({ retries: 0 });

/** Opens a Popup fixture page and waits until Blazor is interactive. */
export async function openFixture(page: Page, route: string): Promise<void> {
    await page.setViewportSize({ width: 1024, height: 768 });
    await page.goto(`${BASE_URL}${route}`);
    await page.waitForLoadState('networkidle');
    await expect(page.locator('[data-testid="fixture-ready"]')).toHaveAttribute('data-ready', 'true');
}

/** Returns the bounding rectangle of the first element matching the selector. */
export async function rectOf(page: Page, selector: string) {
    const box = await page.locator(selector).first().boundingBox();
    if (!box) {
        throw new Error(`no box for ${selector}`);
    }
    return box;
}

/** Counts live window and document listeners from page start; read the count with {@link liveListeners}. */
export async function trackListeners(page: Page): Promise<void> {
    await page.addInitScript(() => {
        const live = new Map<string, number>();
        const w = window as unknown as { __listeners: () => number };
        const add = EventTarget.prototype.addEventListener;
        const remove = EventTarget.prototype.removeEventListener;
        const key = (t: EventTarget, type: string) => (t === window ? 'w:' : t === document ? 'd:' : '') + type;
        EventTarget.prototype.addEventListener = function (type: string, l: EventListenerOrEventListenerObject | null, o?: boolean | AddEventListenerOptions) {
            const k = key(this, type);
            if (k.includes(':')) {
                live.set(k, (live.get(k) ?? 0) + 1);
            }
            return add.call(this, type, l, o);
        };
        EventTarget.prototype.removeEventListener = function (type: string, l: EventListenerOrEventListenerObject | null, o?: boolean | EventListenerOptions) {
            const k = key(this, type);
            if (k.includes(':')) {
                live.set(k, (live.get(k) ?? 0) - 1);
            }
            return remove.call(this, type, l, o);
        };
        w.__listeners = () => [...live.values()].reduce((a, b) => a + b, 0);
    });
}

/** The number of live window and document listeners counted by {@link trackListeners}. */
export async function liveListeners(page: Page): Promise<number> {
    return page.evaluate(() => (window as unknown as { __listeners: () => number }).__listeners());
}

/** Tolerance in CSS px for geometry assertions (TEST-MATRIX.md §2). */
export const PX_TOLERANCE = 1;

/** The one comparison setting every Popup screenshot uses (VR-POPUP-017). */
export const SHOT = { animations: 'disabled', caret: 'hide', maxDiffPixelRatio: 0.01 } as const;
