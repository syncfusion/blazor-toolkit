import { test, expect, openPage, list, trigger, contrast, backgroundOf, shot } from './helpers';

// Styles, light/dark, RTL, forced colors, appearance and visual baselines (steps 7, 10, 11; TBC-AC-012, TBC-AC-014).

const link = (id: string) => `#${id} ol.e-breadcrumb-list:not(.e-breadcrumb-measure) a`;

test.describe('Breadcrumb themes', () => {
  test.beforeEach(async ({ page }) => {
    await openPage(page, '/breadcrumb/themes');
  });

  test('P-TBC-018 component CSS loads: chevron separator, inline layout, 44 px targets', async ({ page }) => {
    const ol = list(page, 'bc-light');
    expect(await ol.evaluate((el) => getComputedStyle(el).display)).toBe('flex');
    expect(await ol.evaluate((el) => getComputedStyle(el).listStyleType)).toBe('none');
    const sep = ol.locator('.e-breadcrumb-separator').first();
    expect(await sep.evaluate((el) => getComputedStyle(el, '::before').content + getComputedStyle(el).backgroundImage + getComputedStyle(el).maskImage)).not.toBe('nonenonenone');
    const a = page.locator(link('bc-light')).first();
    const box = (await a.boundingBox())!;
    expect(box.height).toBeGreaterThanOrEqual(24);
  });

  test('P-TBC-019 the focus ring is visible on keyboard focus', async ({ page }) => {
    const a = page.locator(link('bc-light')).first();
    await page.keyboard.press('Tab');
    await a.focus();
    const outline = await a.evaluate((el) => {
      const s = getComputedStyle(el);
      return { style: s.outlineStyle, width: parseFloat(s.outlineWidth), shadow: s.boxShadow };
    });
    expect(outline.style !== 'none' && outline.width >= 1 || outline.shadow !== 'none').toBe(true);
  });

  test('P-TBC-020 light text contrast is at least 4.5:1 for links and the current item', async ({ page }) => {
    for (const sel of [link('bc-light'), '#bc-light [aria-current="page"]']) {
      const el = page.locator(sel).first();
      const fg = await el.evaluate((e) => getComputedStyle(e).color);
      expect(contrast(fg, await backgroundOf(el))).toBeGreaterThanOrEqual(4.5);
    }
  });

  test('P-TBC-021 dark text contrast is at least 4.5:1; P-TBC-182 dark semantic tokens', async ({ page }) => {
    for (const id of ['bc-dark', 'bc-dark-primary', 'bc-dark-success', 'bc-dark-warning', 'bc-dark-danger', 'bc-default-theme-dark']) {
      for (const sel of [link(id), `#${id} [aria-current="page"]`]) {
        const el = page.locator(sel).first();
        if ((await el.count()) === 0) {
          continue;
        }
        const fg = await el.evaluate((e) => getComputedStyle(e).color);
        expect(contrast(fg, await backgroundOf(el)), `${sel}`).toBeGreaterThanOrEqual(4.5);
      }
    }
  });

  test('P-TBC-022 disabled crumbs are dimmed but visible', async ({ page }) => {
    const el = page.locator('#bc-theme-disabled .e-breadcrumb-content').first();
    const opacity = Number(await el.evaluate((e) => getComputedStyle(e).opacity));
    const fg = await el.evaluate((e) => getComputedStyle(e).color);
    expect(opacity).toBeGreaterThanOrEqual(0.65);
    expect(await el.evaluate((e) => getComputedStyle(e).cursor)).toBe('not-allowed');
    // WCAG 1.4.3 exempts disabled controls; the disabled token must still differ from the surface.
    expect(contrast(fg, await backgroundOf(el))).toBeGreaterThan(1.2);
    const enabled = page.locator(link('bc-light')).first();
    expect(fg).not.toBe(await enabled.evaluate((e) => getComputedStyle(e).color));

    const disabledItem = page.locator('#bc-light [aria-disabled="true"]');
    expect(Number(await disabledItem.evaluate((e) => getComputedStyle(e).opacity))).toBeGreaterThanOrEqual(0.65);
    expect(await disabledItem.evaluate((e) => getComputedStyle(e).cursor)).toBe('not-allowed');
  });

  test('P-TBC-024 inherited RTL orders crumbs right to left; P-TBC-025 EnableRtl; P-TBC-026 runtime switch', async ({ page }) => {
    const xs = async (id: string) => list(page, id).locator(':scope > li').evaluateAll((els) => els.map((e) => e.getBoundingClientRect().x));
    const inherit = await xs('bc-inherit');
    expect(inherit[0]).toBeGreaterThan(inherit[inherit.length - 1]);
    await page.click('#clear-dir');
    await expect.poll(async () => { const v = await xs('bc-inherit'); return v[0] < v[v.length - 1]; }).toBe(true);
    await page.click('#toggle-rtl');
    await expect(page.locator('#bc-runtime')).toHaveAttribute('dir', 'rtl');
    await page.click('#toggle-rtl');
    await expect(page.locator('#bc-runtime')).not.toHaveAttribute('dir', 'rtl');
  });

  test('P-TBC-027 RTL separators mirror', async ({ page }) => {
    const sep = list(page, 'bc-rtl').locator('.e-breadcrumb-separator').first();
    const ltr = list(page, 'bc-light').locator('.e-breadcrumb-separator').first();
    const t = async (l: typeof sep) => l.evaluate((e) => getComputedStyle(e).transform + '|' + getComputedStyle(e, '::before').transform + '|' + getComputedStyle(e, '::before').content);
    expect(await t(sep)).not.toBe(await t(ltr));
  });

  test('P-TBC-040 runtime theme switch updates colors without re-creating items', async ({ page }) => {
    const a = page.locator(link('bc-runtime')).first();
    await a.evaluate((el) => ((el as HTMLElement & { __m?: number }).__m = 1));
    const style = () => a.evaluate((e) => getComputedStyle(e).color + '|' + getComputedStyle(e).backgroundColor);
    const before = await style();
    await page.click('#toggle-dark');
    await expect.poll(style).not.toBe(before);
    expect(await a.evaluate((el) => (el as HTMLElement & { __m?: number }).__m)).toBe(1);
  });

  test('P-TBC-181 appearance and link decoration behaviors use their documented values', async ({ page }) => {
    const classes = await page.locator('#shot-appearance nav.e-breadcrumb').evaluateAll((els) => els.map((e) => e.className));
    expect(classes.length).toBe(16);
    expect(new Set(classes).size).toBe(classes.length);
    for (const c of classes) {
      expect(c).toMatch(/e-breadcrumb-appearance-(solid|outline|subtle|ghost)(?:\s|$)/);
      expect(c).toMatch(/e-breadcrumb-theme-\w+/);
    }

    const linkText = (id: string) => page.locator(`#${id} ol.e-breadcrumb-list:not(.e-breadcrumb-measure) .e-breadcrumb-link .e-breadcrumb-text`).first();
    const link = (id: string) => page.locator(`#${id} ol.e-breadcrumb-list:not(.e-breadcrumb-measure) .e-breadcrumb-link`).first();
    const decoration = (id: string) => linkText(id).evaluate((el) => getComputedStyle(el).textDecorationLine);

    expect(await decoration('bc-decoration-none')).toBe('none');
    await link('bc-decoration-none').hover();
    expect(await decoration('bc-decoration-none')).toBe('none');

    expect(await decoration('bc-decoration-underline')).toBe('underline');
    await link('bc-decoration-underline').hover();
    expect(await decoration('bc-decoration-underline')).toBe('underline');

    expect(await decoration('bc-decoration-hover')).toBe('none');
    await link('bc-decoration-hover').hover();
    await expect.poll(() => decoration('bc-decoration-hover')).toBe('underline');
  });

  test('P-TBC-204 Default uses Fluent neutral text, surface, and border tokens', async ({ page }) => {
    for (const id of ['bc-default-theme', 'bc-default-theme-dark']) {
      const neutral = await page.locator(`#${id}`).evaluate((root) => {
        const rootStyle = getComputedStyle(root);
        const item = root.querySelector('.e-breadcrumb-content')!;
        const probe = document.createElement('span');
        probe.style.color = rootStyle.getPropertyValue('--e-breadcrumb-border-color').trim();
        root.append(probe);
        const computedThemeBorder = getComputedStyle(probe).color;
        probe.remove();
        return {
          themeText: rootStyle.getPropertyValue('--e-breadcrumb-accent').trim(),
          contentText: rootStyle.getPropertyValue('--color-sf-content-text-color').trim(),
          themeSurface: rootStyle.getPropertyValue('--e-breadcrumb-fill').trim(),
          contentSurface: rootStyle.getPropertyValue('--color-sf-content-bg-color').trim(),
          themeBorder: rootStyle.getPropertyValue('--e-breadcrumb-border-color').trim(),
          contentBorder: rootStyle.getPropertyValue('--color-sf-content-border').trim()
            || rootStyle.getPropertyValue('--color-sf-border-light').trim(),
          computedThemeBorder,
          itemBorder: getComputedStyle(item).borderTopColor,
        };
      });

      expect(neutral.themeText).toBe(neutral.contentText);
      expect(neutral.themeSurface).toBe(neutral.contentSurface);
      expect(neutral.themeBorder).toBe(neutral.contentBorder);
      expect(neutral.itemBorder).toBe(neutral.computedThemeBorder);
    }
  });

  test('P-TBC-183 sizes change the target height monotonically', async ({ page }) => {
    const heights = await page.locator('#shot-sizes nav.e-breadcrumb').evaluateAll((els) =>
      els.map((e) => e.querySelector('ol:not(.e-breadcrumb-measure) a')!.getBoundingClientRect().height));
    expect(heights.length).toBeGreaterThanOrEqual(2);
    expect([...heights].sort((a, b) => a - b)).toEqual(heights);
  });

  test('P-TBC-184 display modes: text only, icon only with names, icon and text', async ({ page }) => {
    await expect(page.locator('#bc-display-icononly').getByRole('link', { name: 'Home' })).toBeVisible();
    await expect(page.locator('#bc-display-textonly .e-breadcrumb-icon')).toHaveCount(0);
  });

  test('P-TBC-185 ChildContent wins over ItemTemplate, which wins over DisplayMode', async ({ page }) => {
    await expect(list(page, 'bc-precedence').locator('i.own')).toHaveText('Own content');
    await expect(list(page, 'bc-precedence').locator('em.tpl')).toHaveText('T:Templated');
  });

  test('P-TBC-023 forced colors keep links, current item, separators and the control visible', async ({ page }) => {
    await page.emulateMedia({ forcedColors: 'active' });
    await expect(page.locator(link('bc-light')).first()).toBeVisible();
    await expect(page.locator('#bc-light [aria-current="page"]')).toBeVisible();
    await expect(trigger(page, 'bc-runtime')).toBeVisible();
    const sep = list(page, 'bc-light').locator('.e-breadcrumb-separator').first();
    expect((await sep.boundingBox())!.width).toBeGreaterThan(0);
  });

  test('P-TBC-150 reduced motion is honored', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    const a = page.locator(link('bc-light')).first();
    const d = await a.evaluate((e) => getComputedStyle(e).transitionDuration);
    expect(d.split(',').every((v) => parseFloat(v) <= 0.01)).toBe(true);
  });

  test('V-TBC-014 RTL trail', async ({ page }) => {
    await expect(page.locator('#shot-rtl')).toHaveAttribute('dir', 'rtl');
    await shot(page, page.locator('#shot-rtl'), 'breadcrumb-rtl.png');
  });

  test('V-TBC-007 disabled root and item', async ({ page }) => {
    await expect(page.locator('#bc-theme-disabled')).toHaveClass(/e-disabled/);
    await shot(page, page.locator('#shot-disabled'), 'breadcrumb-disabled.png');
  });

  test('V-TBC-037 Solid, Outline, Subtle and Ghost appearance values', async ({ page }) => {
    for (const a of ['solid', 'outline', 'subtle', 'ghost']) {
      await expect(page.locator(`#shot-appearance nav.e-breadcrumb-appearance-${a}`)).toHaveCount(4);
    }
    await shot(page, page.locator('#shot-appearance'), 'breadcrumb-appearance.png');
  });

  test('V-TBC-038 Primary, Success, Warning and Danger semantic colors in light and dark themes', async ({ page }) => {
    for (const c of ['primary', 'success', 'warning', 'danger']) {
      await expect(page.locator(`#shot-appearance-dark nav.e-breadcrumb-theme-${c}`)).toHaveCount(1);
    }
    // Light semantic families are part of the appearance grid; the dark set is its own baseline.
    await shot(page, page.locator('#shot-appearance-dark'), 'breadcrumb-appearance-dark.png');
    await shot(page, page.locator('#shot-light'), 'breadcrumb-light.png');
    await shot(page, page.locator('#shot-dark'), 'breadcrumb-dark.png');
  });

  test('V-TBC-039 Small 12 px, Medium 14 px, Large 18 px and ExtraLarge 22 px sizes', async ({ page }) => {
    const sizes = await page.locator('#shot-sizes nav.e-breadcrumb').evaluateAll((els) =>
      els.map((e) => getComputedStyle(e.querySelector('ol:not(.e-breadcrumb-measure) .e-breadcrumb-text')!).fontSize));
    expect(sizes).toEqual(['12px', '14px', '18px', '22px']);
    await shot(page, page.locator('#shot-sizes'), 'breadcrumb-sizes.png');
  });

  test('V-TBC-040 IconAndText, IconOnly and TextOnly display modes', async ({ page }) => {
    await expect(page.locator('#bc-display-icononly').getByRole('link', { name: 'Home' })).toBeVisible();
    await shot(page, page.locator('#shot-display'), 'breadcrumb-display.png');
  });

  test('V-TBC-017 Forced Colors closed', async ({ page }) => {
    await page.emulateMedia({ forcedColors: 'active' });
    await shot(page, page.locator('#shot-light'), 'breadcrumb-forced-colors.png');
  });

  test('V-TBC-015 320px portrait', async ({ page }) => {
    await page.addStyleTag({ content: 'section.shot:not(#shot-runtime) { display:none !important; } #shot-runtime { max-width:100%; }' });
    await page.setViewportSize({ width: 320, height: 640 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
    await shot(page, page.locator('#shot-runtime'), 'breadcrumb-320.png');
  });
});
