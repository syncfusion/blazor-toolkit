import { Page, expect, test } from '@playwright/test';
import { openFixture } from './popup.helpers';

// A popup must appear once: after its surface or backdrop has been painted, neither may vanish again while it opens.
// The render that reveals the surface and the call that starts the motion are separate SignalR messages, which may or
// may not share one WebSocket frame. The tests deliver every SignalR message on its own, some frames apart, so a frame
// painted between two of them is certain instead of occasional.
const GAP = 60;

interface Frame { surface: number; backdrop: number }

/** Splits a WebSocket frame into its SignalR messages: each is prefixed with its length as a VarInt (blazorpack). */
function splitMessages(frame: string | Buffer): (string | Buffer)[] {
    if (typeof frame === 'string') {
        return [frame];
    }
    const messages: Buffer[] = [];
    let start = 0;
    while (start < frame.length) {
        let length = 0;
        let shift = 0;
        let at = start;
        let byte: number;
        do {
            byte = frame[at++];
            length += (byte & 0x7f) * 2 ** shift;
            shift += 7;
        } while (byte & 0x80);
        // A message continued in the next frame: pass the rest on as it is.
        const end = Math.min(at + length, frame.length);
        messages.push(frame.subarray(start, end));
        start = end;
    }
    return messages;
}

/** Delivers the messages from the server in order, at least {@link GAP} ms apart, once `slow.on` is set. */
async function spaceServerMessages(page: Page): Promise<{ on: boolean }> {
    const slow = { on: false };
    await page.routeWebSocket(/_blazor/, (ws) => {
        const server = ws.connectToServer();
        let last = Promise.resolve();
        server.onMessage((message) => {
            last = last.then(async () => {
                for (const part of slow.on ? splitMessages(message) : [message]) {
                    if (slow.on) {
                        await new Promise((r) => setTimeout(r, GAP));
                    }
                    ws.send(part);
                }
            });
        });
    });
    return slow;
}

/** Records what each painted frame shows of the surface and the backdrop, as effective opacity (0 = not visible). */
async function record(page: Page): Promise<void> {
    await page.evaluate(() => {
        const w = window as unknown as { __frames: { surface: number; backdrop: number }[] };
        w.__frames = [];
        const seen = (e: Element | null) => {
            if (!e || e.getClientRects().length === 0) {
                return 0;
            }
            const s = getComputedStyle(e);
            return s.visibility === 'hidden' ? 0 : Number(s.opacity);
        };
        const channel = new MessageChannel();
        // Runs after the frame is painted, so it sees what the user saw.
        channel.port1.onmessage = () => {
            w.__frames.push({ surface: seen(document.querySelector('#pop')), backdrop: seen(document.querySelector('.e-popup-backdrop')) });
        };
        const tick = () => {
            channel.port2.postMessage(0);
            requestAnimationFrame(tick);
        };
        requestAnimationFrame(tick);
    });
}

/** The largest fall in visibility from one frame to a later one; an opening popup only ever gains visibility. */
function largestDrop(values: number[]): number {
    let peak = 0;
    let drop = 0;
    for (const v of values) {
        peak = Math.max(peak, v);
        drop = Math.max(drop, peak - v);
    }
    return drop;
}

async function openAndRecord(page: Page, query: string): Promise<Frame[]> {
    const slow = await spaceServerMessages(page);
    await openFixture(page, `/popup/animation?${query}`);
    slow.on = true;
    await record(page);
    await page.click('#open');
    await expect(page.locator('#status')).toHaveAttribute('data-log', 'Opened', { timeout: 15000 });
    await page.waitForTimeout(200);
    return page.evaluate(() => (window as unknown as { __frames: Frame[] }).__frames);
}

const CASES: [string, string, string][] = [
    ['W-POPUP-242', 'no motion', ''],
    ['W-POPUP-243', 'no motion, with a backdrop', 'backdrop=true'],
    ['W-POPUP-244', 'a duration', 'show=Fade&duration=400'],
    ['W-POPUP-245', 'a duration, with a backdrop', 'show=FadeScale&duration=400&backdrop=true'],
    ['W-POPUP-246', 'a long delay', 'show=Fade&duration=300&delay=1000'],
    ['W-POPUP-247', 'a long delay, with a backdrop', 'show=SlideTop&duration=300&delay=1000&backdrop=true'],
    ['W-POPUP-248', 'a long delay, with a backdrop, kept mounted', 'show=Fade&duration=300&delay=1000&backdrop=true&content=KeepMounted'],
];

test.describe('Popup opens without flicker', () => {
    for (const [id, name, query] of CASES) {
        test(`${id} ${name}`, async ({ page }) => {
            const frames = await openAndRecord(page, query);
            expect(largestDrop(frames.map((f) => f.surface)), 'surface').toBeLessThan(0.02);
            expect(largestDrop(frames.map((f) => f.backdrop)), 'backdrop').toBeLessThan(0.02);
            expect(frames.at(-1)).toEqual({ surface: 1, backdrop: query.includes('backdrop') ? 1 : 0 });
        });
    }

    test('W-POPUP-249 a reopen during the hide motion continues from the current state', async ({ page }) => {
        const slow = await spaceServerMessages(page);
        await openFixture(page, '/popup/animation?show=Fade&hide=Fade&duration=1500&backdrop=true');
        await page.click('#open');
        await expect(page.locator('#status')).toHaveAttribute('data-log', 'Opened');
        slow.on = true;
        await page.locator('#close').dispatchEvent('click');
        await expect(page.locator('#pop')).toHaveAttribute('data-e-popup-motion', 'Fade hide');
        await page.waitForTimeout(300);
        await page.locator('#open').dispatchEvent('click');
        await expect(page.locator('#pop')).toHaveAttribute('data-e-popup-motion', 'Fade show', { timeout: 5000 });
        await record(page);
        await expect(page.locator('#status')).toHaveAttribute('data-log', 'Opened,Opened', { timeout: 15000 });
        const frames = await page.evaluate(() => (window as unknown as { __frames: Frame[] }).__frames);
        expect(frames[0].surface).toBeGreaterThan(0);
        expect(largestDrop(frames.map((f) => f.surface)), 'surface').toBeLessThan(0.02);
        expect(Math.min(...frames.map((f) => f.backdrop)), 'backdrop').toBe(1);
        expect(frames.at(-1)).toEqual({ surface: 1, backdrop: 1 });
    });

    test('W-POPUP-250 a close during the show delay shows neither the surface nor the backdrop', async ({ page }) => {
        const slow = await spaceServerMessages(page);
        await openFixture(page, '/popup/animation?show=Fade&hide=Fade&duration=300&delay=1500&backdrop=true');
        slow.on = true;
        await record(page);
        await page.click('#open');
        await expect(page.locator('#pop')).toHaveAttribute('data-e-popup-motion', 'Fade show');
        await page.waitForTimeout(500);
        await page.locator('#close').dispatchEvent('click');
        await expect(page.locator('#status')).toHaveAttribute('data-log', 'Closed', { timeout: 15000 });
        const frames = await page.evaluate(() => (window as unknown as { __frames: Frame[] }).__frames);
        expect(Math.max(...frames.map((f) => f.surface)), 'surface').toBeLessThan(0.02);
        expect(Math.max(...frames.map((f) => f.backdrop)), 'backdrop').toBe(0);
    });
});
