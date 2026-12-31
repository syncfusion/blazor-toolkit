import { type Page } from '@playwright/test';
import { test, expect, openPage } from './helpers';

// Main Breadcrumb samples and overflow lifecycle coverage (R17.12; P-TBC-186 – P-TBC-190).
//
// The demo lives in the main samples app, not the Playwright samples app. Start it first:
//
//   dotnet run --project samples/Blazor.Toolkit.Samples/Blazor.Toolkit.Samples.csproj -c Release --urls http://localhost:5010
//
// Set BREADCRUMB_SAMPLES_URL to use another address.

const SAMPLES = process.env.BREADCRUMB_SAMPLES_URL ?? 'http://localhost:5010';
const PAGE = `${SAMPLES}/navigations/breadcrumb`;

async function openSamples(page: Page): Promise<void> {
  // App.razor links two demo stylesheets that the samples app does not ship (css/calendar-demo.css,
  // css/textbox-demo.css). Their 404 console errors are a samples-shell defect unrelated to Breadcrumb, so they are
  // served empty here; every other console or page error still fails the test.
  await page.route(/\/css\/(calendar|textbox)-demo\.css$/, (r) => r.fulfill({ status: 200, contentType: 'text/css', body: '' }));
  await page.goto(PAGE);
  await expect(page.locator('#bc-overflow-responsive')).toBeVisible();
}

async function openOverflowTestPage(page: Page): Promise<void> {
  await openPage(page, '/breadcrumb/overflow');
}

function overflowMode(page: Page) {
  return page.getByLabel('Overflow mode');
}

/** Selects a mode, retrying until the interactive runtime updates the live root class. */
async function selectMode(page: Page, mode: string): Promise<void> {
  const token = mode === 'Hide' ? 'hidden' : mode.toLowerCase();
  const root = page.locator('#bc-overflow-responsive');
  await expect(async () => {
    await overflowMode(page).selectOption(mode);
    await expect(root).toHaveClass(new RegExp(`(^|\\s)e-breadcrumb-mode-${token}(\\s|$)`), { timeout: 1000 });
  }).toPass({ timeout: 30000 });
}

function overflowLog(page: Page) {
  return page.locator('#log > li');
}

test.describe('Breadcrumb overflow demo', () => {
  test('P-TBC-186 the demo mode dropdown sets the root class for all six modes', async ({ page }) => {
    await openSamples(page);
    for (const mode of ['None', 'Hide', 'Menu', 'Wrap', 'Scroll', 'Collapsed']) {
      await selectMode(page, mode);
      const token = mode === 'Hide' ? 'hidden' : mode.toLowerCase();
      await expect(page.locator('#bc-overflow-responsive')).toHaveClass(new RegExp(`(^|\\s)e-breadcrumb-mode-${token}(\\s|$)`));
      await expect(overflowMode(page)).toHaveValue(mode);
    }
    const demo = sampleSection(page, 'bc-overflow-responsive');
    await selectMode(page, 'None');
    const root = page.locator('#bc-overflow-responsive');
    await root.getByRole('button', { name: 'Products' }).click();
    await expect(crumbs(page, 'bc-overflow-responsive')).toHaveText(['Home', 'Products']);
    await demo.getByRole('spinbutton').fill('5');
    await demo.getByRole('button', { name: 'Reset' }).click();
    await expect(overflowMode(page)).toHaveValue('None');
    await expect(demo.getByRole('spinbutton')).toHaveValue('3');
    await expect(root).toHaveClass(/e-breadcrumb-mode-none/);
    await expect(crumbs(page, 'bc-overflow-responsive')).toHaveText([
      'Home',
      'Products',
      'Computers',
      'Laptops',
      'Ultrabooks',
      'Enterprise 14',
    ]);
  });

  test('P-TBC-187 the main demo defaults to None, exposes no placement control, and opens Menu with SfPopup defaults', async ({ page }) => {
    await page.setViewportSize({ width: 540, height: 900 });
    await openSamples(page);
    const root = page.locator('#bc-overflow-responsive');
    await expect(root).toHaveClass(/e-breadcrumb-mode-none/);
    await expect(root.locator('ol.e-breadcrumb-list:not(.e-breadcrumb-measure) > li')).toHaveCount(6);
    const overflowDemo = page.locator('.preview-section').filter({ has: page.locator('.breadcrumb-overflow-stage') });
    await expect(overflowDemo.getByText('Menu placement', { exact: true })).toHaveCount(0);
    await expect(async () => {
      await overflowMode(page).selectOption('Menu');
      await expect(root).toHaveClass(/e-breadcrumb-mode-menu/, { timeout: 1000 });
    }).toPass({ timeout: 30000 });
    const trigger = root.getByRole('button', { name: 'Show more breadcrumb items' });
    await trigger.click();
    await expect(trigger).toHaveAttribute('aria-expanded', 'true');
    const menu = page.locator('#bc-overflow-responsive-menu');
    await expect(menu).toBeVisible();
    const stage = overflowDemo.locator('.breadcrumb-overflow-stage');
    const stageOverflow = await stage.evaluate((element) => ({
      clientWidth: element.clientWidth,
      scrollWidth: element.scrollWidth,
    }));
    expect(stageOverflow.scrollWidth).toBeLessThanOrEqual(stageOverflow.clientWidth);
    const box = (await menu.boundingBox())!;
    const viewport = page.viewportSize()!;
    expect(box.x).toBeGreaterThanOrEqual(-1);
    expect(box.y).toBeGreaterThanOrEqual(-1);
    expect(box.x + box.width).toBeLessThanOrEqual(viewport.width + 1);
    expect(box.y + box.height).toBeLessThanOrEqual(viewport.height + 1);
  });

  test('P-TBC-188 Cancel opening keeps the overflow closed and logs the cancelled request', async ({ page }) => {
    await openOverflowTestPage(page);
    await page.locator('#cancel-open').check();
    const trigger = page.locator('#bc-menu-overflow');
    await trigger.click();
    await expect(overflowLog(page).first()).toHaveText('opening');
    await expect(trigger).toHaveAttribute('aria-expanded', 'false');
    await expect(page.locator('#bc-menu-menu')).toHaveCount(0);
    await expect(overflowLog(page).filter({ hasText: /^opened$/ })).toHaveCount(0);
  });

  test('P-TBC-189 Cancel closing keeps the menu open on Escape and logs the cancelled request with its reason', async ({ page }) => {
    await openOverflowTestPage(page);
    await page.locator('#cancel-close').check();
    const trigger = page.locator('#bc-menu-overflow');
    await trigger.click();
    await expect(trigger).toHaveAttribute('aria-expanded', 'true');
    await expect(page.locator('#bc-menu-menu')).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(overflowLog(page).filter({ hasText: /^closing:Escape$/ })).toHaveCount(1);
    await expect(trigger).toHaveAttribute('aria-expanded', 'true');
    await expect(page.locator('#bc-menu-menu')).toBeVisible();
    await expect(overflowLog(page).filter({ hasText: /^closed:/ })).toHaveCount(0);
  });

  test('P-TBC-190 the overflow demo has no Show, Hide or Toggle button', async ({ page }) => {
    await openSamples(page);
    const demo = sampleSection(page, 'bc-overflow-responsive');
    await expect(demo).toHaveCount(1);
    const demoButtons = demo.locator('button:not(.e-breadcrumb button)');
    await expect(demoButtons.filter({ hasText: /\b(Show|Hide|Toggle)\b/ })).toHaveCount(0);
    for (const name of ['Show overflow', 'Hide overflow', 'Toggle overflow']) {
      await expect(demo.getByRole('button', { name, exact: true })).toHaveCount(0);
    }
  });
});

// The other eight demos of the catalog page (R17.8, R17.13, R17.14; P-TBC-191 – P-TBC-200).

/** Opens the page and waits until the interactive runtime handles clicks (an overflow mode round trip). */
async function openInteractive(page: Page): Promise<void> {
  await openSamples(page);
  await selectMode(page, 'Scroll');
  await selectMode(page, 'None');
}

/** The visible list of a breadcrumb root (the off-screen measuring copy is excluded). */
function visible(page: Page, id: string) {
  return page.locator(`#${id} ol.e-breadcrumb-list:not(.e-breadcrumb-measure)`);
}

/** Visible crumb texts of a breadcrumb root, in DOM order. */
function crumbs(page: Page, id: string) {
  return visible(page, id).locator(':scope > li .e-breadcrumb-text');
}

function current(page: Page, id: string) {
  return visible(page, id).locator('[aria-current="page"]');
}

function sampleSection(page: Page, id: string) {
  return page.locator('.preview-section', { has: page.locator(`#${id}`) });
}

test.describe('Breadcrumb toolbar layout', () => {
  test('sample controls appear above the breadcrumb instead of beside it', async ({ page }) => {
    await page.route(/\/css\/(calendar|textbox)-demo\.css$/, (r) => r.fulfill({ status: 200, contentType: 'text/css', body: '' }));
    await page.goto(`${SAMPLES}/navigations/breadcrumb`);

    for (const id of ['bc-active-disabled-items', 'bc-navigation', 'bc-template-item', 'bc-datasource']) {
      const sample = sampleSection(page, id);
      const toolbar = sample.locator('.breadcrumb-demo-toolbar');
      const breadcrumb = sample.locator(`#${id}`);
      await expect(toolbar).toBeVisible();
      await expect(breadcrumb).toBeVisible();

      const toolbarBox = await toolbar.boundingBox();
      const breadcrumbBox = await breadcrumb.boundingBox();
      expect(toolbarBox).not.toBeNull();
      expect(breadcrumbBox).not.toBeNull();
      expect(toolbarBox!.y + toolbarBox!.height, `${id} toolbar must be above the breadcrumb`).toBeLessThanOrEqual(breadcrumbBox!.y + 4);
    }

    const events = page.locator('.preview-section', { has: page.locator('.breadcrumb-event-log') });
    const eventBreadcrumbBox = await events.locator('#bc-events').boundingBox();
    const eventLogBox = await events.locator('.breadcrumb-event-log').boundingBox();
    expect(eventBreadcrumbBox).not.toBeNull();
    expect(eventLogBox).not.toBeNull();
    expect(eventBreadcrumbBox!.y + eventBreadcrumbBox!.height).toBeLessThanOrEqual(eventLogBox!.y);

    const overflow = sampleSection(page, 'bc-overflow-responsive');
    const overflowToolbar = overflow.locator('.breadcrumb-demo-toolbar');
    const overflowBreadcrumb = overflow.locator('#bc-overflow-responsive');
    const overflowToolbarBox = await overflowToolbar.boundingBox();
    const overflowBreadcrumbBox = await overflowBreadcrumb.boundingBox();
    expect(overflowToolbarBox).not.toBeNull();
    expect(overflowBreadcrumbBox).not.toBeNull();
    expect(overflowToolbarBox!.y + overflowToolbarBox!.height).toBeLessThanOrEqual(overflowBreadcrumbBox!.y + 4);
  });
});

const DEMO_ROOTS = [
  'bc-default',
  'bc-icons-on',
  'bc-active-disabled-items',
  'bc-navigation',
  'bc-overflow-responsive',
  'bc-template-item',
  'bc-datasource',
  'bc-file-explorer',
  'bc-events',
];

test.describe('Breadcrumb demo settings sidebars', () => {
  test('icons and playground sidebars start open and toggle with accessible settings buttons', async ({ page }) => {
    await openSamples(page);

    await expect(page.locator('.breadcrumb-demo-card')).toHaveCount(0);
    for (const id of ['bc-icons-settings', 'bc-playground-settings']) {
      const sidebar = page.locator(`#${id}`);
      await expect(sidebar).toBeVisible();
      const button = page.locator(`[aria-controls="${id}"]`);
      await expect(button).toHaveAttribute('aria-expanded', 'true');
      await button.click();
      await expect(button).toHaveAttribute('aria-expanded', 'false');
      await button.click();
      await expect(button).toHaveAttribute('aria-expanded', 'true');
      await expect(sidebar).toBeVisible();
    }

    await expect(page.locator('#bc-overflow-settings')).toHaveCount(0);
    await expect(page.locator('#bc-icons-on')).toBeVisible();
    await expect(page.locator('#bc-overflow-responsive')).toBeVisible();
    await expect(page.locator('.breadcrumb-playground-preview .e-breadcrumb')).toBeVisible();
    await expect(page.locator('.breadcrumb-demo-info-card')).toHaveCount(0);

    for (const [sidebarId, previewSelector, breadcrumbSelector] of [
      ['bc-default', '.preview-host', '#bc-default'],
      ['bc-icons-settings', '.breadcrumb-demo-live-preview', '#bc-icons-on'],
      ['bc-overflow-responsive', '.breadcrumb-demo-live-preview', '#bc-overflow-responsive'],
      ['bc-playground-settings', '.breadcrumb-playground-preview', '.e-breadcrumb'],
    ]) {
      const sample = sampleSection(page, sidebarId);
      const preview = sample.locator(previewSelector);
      const breadcrumb = sample.locator(breadcrumbSelector);
      await expect(async () => {
        const previewBox = await preview.boundingBox();
        const breadcrumbBox = await breadcrumb.boundingBox();
        expect(previewBox).not.toBeNull();
        expect(breadcrumbBox).not.toBeNull();
        const centerOffset = Math.abs((previewBox!.x + previewBox!.width / 2) - (breadcrumbBox!.x + breadcrumbBox!.width / 2));
        expect(centerOffset, `${sidebarId} preview is offset ${centerOffset}px from center`).toBeLessThanOrEqual(4);
      }).toPass({ timeout: 3000 });
    }
  });

  test('sidebar controls update the breadcrumb previews without removing trails', async ({ page }) => {
    await openSamples(page);

    const iconsCard = sampleSection(page, 'bc-icons-settings');
    await iconsCard.locator('#bc-icons-appearance').selectOption('Outline');
    await iconsCard.locator('#bc-icons-display-mode').selectOption('TextOnly');
    await expect(page.locator('#bc-icons-off')).toBeVisible();
    await expect(page.locator('#bc-icons-off')).toContainText('Home');
    await expect(page.locator('#bc-icons-off')).toContainText('Products');
    await expect(page.locator('#bc-icons-off')).toContainText('Details');
    await expect(iconsCard.getByText('Show icons', { exact: true })).toHaveCount(0);
    await expect(iconsCard.locator('.e-btn-group')).toHaveCount(0);

    const overflowCard = sampleSection(page, 'bc-overflow-responsive');
    const overflowToolbar = overflowCard.locator('.breadcrumb-demo-toolbar');
    await expect(overflowToolbar).toBeVisible();
    await expect(overflowToolbar.getByRole('spinbutton')).toHaveCount(1);
    const overflowControls = overflowToolbar.locator('.breadcrumb-overflow-control');
    const modeControl = overflowControls.nth(0).locator('select');
    const maxItemsControl = overflowToolbar.locator('.breadcrumb-overflow-numeric');
    const modeBox = (await modeControl.boundingBox())!;
    const maxItemsBox = (await maxItemsControl.boundingBox())!;
    expect(Math.abs(modeBox.width - maxItemsBox.width)).toBeLessThanOrEqual(1);
    expect(Math.abs(modeBox.height - maxItemsBox.height)).toBeLessThanOrEqual(1);
    await overflowCard.getByLabel('Overflow mode').selectOption('Scroll');
    await expect(page.locator('#bc-overflow-responsive')).toHaveClass(/e-breadcrumb-mode-scroll/);
    await expect(overflowCard.getByRole('slider', { name: 'Available breadcrumb width' })).toHaveCount(0);
    await expect(overflowCard.locator('.breadcrumb-overflow-stage')).toHaveCSS('width', '450px');
    await expect(page.locator('#bc-overflow-responsive')).toContainText('Enterprise 14');
    const stageBox = (await overflowCard.locator('.breadcrumb-overflow-stage').boundingBox())!;
    const toolbarBox = (await overflowToolbar.boundingBox())!;
    expect(stageBox.width).toBe(450);
    expect(stageBox.y - (toolbarBox.y + toolbarBox.height)).toBeLessThanOrEqual(16);

    const dataBound = sampleSection(page, 'bc-datasource');
    const buttonGroups = dataBound.locator('.e-btn-group');
    await expect(buttonGroups).toHaveCount(2);
    const itemActions = buttonGroups.nth(1);
    await itemActions.getByRole('button', { name: 'Add item', exact: true }).click();
    await expect(dataBound.locator('#bc-datasource')).toContainText('Section 1');
    await itemActions.getByRole('button', { name: 'Remove item', exact: true }).click();
    await expect(dataBound.locator('#bc-datasource')).not.toContainText('Section 1');

    const playground = sampleSection(page, 'bc-playground-settings');
    await playground.getByLabel('Home label').fill('Dashboard');
    await playground.getByLabel('Section label').fill('Catalog');
    await playground.getByLabel('Maximum items').fill('4');
    await expect(playground.locator('.e-breadcrumb')).toContainText('Dashboard');
    await expect(playground.locator('.e-breadcrumb')).toContainText('Catalog');
  });
});

test.describe('Breadcrumb catalog demos', () => {
  test('T-033 Static SSR preview loads Breadcrumb styles from the global stylesheet', async ({ page }) => {
    await page.route(/\/css\/(calendar|textbox)-demo\.css$/, (route) =>
      route.fulfill({ status: 200, contentType: 'text/css', body: '' }));
    await page.route(/\/favicon\.ico$/, (route) =>
      route.fulfill({ status: 200, contentType: 'image/x-icon', body: '' }));
    await page.route(/syncfusion\.boldagent\.ai/, (route) =>
      route.fulfill({ status: 200, contentType: 'application/javascript', body: '' }));
    await page.route(/\/_framework\/dotnet-browser-tools\/hot-reload-settings\.json$/, (route) =>
      route.fulfill({ status: 200, contentType: 'application/json', body: '{}' }));
    const cssResponse = await page.request.get(`${SAMPLES}/css/breadcrumb.css`);
    expect(cssResponse.status()).toBe(200);

    await page.goto(`${SAMPLES}/ssr-preview?demo=Blazor.Toolkit.Samples.Client.Pages.Demos.Navigations.Breadcrumb.OverflowDemo`);

    const host = page.locator('.ssr-preview-host');
    await expect(host).toHaveClass(/breadcrumb-demo-page/);
    const sample = host.locator('.breadcrumb-demo-sample');
    await expect(sample).toBeVisible();
    await expect(sample).toHaveCSS('display', 'flex');
  });

  test('follow-up: navigation is disabled across the remaining catalog demos', async ({ page }) => {
    await openSamples(page);

    for (const id of [
      'bc-default',
      'bc-icons-on',
      'bc-active-disabled-items',
      'bc-overflow-responsive',
      'bc-template-item',
      'bc-datasource',
      'bc-file-explorer',
    ]) {
      await expect(page.locator(`#${id} a`)).toHaveCount(0);
    }

    await page.getByRole('radio', { name: 'SeparatorTemplate' }).click();
    await expect(page.locator('#bc-template-separator a')).toHaveCount(0);

    await expect(page.locator('#bc-navigation a').first()).toBeVisible();
    await expect(page.locator('#bc-events a').first()).toBeVisible();
  });

  test('P-TBC-205 Basic Breadcrumb demo uses the Default theme color without an override', async ({ page }) => {
    await openSamples(page);
    const root = page.locator('#bc-default');
    await expect(root).toBeVisible();
    await expect(root).toHaveClass(/e-breadcrumb-theme-default/);
  });

  test('P-TBC-206 Explore catalog opens the Breadcrumb sample route with its own illustration', async ({ page }) => {
    await page.goto(`${SAMPLES}/explore`);
    const card = page.locator('.sf-component-card').filter({ hasText: 'Breadcrumb' });
    await expect(card).toHaveCount(1);
    await expect(async () => {
      const targetPath = await card.evaluate((element) => new URL((element as HTMLAnchorElement).href).pathname);
      expect(targetPath).toBe('/navigations/breadcrumb');
    }).toPass({ timeout: 30000 });
    const preview = card.locator('.sf-component-preview-img');
    await expect(preview).toHaveAttribute('src', /svg-light\/Breadcrumb\.svg$/);
    await expect(preview).toHaveJSProperty('naturalWidth', 300);
  });

  test('P-TBC-191 Default demo renders its trail with the final item current', async ({ page }) => {
    await openInteractive(page);
    await expect(crumbs(page, 'bc-default')).toHaveText(['Home', 'Components', 'Breadcrumb']);
    await expect(current(page, 'bc-default')).toHaveText('Breadcrumb');
    const demo = sampleSection(page, 'bc-default');
    await visible(page, 'bc-default').getByRole('button', { name: 'Components' }).click();
    await expect(current(page, 'bc-default')).toHaveText('Components');
    await demo.getByRole('button', { name: 'Reset' }).click();
    await expect(crumbs(page, 'bc-default')).toHaveText(['Home', 'Components', 'Breadcrumb']);
    await expect(current(page, 'bc-default')).toHaveText('Breadcrumb');
  });

  test('Default demo updates the active ancestor and truncates its trail without navigation', async ({ page }) => {
    await openInteractive(page);
    const root = page.locator('#bc-default');
    const initialUrl = page.url();
    await expect(crumbs(page, 'bc-default')).toHaveText(['Home', 'Components', 'Breadcrumb']);
    await expect(current(page, 'bc-default')).toHaveText('Breadcrumb');

    await root.getByRole('button', { name: 'Components' }).click();

    await expect(current(page, 'bc-default')).toHaveText('Components');
    await expect(crumbs(page, 'bc-default')).toHaveText(['Home', 'Components']);
    await expect(page).toHaveURL(initialUrl);
  });

  test('P-TBC-192 Icons demo: controls change the live breadcrumb and Reset restores the centered initial state', async ({ page }) => {
    await openSamples(page);
    const iconsDemo = sampleSection(page, 'bc-icons-settings');
    const sidebar = page.locator('#bc-icons-settings');
    const sidebarBox = await sidebar.boundingBox();
    const controlBoxes = await sidebar.locator('.breadcrumb-demo-field').evaluateAll((fields) =>
      fields.map((field) => {
        const bounds = field.getBoundingClientRect();
        return { top: bounds.top, bottom: bounds.bottom };
      }));
    expect(sidebarBox).not.toBeNull();
    expect(controlBoxes).toHaveLength(4);
    for (const bounds of controlBoxes) {
      expect(bounds.top).toBeGreaterThanOrEqual(sidebarBox!.y);
      expect(bounds.bottom).toBeLessThanOrEqual(sidebarBox!.y + sidebarBox!.height);
    }
    await expect(page.locator('#bc-icons-appearance')).toHaveValue('Subtle');
    await expect(iconsDemo.getByLabel('Theme color')).toHaveValue('Default');
    await expect(page.locator('#bc-icons-on .e-breadcrumb-icon').first()).toBeVisible();
    await page.locator('#bc-icons-display-mode').selectOption('TextOnly');
    await expect(page.locator('#bc-icons-off')).toBeVisible();
    await expect(page.locator('#bc-icons-off .e-breadcrumb-icon')).toHaveCount(0);
    await page.locator('#bc-icons-display-mode').selectOption('IconAndText');
    await expect(page.locator('#bc-icons-on')).toBeVisible();
    await page.locator('#bc-icons-appearance').selectOption('Outline');
    await expect(page.locator('#bc-icons-on')).toHaveClass(/outline/i);
    await iconsDemo.getByLabel('Theme color').selectOption('Success');
    await iconsDemo.getByLabel('Size').selectOption('Large');
    await expect(page.getByText('Show icons', { exact: true })).toHaveCount(0);
    await expect(iconsDemo.locator('.e-btn-group')).toHaveCount(0);
    await page.locator('#bc-icons-on').getByRole('button', { name: 'Products' }).click();
    await expect(crumbs(page, 'bc-icons-on')).toHaveText(['Home', 'Products']);
    const reset = iconsDemo.getByRole('button', { name: 'Reset' });
    await reset.click();
    await expect(page.locator('#bc-icons-appearance')).toHaveValue('Subtle');
    await expect(page.locator('#bc-icons-display-mode')).toHaveValue('IconAndText');
    await expect(iconsDemo.getByLabel('Theme color')).toHaveValue('Default');
    await expect(iconsDemo.getByLabel('Size')).toHaveValue('Medium');
    await expect(page.locator('#bc-icons-on .e-breadcrumb-icon').first()).toBeVisible();
    await expect(crumbs(page, 'bc-icons-on')).toHaveText(['Home', 'Products', 'Details']);
    await expect(current(page, 'bc-icons-on')).toHaveText('Details');
    const toolbarBox = await reset.boundingBox();
    const breadcrumbBox = await page.locator('#bc-icons-on').boundingBox();
    expect(toolbarBox).not.toBeNull();
    expect(breadcrumbBox).not.toBeNull();
    expect(Math.abs((toolbarBox!.x + toolbarBox!.width / 2) - (breadcrumbBox!.x + breadcrumbBox!.width / 2)))
      .toBeLessThanOrEqual(4);
    const resetToBreadcrumbGap = breadcrumbBox!.y - (toolbarBox!.y + toolbarBox!.height);
    expect(resetToBreadcrumbGap).toBeGreaterThanOrEqual(0);
    expect(resetToBreadcrumbGap).toBeLessThanOrEqual(24);
  });

  test('P-TBC-193 Active and Disabled demo: disabled item and disabled root', async ({ page }) => {
    await openInteractive(page);
    const id = 'bc-active-disabled-items';
    await expect(current(page, id)).toHaveText('Quarterly reports');
    await expect(page.locator(`#${id} [aria-disabled="true"]`)).toHaveText('Archive');
    const disableCheckbox = page.getByRole('checkbox', { name: 'Disable the entire breadcrumb' });
    await page.getByText('Disable the entire breadcrumb', { exact: true }).click();
    await expect(disableCheckbox).toBeChecked();
    await expect(page.locator('#bc-disabled-root')).toBeVisible();
    await expect(page.locator('#bc-disabled-root a')).toHaveCount(0);
    await page.getByText('Disable the entire breadcrumb', { exact: true }).click();
    await expect(disableCheckbox).not.toBeChecked();
    await expect(crumbs(page, id)).toHaveText(['Home', 'Workspaces', 'Archive', 'Quarterly reports']);
    await page.locator(`#${id}`).getByRole('button', { name: 'Workspaces' }).click();
    await expect(current(page, id)).toHaveText('Workspaces');
    await sampleSection(page, id).getByRole('button', { name: 'Reset' }).click();
    await expect(disableCheckbox).not.toBeChecked();
    await expect(current(page, id)).toHaveText('Quarterly reports');
    await expect(crumbs(page, id)).toHaveText(['Home', 'Workspaces', 'Archive', 'Quarterly reports']);
  });

  test('ActiveDisabled and Playground selections update the active trail without navigation', async ({ page }) => {
    await openInteractive(page);
    const startUrl = page.url();

    const activeDisabledId = 'bc-active-disabled-items';
    await page.locator(`#${activeDisabledId}`).getByRole('button', { name: 'Workspaces' }).click();
    await expect(current(page, activeDisabledId)).toHaveText('Workspaces');
    await expect(crumbs(page, activeDisabledId)).toHaveText(['Home', 'Workspaces']);
    await expect(page).toHaveURL(startUrl);

    const playground = sampleSection(page, 'bc-playground-settings');
    const enableNavigation = playground.getByRole('checkbox', { name: 'Enable navigation links' });
    const preview = playground.locator('.breadcrumb-playground-preview .e-breadcrumb');
    const exploreUrl = 'https://blazor.syncfusion.com/demos/toolkit/explore';
    await expect(playground.getByLabel('Active page')).toHaveValue(exploreUrl);
    await expect(preview.locator('[aria-current="page"]')).toHaveText('Toolkit Explore');
    await expect(preview.getByRole('link', { name: 'Home' })).toHaveAttribute('href', '/');
    await expect(preview.getByRole('link', { name: 'Breadcrumb' }))
      .toHaveAttribute('href', '/navigations/breadcrumb');
    await playground.getByRole('checkbox', { name: 'Navigate from active item' }).check();
    await expect(preview.getByRole('link', { name: 'Toolkit Explore' }))
      .toHaveAttribute('href', exploreUrl);
    await expect(playground.locator('.breadcrumb-playground-preview h3')).toHaveCount(0);

    await enableNavigation.uncheck();
    await playground.getByLabel('Active page').selectOption('/navigations/breadcrumb');
    await expect(preview.locator('[aria-current="page"]')).toHaveText('Breadcrumb');
    await expect(preview.locator('ol.e-breadcrumb-list:not(.e-breadcrumb-measure) > li .e-breadcrumb-text'))
      .toHaveText(['Home', 'Breadcrumb']);
    await expect(page).toHaveURL(startUrl);
  });

  test('Disabled breadcrumb text and separators use the Syncfusion disabled token at full opacity', async ({ page }) => {
    await openSamples(page);
    const id = 'bc-active-disabled-items';
    const root = page.locator(`#${id}`);
    const disabled = root.locator('.e-breadcrumb-item.e-disabled > .e-breadcrumb-content[aria-disabled="true"]');
    await expect(disabled).toHaveCount(1);
    await expect(disabled).toHaveAttribute('aria-disabled', 'true');
    await expect(disabled).not.toHaveAttribute('href');
    await expect(disabled).not.toHaveAttribute('tabindex');
    await expect(disabled).toHaveCSS('opacity', '1');
    await expect(disabled.locator('xpath=..')).toHaveCSS('opacity', '1');

    const startUrl = page.url();
    await disabled.evaluate((element) => element.dispatchEvent(new MouseEvent('click', { bubbles: true })));
    await expect(page).toHaveURL(startUrl);
    await expect(current(page, id)).toHaveText('Quarterly reports');

    for (const dark of [false, true]) {
      for (const appearance of ['solid', 'outline', 'subtle', 'ghost']) {
        await page.evaluate(({ darkMode, appearanceName, rootId }) => {
          document.body.classList.toggle('e-dark-mode', darkMode);
          const breadcrumb = document.getElementById(rootId)!;
          for (const name of Array.from(breadcrumb.classList)) {
            if (name.startsWith('e-breadcrumb-appearance-')) {
              breadcrumb.classList.remove(name);
            }
          }
          breadcrumb.classList.add(`e-breadcrumb-appearance-${appearanceName}`);
          breadcrumb.style.backgroundColor = 'var(--color-sf-content-bg-color)';
        }, { darkMode: dark, appearanceName: appearance, rootId: id });

        const expectedDisabledColor = await root.evaluate((element) => {
          const probe = document.createElement('span');
          probe.style.color = 'var(--color-sf-content-text-color-disabled)';
          element.append(probe);
          const resolvedColor = getComputedStyle(probe).color;
          probe.remove();
          return resolvedColor;
        });
        const labelColor = await disabled.evaluate((element) => getComputedStyle(element).color);
        expect(labelColor, `${dark ? 'dark' : 'light'} ${appearance} disabled label`)
          .toBe(expectedDisabledColor);

        const disabledSeparator = disabled.locator('xpath=..').locator('.e-breadcrumb-separator');
        const precedingSeparator = disabled.locator('xpath=../preceding-sibling::li[1]').locator('.e-breadcrumb-separator');
        for (const separator of [precedingSeparator, disabledSeparator]) {
          if (await separator.count()) {
            const separatorColor = await separator.evaluate((element) => getComputedStyle(element).color);
            expect(separatorColor, `${dark ? 'dark' : 'light'} ${appearance} adjacent separator`)
              .toBe(expectedDisabledColor);
          }
        }
      }
    }
  });

  test('Disabled styling overrides active appearance while the item remains current', async ({ page }) => {
    await openSamples(page);
    const root = page.locator('#bc-active-disabled-items');
    const activeItem = root.locator('.e-breadcrumb-item.e-active');
    const activeContent = activeItem.locator('.e-breadcrumb-content');
    await expect(activeContent).toHaveAttribute('aria-current', 'page');

    await activeItem.evaluate((element) => element.classList.add('e-disabled'));
    await activeContent.evaluate((element) => {
      element.classList.add('e-disabled');
      element.setAttribute('aria-disabled', 'true');
    });

    for (const dark of [false, true]) {
      for (const appearance of ['solid', 'outline', 'subtle', 'ghost']) {
        await page.evaluate(({ darkMode, appearanceName, rootId }) => {
          document.body.classList.toggle('e-dark-mode', darkMode);
          const breadcrumb = document.getElementById(rootId)!;
          for (const name of Array.from(breadcrumb.classList)) {
            if (name.startsWith('e-breadcrumb-appearance-')) {
              breadcrumb.classList.remove(name);
            }
          }
          breadcrumb.classList.add(`e-breadcrumb-appearance-${appearanceName}`);
        }, { darkMode: dark, appearanceName: appearance, rootId: 'bc-active-disabled-items' });

        const expectedDisabledColor = await root.evaluate((element) => {
          const probe = document.createElement('span');
          probe.style.color = 'var(--color-sf-content-text-color-disabled)';
          element.append(probe);
          const resolvedColor = getComputedStyle(probe).color;
          probe.remove();
          return resolvedColor;
        });
        await expect(activeContent).toHaveAttribute('aria-current', 'page');
        await expect(activeContent).toHaveAttribute('aria-disabled', 'true');
        await expect(activeContent).toHaveCSS('color', expectedDisabledColor);
        await expect(activeContent).toHaveCSS('background-color', 'rgba(0, 0, 0, 0)');
        await expect(activeContent).toHaveCSS('font-weight', '600');
      }
    }
  });

  test('P-TBC-194 Navigation and Playground demos use the compact active label and valid Explore URL', async ({ page }) => {
    await openInteractive(page);
    await expect(crumbs(page, 'bc-navigation')).toHaveText([
      'Home',
      'Breadcrumb',
      'Toolkit Explore',
    ]);
    const enableNavigation = page.getByRole('checkbox', { name: /EnableNavigation/ });
    const enableActiveItemNavigation = page.getByRole('checkbox', { name: 'EnableActiveItemNavigation' });
    const navigationDemo = sampleSection(page, 'bc-navigation');
    await expect(navigationDemo.locator('#bc-navigation').getByRole('link', { name: 'Home' }))
      .toHaveAttribute('href', '/');
    await expect(navigationDemo.locator('#bc-navigation').getByRole('link', { name: 'Breadcrumb' }))
      .toHaveAttribute('href', '/navigations/breadcrumb');
    await navigationDemo.locator('.e-label').filter({ hasText: /^EnableActiveItemNavigation$/ }).click();
    await expect(enableActiveItemNavigation).toBeChecked();
    await expect(current(page, 'bc-navigation')).toHaveText('Toolkit Explore');
    await expect(navigationDemo.locator('#bc-navigation').getByRole('link', {
      name: 'Toolkit Explore',
    })).toHaveAttribute('href', 'https://blazor.syncfusion.com/demos/toolkit/explore');
    await navigationDemo.locator('.e-label').filter({ hasText: /^EnableNavigation$/ }).click();
    await expect(enableNavigation).not.toBeChecked();
    const playground = sampleSection(page, 'bc-playground-settings');
    const playgroundPreview = playground.locator('.breadcrumb-playground-preview');
    await expect(playground.getByLabel('Active page')).toHaveValue('https://blazor.syncfusion.com/demos/toolkit/explore');
    await expect(playgroundPreview.locator('[aria-current="page"]')).toHaveText('Toolkit Explore');
    await playground.getByRole('checkbox', { name: 'Navigate from active item' }).check();
    await expect(playgroundPreview.getByRole('link', { name: 'Toolkit Explore' }))
      .toHaveAttribute('href', 'https://blazor.syncfusion.com/demos/toolkit/explore');
    await expect(playgroundPreview.getByRole('heading', { name: 'Live preview' })).toHaveCount(0);
    await expect(crumbs(page, 'bc-navigation')).toHaveText([
      'Home',
      'Breadcrumb',
      'Toolkit Explore',
    ]);
  });

  test('P-TBC-195 Templates demo switches between item and separator templates', async ({ page }) => {
    await openInteractive(page);
    await expect(page.locator('#bc-template-item .e-chip')).toHaveText(['Cart', 'Shipping', 'Payment']);
    await expect(crumbs(page, 'bc-template-item')).toHaveCount(0);
    await page.locator('#bc-template-item').getByText('Shipping', { exact: true }).click();
    await expect(page.locator('#bc-template-item .e-chip')).toHaveText(['Cart', 'Shipping']);
    await expect(page.locator('#bc-template-item [aria-current="page"]')).toHaveText('Shipping');
    await sampleSection(page, 'bc-template-item').getByRole('button', { name: 'Reset' }).click();
    await expect(page.locator('#bc-template-item .e-chip')).toHaveText(['Cart', 'Shipping', 'Payment']);
    await expect(page.locator('#bc-template-item [aria-current="page"]')).toHaveText('Payment');
    await page.getByRole('radio', { name: 'SeparatorTemplate' }).click();
    await expect(page.locator('#bc-template-separator')).toBeVisible();
    await page.locator('#bc-template-separator').getByRole('button', { name: 'Projects' }).click();
    await expect(crumbs(page, 'bc-template-separator')).toHaveText(['Workspace', 'Projects']);
    await expect(page.locator('#bc-template-separator .breadcrumb-template-arrow')).toHaveCount(2);
    await sampleSection(page, 'bc-template-separator').getByRole('button', { name: 'Reset' }).click();
    await expect(page.locator('#bc-template-item .e-chip')).toHaveText(['Cart', 'Shipping', 'Payment']);
    await expect(page.locator('#bc-template-separator')).toHaveCount(0);
    await expect(page.locator('#bc-template-item [aria-current="page"]')).toHaveText('Payment');
  });

  test('P-TBC-196 DataSource demo: add/remove actions and path selection update the live trail', async ({ page }) => {
    await openInteractive(page);
    const demo = sampleSection(page, 'bc-datasource');
    const pathGroup = demo.locator('.e-btn-group').first();
    await expect(crumbs(page, 'bc-datasource')).toHaveText(['Docs', 'Components', 'Breadcrumb']);
    await demo.getByRole('button', { name: 'Add item' }).click();
    await expect(crumbs(page, 'bc-datasource')).toHaveText(['Docs', 'Components', 'Breadcrumb', 'Section 1']);
    await expect(current(page, 'bc-datasource')).toHaveText('Section 1');
    await demo.getByRole('button', { name: 'Remove item' }).click();
    await expect(crumbs(page, 'bc-datasource')).toHaveText(['Docs', 'Components', 'Breadcrumb']);
    await pathGroup.locator('label.e-btn').filter({ hasText: /^API path$/ }).click();
    await expect(crumbs(page, 'bc-datasource-refresh')).toHaveText(['Docs', 'API reference', 'Navigations', 'SfBreadcrumb']);
    await expect(current(page, 'bc-datasource-refresh')).toHaveText('SfBreadcrumb');
    await sampleSection(page, 'bc-datasource-refresh').locator('.e-btn-group').first()
      .locator('label.e-btn').filter({ hasText: /^Guide path$/ }).click();
    await expect(crumbs(page, 'bc-datasource-refresh')).toHaveText(['Docs', 'Components', 'Breadcrumb']);
    await sampleSection(page, 'bc-datasource-refresh').getByRole('button', { name: 'Reset' }).click();
    await expect(crumbs(page, 'bc-datasource')).toHaveText(['Docs', 'Components', 'Breadcrumb']);
    await expect(current(page, 'bc-datasource')).toHaveText('Breadcrumb');
    await expect(page.locator('#bc-datasource-refresh')).toHaveCount(0);
    await sampleSection(page, 'bc-datasource').getByRole('button', { name: 'Add item' }).click();
    await expect(crumbs(page, 'bc-datasource')).toHaveText(['Docs', 'Components', 'Breadcrumb', 'Section 1']);
  });

  test('P-TBC-197 File Explorer demo: opening folders and choosing an ancestor update the trail and the folder list', async ({ page }) => {
    await openInteractive(page);
    const demo = sampleSection(page, 'bc-file-explorer');
    await expect(demo.locator('.file-explorer__header')).toHaveCount(0);
    await expect(demo.locator('.breadcrumb-demo-title')).toHaveCount(0);
    const tableWrap = demo.locator('.file-explorer__table-wrap');
    await expect(tableWrap.locator(':scope > #bc-file-explorer')).toBeVisible();
    await expect(tableWrap.locator(':scope > .file-explorer__table')).toHaveCount(1);
    const table = demo.locator('.file-explorer__table');
    await expect(crumbs(page, 'bc-file-explorer')).toHaveText(['My files']);
    for (const folder of ['Projects', 'Northstar', 'Brand assets']) {
      await table.getByRole('button', { name: folder, exact: true }).click();
      await expect(current(page, 'bc-file-explorer')).toHaveText(folder);
      await expect(table.locator('caption')).toHaveText(`Items in the ${folder} folder`);
    }
    await expect(crumbs(page, 'bc-file-explorer')).toHaveText(['My files', 'Projects', 'Northstar', 'Brand assets']);
    await expect(table.locator('tbody tr')).toHaveCount(3);
    await visible(page, 'bc-file-explorer').getByText('Projects', { exact: true }).click();
    await expect(crumbs(page, 'bc-file-explorer')).toHaveText(['My files', 'Projects']);
    await expect(table.getByRole('button', { name: 'Northstar', exact: true })).toBeVisible();
    await expect(table.getByRole('button', { name: 'Atlas', exact: true })).toBeVisible();
    await expect(page).toHaveURL(PAGE);
  });

  test('P-TBC-198 Events demo: canceled item activation is logged and can be cleared', async ({ page }) => {
    await openInteractive(page);
    const demo = sampleSection(page, 'bc-events');
    const entries = demo.locator('.breadcrumb-event-log__list > li');
    await expect(demo.getByText('No events yet')).toBeVisible();

    await visible(page, 'bc-events').getByText('Products', { exact: true }).click();
    await expect(entries).toHaveText(['OnItemClick: Products (index 1); navigation canceled.']);
    await expect(current(page, 'bc-events')).toHaveText('Keyboards');
    await demo.getByRole('button', { name: 'Clear', exact: true }).click();
    await expect(demo.getByText('No events yet')).toBeVisible();
  });

  test('P-TBC-199 at a 320 px viewport the demo page does not scroll horizontally', async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 800 });
    await openInteractive(page);
    for (const id of DEMO_ROOTS) {
      await expect(page.locator(`#${id}`)).toBeAttached();
    }
    const { scrollWidth, clientWidth } = await page.evaluate(() => {
      const el = document.scrollingElement!;
      return { scrollWidth: el.scrollWidth, clientWidth: el.clientWidth };
    });
    expect(scrollWidth, 'document scroll width at 320 px').toBeLessThanOrEqual(clientWidth);
  });

  test('P-TBC-200 at 1280 px each demo breadcrumb and its controls are visible and do not overlap', async ({ page }) => {
    await page.setViewportSize({ width: 1280, height: 900 });
    await openInteractive(page);
    for (const id of DEMO_ROOTS) {
      const root = page.locator(`#${id}`);
      await expect(root).toBeVisible();
      await root.scrollIntoViewIfNeeded();
      const controls = sampleSection(page, id).locator('button:not(.e-breadcrumb button), select, label.breadcrumb-demo-field');
      const count = await controls.count();
      const rb = (await root.boundingBox())!;
      for (let i = 0; i < count; i++) {
        const control = controls.nth(i);
        await expect(control).toBeVisible();
        const cb = (await control.boundingBox())!;
        const overlaps = cb.x < rb.x + rb.width && rb.x < cb.x + cb.width && cb.y < rb.y + rb.height && rb.y < cb.y + cb.height;
        expect(overlaps, `${id}: control ${i} overlaps the breadcrumb`).toBe(false);
      }
    }
  });
});
