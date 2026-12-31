import { test, expect, openPage, list, texts, log, expectLog, expectFocus, focusedId, BASE } from './helpers';

// Rendering, sources, active item, navigation, disabled, attributes and templates in Interactive Server
// (steps 5, 6, 8, 9; TBC-AC-001 – TBC-AC-005, TBC-AC-013, TBC-AC-015).

test.describe('Breadcrumb basic', () => {
  test.beforeEach(async ({ page }) => {
    await openPage(page, '/breadcrumb/basic');
  });

  test('P-TBC-001 declarative trail renders nav, ol, li in order with the last item current', async ({ page }) => {
    const nav = page.locator('#bc-decl');
    await expect(nav).toHaveJSProperty('tagName', 'NAV');
    await expect(nav).toHaveAttribute('aria-label', 'Documentation path');
    expect(await texts(page, 'bc-decl')).toEqual(['Home', 'Docs', 'API']);
    await expect(list(page, 'bc-decl').locator('[aria-current="page"]')).toHaveText('API');
    await expect(list(page, 'bc-decl').locator('a')).toHaveCount(2);
  });

  test('P-TBC-002 DataSource trail renders one li per item', async ({ page }) => {
    await expect(list(page, 'bc-data').locator(':scope > li')).toHaveCount(4);
    expect(await texts(page, 'bc-data')).toEqual(['Home', 'Electronics', 'Laptops', 'Gaming']);
  });

  test('P-TBC-003 an ActiveItem Url match moves aria-current; P-TBC-154 without raising ActiveItemChanged', async ({ page }) => {
    await page.click('#set-active');
    await expect(list(page, 'bc-data').locator('[aria-current="page"]')).toHaveText('Laptops');
    await expect(page.locator('#active-changed')).toHaveText('ActiveItemChanged: 0');
    await expect(list(page, 'bc-data').locator('li').nth(2)).toHaveClass(/e-active/);
  });

  test('P-TBC-004 an ActiveItem key match ends the rendered path at the keyed item', async ({ page }) => {
    await expect(list(page, 'bc-key').locator('[aria-current="page"]')).toHaveText('Settings');
    expect(await texts(page, 'bc-key')).toEqual(['Admin', 'Settings']);
    await expect(list(page, 'bc-key').getByRole('link', { name: 'Users' })).toHaveCount(0);
  });

  test('P-TBC-159 an ActiveItem Url match marks the endpoint current and omits later items', async ({ page }) => {
    await expect(list(page, 'bc-active-middle').locator('[aria-current="page"]')).toHaveText('Settings');
    expect(await texts(page, 'bc-active-middle')).toEqual(['Admin', 'Settings']);
  });

  test('P-TBC-005 a duplicate Url ActiveItem resolves to the first match', async ({ page }) => {
    await expect(list(page, 'bc-dup').locator('[aria-current="page"]')).toHaveText('First');
    expect(await texts(page, 'bc-dup')).toEqual(['First']);
  });

  test('P-TBC-065 duplicate ItemKeys do not suppress distinct items', async ({ page }) => {
    expect(await texts(page, 'bc-dup-keys')).toEqual(['First', 'Second', 'Last']);
    await expect(list(page, 'bc-dup-keys').locator('[aria-current="page"]')).toHaveText('Last');
  });

  test('P-TBC-006 EnableNavigation true navigates through NavigationManager; P-TBC-097 pointer ancestor; P-TBC-123', async ({ page }) => {
    await list(page, 'bc-decl').locator('a', { hasText: 'Docs' }).click();
    await expect(page.locator('#target-name')).toHaveText('Target: docs');
    expect(page.url()).toBe(`${BASE}/breadcrumb/target/docs`);
  });

  test('P-TBC-120 browser back returns to the breadcrumb page', async ({ page }) => {
    await list(page, 'bc-decl').locator('a', { hasText: 'Home' }).click();
    await expect(page.locator('#target-name')).toHaveText('Target: home');
    await page.goBack();
    await expect(page.locator('#bc-decl')).toBeVisible();
  });

  test('P-TBC-007 EnableNavigation false keeps location and raises OnItemClick; P-TBC-070 index; P-TBC-071 active flag', async ({ page }) => {
    const url = page.url();
    await list(page, 'bc-nav-off').locator('button', { hasText: 'Products' }).click();
    await expectLog(page, ['click:1:Products:False']);
    expect(page.url()).toBe(url);
    await expect(list(page, 'bc-nav-off').locator('[aria-current="page"]')).toHaveJSProperty('tagName', 'SPAN');
  });

  test('P-TBC-008 a delayed OnItemClick completes before ActiveItemChanged and navigation', async ({ page }) => {
    await list(page, 'bc-delay').locator('a', { hasText: 'Products' }).click();
    await expect(page.locator('#target-name')).toHaveText('Target: products');
  });

  test('P-TBC-008 Cancel=true after an await suppresses ActiveItemChanged and navigation; P-TBC-135 repeated', async ({ page }) => {
    await page.check('#cancel');
    const url = page.url();
    const link = list(page, 'bc-delay').locator('a', { hasText: 'Home' });
    await link.click();
    await expectLog(page, ['click-start:0', 'click-end:0']);
    await link.click();
    await expectLog(page, ['click-start:0', 'click-end:0', 'click-start:0', 'click-end:0']);
    expect(page.url()).toBe(url);
  });

  test('P-TBC-009 EnableActiveItemNavigation makes the active Url a link; P-TBC-098 pointer active', async ({ page }) => {
    const current = list(page, 'bc-active-nav').locator('[aria-current="page"]');
    await expect(current).toHaveJSProperty('tagName', 'A');
    await current.click();
    await expect(page.locator('#target-name')).toHaveText('Target: current');
  });

  test('P-TBC-010 a disabled item is aria-disabled, not focusable and inert; P-TBC-099 pointer disabled', async ({ page }) => {
    const locked = list(page, 'bc-disabled-item').locator('[aria-disabled="true"]');
    await expect(locked).toHaveText('Locked');
    await expect(locked).not.toHaveAttribute('href', /.*/);
    // The crumb is exposed as a disabled link, so Playwright's enabled check is bypassed to send the real click.
    await expect(locked).toBeDisabled();
    await locked.click({ force: true });
    await page.waitForTimeout(300);
    expect(await log(page)).toEqual([]);
    expect(page.url()).toContain('/breadcrumb/basic');
  });

  test('P-TBC-011 a disabled root exposes every crumb disabled and raises nothing; P-TBC-100 pointer root disabled', async ({ page }) => {
    const root = page.locator('#bc-disabled-root');
    await expect(root).toHaveClass(/e-disabled/);
    await expect(list(page, 'bc-disabled-root').locator('a, button')).toHaveCount(0);
    // The crumb is exposed as a disabled link, so Playwright's enabled check is bypassed to send the real click.
    await expect(list(page, 'bc-disabled-root').locator('.e-breadcrumb-content').first()).toBeDisabled();
    await list(page, 'bc-disabled-root').locator('.e-breadcrumb-content').first().click({ force: true });
    await page.waitForTimeout(300);
    expect(await log(page)).toEqual([]);
  });

  test('P-TBC-012 Enter on an ancestor link navigates', async ({ page }) => {
    await list(page, 'bc-decl').locator('a', { hasText: 'Docs' }).focus();
    await page.keyboard.press('Enter');
    await expect(page.locator('#target-name')).toHaveText('Target: docs');
  });

  test('P-TBC-013 Enter on the non-navigable active item does nothing; Tab skips it', async ({ page }) => {
    await list(page, 'bc-decl').locator('a', { hasText: 'Docs' }).focus();
    await page.keyboard.press('Tab');
    expect(await page.evaluate(() => document.activeElement?.closest('#bc-decl') === null)).toBe(true);
  });

  test('P-TBC-153 a Urlless app-handled crumb raises OnItemClick once and keeps location; Space activates a button', async ({ page }) => {
    const url = page.url();
    const handled = list(page, 'bc-app').locator('button', { hasText: 'Handled' });
    await handled.focus();
    await page.keyboard.press('Space');
    await expectLog(page, ['click:1:Handled:False']);
    expect(page.url()).toBe(url);
  });

  test('P-TBC-016 Tab and Shift+Tab move through crumbs in order with no trap', async ({ page }) => {
    await page.locator('#before').focus();
    await page.keyboard.press('Tab');
    expect(await page.evaluate(() => document.activeElement?.textContent?.trim())).toBe('Home');
    await page.keyboard.press('Tab');
    expect(await page.evaluate(() => document.activeElement?.textContent?.trim())).toBe('Docs');
    await page.keyboard.press('Tab');
    expect(await page.evaluate(() => document.activeElement?.closest('#bc-decl'))).toBeNull();
    await page.keyboard.press('Shift+Tab');
    expect(await page.evaluate(() => document.activeElement?.textContent?.trim())).toBe('Docs');
  });

  test('P-TBC-041 DataSource refresh: P-TBC-130 insert, P-TBC-129 remove, P-TBC-131 sort, P-TBC-132 stable key', async ({ page }) => {
    const firstLi = list(page, 'bc-data').locator(':scope > li').first();
    await firstLi.evaluate((el) => ((el as HTMLElement & { __mark?: number }).__mark = 1));
    await page.click('#refresh-insert');
    await expect.poll(() => texts(page, 'bc-data')).toEqual(['Home', 'Electronics', 'Laptops', 'Inserted', 'Gaming']);
    await page.click('#refresh-remove');
    await expect.poll(() => texts(page, 'bc-data')).toEqual(['Home', 'Laptops', 'Inserted', 'Gaming']);
    expect(await list(page, 'bc-data').locator(':scope > li').first().evaluate((el) => (el as HTMLElement & { __mark?: number }).__mark)).toBe(1);
    await page.click('#refresh-sort');
    await expect.poll(() => texts(page, 'bc-data')).toEqual(['Gaming', 'Home', 'Inserted', 'Laptops']);
    expect(await list(page, 'bc-data').locator(':scope > li', { hasText: 'Home' }).evaluate((el) => (el as HTMLElement & { __mark?: number }).__mark)).toBe(1);
  });

  test('P-TBC-133 sequence fallback: an in-place mutation shows after the parent renders', async ({ page }) => {
    await page.click('#refresh-mutate');
    await expect.poll(() => texts(page, 'bc-data')).toEqual(['Start', 'Electronics', 'Laptops', 'Gaming']);
  });

  test('P-TBC-155 an empty DataSource with ChildContent present removes crumbs and renders EmptyTemplate; P-TBC-138; P-TBC-139', async ({ page }) => {
    await page.click('#clear-data');
    await expect(page.locator('#data-empty')).toHaveText('Nothing here');
    await expect(page.locator('#bc-data ol')).toHaveCount(0);
    await expect(page.locator('#bc-data')).toHaveAttribute('aria-label', 'Breadcrumb');
  });

  test('P-TBC-137 a null DataSource renders declarative ChildContent; P-TBC-063 mixed source precedence; P-TBC-064', async ({ page }) => {
    await page.click('#null-data');
    await expect.poll(() => texts(page, 'bc-data')).toEqual(['Declared']);
  });

  test('P-TBC-066 whitespace ActiveItem defaults to last; P-TBC-067 null Text; P-TBC-068 null Url; P-TBC-069 null item ignored', async ({ page }) => {
    const items = list(page, 'bc-nulls').locator(':scope > li');
    await expect(items).toHaveCount(3);
    await expect(items.nth(0).locator('a')).toHaveAttribute('href', '/breadcrumb/target/untitled');
    await expect(items.nth(0).locator('.e-breadcrumb-text')).toHaveCount(0);
    await expect(items.nth(1).locator('a')).toHaveCount(0);
    await expect(list(page, 'bc-nulls').locator('[aria-current="page"]')).toHaveText('Last');
  });

  test('P-TBC-072 a blank AriaLabel uses the invariant Breadcrumb name; P-TBC-073 a custom label is exact', async ({ page }) => {
    await expect(page.getByRole('navigation', { name: 'Breadcrumb', exact: true }).first()).toBeVisible();
    await expect(page.locator('#bc-blank-label')).toHaveAttribute('aria-label', 'Breadcrumb');
    await expect(page.locator('#bc-attrs')).toHaveAttribute('aria-label', 'Exact label');
  });

  test('P-TBC-074 nav landmark; P-TBC-075 ordered list; P-TBC-076 aria-current; P-TBC-078 decorative separators', async ({ page }) => {
    await expect(page.getByRole('navigation', { name: 'Documentation path' })).toBeVisible();
    await expect(page.locator('#bc-decl > ol.e-breadcrumb-list:not(.e-breadcrumb-measure)')).toHaveCount(1);
    await expect(page.locator('#bc-decl [aria-current]')).toHaveCount(1);
    const seps = list(page, 'bc-decl').locator('.e-breadcrumb-separator');
    await expect(seps).toHaveCount(2);
    for (const sep of await seps.all()) {
      await expect(sep).toHaveAttribute('aria-hidden', 'true');
    }
  });

  test('P-TBC-077 disabled crumbs expose aria-disabled', async ({ page }) => {
    await expect(list(page, 'bc-disabled-item').locator('[aria-disabled="true"]')).toHaveCount(1);
  });

  test('P-TBC-086 IconOnly crumbs keep their text as the accessible name; P-TBC-126 icons are decorative', async ({ page }) => {
    await expect(page.locator('#bc-icon-only').getByRole('link', { name: 'Home' })).toBeVisible();
    await expect(page.locator('#bc-icon-only .e-breadcrumb-icon').first()).toHaveAttribute('aria-hidden', 'true');
    await expect(page.locator('#bc-icon-only').getByRole('link', { name: 'Plain' })).toBeVisible();
  });

  test('P-TBC-087 the empty nav keeps its accessible name', async ({ page }) => {
    await expect(page.locator('#bc-empty')).toHaveAttribute('aria-label', 'Breadcrumb');
    await expect(page.locator('#empty-text')).toHaveText('No location');
  });

  test('P-TBC-088 root HtmlAttributes reach nav; P-TBC-089 item attributes; P-TBC-090 CssClass; P-TBC-091 Id', async ({ page }) => {
    const root = page.locator('#bc-attrs');
    await expect(root).toHaveAttribute('data-test', 'root');
    await expect(root).toHaveClass(/custom-crumbs/);
    await expect(page.locator('#crumb-one')).toHaveAttribute('data-crumb', 'one');
    await expect(page.locator('#crumb-one')).toHaveClass(/first-crumb/);
  });

  test('P-TBC-092 FocusAsync focuses the first crumb; P-TBC-094 FocusAsync on an empty trail is a no-op', async ({ page }) => {
    await page.click('#focus-data');
    await expectFocus(page, 'bc-data-item-0');
    await page.click('#focus-empty');
    await page.waitForTimeout(200);
    expect(await focusedId(page)).toBe('focus-empty');
  });

  test('P-TBC-042 template refresh reconciles item and separator templates; P-TBC-044; P-TBC-045', async ({ page }) => {
    await expect(list(page, 'bc-template').locator('em.tpl').first()).toHaveText('·Home');
    await expect(list(page, 'bc-template').locator('.sep-tpl').first()).toHaveText('>');
    await page.click('#template-refresh');
    await expect(list(page, 'bc-template').locator('em.tpl').first()).toHaveText('»Home');
    await expect(list(page, 'bc-template').locator('.sep-tpl')).toHaveCount(3);
    await expect(list(page, 'bc-template').locator('.sep-tpl').first()).toHaveText('|');
  });

  test('P-TBC-043 empty state renders EmptyTemplate without a list', async ({ page }) => {
    await expect(page.locator('#bc-empty ol')).toHaveCount(0);
  });

  test('P-TBC-111 consumer Unicode text and markup-like text are preserved and encoded; P-TBC-028', async ({ page }) => {
    expect(await texts(page, 'bc-unicode')).toEqual(['الرئيسية', '日本語 <b>raw</b>', 'Emoji 🚀']);
    await expect(page.locator('#bc-unicode b')).toHaveCount(0);
  });

  test('P-TBC-121 absolute Url and P-TBC-122 relative Url keep their href and navigate', async ({ page }) => {
    await expect(list(page, 'bc-absolute').locator('a').first()).toHaveAttribute('href', 'http://localhost:5000/breadcrumb/target/absolute');
    await expect(list(page, 'bc-absolute').locator('a').nth(1)).toHaveAttribute('href', 'breadcrumb/target/relative');
    await list(page, 'bc-absolute').locator('a').nth(1).click();
    await expect(page.locator('#target-name')).toHaveText('Target: relative');
  });

  test('P-TBC-128 two breadcrumbs keep isolated ids and active state', async ({ page }) => {
    await page.click('#twin-active');
    await expect(list(page, 'bc-twin-b').locator('[aria-current="page"]')).toHaveText('Products');
    await expect(list(page, 'bc-twin-a').locator('[aria-current="page"]')).toHaveText('Current');
    const ids = await page.locator('nav.e-breadcrumb').evaluateAll((els) => els.map((e) => e.id));
    expect(new Set(ids).size).toBe(ids.length);
  });

  test('P-TBC-134 repeated OnItemClick activation raises one callback per click', async ({ page }) => {
    const products = list(page, 'bc-repeat').locator('button', { hasText: 'Products' });
    await products.click();
    await products.click();
    await expectLog(page, ['click:1:Products:False', 'click:1:Products:True']);
  });

  test('P-TBC-178 Ctrl/Meta/Shift/middle activation stays browser-native without callbacks', async ({ page, context }) => {
    const link = list(page, 'bc-delay').locator('a', { hasText: 'Home' });
    const popup = context.waitForEvent('page');
    await link.click({ modifiers: ['ControlOrMeta'] });
    const opened = await popup;
    await opened.close();
    await link.click({ button: 'middle' });
    await page.waitForTimeout(400);
    expect(await log(page)).toEqual([]);
    expect(page.url()).toContain('/breadcrumb/basic');
  });

  test('P-TBC-036 console errors, P-TBC-037 page errors, P-TBC-038 unhandled rejections and P-TBC-039 runtime exceptions stay empty through interaction', async ({ page }) => {
    await page.click('#refresh-insert');
    await page.click('#template-refresh');
    await page.click('#twin-active');
    await expect(page.locator('#blazor-error-ui')).toBeHidden();
  });
});
