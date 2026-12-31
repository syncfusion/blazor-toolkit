import { test, expect, openPage, trigger, menu, expectFocus } from './helpers';

// Accessibility-tree checks SR-TBC-001 – SR-TBC-012 (TBC-AC-001, TBC-AC-003, TBC-AC-005, TBC-AC-007, TBC-AC-011,
// TBC-AC-012, TBC-AC-014, TBC-AC-016). Each test asserts Chromium's computed accessibility tree through
// toMatchAriaSnapshot, plus a DOM check where the tree alone cannot show it (for example focusability).

test.describe('Breadcrumb accessibility tree (basic)', () => {
  test.beforeEach(async ({ page }) => {
    await openPage(page, '/breadcrumb/basic');
  });

  test('SR-TBC-001 nav landmark exposes the configured or localized accessible name', async ({ page }) => {
    await expect(page.locator('#bc-decl')).toMatchAriaSnapshot(`- navigation "Documentation path"`);
    // A blank AriaLabel falls back to the Toolkit "Breadcrumb" label.
    await expect(page.locator('#bc-blank-label')).toMatchAriaSnapshot(`- navigation "Breadcrumb"`);
    await expect(page.getByRole('navigation', { name: 'Documentation path', exact: true })).toHaveCount(1);
  });

  test('SR-TBC-002 ordered list exposes the rendered crumb count and reading order', async ({ page }) => {
    await expect(page.locator('#bc-decl')).toMatchAriaSnapshot(`
      - navigation "Documentation path":
        - list:
          - listitem:
            - link "Home"
          - listitem:
            - link "Docs"
          - listitem: API
    `);
    await expect(page.locator('#bc-decl').getByRole('list')).toHaveCount(1);
    await expect(page.locator('#bc-decl').getByRole('listitem')).toHaveCount(3);
  });

  test('SR-TBC-003 exactly the resolved current crumb exposes aria-current="page"', async ({ page }) => {
    await expect(page.locator('#bc-key [aria-current]')).toHaveCount(1);
    await expect(page.locator('#bc-key [aria-current="page"]')).toHaveText('Settings');
    await page.click('#set-active');
    await expect(page.locator('#bc-data ol:not(.e-breadcrumb-measure) [aria-current]')).toHaveCount(1);
    await expect(page.locator('#bc-data ol:not(.e-breadcrumb-measure) [aria-current="page"]')).toHaveText('Laptops');
    // The current crumb is not a link in the tree.
    await expect(page.locator('#bc-data').getByRole('link', { name: 'Laptops' })).toHaveCount(0);
  });

  test('SR-TBC-004 navigable crumbs expose link roles and their text names', async ({ page }) => {
    await expect(page.locator('#bc-decl')).toMatchAriaSnapshot(`
      - navigation:
        - list:
          - listitem:
            - link "Home":
              - /url: /breadcrumb/target/home
          - listitem:
            - link "Docs":
              - /url: /breadcrumb/target/docs
          - listitem: API
    `);
  });

  test('SR-TBC-005 disabled root and items expose disabled state and are not focusable', async ({ page }) => {
    await expect(page.locator('#bc-disabled-item')).toMatchAriaSnapshot(`
      - navigation:
        - list:
          - listitem:
            - link "Home"
          - listitem:
            - link "Locked" [disabled]
          - listitem: Here
    `);
    await expect(page.locator('#bc-disabled-root')).toMatchAriaSnapshot(`
      - navigation:
        - list:
          - listitem:
            - link "Home" [disabled]
          - listitem:
            - link "Products" [disabled]
          - listitem:
            - button "Phones" [disabled]
          - listitem: Current
    `);
    const focusable = await page.locator('#bc-disabled-root ol:not(.e-breadcrumb-measure) [aria-disabled="true"]').evaluateAll((els) =>
      els.map((e) => (e as HTMLElement).tabIndex >= 0 || e.matches('a[href],button:not([disabled])')));
    expect(focusable.length).toBeGreaterThan(0);
    expect(focusable.every((f) => !f)).toBe(true);
  });

  test('SR-TBC-006 separators are absent from the accessibility tree', async ({ page }) => {
    // Custom separator text would appear as a text node if it were exposed; the snapshot has listitems only.
    const sepText = await page.locator('#bc-template ol:not(.e-breadcrumb-measure) .e-breadcrumb-separator').first().textContent();
    expect(sepText?.trim().length).toBeGreaterThan(0);
    await expect(page.locator('#bc-template').getByRole('listitem')).toHaveCount(4);
    const tree = await page.locator('#bc-template').ariaSnapshot();
    expect(tree).not.toContain('separator');
    expect(tree).not.toContain(sepText!.trim());
    await expect(page.locator('#bc-template')).toMatchAriaSnapshot(`
      - navigation:
        - list:
          - listitem:
            - link "·Home"
          - listitem:
            - link "·Products"
          - listitem:
            - emphasis: ·Phones
          - listitem:
            - emphasis: ·Current
    `);
  });
});

test.describe('Breadcrumb accessibility tree (overflow)', () => {
  test.beforeEach(async ({ page }) => {
    await openPage(page, '/breadcrumb/overflow');
  });

  test('SR-TBC-007 Collapsed expansion exposes the revealed crumbs while removing its control', async ({ page }) => {
    await expect(page.locator('#bc-collapsed')).toMatchAriaSnapshot(`
      - navigation "Collapsed trail":
        - list:
          - listitem:
            - button "Level 0"
          - listitem:
            - button "Show more breadcrumb items" [expanded=false]
          - listitem: Level 6
    `);
    await trigger(page, 'bc-collapsed').click();
    await expect(page.locator('#bc-collapsed-overflow')).toHaveCount(0);
    await expect(page.locator('#bc-collapsed')).toMatchAriaSnapshot(`
      - navigation "Collapsed trail":
        - list:
          - listitem:
            - button "Level 0"
          - listitem:
            - button "Level 1"
          - listitem:
            - button "Level 2"
          - listitem:
            - button "Level 3"
          - listitem:
            - button "Level 4"
          - listitem:
            - button "Level 5"
          - listitem: Level 6
    `);
  });

  test('SR-TBC-008 Menu overflow exposes menu/menuitem roles only while open', async ({ page }) => {
    await expect(page.getByRole('menu')).toHaveCount(0);
    await expect(page.getByRole('menuitem')).toHaveCount(0);
    await trigger(page, 'bc-menu').click();
    await expect(menu(page, 'bc-menu')).toMatchAriaSnapshot(`
      - menu "Show more breadcrumb items":
        - menuitem "Level 1"
        - menuitem "Level 2"
        - menuitem "Level 3" [disabled]
        - menuitem "Level 4"
        - menuitem "Level 5"
    `);
    await page.keyboard.press('Escape');
    await expect(menu(page, 'bc-menu')).toBeHidden();
    await expect(page.getByRole('menu')).toHaveCount(0);
    await expect(page.getByRole('menuitem')).toHaveCount(0);
  });

  test('SR-TBC-011 Menu exposes expanded state; Collapsed removes and restores its trigger around inline expansion', async ({ page }) => {
    await expect(page.locator('#bc-menu-overflow')).toMatchAriaSnapshot(`- button "Show more breadcrumb items" [expanded=false]`);
    await trigger(page, 'bc-menu').click();
    await expect(menu(page, 'bc-menu')).toBeVisible();
    await expect(page.locator('#bc-menu-overflow')).toMatchAriaSnapshot(`- button "Show more breadcrumb items" [expanded]`);
    await trigger(page, 'bc-menu').click();
    await expect(menu(page, 'bc-menu')).toBeHidden();
    await expect(page.locator('#bc-menu-overflow')).toMatchAriaSnapshot(`- button "Show more breadcrumb items" [expanded=false]`);

    await trigger(page, 'bc-collapsed').click();
    await expect(page.locator('#bc-collapsed-overflow')).toHaveCount(0);
    await expect(page.locator('#bc-collapsed').getByRole('listitem')).toHaveCount(7);
    await page.keyboard.press('Escape');
    await expect(page.locator('#bc-collapsed-overflow')).toMatchAriaSnapshot(`- button "Show more breadcrumb items" [expanded=false]`);
  });

  test('SR-TBC-012 disabled menu items expose disabled state and are skipped by keyboard focus', async ({ page }) => {
    await trigger(page, 'bc-menu').click();
    await expect(menu(page, 'bc-menu')).toMatchAriaSnapshot(`
      - menu:
        - menuitem "Level 3" [disabled]
    `);
    await expectFocus(page, 'bc-menu-menuitem-1');
    await page.keyboard.press('ArrowDown');
    await expectFocus(page, 'bc-menu-menuitem-2');
    await page.keyboard.press('ArrowDown');
    // Level 3 (index 3) is disabled and is skipped.
    await expectFocus(page, 'bc-menu-menuitem-4');
    await page.keyboard.press('ArrowUp');
    await expectFocus(page, 'bc-menu-menuitem-2');
  });
});

test.describe('Breadcrumb accessibility tree (state)', () => {
  test('SR-TBC-009 runtime direction and culture changes update component-owned semantics without rewriting consumer text', async ({ page }) => {
    await openPage(page, '/breadcrumb/state');
    const expected = `
      - navigation "Store path":
        - list:
          - listitem:
            - link "الرئيسية"
          - listitem:
            - button "Show more breadcrumb items" [expanded=false]
          - listitem:
            - link "Ελληνικά"
          - listitem: 日本語
    `;
    await expect(page.locator('#bc-culture')).toMatchAriaSnapshot(expected);
    await page.click('#culture-ar');
    await expect(page.locator('#culture-name')).toHaveText('Culture: ar-SA');
    await expect(page.locator('#culture-host')).toHaveAttribute('dir', 'rtl');
    // The library ships only invariant resources, so the component-owned label falls back to invariant English;
    // consumer text is unchanged.
    await expect(page.locator('#bc-culture')).toMatchAriaSnapshot(expected);
    await page.click('#label-change');
    await expect(page.locator('#bc-culture')).toMatchAriaSnapshot(`- navigation "Catalog path"`);
    await page.click('#label-blank');
    await expect(page.locator('#bc-culture')).toMatchAriaSnapshot(`- navigation "Breadcrumb"`);
    await page.click('#rtl-true');
    await expect(page.locator('#bc-culture')).toHaveAttribute('dir', 'rtl');
    await expect(page.locator('#bc-culture').getByRole('link', { name: 'الرئيسية' })).toHaveCount(1);
  });
});
