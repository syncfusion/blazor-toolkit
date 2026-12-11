// Screenshot checks for the samples AppBar page.
// A missing scoped stylesheet leaves the bar as stacked plain text. These
// assertions fail that render: the host must be one row at the contract height.

import { test, expect, type Page } from '@playwright/test';

const HOST = process.env.APPBAR_SAMPLES_URL ?? 'http://localhost:5000';

async function openDemos(page: Page, route: string) {
  await page.setViewportSize({ width: 1440, height: 900 });
  await page.goto(`${HOST}${route}`, { waitUntil: 'domcontentloaded', timeout: 60000 });
  await expect(page.locator('#appbar-ready')).toHaveAttribute('data-ready', 'true', { timeout: 20000 });
  await expect(page.getByTestId('appbar-root').first()).toBeVisible({ timeout: 20000 });
}

function contrastRatio(foreground: string, background: string) {
  const luminance = (color: string) => {
    const channels = color.match(/\d+(?:\.\d+)?/g)?.slice(0, 3).map(Number);
    if (!channels || channels.length !== 3) {
      throw new Error(`Could not read RGB color ${color}.`);
    }

    const linearChannels = channels.map((channel) => {
      const value = channel / 255;
      return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
    });
    return 0.2126 * linearChannels[0] + 0.7152 * linearChannels[1] + 0.0722 * linearChannels[2];
  };
  const values = [luminance(foreground), luminance(background)].sort((left, right) => right - left);
  return (values[0] + 0.05) / (values[1] + 0.05);
}

async function visibleBar(bar: ReturnType<Page['locator']>) {
  await bar.scrollIntoViewIfNeeded();
  await expect(bar).toBeVisible();
  return bar;
}

test.describe('AppBar rendered layout @appbar', () => {
  test('primary bar is a single 56px row, not stacked text', async ({ page }) => {
    await openDemos(page, '/appbar/basic');
    const bar = await visibleBar(page.getByTestId('appbar-root').first());
    await expect(bar).toHaveClass(/e-appbar/);
    await expect(bar).toHaveClass(/e-primary/);
    await expect(bar.getByTestId('appbar-title')).toHaveText('Toolkit');

    const layout = await bar.evaluate((el) => {
      const content = el.querySelector('[data-testid="appbar-content"]');
      const style = getComputedStyle(el);
      const contentStyle = content ? getComputedStyle(content) : null;
      return {
        hostDisplay: style.display,
        hostHeight: el.getBoundingClientRect().height,
        hostBackground: style.backgroundColor,
        contentDisplay: contentStyle?.display ?? '',
        contentDirection: contentStyle?.flexDirection ?? '',
        scopeAttribute: [...el.attributes].some(attribute => attribute.name.startsWith('b-')),
      };
    });
    expect(layout.hostDisplay).toBe('flex');
    expect(layout.hostHeight).toBeGreaterThanOrEqual(48);
    expect(layout.hostHeight).toBeLessThanOrEqual(64);
    expect(layout.hostBackground).not.toBe('rgba(0, 0, 0, 0)');
    expect(layout.contentDisplay).toBe('flex');
    expect(layout.contentDirection).toBe('row');
    expect(layout.scopeAttribute).toBe(true);

  });

  test('templated title, leading content, and action keep their layout', async ({ page }) => {
    await openDemos(page, '/appbar/templates');
    const bar = await visibleBar(page.getByTestId('appbar-root').first());
    await expect(bar.getByTestId('appbar-title')).toHaveText('Templated');
    await expect(bar.locator('.e-appbar-leading')).toContainText('Brand');
    const layout = await bar.evaluate((el) => ({
      display: getComputedStyle(el).display,
      contentDisplay: getComputedStyle(el.querySelector('[data-testid="appbar-content"]')!).display,
    }));
    expect(layout.display).toBe('flex');
    expect(layout.contentDisplay).toBe('flex');
  });

  test('bottom bar is a footer pinned in its frame', async ({ page }) => {
    await openDemos(page, '/appbar/bottom');
    const bar = await visibleBar(page.locator('footer[data-testid="appbar-root"]'));
    await expect(bar).toHaveClass(/e-appbar-bottom/);
    await expect(bar).toHaveText(/Bottom/);
    const box = await bar.boundingBox();
    expect(box).not.toBeNull();
    expect(box!.height).toBeGreaterThanOrEqual(48);
    expect(box!.height).toBeLessThanOrEqual(64);
  });

  test('V-APPBAR-001 primary screenshot matches the AppBar render', async ({ page }) => {
    await openDemos(page, '/appbar/basic');
    const bar = await visibleBar(page.getByTestId('appbar-root').first());
    await expect(bar).toHaveScreenshot('v-appbar-001-primary.png', {
      animations: 'disabled',
      caret: 'hide',
      maxDiffPixelRatio: 0.02,
    });
  });

  test('V-APPBAR-015 RTL screenshot matches the AppBar render', async ({ page }) => {
    await openDemos(page, '/appbar/rtl');
    const bar = await visibleBar(page.getByTestId('appbar-root').first());
    await expect(bar).toHaveScreenshot('v-appbar-015-rtl.png', {
      animations: 'disabled',
      caret: 'hide',
      maxDiffPixelRatio: 0.02,
    });
  });

  test('V-APPBAR-025 contextual screenshot matches the AppBar render', async ({ page }) => {
    await openDemos(page, '/appbar/contextual-active');
    const bar = await visibleBar(page.getByTestId('appbar-root').first());
    await expect(bar).toHaveScreenshot('v-appbar-025-contextual.png', {
      animations: 'disabled',
      caret: 'hide',
      maxDiffPixelRatio: 0.02,
    });
  });

  test('V-APPBAR-020 lifted/hidden scroll screenshot state is visible', async ({ page }) => {
    await openDemos(page, '/appbar/scroll');
    const bar = await visibleBar(page.getByTestId('appbar-root').filter({ hasText: 'Scroll' }).first());
    await page.locator('#scroll-region').evaluate((element) => {
      element.scrollTop = 80;
    });
    await expect(bar).toHaveScreenshot('v-appbar-020-scroll-lifted.png', {
      animations: 'disabled',
      caret: 'hide',
      maxDiffPixelRatio: 0.02,
    });
  });

});

test('Info AppBar title meets WCAG AA contrast', async ({ page }) => {
  await page.setViewportSize({ width: 1440, height: 900 });
  await page.goto(`${HOST}/appbar/showcase`, { waitUntil: 'domcontentloaded', timeout: 60000 });
  await expect(page.locator('#appbar-showcase')).toHaveAttribute('data-ready', 'true', { timeout: 60000 });

  const title = page.getByText('Theme variant', { exact: true });
  const appBar = page.locator('.e-appbar').filter({ has: title });
  await expect(appBar).toHaveCount(1);
  await expect(title).toBeVisible();

  await appBar.evaluate((element) => {
    element.classList.remove('e-primary');
    element.classList.add('e-info');
  });
  await page.waitForTimeout(250);

  const colors = await title.evaluate((element) => {
    const appBar = element.closest<HTMLElement>('.e-appbar');
    if (!appBar) {
      throw new Error('The Info AppBar title is not inside an AppBar.');
    }

    return {
      foreground: getComputedStyle(element).color,
      background: getComputedStyle(appBar).backgroundColor,
    };
  });
  expect(contrastRatio(colors.foreground, colors.background), `text ${colors.foreground} on ${colors.background}`)
    .toBeGreaterThanOrEqual(4.5);
});
