import { Page, expect, test } from '@playwright/test';
import { PX_TOLERANCE, openFixture, rectOf } from './popup.helpers';

const ROOT = '[data-testid="popup-root"]';

async function log(page: Page): Promise<string> {
    return (await page.locator('#status').getAttribute('data-log')) ?? '';
}

async function count(page: Page, prefix: string): Promise<number> {
    return (await log(page)).split(',').filter((e) => e.startsWith(prefix)).length;
}

async function openAndClose(page: Page): Promise<void> {
    await openFixture(page, '/popup/destinations?mode=Inline');
    await expect(page.locator(ROOT)).toHaveCount(0);
    await page.click('#open');
    await expect(page.locator(ROOT)).toBeVisible();
    await expect(page.locator(ROOT)).not.toHaveClass(/e-popup-positioning/);
    await expect.poll(() => count(page, 'Opened')).toBe(1);
    await page.click('#close');
    await expect(page.locator(ROOT)).toHaveCount(0);
    await expect.poll(() => count(page, 'Closed')).toBe(1);
}

async function placement(page: Page): Promise<void> {
    await openFixture(page, '/popup/positioning?placement=BottomStart&collision=None');
    const popup = page.locator(ROOT);
    await expect(popup).not.toHaveClass(/e-popup-positioning/);
    const p = await rectOf(page, ROOT);
    const a = await rectOf(page, '#anchor');
    expect(Math.abs(p.x - a.x)).toBeLessThanOrEqual(PX_TOLERANCE);
    expect(Math.abs(p.y - (a.y + a.height))).toBeLessThanOrEqual(PX_TOLERANCE);
    await expect(page.locator('#status')).toHaveAttribute('data-resolved', 'BottomStart');

    await openFixture(page, '/popup/positioning?placement=Top&collision=FlipFit&ay=0');
    await expect(page.locator(ROOT)).not.toHaveClass(/e-popup-positioning/);
    await expect(page.locator('#status')).toHaveAttribute('data-resolved', 'Bottom');
}

async function host(page: Page): Promise<void> {
    for (const [mode, wrapper] of [['Host', 'local-wrap'], ['DocumentBody', 'body-wrap']] as const) {
        await openFixture(page, `/popup/destinations?mode=${mode}`);
        await page.click('#open');
        await expect(page.locator(`[data-testid="${wrapper}"] ${ROOT}`)).toBeVisible();
        await expect(page.locator(`[data-testid="inline-parent"] ${ROOT}`)).toHaveCount(0);
        await expect(page.locator(ROOT)).toHaveCount(1);
    }
}

async function dismissal(page: Page): Promise<void> {
    await openFixture(page, '/popup/layering?escape=1&outside=1');
    const parent = page.locator('#parent');
    const openParent = async () => {
        await page.locator('#open').evaluate((e) => (e as HTMLElement).click());
        await expect(parent).toBeVisible();
        await expect(parent).not.toHaveClass(/e-popup-positioning/);
    };
    await openParent();
    await page.keyboard.press('Escape');
    await expect(parent).toHaveCount(0);
    await expect.poll(() => log(page)).toContain('parent:Closed:Escape');
    await openParent();
    await page.mouse.click(930, 680);
    await expect(parent).toHaveCount(0);
    await expect.poll(() => log(page)).toContain('parent:Closed:OutsideClick');
}

test.describe('Popup Chromium smoke flow', () => {
    test('W-POPUP-129 Chromium: open and close', async ({ page }) => {
        await openAndClose(page);
    });

    test('W-POPUP-130 Chromium: placement and flip', async ({ page }) => {
        await placement(page);
    });

    test('W-POPUP-131 Chromium: named host and body host', async ({ page }) => {
        await host(page);
    });

    test('W-POPUP-132 Chromium: Escape and outside dismissal', async ({ page }) => {
        await dismissal(page);
    });
});
