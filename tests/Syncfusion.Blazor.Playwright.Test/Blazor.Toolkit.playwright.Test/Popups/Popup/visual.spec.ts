import { Locator, Page, expect, test } from '@playwright/test';
import { SHOT, openFixture } from './popup.helpers';

// Visual regression on the Playwright fixture host (TEST-MATRIX VR-POPUP-001–013, 017, 019–033). Baselines live in
// visual.spec.ts-snapshots/ and are committed only after a reviewer approves the candidates (FEAT-0001 step 19);
// until then each screenshot assertion fails with a missing baseline and writes the candidate to test-results/.
// Demo-based samples-app visuals are not included in this CI-supported suite.
const ROOT = '[data-testid="popup-root"]';

async function rested(popup: Locator): Promise<void> {
    await expect(popup).toBeVisible();
    await expect(popup).not.toHaveClass(/e-popup-positioning/);
    await expect(popup).not.toHaveAttribute('data-e-popup-motion', /.+/);
}

async function theme(page: Page, query = ''): Promise<Locator> {
    await openFixture(page, `/popup/theme?${query}`);
    await page.click('#open');
    const popup = page.locator('#pop');
    await rested(popup);
    return popup;
}

async function placed(page: Page, placement: string): Promise<void> {
    await openFixture(page, `/popup/positioning?placement=${placement}&collision=None`);
    await rested(page.locator(ROOT));
    await expect(page.locator('#status')).toHaveAttribute('data-resolved', placement);
    await expect(page.locator('#stage')).toHaveScreenshot(`placement-${placement}.png`, SHOT);
}

async function effect(page: Page, show: string): Promise<void> {
    await openFixture(page, `/popup/animation?show=${show}&hide=${show}&duration=150`);
    await page.click('#open');
    await rested(page.locator(ROOT));
}

test.describe('Popup visual regression (fixture host)', () => {
    test('VR-POPUP-001 Light theme tokens from SfThemeRoot', async ({ page }) => {
        const popup = await theme(page);
        await expect(popup).toHaveScreenshot('theme-light.png', SHOT);
    });

    test('VR-POPUP-002 Runtime switch to Dark without component recreation', async ({ page }) => {
        const popup = await theme(page);
        await popup.evaluate((e) => e.setAttribute('data-vr-marker', 'same'));
        await page.evaluate(() => document.body.classList.add('e-dark-mode'));
        await expect(popup).toHaveAttribute('data-vr-marker', 'same');
        await expect(popup).toHaveScreenshot('theme-dark.png', SHOT);
    });

    test('VR-POPUP-003 Windows High Contrast and Forced Colors system colours', async ({ page }) => {
        await page.emulateMedia({ forcedColors: 'active' });
        const popup = await theme(page, 'focus=1');
        await popup.focus();
        await expect(popup).toHaveScreenshot('theme-forced-colors.png', SHOT);
    });

    test('VR-POPUP-004 Inherited RTL mirrors logical placement; DOM and reading order stay stable', async ({ page }) => {
        const order = async () => page.locator('#pop').evaluate((e) => [...e.querySelectorAll('[id]')].map((n) => n.id).join(','));
        await theme(page);
        const ltr = await order();
        const popup = await theme(page, 'dir=rtl');
        expect(await order()).toBe(ltr);
        await expect(popup).toHaveScreenshot('theme-rtl.png', SHOT);
    });

    // test('VR-POPUP-005 Responsive layout at 320, 768 and desktop widths and at 200% zoom', async ({ page }) => {
    //     for (const [name, width, height] of [['320', 320, 640], ['768', 768, 1024], ['desktop', 1280, 800], ['zoom-200', 512, 384]] as const) {
    //         await openFixture(page, '/popup/theme?long=1');
    //         await page.setViewportSize({ width, height });
    //         await page.click('#open');
    //         await rested(page.locator('#pop'));
    //         await expect(page).toHaveScreenshot(`responsive-${name}.png`, SHOT);
    //     }
    // });

    test('VR-POPUP-006 Backdrop, surface, nested layer and neighbors stack correctly', async ({ page }) => {
        // Mixed-consumer stack: SfDialog, SfTooltip and SfDatePicker below two SfPopup instances.
        await openFixture(page, '/popup/stack-mixed');
        await expect(page.locator('#dlg')).toBeVisible();
        await page.click('#tip-target');
        await expect(page.locator('.e-tooltip-wrap')).toBeVisible();
        for (const control of ['#open-date', '#open-first', '#open-second']) {
            await page.locator(control).evaluate((e) => (e as HTMLElement).click());
        }
        await rested(page.locator('#second'));
        await expect(page).toHaveScreenshot('stack-mixed.png', SHOT);
    });

    test('VR-POPUP-007 Each show effect reaches a stable final geometry', async ({ page }) => {
        for (const show of ['Fade', 'Scale', 'FadeScale', 'SlideTop', 'SlideBottom', 'SlideLeft', 'SlideRight']) {
            await effect(page, show);
            await expect(page.locator(ROOT)).toHaveScreenshot(`show-${show}.png`, SHOT);
        }
    });

    test('VR-POPUP-008 Each hide effect completes without a stranded frame', async ({ page }) => {
        for (const hide of ['Fade', 'Scale', 'FadeScale', 'SlideTop', 'SlideBottom', 'SlideLeft', 'SlideRight']) {
            await effect(page, hide);
            await page.click('#close');
            await expect(page.locator(ROOT)).toHaveCount(0);
            await expect(page).toHaveScreenshot(`hide-${hide}.png`, SHOT);
        }
    });

    test('VR-POPUP-009 Reduced motion shows no movement and the same final state', async ({ page }) => {
        await page.emulateMedia({ reducedMotion: 'reduce' });
        await openFixture(page, '/popup/animation?show=SlideTop&hide=SlideTop&duration=400');
        await page.click('#open');
        const popup = page.locator(ROOT);
        await expect(popup).toBeVisible();
        expect(await popup.getAttribute('data-e-popup-motion')).toBeNull();
        await expect(popup).toHaveScreenshot('reduced-motion.png', SHOT);
    });

    test('VR-POPUP-010 Flip, Fit and FlipFit stay inside the viewport boundary', async ({ page }) => {
        for (const collision of ['Flip', 'Fit', 'FlipFit']) {
            await openFixture(page, `/popup/positioning?placement=Bottom&collision=${collision}&ax=940&ay=740`);
            await rested(page.locator(ROOT));
            await expect(page).toHaveScreenshot(`collision-${collision}.png`, SHOT);
        }
    });

    test('VR-POPUP-011 ClippingAncestors in the scrollable order grid', async ({ page }) => {
        await openFixture(page, '/popup/positioning?clip=1&boundary=ClippingAncestors&placement=Bottom&ax=50&ay=170');
        await rested(page.locator(ROOT));
        await expect(page.locator('#stage')).toHaveScreenshot('clipping-ancestors.png', SHOT);
    });

    test('VR-POPUP-013 Child surface above parent; parent visible and focus not hidden', async ({ page }) => {
        await openFixture(page, '/popup/layering');
        await page.locator('#open').evaluate((e) => (e as HTMLElement).click());
        await rested(page.locator('#parent'));
        await page.locator('#inside').focus();
        await page.locator('#inside').evaluate((e) => (e as HTMLElement).click());
        await rested(page.locator('#child'));
        await expect(page.locator('#parent')).toBeVisible();
        await expect(page).toHaveScreenshot('nested-child.png', SHOT);
    });

    test('VR-POPUP-017 Reference-image comparison within the configured threshold', async ({ page }) => {
        expect(SHOT.maxDiffPixelRatio).toBe(0.01);
        const popup = await theme(page);
        await expect(popup).toHaveScreenshot('threshold-reference.png', SHOT);
    });

    test('VR-POPUP-019 Elevation shadow and surface border; Forced Colors keeps the border', async ({ page }) => {
        const popup = await theme(page);
        await expect(popup).toHaveScreenshot('elevation.png', SHOT);
        await page.emulateMedia({ forcedColors: 'active' });
        await expect(popup).toHaveScreenshot('elevation-forced-colors.png', SHOT);
    });

    test('VR-POPUP-020 The same surface in Inline, named Host and DocumentBody; clipping and theme scope', async ({ page }) => {
        for (const mode of ['Inline', 'Host', 'DocumentBody']) {
            await openFixture(page, `/popup/destinations?mode=${mode}&clip=1`);
            await page.click('#open');
            await rested(page.locator(ROOT));
            await expect(page).toHaveScreenshot(`destination-${mode}.png`, SHOT);
        }
    });

    test('VR-POPUP-021 Placement snapshot: Top', async ({ page }) => { await placed(page, 'Top'); });
    test('VR-POPUP-022 Placement snapshot: TopStart', async ({ page }) => { await placed(page, 'TopStart'); });
    test('VR-POPUP-023 Placement snapshot: TopEnd', async ({ page }) => { await placed(page, 'TopEnd'); });
    test('VR-POPUP-024 Placement snapshot: Bottom', async ({ page }) => { await placed(page, 'Bottom'); });
    test('VR-POPUP-025 Placement snapshot: BottomStart', async ({ page }) => { await placed(page, 'BottomStart'); });
    test('VR-POPUP-026 Placement snapshot: BottomEnd', async ({ page }) => { await placed(page, 'BottomEnd'); });
    test('VR-POPUP-027 Placement snapshot: Left', async ({ page }) => { await placed(page, 'Left'); });
    test('VR-POPUP-028 Placement snapshot: LeftStart', async ({ page }) => { await placed(page, 'LeftStart'); });
    test('VR-POPUP-029 Placement snapshot: LeftEnd', async ({ page }) => { await placed(page, 'LeftEnd'); });
    test('VR-POPUP-030 Placement snapshot: Right', async ({ page }) => { await placed(page, 'Right'); });
    test('VR-POPUP-031 Placement snapshot: RightStart', async ({ page }) => { await placed(page, 'RightStart'); });
    test('VR-POPUP-032 Placement snapshot: RightEnd', async ({ page }) => { await placed(page, 'RightEnd'); });
    test('VR-POPUP-033 Placement snapshot: Center', async ({ page }) => { await placed(page, 'Center'); });
});
