import AxeBuilder from '@axe-core/playwright';
import { test, expect, openPage, list, texts, trigger, menu, log, expectFocus, contrast, backgroundOf, BASE } from './helpers';
import type { Locator, Page } from '@playwright/test';

// Targets, focus, lifecycle, RTL/localization, themes, devices, churn, culture and Axe (TBC-AC-001, TBC-AC-002,
// TBC-AC-011 – TBC-AC-013, TBC-AC-015, TBC-AC-016).

const visible = (id: string) => `#${id} ol.e-breadcrumb-list:not(.e-breadcrumb-measure)`;
const interactive = (id: string) => `${visible(id)} a, ${visible(id)} button`;

async function boxes(page: Page, selector: string): Promise<DOMRect[]> {
  return page.locator(selector).evaluateAll((els) => els.map((e) => e.getBoundingClientRect().toJSON() as DOMRect));
}

async function focusRing(l: Locator): Promise<{ style: string; width: number; offset: number }> {
  return l.evaluate((e) => {
    const s = getComputedStyle(e);
    return { style: s.outlineStyle, width: parseFloat(s.outlineWidth), offset: parseFloat(s.outlineOffset) };
  });
}

async function axe(page: Page, include: string): Promise<string[]> {
  const result = await new AxeBuilder({ page }).include(include).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa']).analyze();
  return result.violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`);
}

test.describe('Breadcrumb targets and focus', () => {
  test.beforeEach(async ({ page }) => {
    await openPage(page, '/breadcrumb/overflow');
  });

  test('P-TBC-081 every interactive target is at least 44 x 44 CSS px', async ({ page }) => {
    const all: DOMRect[] = [];
    for (const id of ['bc-collapsed', 'bc-menu', 'bc-none', 'bc-rtl-menu']) {
      all.push(...(await boxes(page, interactive(id))));
    }
    await trigger(page, 'bc-menu').click();
    await expect(menu(page, 'bc-menu')).toBeVisible();
    all.push(...(await boxes(page, '#bc-menu-menu [role="menuitem"]')));
    expect(all.length).toBeGreaterThan(10);
    for (const b of all) {
      expect(b.width).toBeGreaterThanOrEqual(44);
      expect(b.height).toBeGreaterThanOrEqual(44);
    }
  });

  test('P-TBC-084 focus visible on the overflow control', async ({ page }) => {
    await page.locator('#bc-collapsed-item-0').focus();
    await page.keyboard.press('Tab');
    await expectFocus(page, 'bc-collapsed-overflow');
    const t = trigger(page, 'bc-collapsed');
    expect(await t.evaluate((e) => e.matches(':focus-visible'))).toBe(true);
    const ring = await focusRing(t);
    expect(ring.style).toBe('solid');
    expect(ring.width).toBeGreaterThanOrEqual(2);
    const color = await t.evaluate((e) => getComputedStyle(e).outlineColor);
    expect(contrast(color, await backgroundOf(t))).toBeGreaterThanOrEqual(3);
  });

  test('P-TBC-085 focus indicators stay within the component and viewport and are not clipped', async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 800 });
    const ids = ['bc-collapsed-item-0', 'bc-collapsed-overflow', 'bc-menu-item-0', 'bc-menu-overflow', 'bc-rtl-menu-overflow'];
    for (const id of ids) {
      const el = page.locator('#' + id);
      await el.scrollIntoViewIfNeeded();
      await el.focus();
      await page.keyboard.press('Shift+Tab');
      await page.keyboard.press('Tab');
      await expectFocus(page, id);
      const r = await el.evaluate((e) => {
        const s = getComputedStyle(e);
        const grow = parseFloat(s.outlineWidth) + parseFloat(s.outlineOffset);
        const b = e.getBoundingClientRect();
        let clipped = false;
        for (let n = e.parentElement; n; n = n.parentElement) {
          const cs = getComputedStyle(n);
          if (cs.overflowX !== 'visible' || cs.overflowY !== 'visible') {
            const c = n.getBoundingClientRect();
            if (b.left - grow < c.left - 0.5 || b.right + grow > c.right + 0.5 || b.top - grow < c.top - 0.5 || b.bottom + grow > c.bottom + 0.5) {
              clipped = n !== document.documentElement && n !== document.body;
            }
          }
        }
        return { left: b.left - grow, right: b.right + grow, top: b.top - grow, bottom: b.bottom + grow, clipped, vw: innerWidth, vh: innerHeight };
      });
      expect(r.clipped, id).toBe(false);
      expect(r.left, id).toBeGreaterThanOrEqual(0);
      expect(r.right, id).toBeLessThanOrEqual(r.vw);
      expect(r.top, id).toBeGreaterThanOrEqual(0);
      expect(r.bottom, id).toBeLessThanOrEqual(r.vh);
    }
  });

  test('P-TBC-148 Axe overflow: Collapsed, Menu and Scroll trails have no WCAG A/AA violations', async ({ page }) => {
    expect(await axe(page, '.test-container')).toEqual([]);
  });

  test('P-TBC-152 Axe menu: the open overflow menu has no WCAG A/AA violations', async ({ page }) => {
    await trigger(page, 'bc-menu').click();
    await expect(menu(page, 'bc-menu')).toBeVisible();
    expect(await axe(page, '#bc-menu-menu')).toEqual([]);
    expect(await axe(page, '#bc-menu')).toEqual([]);
  });

  test('P-TBC-145 zoom resize: at a 200% zoom-equivalent viewport the trail reflows without page overflow', async ({ page }) => {
    // OverflowMode.None ignores width by contract (TBC-OVF-005), so that fixture is removed from the page-reflow check.
    await page.locator('#bc-none').evaluate((e) => e.remove());
    // The Wrap fixture sits in a fixed 360 px demo box; make fixed-width fixture boxes fluid so only component layout is tested.
    await page.addStyleTag({ content: '.test-container div[style*="width:360px"], .test-container div[style*="width:320px"] { width: auto !important; }' });
    await page.setViewportSize({ width: 640, height: 400 });
    await page.setViewportSize({ width: 320, height: 256 });
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
    await expect.poll(async () => (await texts(page, 'bc-width')).length).toBeLessThan(9);
    await expect(trigger(page, 'bc-width')).toBeVisible();
    await page.setViewportSize({ width: 1400, height: 800 });
    await expect.poll(async () => (await texts(page, 'bc-width')).length).toBe(9);
  });
});

test.describe('Breadcrumb basic states', () => {
  test.beforeEach(async ({ page }) => {
    await openPage(page, '/breadcrumb/basic');
  });

  test('P-TBC-083 focus visible on a crumb link', async ({ page }) => {
    await page.locator('#before').focus();
    await page.keyboard.press('Tab');
    await expectFocus(page, 'bc-decl-item-0');
    const a = page.locator('#bc-decl-item-0');
    expect(await a.evaluate((e) => e.matches(':focus-visible'))).toBe(true);
    const ring = await focusRing(a);
    expect(ring.style).toBe('solid');
    expect(ring.width).toBeGreaterThanOrEqual(2);
    // The 2 px offset ring is drawn on the surface around the crumb, so it is measured against the parent surface.
    expect(contrast(await a.evaluate((e) => getComputedStyle(e).outlineColor), await backgroundOf(a.locator('xpath=..')))).toBeGreaterThanOrEqual(3);
  });

  test('P-TBC-127 icon state: icons render decoratively and follow DisplayMode', async ({ page }) => {
    const icon = page.locator(`${visible('bc-icon-only')} .e-breadcrumb-icon`).first();
    await expect(icon).toHaveAttribute('aria-hidden', 'true');
    await expect(list(page, 'bc-icon-only').locator('li').first()).toHaveClass(/e-icon-item/);
    await expect(list(page, 'bc-icon-only').locator('li').nth(1)).not.toHaveClass(/e-icon-item/);
    await expect(page.locator('#bc-icon-only').getByRole('link', { name: 'Home' })).toBeVisible();
    const hidden = list(page, 'bc-icon-only').locator('li').first().locator('.e-breadcrumb-text');
    await expect(hidden).toHaveClass(/e-breadcrumb-text-hidden/);
    expect((await hidden.boundingBox())!.width).toBeLessThanOrEqual(1);
  });

  test('P-TBC-147 Axe default: declarative and DataSource trails have no WCAG A/AA violations', async ({ page }) => {
    expect(await axe(page, '#bc-decl')).toEqual([]);
    expect(await axe(page, '#bc-data')).toEqual([]);
    expect(await axe(page, '#bc-icon-only')).toEqual([]);
  });

  test('P-TBC-149 Axe disabled: disabled item and root trails have no WCAG A/AA violations', async ({ page }) => {
    expect(await axe(page, '#bc-disabled-item')).toEqual([]);
    expect(await axe(page, '#bc-disabled-root')).toEqual([]);
  });

  test('P-TBC-151 Axe empty: the empty trail with EmptyTemplate has no WCAG A/AA violations', async ({ page }) => {
    await expect(page.locator('#empty-text')).toBeVisible();
    expect(await axe(page, '#bc-empty')).toEqual([]);
  });
});

test.describe('Breadcrumb themes and devices', () => {
  test.beforeEach(async ({ page }) => {
    await openPage(page, '/breadcrumb/themes');
  });

  test('P-TBC-082 hover affordance changes the crumb surface and shows a pointer cursor', async ({ page }) => {
    const a = page.locator(`${visible('bc-outline-primary')} a`).first();
    const bg = () => a.evaluate((e) => getComputedStyle(e).backgroundColor);
    await page.mouse.move(0, 0);
    const before = await bg();
    await a.hover();
    await expect.poll(bg).not.toBe(before);
    expect(await a.evaluate((e) => getComputedStyle(e).cursor)).toBe('pointer');
    const current = page.locator('#bc-outline-primary [aria-current="page"]');
    expect(await current.evaluate((e) => getComputedStyle(e).cursor)).not.toBe('pointer');
  });

  test('P-TBC-112 dark visual tokens: dark trail text meets 4.5:1 on the dark surface', async ({ page }) => {
    const surface = await backgroundOf(page.locator('#shot-dark'));
    expect(contrast(surface, 'rgb(0, 0, 0)')).toBeLessThan(3);
    for (const sel of [`${visible('bc-dark')} a`, '#bc-dark [aria-current="page"]', `${visible('bc-dark-primary')} a`, `${visible('bc-dark-success')} a`, `${visible('bc-dark-danger')} a`]) {
      const el = page.locator(sel).first();
      expect(contrast(await el.evaluate((e) => getComputedStyle(e).color), await backgroundOf(el)), sel).toBeGreaterThanOrEqual(4.5);
    }
    const sep = list(page, 'bc-dark').locator('.e-breadcrumb-separator').first();
    expect(contrast(await sep.evaluate((e) => getComputedStyle(e).color), surface)).toBeGreaterThanOrEqual(3);
  });

  test('P-TBC-113 light visual tokens: light trail text meets 4.5:1 on the light surface', async ({ page }) => {
    const surface = await backgroundOf(page.locator('#shot-light'));
    expect(contrast(surface, 'rgb(255, 255, 255)')).toBeLessThan(3);
    for (const sel of [`${visible('bc-light')} a`, '#bc-light [aria-current="page"]', `${visible('bc-outline-success')} a`]) {
      const el = page.locator(sel).first();
      expect(contrast(await el.evaluate((e) => getComputedStyle(e).color), await backgroundOf(el)), sel).toBeGreaterThanOrEqual(4.5);
    }
    const sep = list(page, 'bc-light').locator('.e-breadcrumb-separator').first();
    expect(contrast(await sep.evaluate((e) => getComputedStyle(e).color), surface)).toBeGreaterThanOrEqual(3);
  });

  test('P-TBC-114 high contrast: forced colors map crumbs, separators and the trigger to system colors', async ({ page }) => {
    await page.emulateMedia({ forcedColors: 'active' });
    const a = page.locator(`${visible('bc-light')} a`).first();
    expect(await a.evaluate((e) => getComputedStyle(e).forcedColorAdjust)).toBe('none');
    const sys = await page.evaluate(() => {
      const probe = document.createElement('span');
      probe.style.color = 'LinkText';
      probe.style.background = 'Canvas';
      document.body.append(probe);
      const s = getComputedStyle(probe);
      const r = { link: s.color, canvas: s.backgroundColor };
      probe.remove();
      return r;
    });
    expect(await a.evaluate((e) => getComputedStyle(e).color)).toBe(sys.link);
    expect(await a.evaluate((e) => getComputedStyle(e).backgroundColor)).toBe(sys.canvas);
    await expect(trigger(page, 'bc-runtime')).toBeVisible();
    expect((await list(page, 'bc-light').locator('.e-breadcrumb-separator').first().boundingBox())!.width).toBeGreaterThan(0);
  });

  test('P-TBC-115 reduced motion: revealed Collapsed items do not animate', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await trigger(page, 'bc-runtime').click();
    const revealed = list(page, 'bc-runtime').locator('.e-breadcrumb-revealed').first();
    await expect(revealed).toBeVisible();
    expect(await revealed.evaluate((e) => getComputedStyle(e).animationName)).toBe('none');
  });

  test('P-TBC-124 theme token fallback: unset content tokens still produce readable, styled crumbs', async ({ page }) => {
    // Remove the Toolkit theme sheet so only SfThemeRoot tokens and component fallbacks apply.
    await page.evaluate(() => document.querySelector('link[href*="fluent.min.css"]')?.remove());
    await expect(page.locator('link[href*="fluent.min.css"]')).toHaveCount(0);
    const a = page.locator(`${visible('bc-outline-primary')} a`).first();
    const fg = await a.evaluate((e) => getComputedStyle(e).color);
    expect(contrast(fg, await backgroundOf(a))).toBeGreaterThanOrEqual(4.5);
    expect(await a.evaluate((e) => getComputedStyle(e).borderTopStyle)).toBe('solid');
    const target = (await a.boundingBox())!;
    expect(target.height).toBeGreaterThanOrEqual(44);
    // Consumer override below 44px cannot shrink the target (TBC-THEME-003).
    await page.locator('#bc-outline-primary').evaluate((e) => (e as HTMLElement).style.setProperty('--e-breadcrumb-target', '20px'));
    expect((await a.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  });

  test('P-TBC-125 component-only host: isolation and theme stylesheets load and no demo-shell CSS is needed', async ({ page }) => {
    const responses: Record<string, number> = {};
    page.on('response', (r) => { responses[new URL(r.url()).pathname] = r.status(); });
    await openPage(page, '/breadcrumb/themes');
    // 200 or 304 (served from a validated cache) are both successful stylesheet responses.
    expect([200, 304]).toContain(responses['/_content/Syncfusion.Blazor.Toolkit/Syncfusion.Blazor.Toolkit.bundle.scp.css']);
    expect([200, 304]).toContain(responses['/_content/Syncfusion.Blazor.Toolkit/styles/fluent.min.css']);
    await page.evaluate(() => {
      for (const l of Array.from(document.querySelectorAll('link[rel="stylesheet"]')) as HTMLLinkElement[]) {
        if (!l.href.includes('_content/Syncfusion.Blazor.Toolkit/')) l.remove();
      }
    });
    const nav = page.locator('#bc-light');
    await expect(nav).toHaveClass(/e-breadcrumb e-breadcrumb-appearance-solid e-breadcrumb-theme-primary e-breadcrumb-size-medium/);
    const ol = list(page, 'bc-light');
    expect(await ol.evaluate((e) => getComputedStyle(e).display)).toBe('flex');
    expect(await ol.evaluate((e) => getComputedStyle(e).listStyleType)).toBe('none');
    expect(await nav.evaluate((e) => getComputedStyle(e).getPropertyValue('--e-breadcrumb-target').trim())).toBe('44px');
    expect(await nav.evaluate((e) => getComputedStyle(e).getPropertyValue('--e-breadcrumb-font-size').trim())).toBe('14px');
    const a = page.locator(`${visible('bc-light')} a`).first();
    expect((await a.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  });

  test('P-TBC-105 RTL item order: the first crumb is rightmost in an RTL trail', async ({ page }) => {
    const xs = await list(page, 'bc-rtl').locator(':scope > li').evaluateAll((els) => els.map((e) => e.getBoundingClientRect().x));
    for (let i = 1; i < xs.length; i++) expect(xs[i - 1]).toBeGreaterThan(xs[i]);
    expect((await texts(page, 'bc-rtl'))[0]).toBe('Home');
  });

  test('P-TBC-107 RTL separator sits on the inline-end (left) side of its crumb and mirrors', async ({ page }) => {
    const li = list(page, 'bc-rtl').locator(':scope > li').first();
    const content = (await li.locator('.e-breadcrumb-content').boundingBox())!;
    const sep = (await li.locator('.e-breadcrumb-separator').boundingBox())!;
    expect(sep.x + sep.width).toBeLessThanOrEqual(content.x + 0.5);
    const rotate = (id: string) => list(page, id).locator('.e-breadcrumb-separator').first().evaluate((e) => getComputedStyle(e, '::before').transform);
    expect(await rotate('bc-rtl')).not.toBe(await rotate('bc-light'));
  });

  test('P-TBC-143 runtime direction removal: clearing parent dir returns the trail to LTR', async ({ page }) => {
    const xs = () => list(page, 'bc-inherit').locator(':scope > li').evaluateAll((els) => els.map((e) => e.getBoundingClientRect().x));
    expect((await xs())[0]).toBeGreaterThan((await xs()).at(-1)!);
    await expect(page.locator('#bc-inherit')).not.toHaveAttribute('dir', /.+/);
    await page.click('#clear-dir');
    await expect(page.locator('#shot-inherit')).not.toHaveAttribute('dir', /.+/);
    await expect.poll(async () => { const v = await xs(); return v[0] < v[v.length - 1]; }).toBe(true);
    await page.click('#set-parent-rtl');
    await expect.poll(async () => { const v = await xs(); return v[0] > v[v.length - 1]; }).toBe(true);
  });

  test('P-TBC-144 prefers-reduced-motion change at runtime takes effect without reload', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'no-preference' });
    await trigger(page, 'bc-runtime').click();
    const revealed = list(page, 'bc-runtime').locator('.e-breadcrumb-revealed').first();
    await expect(revealed).toBeVisible();
    expect(await revealed.evaluate((e) => getComputedStyle(e).animationName)).toMatch(/^e-breadcrumb-reveal/);
    await page.emulateMedia({ reducedMotion: 'reduce' });
    expect(await revealed.evaluate((e) => getComputedStyle(e).animationName)).toBe('none');
  });
});

test.describe('Breadcrumb devices', () => {
  for (const [id, name, size, touch] of [
    ['P-TBC-116', 'touch tablet', { width: 820, height: 1180 }, true],
    ['P-TBC-117', 'touch phone', { width: 390, height: 844 }, true],
    ['P-TBC-118', 'orientation portrait', { width: 768, height: 1024 }, false],
    ['P-TBC-119', 'orientation landscape', { width: 1024, height: 768 }, false],
  ] as const) {
    test(`${id} ${name}: trail fits, targets are 44 px and a tap opens and navigates`, async ({ browser }) => {
      const context = await browser.newContext({ viewport: size, hasTouch: touch, isMobile: touch });
      const page = await context.newPage();
      const errors: string[] = [];
      page.on('pageerror', (e) => errors.push(e.message));
      page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
      await openPage(page, '/breadcrumb/overflow');
      expect(await page.evaluate(() => window.matchMedia('(orientation: portrait)').matches)).toBe(size.height > size.width);
      // OverflowMode.None ignores width by contract (TBC-OVF-005); every width-aware trail must fit the device.
      await page.locator('#bc-none').evaluate((e) => e.remove());
      await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(size.width);
      for (const b of await boxes(page, interactive('bc-menu'))) {
        expect(b.width).toBeGreaterThanOrEqual(44);
        expect(b.height).toBeGreaterThanOrEqual(44);
      }
      const t = trigger(page, 'bc-menu');
      if (touch) await t.tap(); else await t.click();
      await expect(menu(page, 'bc-menu')).toBeVisible();
      const m = (await menu(page, 'bc-menu').boundingBox())!;
      expect(m.x).toBeGreaterThanOrEqual(0);
      expect(m.x + m.width).toBeLessThanOrEqual(size.width);
      const item = page.locator('#bc-menu-menuitem-1');
      if (touch) await item.tap(); else await item.click();
      await expect(page).toHaveURL(/\/breadcrumb\/target\/level1$/);
      expect(errors).toEqual([]);
      await context.close();
    });
  }
});

test.describe('Breadcrumb lifecycle, culture and churn', () => {
  test.beforeEach(async ({ page }) => {
    await openPage(page, '/breadcrumb/state');
  });

  test('P-TBC-095 dispose raises no events and leaves no menu or observer behind', async ({ page }) => {
    await trigger(page, 'bc-dispose').click();
    await expect(menu(page, 'bc-dispose')).toBeVisible();
    await expect.poll(() => log(page)).toContain('opened');
    await page.locator('#remove-menu').evaluate((e) => (e as HTMLElement).click());
    await expect(page.locator('#bc-dispose')).toHaveCount(0);
    await expect(page.locator('#bc-dispose-menu')).toHaveCount(0);
    await page.setViewportSize({ width: 400, height: 600 });
    await page.mouse.click(5, 5);
    await page.keyboard.press('Escape');
    await page.waitForTimeout(300);
    const entries = await log(page);
    expect(entries.slice(entries.indexOf('removed') + 1)).toEqual([]);
  });

  test('P-TBC-096 interactivity no stale state: a re-rendered page starts closed with fresh ids and focus', async ({ page }) => {
    await trigger(page, 'bc-dispose').click();
    await expect(menu(page, 'bc-dispose')).toBeVisible();
    await page.goto(`${BASE}/breadcrumb/target/away`);
    await expect(page.locator('#target-name')).toHaveText('Target: away');
    await page.goBack();
    await expect(page.locator('#interactive-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
    await expect(trigger(page, 'bc-dispose')).toHaveAttribute('aria-expanded', 'false');
    await expect(page.locator('#bc-dispose-menu')).toHaveCount(0);
    await expect(page.locator('[id="bc-dispose"]')).toHaveCount(1);
    await trigger(page, 'bc-dispose').click();
    await expectFocus(page, 'bc-dispose-menuitem-1');
  });

  test('P-TBC-140 template throw: the error path is visible and no success event is raised', async ({ page }) => {
    await page.click('#throw-template');
    await expect(page.locator('#template-error')).toHaveText('The trail could not be shown.');
    await expect(page.locator('#bc-throw')).toHaveCount(0);
    const entries = await log(page);
    expect(entries.filter((e) => e.startsWith('throw-'))).toEqual([]);
    // The circuit survives: the rest of the page still works.
    await trigger(page, 'bc-state-collapsed').click();
    await expect(trigger(page, 'bc-state-collapsed')).toHaveAttribute('aria-expanded', 'true');
  }, );

  test('P-TBC-109 localization ar: Arabic culture applies RTL from the app and keeps consumer text', async ({ page }) => {
    await page.click('#culture-ar');
    await expect(page.locator('#culture-name')).toHaveText('Culture: ar-SA');
    const xs = await list(page, 'bc-culture').locator(':scope > li').evaluateAll((els) => els.map((e) => e.getBoundingClientRect().x));
    expect(xs[0]).toBeGreaterThan(xs[xs.length - 1]);
    expect(await texts(page, 'bc-culture')).toEqual(['الرئيسية', 'Ελληνικά', '日本語']);
    await expect(trigger(page, 'bc-culture')).toHaveAttribute('aria-label', 'Show more breadcrumb items');
  });

  test('P-TBC-110 localization fallback: a culture without resources uses the invariant labels', async ({ page }) => {
    await page.click('#culture-fr');
    await expect(page.locator('#culture-name')).toHaveText('Culture: fr-CH');
    await page.click('#label-blank');
    await expect(page.locator('#bc-culture')).toHaveAttribute('aria-label', 'Breadcrumb');
    await expect(trigger(page, 'bc-culture')).toHaveAttribute('aria-label', 'Show more breadcrumb items');
    await trigger(page, 'bc-culture').click();
    await expect(menu(page, 'bc-culture')).toBeVisible();
    await expect(menu(page, 'bc-culture').getByRole('menuitem', { name: 'Café' })).toBeVisible();
  });

  test('P-TBC-142 runtime culture change keeps the trail, active item and open state consistent', async ({ page }) => {
    await page.click('#culture-ar');
    await expect(page.locator('#culture-host')).toHaveAttribute('dir', 'rtl');
    await page.click('#culture-en');
    await expect(page.locator('#culture-name')).toHaveText('Culture: en-US');
    await expect(page.locator('#culture-host')).not.toHaveAttribute('dir', /.+/);
    await expect(list(page, 'bc-culture').locator('[aria-current="page"]')).toHaveText('日本語');
    const xs = await list(page, 'bc-culture').locator(':scope > li').evaluateAll((els) => els.map((e) => e.getBoundingClientRect().x));
    expect(xs[0]).toBeLessThan(xs[xs.length - 1]);
    await trigger(page, 'bc-culture').click();
    await expect(menu(page, 'bc-culture').getByRole('menuitem')).toHaveCount(2);
  });

  test('P-TBC-146 localization label change updates the landmark name in place', async ({ page }) => {
    const nav = page.locator('#bc-culture');
    await nav.evaluate((e) => ((e as HTMLElement & { __m?: number }).__m = 1));
    await expect(nav).toHaveAttribute('aria-label', 'Store path');
    await page.click('#label-change');
    await expect(nav).toHaveAttribute('aria-label', 'Catalog path');
    await page.click('#label-blank');
    await expect(nav).toHaveAttribute('aria-label', 'Breadcrumb');
    expect(await nav.evaluate((e) => (e as HTMLElement & { __m?: number }).__m)).toBe(1);
  });

  test('P-TBC-136 Root parameter churn: repeated appearance, size, color, MaxItems and Disabled changes stay consistent', async ({ page }) => {
    const nav = page.locator('#bc-churn');
    for (let i = 1; i <= 12; i++) {
      await page.click('#churn');
      const state = (await page.locator('#churn-state').textContent())!.split('|');
      await expect(page.locator('#churn-state')).toHaveText(new RegExp('^' + i + '\\|'));
      const [, appearance, size, color, maxItems, disabled] = (await page.locator('#churn-state').textContent())!.split('|');
      expect(state.length).toBe(6);
      const kebab = (s: string) => s.replace(/([a-z])([A-Z])/g, '$1-$2').toLowerCase();
      await expect(nav).toHaveClass(new RegExp(`e-breadcrumb-appearance-${kebab(appearance)}\\b`));
      await expect(nav).toHaveClass(new RegExp(`e-breadcrumb-size-${kebab(size)}\\b`));
      await expect(nav).toHaveClass(new RegExp(`e-breadcrumb-theme-${kebab(color)}\\b`));
      const cls = (await nav.getAttribute('class'))!;
      expect(cls.match(/e-breadcrumb-appearance-/g)!.length).toBe(1);
      expect(cls.match(/e-breadcrumb-size-/g)!.length).toBe(1);
      expect(cls.match(/e-breadcrumb-theme-/g)!.length).toBe(1);
      // Seven items exceed every MaxItems value used (2–5), so Collapsed shows first and last plus the control (TBC-OVF-007).
      expect(Number(maxItems)).toBeLessThan(7);
      await expect(list(page, 'bc-churn').locator(':scope > li:not(.e-breadcrumb-collapsed-item)')).toHaveCount(2);
      await expect(list(page, 'bc-churn').locator(':scope > li.e-breadcrumb-collapsed-item')).toHaveCount(1);
      if (disabled === 'True') {
        await expect(nav).toHaveClass(/e-disabled/);
        await expect(trigger(page, 'bc-churn')).toHaveAttribute('aria-disabled', 'true');
      } else {
        await expect(nav).not.toHaveClass(/e-disabled/);
        await expect(trigger(page, 'bc-churn')).not.toHaveAttribute('aria-disabled', /.*/);
      }
      await expect(list(page, 'bc-churn').locator('[aria-current="page"]')).toHaveCount(1);
    }
  });
});

test.describe('Breadcrumb performance', () => {
  test('P-TBC-180 50 instances x 10 items use one observer each; render and resize timings are recorded', async ({ page }) => {
    await page.addInitScript(() => {
      const w = window as unknown as { __observed: Element[]; __observers: number };
      w.__observed = [];
      w.__observers = 0;
      const Native = window.ResizeObserver;
      window.ResizeObserver = class extends Native {
        constructor(cb: ResizeObserverCallback) { super(cb); w.__observers++; }
        observe(target: Element, options?: ResizeObserverOptions): void { w.__observed.push(target); super.observe(target, options); }
      };
    });
    const start = Date.now();
    await page.goto(`${BASE}/breadcrumb/stress`, { waitUntil: 'commit' });
    await expect(page.locator('#interactive-ready')).toHaveAttribute('data-ready', 'true', { timeout: 30000 });
    await expect(page.locator('#stress-frame > nav.e-breadcrumb')).toHaveCount(50);
    await expect.poll(() => page.evaluate(() => (window as unknown as { __observed: Element[] }).__observed.filter((e) => e.matches('nav.e-breadcrumb')).length), { timeout: 15000 }).toBe(50);
    const firstRender = Date.now() - start;
    const per = await page.evaluate(() => {
      const w = window as unknown as { __observed: Element[]; __observers: number };
      const navs = w.__observed.filter((e) => e.matches('nav.e-breadcrumb'));
      return { navs: navs.length, unique: new Set(navs.map((n) => n.id)).size };
    });
    expect(per).toEqual({ navs: 50, unique: 50 });
    for (let i = 0; i < 50; i++) {
      await expect(page.locator(`#bc-stress-${i} ol:not(.e-breadcrumb-measure) > li`)).toHaveCount(10);
    }

    const resizeStart = Date.now();
    await page.click('#stress-narrow');
    await expect.poll(async () => page.locator('#stress-frame > nav.e-breadcrumb').evaluateAll((navs) =>
      navs.filter((n) => n.querySelector('ol:not(.e-breadcrumb-measure) .e-breadcrumb-menu-trigger')).length), { timeout: 30000, intervals: [20] }).toBe(50);
    const resize = Date.now() - resizeStart;
    for (let i = 0; i < 50; i++) {
      expect(await page.locator(`#bc-stress-${i} ol:not(.e-breadcrumb-measure) > li`).count()).toBeLessThan(10);
    }
    const observers = await page.evaluate(() => (window as unknown as { __observers: number }).__observers);
    console.log(`P-TBC-180 timings: first render to 50 observed instances = ${firstRender} ms; 1200px -> 360px resize until all 50 show the Menu trigger = ${resize} ms; ResizeObserver instances on page = ${observers}; breadcrumb navs observed = ${per.navs}`);
  });
});
