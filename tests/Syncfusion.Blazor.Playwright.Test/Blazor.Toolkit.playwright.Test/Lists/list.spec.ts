import { test, expect, type Page } from '@playwright/test';

const BASE = 'http://localhost:5000';

async function openList(page: Page, route: string) {
  await page.goto(BASE + route, { waitUntil: 'commit' });
  await expect(page.locator('#list-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
}

test.describe('List Chromium @list', () => {
  test('P-001 pointer single select', async ({ page }) => {
    await openList(page, '/list/single');
    await page.locator('[data-testid="list-item"]').nth(1).click();
    await expect(page.locator('[data-testid="list-item"]').nth(1)).toHaveAttribute('aria-selected', 'true');
  });

  test('P-002 pointer multiple toggle', async ({ page }) => {
    await openList(page, '/list/multiple');
    const item = page.locator('[data-testid="list-item"]').nth(0);
    await item.click();
    await item.click();
    await expect(item).not.toHaveAttribute('aria-selected', 'true');
  });

  test('P-004 checkbox check', async ({ page }) => {
    await openList(page, '/list/check');
    await page.locator('[data-testid="list-checkbox"]').first().check();
    await expect(page.locator('[data-testid="list-item"]').first()).not.toHaveAttribute('aria-selected', 'true');
  });

  test('P-009 nested button isolated', async ({ page }) => {
    await openList(page, '/list/nested');
    await page.locator('[data-testid="nested-button"]').first().click();
    await expect(page.locator('[data-testid="list-item"]').first()).not.toHaveAttribute('aria-selected', 'true');
  });

  test('P-013 ArrowDown selects in single', async ({ page }) => {
    await openList(page, '/list/keyboard');
    await page.locator('[data-testid="list-root"]').focus();
    await page.keyboard.press('ArrowDown');
    await expect(page.locator('[data-testid="list-item"]').nth(1)).toHaveAttribute('aria-selected', 'true');
  });

  test('T043 Tab-out and blank-area click clear focus styling without losing the active row', async ({ page }) => {
    await openList(page, '/list/keyboard');
    const root = page.locator('[data-testid="list-root"]');
    const rows = page.locator('[data-testid="list-item"]');
    const firstRow = rows.first();

    for (let index = 0; index < 20; index++) {
      if (await firstRow.evaluate(row => row === document.activeElement)) {
        break;
      }

      await page.keyboard.press('Tab');
    }

    await expect(firstRow).toBeFocused();
    await expect(firstRow).toHaveClass(/e-list-item-focused/);
    await page.keyboard.press('Tab');
    await expect(firstRow).not.toHaveClass(/e-list-item-focused/);
    await expect(firstRow).toHaveAttribute('tabindex', '0');

    await root.evaluate(element => { element.style.height = '500px'; });
    await firstRow.focus();
    await expect(firstRow).toHaveClass(/e-list-item-focused/);
    const rootBox = await root.boundingBox();
    if (rootBox === null) {
      throw new Error('SfList root has no bounding box.');
    }

    await page.mouse.click(rootBox.x + rootBox.width / 2, rootBox.y + rootBox.height - 8);
    await expect(firstRow).not.toHaveClass(/e-list-item-focused/);
    await expect(firstRow).toHaveAttribute('tabindex', '0');

    await page.keyboard.press('ArrowDown');
    await expect(rows.nth(1)).toBeFocused();
    await expect(rows.nth(1)).toHaveClass(/e-list-item-focused/);
  });

  test('T043 Drag reorder clears focus styling after clicking outside the list', async ({ page }) => {
    await openList(page, '/list/drag-focus');
    const root = page.locator('[data-testid="list-root"]');
    const rows = root.locator('[data-testid="list-item"]');
    const source = rows.filter({ hasText: 'A' });
    const target = rows.filter({ hasText: 'C' });
    const sourceBox = await source.boundingBox();
    const targetBox = await target.boundingBox();
    if (sourceBox === null || targetBox === null) {
      throw new Error('SfList drag rows have no bounding boxes.');
    }

    await page.mouse.move(sourceBox.x + sourceBox.width / 2, sourceBox.y + sourceBox.height / 2);
    await page.mouse.down();
    await page.mouse.move(targetBox.x + targetBox.width / 2, targetBox.y + targetBox.height / 2, { steps: 5 });
    await page.mouse.up();

    await expect.poll(async () => rows.allTextContents()).toEqual(['B', 'C', 'A']);
    await expect(rows.filter({ hasText: 'A' })).toHaveClass(/e-list-item-focused/);
    await page.locator('[data-testid="outside-space"]').click({ position: { x: 20, y: 20 } });
    await expect(rows.filter({ hasText: 'A' })).not.toHaveClass(/e-list-item-focused/);
    await expect(rows.filter({ hasText: 'A' })).toHaveAttribute('tabindex', '0');
  });

  test('P-021 Space checks focused row without scrolling and preserves checkbox behavior', async ({ page }) => {
    await openList(page, '/list/check');
    await page.evaluate(() => {
      document.documentElement.style.height = '3000px';
      document.body.style.height = '3000px';
      window.scrollTo(0, 700);
    });

    const row = page.locator('[data-testid="list-item"]').first();
    const checkbox = row.locator('[data-testid="list-checkbox"]');
    await row.focus();
    const scrollYBeforeSpace = await page.evaluate(() => window.scrollY);
    await page.keyboard.press('Space');

    await expect(checkbox).toBeChecked();
    await expect.poll(() => page.evaluate(() => window.scrollY)).toBe(scrollYBeforeSpace);

    await page.keyboard.press('Tab');
    await expect(checkbox).toBeFocused();
    await page.keyboard.press('Space');
    await expect(checkbox).not.toBeChecked();
  });

  test('P-022 keyboard focus and Space remain functional after reload', async ({ page }) => {
    await openList(page, '/list/check');
    await page.reload({ waitUntil: 'commit' });
    await expect(page.locator('#list-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });

    const rows = page.locator('[data-testid="list-item"]');
    const secondRow = rows.nth(1);
    await page.keyboard.press('Tab');
    for (let index = 0; index < 20; index++) {
      if (await rows.first().evaluate(row => row === document.activeElement)) {
        break;
      }

      await page.keyboard.press('Tab');
    }
    await expect(rows.first()).toBeFocused();
    await page.keyboard.press('ArrowDown');
    await expect(secondRow).toBeFocused();

    const checkbox = secondRow.locator('[data-testid="list-checkbox"]');
    await page.evaluate(() => {
      document.documentElement.style.height = '3000px';
      document.body.style.height = '3000px';
      window.scrollTo(0, 700);
    });
    const scrollYBeforeSpace = await page.evaluate(() => window.scrollY);

    await page.keyboard.press('Space');

    await expect(checkbox).toBeChecked();
    await expect.poll(() => page.evaluate(() => window.scrollY)).toBe(scrollYBeforeSpace);
  });

  test('P-023 Escape clears selection', async ({ page }) => {
    await openList(page, '/list/single');
    await page.locator('[data-testid="list-item"]').first().click();
    await page.locator('[data-testid="list-root"]').press('Escape');
    await expect(page.locator('[data-testid="list-item"]').first()).not.toHaveAttribute('aria-selected', 'true');
  });

  test('P-025 Alt+Arrow does nothing when drag is off', async ({ page }) => {
    await openList(page, '/list/keyboard');
    const first = page.locator('[data-testid="list-item-text"]').first();
    const before = await first.textContent();
    await page.locator('[data-testid="list-root"]').press('Alt+ArrowDown');
    await expect(first).toHaveText(before ?? '');
  });

  test('P-026 usable at 320px', async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await openList(page, '/list/responsive');
    await expect(page.locator('[data-testid="list-root"]')).toBeVisible();
  });

  test('P-037 RTL render', async ({ page }) => {
    await openList(page, '/list/rtl');
    await expect(page.locator('[dir="rtl"] [data-testid="list-root"]')).toBeVisible();
  });

  test('P-046 virtualized scroll stays interactive', async ({ page }) => {
    await openList(page, '/list/virtual');
    const count = await page.locator('[data-testid="list-item"]').count();
    expect(count).toBeLessThan(1000);
    await page.locator('[data-testid="list-root"]').evaluate(node => { node.scrollTop = 400; });
    await expect(page.locator('[data-testid="list-root"]')).toBeVisible();
  });

  test('P-051 hydration keeps id and role', async ({ page }) => {
    await openList(page, '/list/hydration');
    await expect(page.locator('#list-hydration')).toHaveAttribute('role', 'list');
  });

  test('P-201 filter bar absent until enabled', async ({ page }) => {
    await openList(page, '/list/opt-in');
    await expect(page.locator('[data-testid="list-filter"]')).toHaveCount(0);
    await page.locator('#enable-filter').check();
    await expect(page.locator('[data-testid="list-filter"]')).toBeVisible();
  });

  test('P-202 filter Space edits query without activating a row', async ({ page }) => {
    await openList(page, '/list/opt-in');
    await page.locator('#enable-filter').check();

    const filter = page.locator('[data-testid="list-filter"]');
    await filter.fill('Beta');
    await filter.focus();
    await page.keyboard.press('ArrowLeft');
    await page.keyboard.press('Backspace');
    await expect(filter).toHaveValue('Bea');
    await page.keyboard.type('t');
    await expect(filter).toHaveValue('Beta');
    await page.keyboard.press('End');
    await page.keyboard.press('Space');
    await expect(filter).toHaveValue('Beta ');

    await page.keyboard.press('Backspace');
    await expect(filter).toHaveValue('Beta');
    await expect(page.locator('[data-testid="list-item"]')).toHaveCount(1);
    await expect(page.locator('[data-testid="list-item"]')).toHaveAttribute('aria-selected', 'false');
  });

  test('P-200 Alt+Arrow reorders only when drag is on', async ({ page }) => {
    await openList(page, '/list/opt-in');
    await page.locator('#enable-drag').check();
    await page.locator('[data-testid="list-root"]').press('Alt+ArrowDown');
    await expect(page.locator('[data-testid="list-item-text"]').first()).toHaveText('Alpha');
  });

  test('A-001 role list', async ({ page }) => {
    await openList(page, '/list/hydration');
    await expect(page.locator('[data-testid="list-root"]')).toHaveAttribute('role', 'list');
  });

  test('A-003 role listbox', async ({ page }) => {
    await openList(page, '/list/single');
    await expect(page.locator('[data-testid="list-root"]')).toHaveAttribute('role', 'listbox');
  });
});

test.describe('List external drag @list', () => {
  // The server round trip after a release needs a moment before the lists settle.
  const texts = async (page: Page, id: string) => {
    await page.waitForTimeout(600);
    return page.locator(`#${id} [data-testid="list-item"] [data-testid="list-item-text"]`).allTextContents();
  };

  async function drag(page: Page, from: string, to: string, release = true) {
    const a = (await page.locator(from).boundingBox())!;
    const b = (await page.locator(to).boundingBox())!;
    await page.mouse.move(a.x + 8, a.y + a.height / 2);
    await page.mouse.down();
    await page.mouse.move(a.x + 30, a.y + a.height / 2, { steps: 3 });
    await page.mouse.move(b.x + 10, b.y + b.height / 2, { steps: 8 });
    await page.waitForTimeout(300);
    if (release) {
      await page.mouse.up();
    }
  }

  const row = (list: string, name: string) => `#${list} [data-testid="list-item"]:has-text("${name}")`;

  test('X-001 single item Foo to Bar inserts after the target', async ({ page }) => {
    await openList(page, '/list/external-drag');
    await drag(page, row('list-foo', 'F1'), row('list-bar', 'B1'));
    expect(await texts(page, 'list-foo')).toEqual(['F2', 'F3', 'F4']);
    expect(await texts(page, 'list-bar')).toEqual(['B1', 'F1', 'B2']);
    await expect(page.locator('.e-list-item-drop-target')).toHaveCount(0);
    await expect(page.locator('[data-testid="list-drag-preview"]')).toHaveCount(0);
  });

  test('X-008 touch long-press moves Foo item to Bar and clears drag feedback', async ({ browser }) => {
    const context = await browser.newContext({
      viewport: { width: 1280, height: 900 },
      isMobile: true,
      hasTouch: true,
      deviceScaleFactor: 1
    });

    try {
      const page = await context.newPage();
      await openList(page, '/list/external-drag');
      const source = page.locator(row('list-foo', 'F1'));
      const target = page.locator(row('list-bar', 'B1'));
      const sourceBox = await source.boundingBox();
      const targetBox = await target.boundingBox();
      if (sourceBox === null || targetBox === null) {
        throw new Error('SfList touch drag rows have no bounding boxes.');
      }

      const sourceX = sourceBox.x + sourceBox.width / 2;
      const sourceY = sourceBox.y + sourceBox.height / 2;
      const targetX = targetBox.x + targetBox.width / 2;
      const targetY = targetBox.y + targetBox.height / 2;
      const cdp = await context.newCDPSession(page);
      await page.evaluate(() => {
        (window as typeof window & { __listTouchPointerEvents?: string[] }).__listTouchPointerEvents = [];
        document.addEventListener('pointerdown', event => {
          if (event.pointerType === 'touch') {
            const item = (event.target as Element).closest('[data-testid="list-item"]');
            (window as typeof window & { __listTouchPointerEvents?: string[] }).__listTouchPointerEvents
              ?.push(`down:${item?.textContent?.trim()}`);
          }
        }, true);
      });

      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchStart',
        touchPoints: [{ id: 1, x: sourceX, y: sourceY }]
      });
      await page.waitForTimeout(700);

      const steps = 12;
      for (let step = 1; step <= steps; step++) {
        await cdp.send('Input.dispatchTouchEvent', {
          type: 'touchMove',
          touchPoints: [{
            id: 1,
            x: sourceX + ((targetX - sourceX) * step / steps),
            y: sourceY + ((targetY - sourceY) * step / steps)
          }]
        });
      }

      await page.waitForTimeout(300);
      const previewPosition = await page.locator('[data-testid="list-drag-preview"]').evaluate(element => ({
        left: Number.parseFloat((element as HTMLElement).style.left)
      }));
      expect(previewPosition.left).toBeCloseTo(targetX + 12, 0);
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
      await expect.poll(() => texts(page, 'list-bar')).toEqual(['B1', 'F1', 'B2']);

      const touchPointerEvents = await page.evaluate(
        () => (window as typeof window & { __listTouchPointerEvents?: string[] }).__listTouchPointerEvents ?? []
      );
      expect(touchPointerEvents).toContain('down:F1');
      expect.soft(await texts(page, 'list-foo')).toEqual(['F2', 'F3', 'F4']);
      expect.soft(await texts(page, 'list-bar')).toEqual(['B1', 'F1', 'B2']);
      await expect.soft(page.locator('.e-list-item-drop-target')).toHaveCount(0);
      await expect.soft(page.locator('[data-testid="list-drag-preview"]')).toHaveCount(0);
    } finally {
      await context.close();
    }
  });

  test('X-009 touch long-press reorders within the same list', async ({ browser }) => {
    const context = await browser.newContext({
      viewport: { width: 1280, height: 900 },
      isMobile: true,
      hasTouch: true,
      deviceScaleFactor: 1
    });

    try {
      const page = await context.newPage();
      await openList(page, '/list/external-drag');
      const source = page.locator(row('list-foo', 'F1'));
      const target = page.locator(row('list-foo', 'F2'));
      const sourceBox = await source.boundingBox();
      const targetBox = await target.boundingBox();
      if (sourceBox === null || targetBox === null) {
        throw new Error('SfList touch drag rows have no bounding boxes.');
      }

      const sourceX = sourceBox.x + sourceBox.width / 2;
      const sourceY = sourceBox.y + sourceBox.height / 2;
      const targetX = targetBox.x + targetBox.width / 2;
      const targetY = targetBox.y + targetBox.height / 2;
      const cdp = await context.newCDPSession(page);

      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchStart',
        touchPoints: [{ id: 1, x: sourceX, y: sourceY }]
      });
      await page.waitForTimeout(700);

      const steps = 12;
      for (let step = 1; step <= steps; step++) {
        await cdp.send('Input.dispatchTouchEvent', {
          type: 'touchMove',
          touchPoints: [{
            id: 1,
            x: sourceX + ((targetX - sourceX) * step / steps),
            y: sourceY + ((targetY - sourceY) * step / steps)
          }]
        });
      }

      await page.waitForTimeout(300);
      await expect(target).toHaveClass(/e-list-item-drop-target/);
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });

      expect(await texts(page, 'list-foo')).toEqual(['F2', 'F1', 'F3', 'F4']);
      await expect(page.locator('.e-list-item-drop-target')).toHaveCount(0);
      await expect(page.locator('[data-testid="list-drag-preview"]')).toHaveCount(0);
    } finally {
      await context.close();
    }
  });

  test('X-010 touch movement before long-press retains native scrolling', async ({ browser }) => {
    const context = await browser.newContext({
      viewport: { width: 1280, height: 900 },
      isMobile: true,
      hasTouch: true,
      deviceScaleFactor: 1
    });

    try {
      const page = await context.newPage();
      const ignoredPreventDefaultWarnings: string[] = [];
      page.on('console', message => {
        if (message.text().includes('Ignored attempt to cancel a touchmove event with cancelable=false')) {
          ignoredPreventDefaultWarnings.push(message.text());
        }
      });
      await openList(page, '/list/external-drag');
      await page.evaluate(() => {
        document.documentElement.style.height = '3000px';
        document.body.style.height = '3000px';
        window.scrollTo(0, 0);
      });

      const source = page.locator(row('list-foo', 'F1'));
      const sourceBox = await source.boundingBox();
      if (sourceBox === null) {
        throw new Error('SfList touch drag row has no bounding box.');
      }

      const x = sourceBox.x + sourceBox.width / 2;
      const y = sourceBox.y + sourceBox.height / 2;
      const cdp = await context.newCDPSession(page);

      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchStart',
        touchPoints: [{ id: 1, x, y }]
      });
      for (let step = 1; step <= 6; step++) {
        await cdp.send('Input.dispatchTouchEvent', {
          type: 'touchMove',
          touchPoints: [{ id: 1, x, y: y - (step * 20) }]
        });
        await page.waitForTimeout(20);
      }
      await page.waitForTimeout(400);
      for (let step = 1; step <= 4; step++) {
        await cdp.send('Input.dispatchTouchEvent', {
          type: 'touchMove',
          touchPoints: [{ id: 1, x, y: y - 120 - (step * 20) }]
        });
        await page.waitForTimeout(20);
      }
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });

      await expect.poll(() => page.evaluate(() => window.scrollY)).toBeGreaterThan(0);
      expect(ignoredPreventDefaultWarnings).toEqual([]);
      await expect(page.locator('[data-testid="list-drag-preview"]')).toHaveCount(0);
      expect(await texts(page, 'list-foo')).toEqual(['F1', 'F2', 'F3', 'F4']);
    } finally {
      await context.close();
    }
  });

  test('X-012 touch movement bridge has no move or leave .NET callbacks', async ({ page }) => {
    await openList(page, '/list/external-drag');
    const script = await page.evaluate(async () => {
      const response = await fetch('/_content/Syncfusion.Blazor.Toolkit/scripts/list.js');
      return await response.text();
    });

    expect(script).not.toContain("invokeMethodAsync('OnTouchDragMoveAsync'");
    expect(script).not.toContain("invokeMethodAsync('OnTouchDragLeaveAsync'");
  });

  test('X-011 stationary long-press does not start drag or leave feedback', async ({ browser }) => {
    const context = await browser.newContext({
      viewport: { width: 1280, height: 900 },
      isMobile: true,
      hasTouch: true,
      deviceScaleFactor: 1
    });

    try {
      const page = await context.newPage();
      await openList(page, '/list/external-drag');
      const source = page.locator(row('list-foo', 'F1'));
      const sourceBox = await source.boundingBox();
      if (sourceBox === null) {
        throw new Error('SfList touch drag row has no bounding box.');
      }

      const x = sourceBox.x + sourceBox.width / 2;
      const y = sourceBox.y + sourceBox.height / 2;
      const cdp = await context.newCDPSession(page);

      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchStart',
        touchPoints: [{ id: 1, x, y }]
      });
      await page.waitForTimeout(700);
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });

      await expect(page.locator('[data-testid="list-drag-preview"]')).toHaveCount(0);
      await expect(page.locator('.e-list-item-drop-target')).toHaveCount(0);
      expect(await texts(page, 'list-foo')).toEqual(['F1', 'F2', 'F3', 'F4']);
      expect(await texts(page, 'list-bar')).toEqual(['B1', 'B2']);
    } finally {
      await context.close();
    }
  });

  test('X-013 mobile touch preview uses the Razor template inside its themed list', async ({ browser }) => {
    const context = await browser.newContext({
      viewport: { width: 390, height: 844 },
      isMobile: true,
      hasTouch: true,
      deviceScaleFactor: 1
    });

    try {
      const page = await context.newPage();
      await openList(page, '/list/touch-preview');
      const list = page.locator('[data-testid="list-root"]');
      const source = list.locator('[data-key="w1"]');
      const sourceBox = await source.boundingBox();
      if (sourceBox === null) {
        throw new Error('SfList custom-template touch row has no bounding box.');
      }

      const x = sourceBox.x + sourceBox.width / 2;
      const y = sourceBox.y + sourceBox.height / 2;
      const cdp = await context.newCDPSession(page);
      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchStart',
        touchPoints: [{ id: 1, x, y }]
      });
      await page.waitForTimeout(700);
      for (let step = 1; step <= 12; step++) {
        await cdp.send('Input.dispatchTouchEvent', {
          type: 'touchMove',
          touchPoints: [{ id: 1, x: x + (step * 2), y }]
        });
      }

      const preview = page.locator('[data-testid="list-drag-preview"]');
      await expect(preview).toBeVisible();
      const previewStyles = await preview.evaluate(element => {
        const template = element.querySelector('.touch-widget-row');
        const details = template?.querySelector('.touch-widget-details');
        const list = document.querySelector('[data-testid="list-root"]');
        return {
          insideList: element.parentElement === list,
          title: template?.querySelector('strong')?.textContent,
          description: template?.querySelector('.touch-widget-details > span')?.textContent,
          layout: template ? getComputedStyle(template).display : '',
          detailsLayout: details ? getComputedStyle(details).display : '',
          detailsDirection: details ? getComputedStyle(details).flexDirection : '',
          previewColor: getComputedStyle(element).color,
          listColor: list ? getComputedStyle(list).color : '',
          previewBackground: getComputedStyle(element).backgroundColor,
          listBackground: list ? getComputedStyle(list).backgroundColor : '',
          inlineThemeSurface: (element as HTMLElement).style.getPropertyValue('--e-list-theme-surface'),
          opacity: getComputedStyle(element).opacity
        };
      });

      expect(previewStyles.insideList).toBe(true);
      expect(previewStyles.title).toBe('Weekly activity');
      expect(previewStyles.description).toBe('Team progress at a glance');
      expect(previewStyles.layout).toBe('grid');
      expect(previewStyles.detailsLayout).toBe('flex');
      expect(previewStyles.detailsDirection).toBe('column');
      expect(previewStyles.previewColor).toBe(previewStyles.listColor);
      expect(previewStyles.previewBackground).toBe(previewStyles.listBackground);
      expect(previewStyles.inlineThemeSurface).toBe('');
      expect(previewStyles.opacity).toBe('0.96');
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
      await expect(preview).toHaveCount(0);
    } finally {
      await context.close();
    }
  });

  test('X-014 touch cancellation clears pending and active drag state without dropping', async ({ browser }) => {
    const context = await browser.newContext({
      viewport: { width: 1280, height: 900 },
      isMobile: true,
      hasTouch: true,
      deviceScaleFactor: 1
    });

    try {
      const page = await context.newPage();
      await openList(page, '/list/external-drag');
      const source = page.locator(row('list-foo', 'F1'));
      const target = page.locator(row('list-bar', 'B1'));
      const sourceBox = await source.boundingBox();
      const targetBox = await target.boundingBox();
      if (sourceBox === null || targetBox === null) {
        throw new Error('SfList touch drag rows have no bounding boxes.');
      }

      const sourceX = sourceBox.x + sourceBox.width / 2;
      const sourceY = sourceBox.y + sourceBox.height / 2;
      const targetX = targetBox.x + targetBox.width / 2;
      const targetY = targetBox.y + targetBox.height / 2;
      const cdp = await context.newCDPSession(page);

      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchStart',
        touchPoints: [{ id: 1, x: sourceX, y: sourceY }]
      });
      await page.waitForTimeout(100);
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchCancel', touchPoints: [] });
      await page.waitForTimeout(400);
      await expect(page.locator('[data-testid="list-drag-preview"]')).toHaveCount(0);

      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchStart',
        touchPoints: [{ id: 2, x: sourceX, y: sourceY }]
      });
      await page.waitForTimeout(700);
      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchMove',
        touchPoints: [{ id: 2, x: targetX, y: targetY }]
      });
      await expect(target).toHaveClass(/e-list-item-drop-target/);
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchCancel', touchPoints: [] });

      await expect(page.locator('[data-testid="list-drag-preview"]')).toHaveCount(0);
      await expect(page.locator('.e-list-item-drop-target')).toHaveCount(0);
      await expect(source).not.toHaveClass(/e-list-item-dragging/);
      expect(await texts(page, 'list-foo')).toEqual(['F1', 'F2', 'F3', 'F4']);
      expect(await texts(page, 'list-bar')).toEqual(['B1', 'B2']);
    } finally {
      await context.close();
    }
  });

  test('X-015 touch drag-start callback errors are reported and cleaned up', async ({ browser }) => {
    const context = await browser.newContext({
      viewport: { width: 1280, height: 900 },
      isMobile: true,
      hasTouch: true,
      deviceScaleFactor: 1
    });

    try {
      const page = await context.newPage();
      const callbackErrors: string[] = [];
      page.on('console', message => {
        if (message.type() === 'error') {
          callbackErrors.push(message.text());
        }
      });
      await openList(page, '/list/external-drag?throwStart=true');
      const source = page.locator(row('list-foo', 'F1'));
      const sourceBox = await source.boundingBox();
      if (sourceBox === null) {
        throw new Error('SfList touch drag row has no bounding box.');
      }

      const x = sourceBox.x + sourceBox.width / 2;
      const y = sourceBox.y + sourceBox.height / 2;
      const cdp = await context.newCDPSession(page);
      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchStart',
        touchPoints: [{ id: 1, x, y }]
      });
      await page.waitForTimeout(700);
      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchMove',
        touchPoints: [{ id: 1, x: x + 20, y }]
      });

      await expect.poll(() => callbackErrors.some(message =>
        message.includes('SfList touch drag start failed.'))).toBe(true);
      await expect(page.locator('[data-testid="list-drag-preview"]')).toHaveCount(0);
      await expect(source).not.toHaveClass(/e-list-item-dragging/);
      expect(await texts(page, 'list-foo')).toEqual(['F1', 'F2', 'F3', 'F4']);
    } finally {
      await context.close();
    }
  });

  test('X-016 touch drop callback errors are reported and cleaned up', async ({ browser }) => {
    const context = await browser.newContext({
      viewport: { width: 1280, height: 900 },
      isMobile: true,
      hasTouch: true,
      deviceScaleFactor: 1
    });

    try {
      const page = await context.newPage();
      const callbackErrors: string[] = [];
      page.on('console', message => {
        if (message.type() === 'error') {
          callbackErrors.push(message.text());
        }
      });
      await openList(page, '/list/external-drag?throwDrop=true');
      const source = page.locator(row('list-foo', 'F1'));
      const target = page.locator(row('list-bar', 'B1'));
      const sourceBox = await source.boundingBox();
      const targetBox = await target.boundingBox();
      if (sourceBox === null || targetBox === null) {
        throw new Error('SfList touch drag rows have no bounding boxes.');
      }

      const sourceX = sourceBox.x + sourceBox.width / 2;
      const sourceY = sourceBox.y + sourceBox.height / 2;
      const targetX = targetBox.x + targetBox.width / 2;
      const targetY = targetBox.y + targetBox.height / 2;
      const cdp = await context.newCDPSession(page);
      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchStart',
        touchPoints: [{ id: 1, x: sourceX, y: sourceY }]
      });
      await page.waitForTimeout(700);
      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchMove',
        touchPoints: [{ id: 1, x: targetX, y: targetY }]
      });
      await expect(target).toHaveClass(/e-list-item-drop-target/);
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });

      await expect.poll(() => callbackErrors.some(message =>
        message.includes('SfList touch drag end failed.'))).toBe(true);
      await expect(page.locator('[data-testid="list-drag-preview"]')).toHaveCount(0);
      await expect(page.locator('.e-list-item-drop-target')).toHaveCount(0);
      expect(await texts(page, 'list-foo')).toEqual(['F1', 'F2', 'F3', 'F4']);
      expect(await texts(page, 'list-bar')).toEqual(['B1', 'B2']);
    } finally {
      await context.close();
    }
  });

  test('X-002 batch shows a count badge and moves in display order', async ({ page }) => {
    await openList(page, '/list/external-drag');
    await page.locator(row('list-foo', 'F3')).click();
    await page.locator(row('list-foo', 'F1')).click();
    await drag(page, row('list-foo', 'F3'), row('list-bar', 'B1'), false);
    await expect(page.locator('[data-testid="list-drag-badge"]')).toHaveText('2');
    await expect(page.locator(row('list-bar', 'B1'))).toHaveClass(/e-list-item-drop-target/);
    await page.mouse.up();
    expect(await texts(page, 'list-bar')).toEqual(['B1', 'F1', 'F3', 'B2']);
    await expect(page.locator('[data-testid="list-drag-badge"]')).toHaveCount(0);
  });

  test('X-003 Bar to Empty then Empty back to Foo', async ({ page }) => {
    await openList(page, '/list/external-drag');
    await drag(page, row('list-bar', 'B1'), '#list-empty [data-testid="list-empty"]', false);
    await expect(page.locator('#list-empty .e-list-empty-drop-target')).toHaveCount(1);
    await page.mouse.up();
    expect(await texts(page, 'list-empty')).toEqual(['B1']);
    await drag(page, row('list-empty', 'B1'), row('list-foo', 'F4'));
    expect(await texts(page, 'list-foo')).toEqual(['F1', 'F2', 'F3', 'F4', 'B1']);
  });

  test('X-004 same-list drop on the next item inserts after it', async ({ page }) => {
    await openList(page, '/list/external-drag');
    await drag(page, row('list-foo', 'F1'), row('list-foo', 'F2'));
    expect(await texts(page, 'list-foo')).toEqual(['F2', 'F1', 'F3', 'F4']);
  });

  test('X-005 same-list cross-group drop is rejected', async ({ page }) => {
    await openList(page, '/list/external-drag');
    await drag(page, row('list-foo', 'F1'), row('list-foo', 'F3'));
    expect(await texts(page, 'list-foo')).toEqual(['F1', 'F2', 'F3', 'F4']);
  });

  test('X-006 release over blank space clears feedback and drops nothing', async ({ page }) => {
    await openList(page, '/list/external-drag');
    await drag(page, row('list-foo', 'F1'), row('list-foo', 'F2'), false);
    await page.mouse.move(600, 650, { steps: 5 });
    await page.waitForTimeout(300);
    await page.mouse.up();
    expect(await texts(page, 'list-foo')).toEqual(['F1', 'F2', 'F3', 'F4']);
    await expect(page.locator('[data-testid="list-drag-preview"]')).toHaveCount(0);
  });

  test('X-007 lists configured for nested data never drag or receive drops', async ({ page }) => {
    await openList(page, '/list/external-drag');
    await drag(page, row('list-field', 'P1'), row('list-field', 'P2'), false);
    await expect(page.locator('[data-testid="list-drag-preview"]')).toHaveCount(0);
    await page.mouse.up();
    await drag(page, row('list-foo', 'F1'), row('list-selector', 'S1'));
    expect(await texts(page, 'list-selector')).toEqual(['S1', 'S2']);
    expect(await texts(page, 'list-foo')).toEqual(['F1', 'F2', 'F3', 'F4']);
  });
});
