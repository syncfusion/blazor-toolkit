import type { Page } from '@playwright/test';
import { test, expect, openPage, trigger, menu, expectFocus } from './helpers';

// Menu placement, collision, layering and containers on SfPopup (step 14; TBC-AC-010, TBC-AC-011).

async function open(page: Page, id: string): Promise<void> {
  await trigger(page, id).click();
  await expect(menu(page, id)).toBeVisible();
  await expectFocus(page, `${id}-menuitem-1`);
}

async function inViewport(page: Page, id: string): Promise<void> {
  const box = (await menu(page, id).boundingBox())!;
  const vp = page.viewportSize()!;
  expect(box.x).toBeGreaterThanOrEqual(-1);
  expect(box.y).toBeGreaterThanOrEqual(-1);
  expect(box.x + box.width).toBeLessThanOrEqual(vp.width + 1);
  expect(box.y + box.height).toBeLessThanOrEqual(vp.height + 1);
}

test.describe('Breadcrumb menu layers', () => {
  test.beforeEach(async ({ page }) => {
    await openPage(page, '/breadcrumb/layers');
  });

  test('P-TBC-170 a menu near the inline-end edge stays in the viewport', async ({ page }) => {
    await open(page, 'bc-edge-end');
    await inViewport(page, 'bc-edge-end');
  });

  test('P-TBC-171 a menu at the bottom edge flips above the trigger', async ({ page }) => {
    await open(page, 'bc-edge-bottom');
    await inViewport(page, 'bc-edge-bottom');
    const t = (await trigger(page, 'bc-edge-bottom').boundingBox())!;
    const m = (await menu(page, 'bc-edge-bottom').boundingBox())!;
    expect(m.y + m.height).toBeLessThanOrEqual(t.y + 1);
  });

  test('P-TBC-172 a TopStart menu at the top edge flips below the trigger', async ({ page }) => {
    await open(page, 'bc-edge-top');
    const t = (await trigger(page, 'bc-edge-top').boundingBox())!;
    const m = (await menu(page, 'bc-edge-top').boundingBox())!;
    expect(m.y).toBeGreaterThanOrEqual(t.y + t.height - 1);
  });

  test('P-TBC-173 an RTL menu at the inline-start edge stays in the viewport', async ({ page }) => {
    await open(page, 'bc-edge-rtl');
    await inViewport(page, 'bc-edge-rtl');
  });

  test('P-TBC-174 a tall menu fits the viewport and its items stay reachable', async ({ page }) => {
    await open(page, 'bc-tall');
    await inViewport(page, 'bc-tall');
    await page.keyboard.press('End');
    await expect(page.locator(':focus')).toBeInViewport();
  });

  test('P-TBC-166 the menu escapes a clipping panel', async ({ page }) => {
    await open(page, 'bc-clipped');
    const panel = (await page.locator('#clip-panel').boundingBox())!;
    const m = (await menu(page, 'bc-clipped').boundingBox())!;
    expect(m.y + m.height).toBeGreaterThan(panel.y + panel.height);
    await expect(page.locator('#bc-clipped-menuitem-1')).toBeInViewport();
    await page.locator('#bc-clipped-menuitem-1').click({ trial: true });
  });

  test('P-TBC-166 the menu follows a transformed ancestor', async ({ page }) => {
    await open(page, 'bc-transformed');
    const t = (await trigger(page, 'bc-transformed').boundingBox())!;
    const m = (await menu(page, 'bc-transformed').boundingBox())!;
    expect(Math.abs(m.x - t.x)).toBeLessThan(30);
  });

  test('P-TBC-166 the menu follows ancestor scrolling', async ({ page }) => {
    await open(page, 'bc-scrolled');
    const before = (await menu(page, 'bc-scrolled').boundingBox())!;
    await page.locator('#scroll-panel').evaluate((el) => (el.scrollTop = 20));
    await expect.poll(async () => (await menu(page, 'bc-scrolled').boundingBox())?.y ?? 0).toBeLessThan(before.y - 10);
  });

  test('P-TBC-166 the menu opens above a modal Dialog and Escape closes only the menu', async ({ page }) => {
    // SfDialog alone (no Breadcrumb inside) stays e-popup-close in about 3 of 20 first opens on this host; that is a
    // Dialog issue outside this task, so the open is retried on a fresh page before the Breadcrumb assertions.
    await expect(async () => {
      await openPage(page, '/breadcrumb/layers');
      await page.click('#open-dialog');
      await expect(page.locator('#bc-in-dialog')).toBeVisible({ timeout: 3000 });
    }).toPass({ timeout: 30000 });
    // SfDialog moves focus to its first focusable element when Opened fires (after its animation); open the menu
    // after that, as a user would, so the Dialog's own initial focus does not race the menu's focus.
    await expect(page.locator('#dialog-opened')).toHaveAttribute('data-opened', 'true');
    await open(page, 'bc-in-dialog');
    const hit = await page.evaluate(() => {
      const m = document.getElementById('bc-in-dialog-menuitem-1')!.getBoundingClientRect();
      return document.elementFromPoint(m.x + m.width / 2, m.y + m.height / 2)?.closest('[role="menu"]')?.id;
    });
    expect(hit).toBe('bc-in-dialog-menu');
    await page.keyboard.press('Escape');
    await expect(menu(page, 'bc-in-dialog')).toBeHidden();
    await expect(page.locator('#dialog-state')).toHaveText('Dialog: True');
    await expectFocus(page, 'bc-in-dialog-overflow');
  });
});
