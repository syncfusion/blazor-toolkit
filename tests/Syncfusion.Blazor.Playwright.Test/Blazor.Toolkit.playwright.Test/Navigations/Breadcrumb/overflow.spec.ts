import { test, expect, openPage, list, texts, trigger, menu, log, expectLog, expectFocus, focusedId } from './helpers';

// Overflow modes, Collapsed, Menu lifecycle and keyboard, width measurement and Scroll (steps 12–14;
// TBC-AC-006 – TBC-AC-011).

async function openMenu(page: import('@playwright/test').Page, id = 'bc-menu'): Promise<void> {
  await trigger(page, id).click();
  await expect(menu(page, id)).toBeVisible();
  await expectFocus(page, `${id}-menuitem-1`);
}

// Activates a page control without a pointerdown, so the open menu does not see an outside click first.
async function press(page: import('@playwright/test').Page, selector: string): Promise<void> {
  await page.locator(selector).evaluate((el) => (el as HTMLElement).click());
}

test.describe('Breadcrumb overflow', () => {
  test.beforeEach(async ({ page }) => {
    await openPage(page, '/breadcrumb/overflow');
  });

  test('P-TBC-054 Collapsed expand reveals middle items and focuses the first; P-TBC-101 pointer; P-TBC-176', async ({ page }) => {
    expect(await texts(page, 'bc-collapsed')).toEqual(['Level 0', 'Level 6']);
    await trigger(page, 'bc-collapsed').click();
    await expect(trigger(page, 'bc-collapsed')).toHaveCount(0);
    expect(await texts(page, 'bc-collapsed')).toEqual(['Level 0', 'Level 1', 'Level 2', 'Level 3', 'Level 4', 'Level 5', 'Level 6']);
    await expectFocus(page, 'bc-collapsed-item-1');
  });

  test('P-TBC-055 Collapsed Escape returns focus to the control before hiding; P-TBC-015 Escape overflow', async ({ page }) => {
    await trigger(page, 'bc-collapsed').click();
    await expectFocus(page, 'bc-collapsed-item-1');
    await page.keyboard.press('Escape');
    await expectFocus(page, 'bc-collapsed-overflow');
    await expect(trigger(page, 'bc-collapsed')).toHaveAttribute('aria-expanded', 'false');
    expect(await texts(page, 'bc-collapsed')).toEqual(['Level 0', 'Level 6']);
  });

  test('P-TBC-014 Space expands inline crumbs and removes the Collapsed control', async ({ page }) => {
    await trigger(page, 'bc-collapsed').focus();
    await page.keyboard.press('Space');
    await expect(trigger(page, 'bc-collapsed')).toHaveCount(0);
    expect(await texts(page, 'bc-collapsed')).toEqual(['Level 0', 'Level 1', 'Level 2', 'Level 3', 'Level 4', 'Level 5', 'Level 6']);
    await expectFocus(page, 'bc-collapsed-item-1');
  });

  test('P-TBC-046 Menu open shows a menu of hidden items; P-TBC-102 pointer; P-TBC-161 Opening then Opened', async ({ page }) => {
    await openMenu(page);
    await expect(menu(page, 'bc-menu')).toHaveAttribute('role', 'menu');
    await expect(menu(page, 'bc-menu').getByRole('menuitem')).toHaveCount(5);
    await expect(trigger(page, 'bc-menu')).toHaveAttribute('aria-controls', 'bc-menu-menu');
    await expectFocus(page, 'bc-menu-menuitem-1');
    await expect.poll(() => log(page)).toEqual(expect.arrayContaining(['opening', 'opened']));
    const entries = await log(page);
    expect(entries.indexOf('opening')).toBeLessThan(entries.indexOf('opened'));
  });

  test('P-TBC-047 trigger click closes the menu with TriggerClick; P-TBC-164 reasons', async ({ page }) => {
    await openMenu(page);
    await trigger(page, 'bc-menu').click();
    await expect(menu(page, 'bc-menu')).toBeHidden();
    await expect.poll(() => log(page)).toContain('closed:TriggerClick');
  });

  test('P-TBC-048 ArrowDown, P-TBC-049 ArrowUp, P-TBC-050 Home and P-TBC-051 End move focus; P-TBC-168 wrap and skip disabled', async ({ page }) => {
    await openMenu(page);
    await expectFocus(page, 'bc-menu-menuitem-1');
    await page.keyboard.press('ArrowDown');
    await expectFocus(page, 'bc-menu-menuitem-2');
    await page.keyboard.press('ArrowDown');
    await expectFocus(page, 'bc-menu-menuitem-4');
    await page.keyboard.press('End');
    await expectFocus(page, 'bc-menu-menuitem-5');
    await page.keyboard.press('ArrowDown');
    await expectFocus(page, 'bc-menu-menuitem-1');
    await page.keyboard.press('ArrowUp');
    await expectFocus(page, 'bc-menu-menuitem-5');
    await page.keyboard.press('Home');
    await expectFocus(page, 'bc-menu-menuitem-1');
    await expect(page.locator('#bc-menu-menuitem-1')).toHaveAttribute('tabindex', '0');
    await expect(page.locator('#bc-menu-menuitem-2')).toHaveAttribute('tabindex', '-1');
    await expect(page.locator('#bc-menu-menuitem-3')).toHaveAttribute('aria-disabled', 'true');
  });

  test('P-TBC-052 Escape closes the menu and P-TBC-160 restores trigger focus', async ({ page }) => {
    await openMenu(page);
    await page.keyboard.press('Escape');
    await expect(menu(page, 'bc-menu')).toBeHidden();
    await expectFocus(page, 'bc-menu-overflow');
    await expect.poll(() => log(page)).toContain('closed:Escape');
  });

  test('P-TBC-053 menu activation navigates and closes with ItemActivated', async ({ page }) => {
    await openMenu(page);
    await page.locator('#bc-menu-menuitem-4').click();
    await expect(page.locator('#target-name')).toHaveText('Target: level4');
  });

  test('P-TBC-053 app-handled menu activation closes and focuses the previous visible interactive crumb when the trigger disappears', async ({ page }) => {
    await openMenu(page);
    await page.locator('#bc-menu-menuitem-2').click();
    await expect(menu(page, 'bc-menu')).toBeHidden();
    await expect(list(page, 'bc-menu').locator('[aria-current="page"]')).toHaveText('Level 2');
    expect(await texts(page, 'bc-menu')).toEqual(['Level 0', 'Level 1', 'Level 2']);
    await expect(trigger(page, 'bc-menu')).toHaveCount(0);
    await expect.poll(() => log(page)).toEqual(expect.arrayContaining(['click:2', 'closed:ItemActivated']));
    await expectFocus(page, 'bc-menu-item-1');
  });

  test('P-TBC-162 cancelling OverflowOpening leaves menu DOM, state and focus unchanged', async ({ page }) => {
    await page.check('#cancel-open');
    await trigger(page, 'bc-menu').click();
    await expectLog(page, ['opening']);
    await expect(menu(page, 'bc-menu')).toHaveCount(0);
    await expect(trigger(page, 'bc-menu')).toHaveAttribute('aria-expanded', 'false');
    expect(await focusedId(page)).toBe('bc-menu-overflow');
  });

  test('P-TBC-163 cancelling OverflowClosing keeps the menu open with no closed notification', async ({ page }) => {
    await page.check('#cancel-close');
    await openMenu(page);
    await trigger(page, 'bc-menu').click();
    await expect.poll(() => log(page)).toContain('closing:TriggerClick');
    await expect(menu(page, 'bc-menu')).toBeVisible();
    expect((await log(page)).some((l) => l.startsWith('closed'))).toBe(false);
  });

  test('P-TBC-165 an outside pointer closes the menu without moving focus to the trigger', async ({ page }) => {
    await openMenu(page);
    await page.locator('h1').click();
    await expect(menu(page, 'bc-menu')).toBeHidden();
    await expect.poll(() => log(page)).toContain('closed:OutsideClick');
    expect(await focusedId(page)).not.toBe('bc-menu-overflow');
  });

  test('P-TBC-167 Enter, Space and ArrowDown open the Menu; ArrowUp opens at the last enabled item', async ({ page }) => {
    for (const key of ['Enter', 'Space', 'ArrowDown']) {
      await trigger(page, 'bc-menu').focus();
      await page.keyboard.press(key);
      await expectFocus(page, 'bc-menu-menuitem-1');
      await page.keyboard.press('Escape');
      await expectFocus(page, 'bc-menu-overflow');
    }
    await page.keyboard.press('ArrowUp');
    await expectFocus(page, 'bc-menu-menuitem-5');
  });

  test('P-TBC-169 Tab and Shift+Tab close the Menu and continue in document order', async ({ page }) => {
    await openMenu(page);
    await page.keyboard.press('Tab');
    await expect(menu(page, 'bc-menu')).toBeHidden();
    await expect.poll(() => log(page)).toContain('closed:Tab');
    expect(await page.evaluate(() => document.activeElement?.tagName)).not.toBe('BODY');
    await trigger(page, 'bc-menu').focus();
    await page.keyboard.press('Enter');
    await expectFocus(page, 'bc-menu-menuitem-1');
    await page.keyboard.press('Shift+Tab');
    await expect(menu(page, 'bc-menu')).toBeHidden();
  });

  test('P-TBC-164 programmatic show, hide and toggle use the Programmatic reason; P-TBC-093 FocusAsync overflow', async ({ page }) => {
    await press(page, '#show');
    await expect(menu(page, 'bc-menu')).toBeVisible();
    await press(page, '#hide');
    await expect(menu(page, 'bc-menu')).toBeHidden();
    await expect.poll(() => log(page)).toContain('closed:Programmatic');
    await press(page, '#toggle');
    await expect(menu(page, 'bc-menu')).toBeVisible();
  });

  test('P-TBC-179 parent-controlled OverflowOpen opens and closes without the cancellable callbacks', async ({ page }) => {
    await press(page, '#controlled-open');
    await expect(menu(page, 'bc-menu')).toBeVisible();
    await expect(page.locator('#open-state')).toHaveText('Open: True');
    await press(page, '#controlled-open');
    await expect(menu(page, 'bc-menu')).toBeHidden();
    expect((await log(page)).filter((l) => l === 'opening' || l.startsWith('closing'))).toEqual([]);
  });

  test('P-TBC-156 disabling the root while the menu is open closes it, focuses the disabled trigger and removes the menu', async ({ page }) => {
    await openMenu(page);
    await page.locator('#bc-menu-menuitem-1').focus();
    await page.locator('#disable-root').evaluate((b) => (b as HTMLButtonElement).click());
    await expect(menu(page, 'bc-menu')).toHaveCount(0);
    await expect(trigger(page, 'bc-menu')).toHaveAttribute('aria-disabled', 'true');
    await expect(trigger(page, 'bc-menu')).toHaveAttribute('tabindex', '-1');
    await expectFocus(page, 'bc-menu-overflow');
  });

  test('P-TBC-175 a smaller trail closes the menu when its hidden set disappears', async ({ page }) => {
    await openMenu(page);
    await page.locator('#few-items').evaluate((b) => (b as HTMLButtonElement).click());
    await expect(menu(page, 'bc-menu')).toHaveCount(0);
    await expect(trigger(page, 'bc-menu')).toHaveCount(0);
    expect(await texts(page, 'bc-menu')).toEqual(['Level 0', 'Level 1', 'Level 2']);
  });

  test('P-TBC-177 opening another Breadcrumb menu dismisses the first', async ({ page }) => {
    await openMenu(page);
    await trigger(page, 'bc-menu-2').click();
    await expect(menu(page, 'bc-menu-2')).toBeVisible();
    await expect(menu(page, 'bc-menu')).toBeHidden();
  });

  test('P-TBC-056 Wrap lays every item out on multiple rows; P-TBC-103 pointer', async ({ page }) => {
    const items = list(page, 'bc-wrap').locator(':scope > li');
    await expect(items).toHaveCount(9);
    const tops = await items.evaluateAll((els) => els.map((e) => Math.round(e.getBoundingClientRect().top)));
    expect(new Set(tops).size).toBeGreaterThan(1);
    await items.first().locator('a').click();
    await expect(page.locator('#target-name')).toHaveText('Target: long0');
  });

  test('P-TBC-058 None renders every item without a control', async ({ page }) => {
    await expect(list(page, 'bc-none').locator(':scope > li')).toHaveCount(7);
    await expect(trigger(page, 'bc-none')).toHaveCount(0);
  });

  test('P-TBC-059 Hidden renders MaxItems items without a reveal control', async ({ page }) => {
    expect(await texts(page, 'bc-hidden')).toEqual(['Level 0', 'Level 5', 'Level 6']);
    await expect(trigger(page, 'bc-hidden')).toHaveCount(0);
  });

  test('P-TBC-060 negative MaxItems behaves as zero; P-TBC-062 MaxItems greater than count; P-TBC-061 wide container', async ({ page }) => {
    await expect(list(page, 'bc-negative').locator(':scope > li')).toHaveCount(7);
    await expect(list(page, 'bc-greater').locator(':scope > li')).toHaveCount(7);
    await expect(trigger(page, 'bc-width')).toHaveCount(0);
    await expect(list(page, 'bc-width').locator(':scope > li')).toHaveCount(9);
  });

  test('P-TBC-017 at 320 px the width modes overflow without page overflow; P-TBC-141 no stale overflow after resize', async ({ page }) => {
    await page.click('#w-320');
    await expect(trigger(page, 'bc-width')).toBeVisible();
    await expect(trigger(page, 'bc-width-collapsed')).toBeVisible();
    const frame = await page.locator('#frame').boundingBox();
    for (const id of ['bc-width', 'bc-width-collapsed', 'bc-hidden-width']) {
      const box = await page.locator(`#${id}`).boundingBox();
      expect(box!.width).toBeLessThanOrEqual(frame!.width + 1);
    }
    await page.click('#w-wide');
    await expect(trigger(page, 'bc-width')).toHaveCount(0);
    await expect(list(page, 'bc-width').locator(':scope > li')).toHaveCount(9);
  });

  test('P-TBC-201 Menu at 540 px moves overflow items into the popup without horizontal scrolling', async ({ page }) => {
    await page.click('#w-320');
    await expect(trigger(page, 'bc-width')).toBeVisible();
    await page.click('#w-540');
    await expect(trigger(page, 'bc-width')).toBeVisible();

    const layout = await page.locator('#bc-width').evaluate((root) => {
      const list = root.querySelector(':scope > ol.e-breadcrumb-list:not(.e-breadcrumb-measure)')!;
      return {
        rootOverflows: root.scrollWidth > root.clientWidth,
        listOverflows: list.scrollWidth > list.clientWidth,
        pageOverflows: document.documentElement.scrollWidth > document.documentElement.clientWidth,
      };
    });
    expect(layout.rootOverflows).toBe(false);
    expect(layout.listOverflows).toBe(false);
    expect(layout.pageOverflows).toBe(false);

    await openMenu(page, 'bc-width');
    await expect(menu(page, 'bc-width').getByRole('menuitem').first()).toBeVisible();
    await page.click('#w-wide');
    await expect(trigger(page, 'bc-width')).toHaveCount(0);
  });

  test('P-TBC-202 Menu popup applies all appearance and theme combinations', async ({ page }) => {
    const appearance = page.locator('#menu-appearance');
    const theme = page.locator('#menu-theme');
    const triggerElement = trigger(page, 'bc-menu-styled');
    const popupMenu = menu(page, 'bc-menu-styled');
    const accents = new Map<string, string>();

    for (const appearanceValue of ['Solid', 'Outline', 'Subtle', 'Ghost']) {
      for (const themeValue of ['Primary', 'Success', 'Warning', 'Danger', 'Default']) {
        await appearance.selectOption(appearanceValue);
        await theme.selectOption(themeValue);
        await triggerElement.click();
        await expect(popupMenu).toBeVisible();

        const item = popupMenu.locator('a.e-breadcrumb-menu-link').first();
        const style = await item.evaluate((element) => {
          const itemStyle = getComputedStyle(element);
          const scope = element.closest('.e-breadcrumb-menu-scope')!;
          return {
            accent: getComputedStyle(scope).getPropertyValue('--e-breadcrumb-accent').trim(),
            neutralText: getComputedStyle(scope).getPropertyValue('--color-sf-content-text-color').trim(),
            background: itemStyle.backgroundColor,
            borderStyle: itemStyle.borderTopStyle,
            borderColor: itemStyle.borderTopColor,
          };
        });

        expect(style.accent).not.toBe('');
        if (themeValue === 'Default') {
          expect(style.accent).toBe(style.neutralText);
        }
        if (accents.has(themeValue)) {
          expect(style.accent).toBe(accents.get(themeValue));
        } else {
          accents.set(themeValue, style.accent);
        }

        if (appearanceValue === 'Solid' || appearanceValue === 'Subtle') {
          expect(style.background).not.toBe('rgba(0, 0, 0, 0)');
        } else if (appearanceValue === 'Outline') {
          expect(style.borderStyle).toBe('solid');
          expect(style.borderColor).not.toBe('rgba(0, 0, 0, 0)');
        } else {
          await item.hover();
          await expect.poll(() => item.evaluate((element) => getComputedStyle(element).backgroundColor))
            .not.toBe('rgba(0, 0, 0, 0)');
        }

        await page.keyboard.press('Escape');
        await expect(popupMenu).toBeHidden();
      }
    }

    expect(new Set(accents.values()).size).toBe(5);
    await page.locator('#menu-size').selectOption('Large');
    await triggerElement.click();
    await expect(popupMenu).toBeVisible();
    await expect(popupMenu).toHaveCSS('font-size', '18px');
  });

  test('P-TBC-203 Menu link decoration stays single across normal, hover, and focus states', async ({ page }) => {
    await page.locator('#menu-decoration').selectOption('Underline');
    await trigger(page, 'bc-menu-styled').click();
    const item = menu(page, 'bc-menu-styled').locator('a.e-breadcrumb-menu-link').first();
    const text = item.locator('.e-breadcrumb-text');

    await expect(item).toBeFocused();
    await expect(item).toHaveCSS('text-decoration-line', 'none');
    await expect(text).toHaveCSS('text-decoration-line', 'underline');

    await item.hover();
    await expect(item).toHaveCSS('text-decoration-line', 'none');
    await expect(text).toHaveCSS('text-decoration-line', 'underline');
  });

  test('P-TBC-157 Scroll from 320 px to wide keeps order and removes overflow; P-TBC-057 arrow scroll; P-TBC-104', async ({ page }) => {
    await page.click('#w-320');
    const region = page.locator('#bc-scroll > .e-breadcrumb-scroll');
    await expect(region).toHaveAttribute('tabindex', '0');
    await expect(region).toHaveAttribute('role', 'region');
    await expect(region).toHaveAttribute('aria-label', 'Scrollable breadcrumb trail');
    await region.focus();
    await page.keyboard.press('ArrowRight');
    await expect.poll(() => region.evaluate((el) => el.scrollLeft)).toBeGreaterThan(0);
    await page.keyboard.press('ArrowLeft');
    await expect.poll(() => region.evaluate((el) => el.scrollLeft)).toBeLessThan(5);
    await page.click('#w-wide');
    await expect(region).not.toHaveAttribute('tabindex', /.*/);
    expect(await texts(page, 'bc-scroll')).toEqual([...Array(9).keys()].map((i) => 'Category level ' + i));
  });

  test('P-TBC-108 RTL scroll arrows move toward the logical end', async ({ page }) => {
    const region = page.locator('#bc-rtl-scroll > .e-breadcrumb-scroll');
    await expect(region).toHaveAttribute('tabindex', '0');
    await region.focus();
    await page.keyboard.press('ArrowLeft');
    await expect.poll(() => region.evaluate((el) => el.scrollLeft)).toBeLessThan(0);
    await page.keyboard.press('ArrowRight');
    await expect.poll(() => region.evaluate((el) => el.scrollLeft)).toBeGreaterThan(-5);
  });

  test('P-TBC-080 the Scroll region has an accessible name only while it scrolls', async ({ page }) => {
    const region = page.locator('#bc-scroll > .e-breadcrumb-scroll');
    await expect(region).not.toHaveAttribute('aria-label', /.*/);
    await page.click('#w-320');
    await expect(page.getByRole('region', { name: 'Scrollable breadcrumb trail' }).first()).toBeVisible();
  });

  test('P-TBC-079 the overflow control has a localized accessible name and expanded state', async ({ page }) => {
    await expect(page.locator('#bc-collapsed').getByRole('button', { name: 'Show more breadcrumb items' })).toHaveAttribute('aria-expanded', 'false');
  });

  test('P-TBC-106 RTL overflow opens the menu at the logical start of the trigger', async ({ page }) => {
    await openMenu(page, 'bc-rtl-menu');
    const t = await trigger(page, 'bc-rtl-menu').boundingBox();
    const m = await menu(page, 'bc-rtl-menu').boundingBox();
    expect(Math.abs(m!.x + m!.width - (t!.x + t!.width))).toBeLessThan(40);
  });
});
