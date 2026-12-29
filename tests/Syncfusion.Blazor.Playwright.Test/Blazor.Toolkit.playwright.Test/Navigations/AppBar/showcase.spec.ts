import { expect, test, type Locator, type Page } from '@playwright/test';

const HOST = 'http://localhost:5000';

async function openShowcase(page: Page) {
  await page.setViewportSize({ width: 1440, height: 900 });
  await page.goto(`${HOST}/appbar/showcase`, {
    waitUntil: 'domcontentloaded',
    timeout: 60000,
  });
  await expect(page.locator('#appbar-showcase')).toHaveAttribute('data-ready', 'true', { timeout: 60000 });
  await expect(page.locator('.appbar-showcase-demo .e-appbar').first()).toBeVisible({ timeout: 60000 });
  const position = page.locator('#showcase-position');
  const bar = page.locator('.showcase-position-frame .e-appbar');
  await expect.poll(async () => {
    await position.selectOption({ label: 'Bottom' });
    return (await bar.getAttribute('class'))?.includes('e-appbar-bottom') ?? false;
  }, { timeout: 60000 }).toBe(true);
  await position.selectOption({ label: 'Top' });
  await expect(bar).not.toHaveClass(/e-appbar-bottom/);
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

async function measureSearchContrast(input: Locator) {
  return input.evaluate((field) => {
    const placeholder = getComputedStyle(field, '::placeholder').color;
    const textColor = getComputedStyle(field).color;
    const appBar = field.closest<HTMLElement>('.e-appbar');
    const searchBox = field.closest<HTMLElement>('.appbar-search-box');
    if (!appBar || !searchBox) {
      throw new Error('The AppBar search surface was not rendered.');
    }

    const canvas = document.createElement('canvas');
    const context = canvas.getContext('2d');
    if (!context) {
      throw new Error('A canvas context is required to measure the rendered search surface.');
    }

    context.fillStyle = getComputedStyle(appBar).backgroundColor;
    context.fillRect(0, 0, 1, 1);
    context.fillStyle = getComputedStyle(searchBox).backgroundColor;
    context.fillRect(0, 0, 1, 1);
    const surface = Array.from(context.getImageData(0, 0, 1, 1).data).slice(0, 3);
    const parse = (value: string) => {
      const match = value.match(/rgba?\(([^)]+)\)/i);
      if (!match) {
        throw new Error(`Unexpected computed color: ${value}`);
      }
      return match[1].split(/[,\s/]+/).filter(Boolean).map(Number);
    };
    const luminance = (channels: number[]) => {
      const rgb = channels.slice(0, 3).map((channel) => {
        const srgb = channel / 255;
        return srgb <= 0.03928 ? srgb / 12.92 : ((srgb + 0.055) / 1.055) ** 2.4;
      });
      return 0.2126 * rgb[0] + 0.7152 * rgb[1] + 0.0722 * rgb[2];
    };
    const foreground = luminance(parse(placeholder));
    const background = luminance(surface);
    const lighter = Math.max(foreground, background);
    const darker = Math.min(foreground, background);
    return {
      ratio: (lighter + 0.05) / (darker + 0.05),
      placeholder,
      textColor,
      surface: `rgb(${surface.join(', ')})`,
    };
  });
}

async function readPositionFrameGaps(frame: Locator) {
  return frame.evaluate((root) => {
    const bar = root.querySelector<HTMLElement>('.e-appbar');
    if (!bar) {
      throw new Error('The AppBar position preview was not rendered.');
    }

    const frameRect = root.getBoundingClientRect();
    const barRect = bar.getBoundingClientRect();
    return {
      top: barRect.top - frameRect.top,
      bottom: frameRect.bottom - barRect.bottom,
    };
  });
}

async function scrollToEnd(scroller: Locator) {
  await scroller.evaluate((element) => {
    element.scrollTop = element.scrollHeight;
  });
}

async function expectAtFrameEdge(frame: Locator, edge: 'top' | 'bottom') {
  await expect.poll(async () => {
    const gaps = await readPositionFrameGaps(frame);
    return Math.abs(gaps[edge]) <= 2;
  }, { message: `AppBar should remain aligned with the preview's ${edge} edge` }).toBe(true);
}

test('wrapped AppBar items are vertically centered', async ({ page }) => {
  await openShowcase(page);

  const bars = page.locator('.appbar-showcase-demo .e-appbar');
  for (const index of [0, 1, 2]) {
    const bar = bars.nth(index);
    await bar.scrollIntoViewIfNeeded();
    const centerDelta = await bar.evaluate((element) => {
      const item = element.querySelector('.e-appbar-leading');
      if (!item) {
        throw new Error('The AppBar leading item was not rendered.');
      }

      const barRect = element.getBoundingClientRect();
      const itemRect = item.getBoundingClientRect();
      return itemRect.top + itemRect.height / 2 - (barRect.top + barRect.height / 2);
    });

    expect(Math.abs(centerDelta)).toBeLessThanOrEqual(1);
  }
});

test('Prominent wrapped toolbar row aligns with the Regular AppBar row', async ({ page }) => {
  await openShowcase(page);

  const regular = page.locator('.appbar-showcase-demo .e-appbar').nth(1);
  const prominent = page.locator('.showcase-prominent-appbar');
  const rowCenters = await Promise.all([regular, prominent].map((bar) => bar.evaluate((element) => {
    const leading = element.querySelector<HTMLElement>('.e-appbar-content > .e-appbar-leading');
    if (!leading) {
      throw new Error('The AppBar leading item was not rendered.');
    }

    const leadingRect = leading.getBoundingClientRect();
    const hostTop = element.getBoundingClientRect().top;
    const leadingCenter = leadingRect.top + leadingRect.height / 2 - hostTop;
    const search = element.querySelector<HTMLElement>('.e-appbar-content .appbar-search-box');
    const actions = [...element.querySelectorAll<HTMLElement>('.e-appbar-content .showcase-static-activity')];
    if (!search || actions.length === 0) {
      throw new Error('The AppBar search or action controls were not rendered.');
    }

    return {
      leadingCenter,
      controlCenters: [search, ...actions].map((control) => {
        const rect = control.getBoundingClientRect();
        return rect.top + rect.height / 2 - hostTop;
      }),
    };
  })));

  expect(Math.abs(rowCenters[1].leadingCenter - rowCenters[0].leadingCenter))
    .toBeLessThanOrEqual(1);
  for (const center of rowCenters[1].controlCenters) {
    expect(Math.abs(center - rowCenters[1].leadingCenter)).toBeLessThanOrEqual(1);
  }
});

test('Prominent toolbar brand and search are centered in the first visual row', async ({ page }) => {
  await openShowcase(page);
  await page.evaluate(() => document.fonts.ready.then(() => true));

  const alignment = await page.locator('.showcase-prominent-appbar').evaluate((element) => {
    const brand = element.querySelector<HTMLElement>('.showcase-prominent-brand strong');
    const search = element.querySelector<HTMLElement>('.e-appbar-content > .appbar-search-box');
    const rowEnd = element.querySelector<HTMLElement>('.showcase-prominent-toolbar-rule');
    if (!brand || !search || !rowEnd) {
      throw new Error('The Prominent toolbar brand, search, or row separator was not rendered.');
    }

    const hostTop = element.getBoundingClientRect().top;
    const visualRowCenter = (hostTop + rowEnd.getBoundingClientRect().top) / 2;
    const center = (control: HTMLElement) => {
      const rect = control.getBoundingClientRect();
      return (rect.top + rect.bottom) / 2;
    };

    return {
      brandOffset: center(brand) - visualRowCenter,
      searchOffset: center(search) - visualRowCenter,
      brandSearchOffset: center(brand) - center(search),
    };
  });

  expect(Math.abs(alignment.brandOffset)).toBeLessThanOrEqual(1);
  expect(Math.abs(alignment.searchOffset)).toBeLessThanOrEqual(1);
  expect(Math.abs(alignment.brandSearchOffset)).toBeLessThanOrEqual(1);
});

test('Prominent dashboard composition renders without overflow and uses the AppBar default radius', async ({ page }) => {
  await openShowcase(page);
  const demo = page.locator('.appbar-showcase-demo').filter({ has: page.locator('.showcase-prominent-appbar') });
  const bar = page.locator('.showcase-prominent-appbar');
  await expect(bar).toBeVisible();

  await expect(bar.locator('.showcase-prominent-toolbar')).toBeVisible();
  await expect(bar.locator('.showcase-prominent-overview')).toBeVisible();
  await expect(bar.locator('.showcase-prominent-report')).toBeVisible();
  await expect(bar.locator('.showcase-prominent-metrics')).toBeVisible();
  await expect(bar.locator('.showcase-prominent-metrics article')).toHaveCount(4);

  const heroTextColors = await bar.locator('.showcase-prominent-copy').evaluate((copy) =>
    [...copy.querySelectorAll('h2, p')].map((text) => getComputedStyle(text).color),
  );
  expect(heroTextColors).toEqual(['rgb(255, 255, 255)', 'rgb(255, 255, 255)']);

  for (const width of [320, 768, 1024, 1440]) {
    await page.setViewportSize({ width, height: 900 });
    const layout = await demo.evaluate((element) => {
      const host = element.querySelector('.showcase-prominent-appbar');
      const metrics = element.querySelector('.showcase-prominent-metrics');
      const copy = element.querySelector('.showcase-prominent-copy');
      const overview = element.querySelector('.showcase-prominent-overview');
      if (!host || !metrics || !copy || !overview) {
        throw new Error('The Prominent dashboard content was not rendered.');
      }

      const hostRect = host.getBoundingClientRect();
      const metricsRect = metrics.getBoundingClientRect();
      const copyRect = copy.getBoundingClientRect();
      const overflowingElements = [...host.querySelectorAll<HTMLElement>('*')]
        .map((child) => {
          const bounds = child.getBoundingClientRect();
          return {
            className: child.className.toString(),
            left: bounds.left,
            right: bounds.right,
          };
        })
        .filter((bounds) => bounds.left < hostRect.left - 1 || bounds.right > hostRect.right + 1)
        .map((bounds) => `${bounds.className}: ${bounds.left}-${bounds.right}`);
      return {
        documentOverflow: document.documentElement.scrollWidth - document.documentElement.clientWidth,
        hostOverflow: host.scrollWidth - host.clientWidth,
        hostRadius: getComputedStyle(host).borderRadius,
        overviewColumnCount: getComputedStyle(overview).gridTemplateColumns.split(' ').length,
        metricsZIndex: Number(getComputedStyle(metrics).zIndex),
        hostZIndex: Number(getComputedStyle(host).zIndex),
        metricsTop: metricsRect.top,
        metricsLeft: metricsRect.left,
        metricsRight: metricsRect.right,
        metricsBottom: metricsRect.bottom,
        hostLeft: hostRect.left,
        hostBottom: hostRect.bottom,
        copyBottom: copyRect.bottom,
        hostRight: hostRect.right,
        overflowingElements,
      };
    });

    expect(layout.documentOverflow, `document overflow at ${width}px`).toBeLessThanOrEqual(1);
    expect(
      layout.hostOverflow,
      `AppBar overflow at ${width}px (host ${layout.hostLeft}-${layout.hostRight}, metrics ${layout.metricsLeft}-${layout.metricsRight}): ${layout.overflowingElements.join('; ')}`,
    )
      .toBeLessThanOrEqual(1);
    expect(layout.hostRadius).toBe('4px');
    expect(layout.metricsZIndex).toBeGreaterThan(layout.hostZIndex);
    expect(layout.metricsTop).toBeLessThan(layout.hostBottom);
    expect(layout.metricsBottom).toBeLessThanOrEqual(layout.hostBottom + 1);
    expect(layout.copyBottom).toBeLessThan(layout.metricsTop);
    if (width <= 640) {
      expect(layout.overviewColumnCount).toBe(1);
    }
  }
});

test('Prominent AppBar metrics use balanced host gutters at desktop and mobile widths', async ({ page }) => {
  await openShowcase(page);
  const bar = page.locator('.showcase-prominent-appbar');
  const demo = page.locator('.appbar-showcase-demo').filter({ has: bar });
  await expect(bar).toBeVisible();

  for (const width of [1440, 390]) {
    await page.setViewportSize({ width, height: 900 });
    const gutterDelta = await demo.evaluate((element) => {
      const host = element.querySelector('.showcase-prominent-appbar');
      const metrics = element.querySelector('.showcase-prominent-metrics');
      if (!host || !metrics) {
        throw new Error('The Prominent AppBar metrics were not rendered.');
      }

      const hostRect = host.getBoundingClientRect();
      const metricsRect = metrics.getBoundingClientRect();
      const inlineStartGap = getComputedStyle(element).direction === 'rtl'
        ? hostRect.right - metricsRect.right
        : metricsRect.left - hostRect.left;
      const inlineEndGap = getComputedStyle(element).direction === 'rtl'
        ? metricsRect.left - hostRect.left
        : hostRect.right - metricsRect.right;
      return inlineStartGap - inlineEndGap;
    });

    expect(Math.abs(gutterDelta), `balanced gutters at ${width}px`).toBeLessThanOrEqual(1);
  }
});

test('Prominent AppBar metrics stay within host bounds at desktop and mobile widths', async ({ page }) => {
  await openShowcase(page);
  const appbar = page.locator('.showcase-prominent-appbar');
  const demo = page.locator('.appbar-showcase-demo').filter({ has: appbar });

  for (const width of [1440, 390]) {
    await page.setViewportSize({ width, height: 900 });
    const bounds = await demo.evaluate((element) => {
      const host = element.querySelector('.showcase-prominent-appbar')!;
      const hostRect = host.getBoundingClientRect();
      const metrics = host.querySelector<HTMLElement>('.showcase-prominent-metrics');
      if (!metrics) {
        throw new Error('The Prominent AppBar metrics were not rendered.');
      }

      const metricsRect = metrics.getBoundingClientRect();
      return {
        metricsInsideHost: host.contains(metrics),
        hostLeft: hostRect.left,
        hostRight: hostRect.right,
        hostTop: hostRect.top,
        hostBottom: hostRect.bottom,
        metricsTop: metricsRect.top,
        metricsLeft: metricsRect.left,
        metricsRight: metricsRect.right,
        metricsBottom: metricsRect.bottom,
      };
    });

    expect(bounds.metricsInsideHost).toBe(true);
    expect(bounds.metricsLeft).toBeGreaterThanOrEqual(bounds.hostLeft - 1);
    expect(bounds.metricsRight).toBeLessThanOrEqual(bounds.hostRight + 1);
    expect(bounds.metricsTop).toBeGreaterThanOrEqual(bounds.hostTop - 1);
    expect(bounds.metricsBottom).toBeLessThanOrEqual(bounds.hostBottom + 1);
  }
});

test('AppBar search keeps its icon separate from editable text in LTR and RTL', async ({ page }) => {
  await openShowcase(page);
  const searchBoxes = page.locator('.appbar-search-box');
  for (const index of [0, 1]) {
    const searchBox = searchBoxes.nth(index);
    const toggle = searchBox.locator('.appbar-search-toggle');
    const icon = toggle.locator('.appbar-search-toggle-icon');
    await expect(toggle).toBeVisible();
    await expect(icon).toBeVisible();
    for (const direction of ['ltr', 'rtl']) {
      await searchBox.evaluate((container, value) => {
        container.dir = value;
      }, direction);
      await toggle.click();
      const input = searchBox.locator('input.e-input');
      await expect(input).toBeVisible();
      await expect(input).toBeFocused();
      await input.fill('Blazor');

      const controlsDoNotOverlap = await searchBox.evaluate((container) => {
        const field = container.querySelector<HTMLInputElement>('input.e-input');
        const button = container.querySelector<HTMLElement>('.appbar-search-toggle');
        if (!field || !button) {
          throw new Error('The expanded AppBar search controls were not rendered.');
        }

        const fieldRect = field.getBoundingClientRect();
        const buttonRect = button.getBoundingClientRect();
        return getComputedStyle(container).direction === 'rtl'
          ? fieldRect.right <= buttonRect.left + 1
          : buttonRect.right <= fieldRect.left + 1;
      });
      expect(controlsDoNotOverlap).toBe(true);
      await toggle.click();
      await expect(input).toHaveCount(0);
      await expect(toggle).toBeFocused();
    }
  }
});

test('vertical navigation items align and have sufficient spacing at desktop and mobile widths', async ({ page }) => {
  await openShowcase(page);
  const frame = page.locator('.showcase-control-row').filter({ hasText: 'Layout' }).locator('xpath=..');
  const layout = frame.locator('#showcase-layout');

  for (const width of [1440, 390]) {
    await page.setViewportSize({ width, height: 900 });
    await layout.selectOption({ label: 'Vertical' });
    const nav = frame.locator('.showcase-navigation--vertical');
    await expect(nav).toBeVisible();

    const spacing = await nav.evaluate((element) => {
      const items = [...element.querySelectorAll<HTMLElement>('.navigation-item')];
      if (items.length === 0) {
        throw new Error('Vertical navigation items were not rendered.');
      }

      const first = items[0].getBoundingClientRect();
      const navRect = element.getBoundingClientRect();
      const deltas = items.map((item) => {
        const rect = item.getBoundingClientRect();
        return rect.left - first.left;
      });
      const gaps = items.slice(1).map((item, index) => {
        const previous = items[index].getBoundingClientRect();
        const current = item.getBoundingClientRect();
        return current.top - previous.bottom;
      });
      const styles = items.map((item) => ({
        horizontalPadding: Number.parseFloat(getComputedStyle(item).paddingInlineStart),
        minimumBlockSize: Number.parseFloat(getComputedStyle(item).minHeight),
      }));

      return {
        aligned: deltas.every((delta) => Math.abs(delta) <= 1),
        verticalSpan: first.height,
        navPadding: {
          inlineStart: navRect.left - element.getBoundingClientRect().left,
        },
        gaps,
        styles,
      };
    });

    expect(spacing.aligned).toBe(true);
    expect(spacing.gaps.every((gap) => gap >= 4)).toBe(true);
    expect(spacing.styles.every((style) => style.horizontalPadding >= 8)).toBe(true);
    expect(spacing.styles.every((style) => style.minimumBlockSize >= 32)).toBe(true);
  }
});

test('Navigation styles keep labels separated from icons at desktop and mobile widths', async ({ page }) => {
  await openShowcase(page);
  const layout = page.locator('#showcase-layout');
  const navigation = page.locator('.showcase-navigation');

  for (const width of [1440, 390]) {
    await page.setViewportSize({ width, height: 900 });
    for (const layoutMode of ['Horizontal', 'Vertical'] as const) {
      await layout.selectOption({ label: layoutMode });
      const gaps = await navigation.locator('.navigation-item').evaluateAll((buttons) =>
        buttons.map((button) => {
          const icon = button.querySelector<HTMLElement>('.e-btn-icon');
          const textNode = [...button.childNodes].find((node) =>
            node.nodeType === Node.TEXT_NODE && node.textContent?.trim());
          if (!icon || !textNode) {
            throw new Error('A navigation button icon or label was not rendered.');
          }

          const range = document.createRange();
          range.selectNodeContents(textNode);
          const iconBounds = icon.getBoundingClientRect();
          const textBounds = range.getBoundingClientRect();
          return Math.max(
            textBounds.left - iconBounds.right,
            iconBounds.left - textBounds.right,
          );
        }),
      );

      expect(gaps.every((gap) => gap >= 8)).toBe(true);
    }
  }
});

test('fixed position previews keep content clear of the AppBar', async ({ page }) => {
  await openShowcase(page);
  const frame = page.locator('.showcase-position-frame');
  const demo = frame.locator('xpath=..');
  const placement = demo.locator('#showcase-placement');
  await placement.selectOption({ label: 'Fixed' });
  await expect(placement).toHaveValue('Fixed');
  const bar = frame.locator('.e-appbar');
  await expect(bar).toHaveClass(/e-appbar-fixed/);

  const topPosition = await frame.evaluate((element) => {
    const bar = element.querySelector('.e-appbar');
    const content = element.querySelector('.showcase-position-hero p');
    if (!bar || !content) {
      throw new Error('The fixed-position preview was not rendered.');
    }

    return {
      position: getComputedStyle(bar).position,
      barBottom: bar.getBoundingClientRect().bottom,
      contentTop: content.getBoundingClientRect().top,
    };
  });
  expect(topPosition.position).toBe('fixed');
  expect(topPosition.contentTop).toBeGreaterThanOrEqual(topPosition.barBottom);

  await demo.locator('#showcase-position').selectOption({ label: 'Bottom' });
  await expect(bar).toHaveClass(/e-appbar-bottom/);
  await frame.locator('.showcase-position-content').evaluate((element) => {
    element.scrollTop = element.scrollHeight;
  });
  const bottomPosition = await frame.evaluate((element) => {
    const bar = element.querySelector('.e-appbar');
    const lastCard = element.querySelector('.showcase-position-grid article:last-child');
    if (!bar || !lastCard) {
      throw new Error('The bottom fixed-position preview was not rendered.');
    }

    return {
      position: getComputedStyle(bar).position,
      barTop: bar.getBoundingClientRect().top,
      contentBottom: lastCard.getBoundingClientRect().bottom,
    };
  });
  expect(bottomPosition.position).toBe('fixed');
  expect(bottomPosition.contentBottom).toBeLessThanOrEqual(bottomPosition.barTop);
});

test('Position Variations Fixed placement preserves AppBar height and layout spacing at both edges', async ({ page }) => {
  await openShowcase(page);
  const frame = page.locator('.showcase-position-frame');
  const demo = frame.locator('xpath=..');
  const position = demo.locator('#showcase-position');
  const placement = demo.locator('#showcase-placement');
  const bar = frame.locator('.e-appbar');

  for (const edge of ['Top', 'Bottom'] as const) {
    await position.selectOption({ label: edge });
    if (edge === 'Bottom') {
      await expect(bar).toHaveClass(/e-appbar-bottom/);
    } else {
      await expect(bar).not.toHaveClass(/e-appbar-bottom/);
    }

    await placement.selectOption({ label: 'Sticky' });
    await expect(bar).toHaveClass(/e-appbar-sticky/);
    const sticky = await frame.evaluate((root) => {
      const appBar = root.querySelector<HTMLElement>('.e-appbar');
      if (!appBar) {
        throw new Error('The Sticky AppBar was not rendered.');
      }
      return {
        height: appBar.getBoundingClientRect().height,
        width: appBar.getBoundingClientRect().width,
      };
    });

    await placement.selectOption({ label: 'Fixed' });
    await expect(bar).toHaveClass(/e-appbar-fixed/);
    await expect(frame).toHaveClass(/showcase-position-frame-fixed/);
    await expect(frame.locator('.showcase-position-fixed-spacer')).toBeAttached();
    const fixed = await frame.evaluate((root) => {
      const appBar = root.querySelector<HTMLElement>('.e-appbar');
      const content = root.querySelector<HTMLElement>('.showcase-position-content');
      if (!appBar || !content) {
        throw new Error('The Fixed preview layout was not rendered.');
      }
      const barBounds = appBar.getBoundingClientRect();
      const contentBounds = content.getBoundingClientRect();
      return {
        height: barBounds.height,
        width: barBounds.width,
        contentTop: contentBounds.top,
        contentBottom: contentBounds.bottom,
        barTop: barBounds.top,
        barBottom: barBounds.bottom,
      };
    });

    expect(fixed.height).toBe(sticky.height);
    expect(Math.abs(fixed.width - sticky.width)).toBeLessThanOrEqual(1);
    if (edge === 'Top') {
      expect(Math.abs(fixed.contentTop - fixed.barBottom)).toBeLessThanOrEqual(1);
    } else {
      expect(Math.abs(fixed.contentBottom - fixed.barTop)).toBeLessThanOrEqual(1);
    }
  }
});

test('Position Variations hero keeps consistent height across placements and viewport widths', async ({ page }) => {
  await openShowcase(page);
  const frame = page.locator('.showcase-position-frame');
  const demo = frame.locator('xpath=..');
  const position = demo.locator('#showcase-position');
  const placement = demo.locator('#showcase-placement');
  const bar = frame.locator('.e-appbar');

  for (const viewport of [{ width: 1440, height: 900 }, { width: 375, height: 812 }]) {
    await page.setViewportSize(viewport);
    for (const edge of ['Top', 'Bottom'] as const) {
      await position.selectOption({ label: edge });
      const heroHeights: number[] = [];

      for (const mode of ['Static', 'Sticky', 'Fixed'] as const) {
        await placement.selectOption({ label: mode });
        if (mode === 'Static') {
          await expect(bar).not.toHaveClass(/e-appbar-sticky|e-appbar-fixed/);
        } else {
          await expect(bar).toHaveClass(new RegExp(`e-appbar-${mode.toLowerCase()}`));
        }
        const hero = await frame.locator('.showcase-position-hero').evaluate((element) => {
          const bounds = element.getBoundingClientRect();
          const textBounds = [...element.querySelectorAll('span, h3, p')].map((text) => text.getBoundingClientRect());
          return {
            height: bounds.height,
            top: bounds.top,
            left: bounds.left,
            right: bounds.right,
            bottom: bounds.bottom,
            textBounds: textBounds.map(({ top, bottom, left, right }) => ({ top, bottom, left, right })),
          };
        });
        heroHeights.push(hero.height);
        for (const text of hero.textBounds) {
          expect(text.top).toBeGreaterThanOrEqual(hero.top);
          expect(text.bottom).toBeLessThanOrEqual(hero.bottom);
          expect(text.left).toBeGreaterThanOrEqual(hero.left);
          expect(text.right).toBeLessThanOrEqual(hero.right);
        }
      }

      expect(Math.max(...heroHeights) - Math.min(...heroHeights)).toBeLessThanOrEqual(1);
      expect(Math.max(...heroHeights)).toBeLessThanOrEqual(160);
    }
  }
});

test('Position Variations preview keeps all six placements at the selected edge', async ({ page }) => {
  await openShowcase(page);
  const frame = page.locator('.showcase-position-frame');
  const demo = frame.locator('xpath=..');
  const position = demo.locator('#showcase-position');
  const placement = demo.locator('#showcase-placement');
  const bar = frame.locator('.e-appbar');
  await frame.scrollIntoViewIfNeeded();

  for (const edge of ['Top', 'Bottom'] as const) {
    await position.selectOption(edge);
    if (edge === 'Bottom') {
      await expect(bar).toHaveClass(/e-appbar-bottom/);
    } else {
      await expect(bar).not.toHaveClass(/e-appbar-bottom/);
    }

    for (const mode of ['Static', 'Sticky', 'Fixed'] as const) {
      await placement.selectOption(mode);
      if (mode === 'Static') {
        await expect(bar).not.toHaveClass(/e-appbar-sticky|e-appbar-fixed/);
      } else {
        await expect(bar).toHaveClass(new RegExp(`e-appbar-${mode.toLowerCase()}`));
      }

      await frame.evaluate((element) => {
        element.scrollTop = 0;
      });
      const scroller = mode === 'Fixed'
        ? frame.locator('.showcase-position-content')
        : frame;
      await scroller.evaluate((element) => {
        element.scrollTop = 0;
      });

      if (edge === 'Top') {
        await expectAtFrameEdge(frame, 'top');
        if (mode !== 'Static') {
          await scrollToEnd(scroller);
          await expectAtFrameEdge(frame, 'top');
        }
      } else {
        await scrollToEnd(scroller);
        await expectAtFrameEdge(frame, 'bottom');
      }
    }
  }
});

test('Hide-on-scroll shows the bar after reversing or disabling hide', async ({ page }) => {
  await openShowcase(page);
  const area = page.locator('.showcase-scroll-area');
  const hide = page.getByRole('checkbox', { name: 'Hide' });
  const lift = page.getByRole('checkbox', { name: 'Lift' });
  await expect(area).toBeVisible();
  await hide.check();
  await lift.check();
  const bar = area.locator('.e-appbar');

  await area.evaluate((element) => {
    element.scrollTop = 0;
  });
  await page.waitForTimeout(100);
  await area.evaluate((element) => {
    element.scrollTop = 80;
  });
  await page.waitForTimeout(300);
  await expect(bar).toHaveClass(/e-appbar-hidden/);
  await expect(bar).toHaveClass(/e-appbar-lifted/);

  await area.evaluate((element) => {
    element.scrollTop = 24;
  });
  await page.waitForTimeout(300);
  await expect(bar).not.toHaveClass(/e-appbar-hidden/);

  await area.evaluate((element) => {
    element.scrollTop = 0;
  });
  await page.waitForTimeout(300);
  await expect(bar).not.toHaveClass(/e-appbar-hidden/);
  await expect(bar).not.toHaveClass(/e-appbar-lifted/);

  await area.evaluate((element) => {
    element.scrollTop = 80;
  });
  await page.waitForTimeout(300);
  await expect(bar).toHaveClass(/e-appbar-hidden/);
  await hide.uncheck();
  await page.waitForTimeout(300);
  await expect(bar).not.toHaveClass(/e-appbar-hidden/);
  await expect(bar).toHaveClass(/e-appbar-lifted/);
  await expect(lift).toBeChecked();
});

test('T-006 AppBar search placeholder contrast is at least 4.5:1', async ({ page }) => {
  await openShowcase(page);
  const primarySearch = page.locator('.appbar-search-box').first();
  await primarySearch.locator('.appbar-search-toggle').click();
  const primaryInput = primarySearch.locator('input.e-input');
  await expect(primaryInput).toBeVisible();
  const primary = await measureSearchContrast(primaryInput);
  expect(primary.placeholder).toBe('rgb(255, 255, 255)');
  expect(primary.ratio, `placeholder ${primary.placeholder} on ${primary.surface}`).toBeGreaterThanOrEqual(4.5);

  const themeDemo = page.locator('.appbar-showcase-demo:has(#showcase-color)');
  await themeDemo.locator('#showcase-color').selectOption('Secondary');
  await expect(themeDemo.locator('.e-appbar')).toHaveClass(/e-secondary/);
  await expect(themeDemo.locator('.e-appbar')).toHaveCSS('background-color', 'rgb(245, 245, 245)');
  const secondarySearch = themeDemo.locator('.appbar-search-box');
  await secondarySearch.locator('.appbar-search-toggle').click();
  const secondaryInput = secondarySearch.locator('input.e-input');
  await expect(secondaryInput).toBeVisible();
  const secondary = await measureSearchContrast(secondaryInput);
  expect(secondary.placeholder).toBe(secondary.textColor);
  expect(secondary.ratio, `placeholder ${secondary.placeholder} on ${secondary.surface}`).toBeGreaterThanOrEqual(4.5);
});

test('T-006 AppBar search supports keyboard activation and restores focus on Escape', async ({ page }) => {
  await openShowcase(page);
  const searchBox = page.locator('.appbar-search-box').first();
  const toggle = searchBox.locator('.appbar-search-toggle');
  await expect(toggle).toHaveAttribute('aria-expanded', 'false');
  await toggle.focus();
  await page.keyboard.press('Enter');

  const input = searchBox.locator('input.e-input');
  await expect(input).toBeVisible();
  await expect(input).toBeFocused();
  await expect(toggle).toHaveAttribute('aria-expanded', 'true');
  await input.fill('Blazor');
  await page.keyboard.press('Escape');
  await expect(input).toHaveCount(0);
  await expect(toggle).toBeFocused();
  await expect(toggle).toHaveAttribute('aria-expanded', 'false');
});

test('T-006 active loader paint sits above AppBar and logo stays above overlay', async ({ page }) => {
  await openShowcase(page);
  const overlay = page.locator('.content-row > div > .overlay');
  await expect(overlay).toHaveCount(1);
  await overlay.evaluate((element) => element.parentElement?.classList.add('loader-class'));

  const stacking = await page.evaluate(() => {
    const loaderOverlay = document.querySelector<HTMLElement>('.overlay');
    const brandLoader = document.querySelector<HTMLElement>('.brand-loader');
    const appBar = document.querySelector<HTMLElement>('.e-appbar');
    if (!loaderOverlay || !brandLoader || !appBar) {
      return null;
    }
    return {
      overlayZ: Number.parseInt(getComputedStyle(loaderOverlay).zIndex, 10) || 0,
      logoZ: Number.parseInt(getComputedStyle(brandLoader).zIndex, 10) || 0,
      appBarZ: Number.parseInt(getComputedStyle(appBar).zIndex, 10) || 0,
    };
  });
  expect(stacking).not.toBeNull();
  if (stacking) {
    expect(stacking.overlayZ).toBeGreaterThan(stacking.appBarZ);
    expect(stacking.logoZ).toBeGreaterThan(stacking.overlayZ);
  }
});

test('T-006 current navigation item exposes selected-page semantics and a usable target', async ({ page }) => {
  await openShowcase(page);
  const current = page.locator('.navigation-item[aria-current="page"]');
  await expect(current).toBeVisible();
  await expect(current).toHaveAttribute('aria-current', 'page');
  const minimumHeight = await current.evaluate((element) =>
    Number.parseFloat(getComputedStyle(element).minHeight));
  expect(minimumHeight).toBeGreaterThanOrEqual(40);

  await page.setViewportSize({ width: 320, height: 900 });
  const bounds = await current.boundingBox();
  expect(bounds).not.toBeNull();
  expect(bounds!.x).toBeGreaterThanOrEqual(0);
  expect(bounds!.x + bounds!.width).toBeLessThanOrEqual(321);
});

test('V-AB-022 prominent bar matches its CI baseline', async ({ page }) => {
  await openShowcase(page);
  const target = page.locator('.showcase-prominent-appbar');
  await expect(target).toBeVisible();
  await expect(target).toHaveScreenshot('V-AB-022.png', {
    animations: 'disabled',
    caret: 'hide',
    maxDiffPixelRatio: 0.01,
  });
});

test('active branded loader fully obscures page content', async ({ page }) => {
  await openShowcase(page);
  const overlay = page.locator('.content-row > div > .overlay');
  await expect(overlay).toHaveCount(1);
  await overlay.evaluate((element) => element.parentElement?.classList.add('loader-class'));

  const alpha = await overlay.evaluate((element) => {
    const background = getComputedStyle(element).backgroundColor;
    const match = background.match(/rgba?\(([^)]+)\)/i);
    if (!match) {
      throw new Error(`Unexpected loader background color: ${background}`);
    }

    const channels = match[1].split(/[,\s/]+/).filter(Boolean);
    return channels.length === 4 ? Number(channels[3]) : 1;
  });

  expect(alpha).toBe(1);
});

test('Configurable and Prominent AppBar search controls expose their toggle and input labels', async ({ page }) => {
  await openShowcase(page);
  const searchBoxes = page.locator('.appbar-search-box');

  for (const index of [0, 1]) {
    const searchBox = searchBoxes.nth(index);
    const toggle = searchBox.locator('.appbar-search-toggle');
    await expect(toggle).toBeVisible();
    await expect(toggle).toHaveAttribute('aria-expanded', 'false');
    await expect(toggle).toHaveAttribute('aria-label', /Search/);
    await expect(toggle.locator('.sb-icons.e-search')).toBeVisible();
    await expect(searchBox.locator('input.e-input')).toHaveCount(0);

    await toggle.click();
    const input = searchBox.locator('input.e-input');
    await expect(input).toBeVisible();
    await expect(input).toHaveAttribute('aria-label', /Search/);
    await expect(toggle).toHaveAttribute('aria-expanded', 'true');
    await input.fill('Blazor');
    await expect(input).toHaveValue('Blazor');
  }
});

test('T-006 Configurable AppBar independently toggles menu, title, and search with static activities', async ({ page }) => {
  await openShowcase(page);

  const demo = page.locator('.showcase-configurable-dashboard');
  const bar = demo.locator('.e-appbar');
  const showMenu = demo.getByRole('checkbox', { name: 'Show menu' });
  const showTitle = demo.getByRole('checkbox', { name: 'Show title' });
  const showSearch = demo.getByRole('checkbox', { name: 'Show search' });

  await expect(showMenu).toBeChecked();
  await expect(showTitle).toBeChecked();
  await expect(showSearch).toBeChecked();
  await expect(bar.locator('[data-testid="configurable-menu"]')).toBeVisible();
  await expect(bar.locator('.showcase-static-activity')).toHaveCount(2);
  await expect(bar.locator('[aria-label="Notifications"]')).toBeVisible();
  await expect(bar.locator('[aria-label="Profile"]')).toBeVisible();
  await expect(bar).toContainText('Toolkit components');

  await showMenu.uncheck();
  await expect(bar.locator('[data-testid="configurable-menu"]')).toHaveCount(0);
  await expect(showTitle).toBeChecked();
  await expect(showSearch).toBeChecked();
  await expect(bar).toContainText('Toolkit components');

  await showTitle.uncheck();
  await expect(bar).not.toContainText('Toolkit components');
  await expect(showMenu).not.toBeChecked();
  await expect(showSearch).toBeChecked();

  await showSearch.uncheck();
  await expect(bar.locator('.appbar-search-box')).toHaveCount(0);
  await expect(showMenu).not.toBeChecked();
  await expect(showTitle).not.toBeChecked();
});

test('T-006 Prominent AppBar has static menu and activity icons without actions', async ({ page }) => {
  await openShowcase(page);
  const bar = page.locator('.showcase-prominent-appbar');
  await expect(bar.locator('[data-testid="prominent-menu"]')).toBeVisible();
  await expect(bar.locator('.showcase-static-activity')).toHaveCount(2);
  await expect(bar.locator('[aria-label="Notifications"]')).toBeVisible();
  await expect(bar.locator('[aria-label="Profile"]')).toBeVisible();
  await expect(bar.locator('[role="button"]')).toHaveCount(0);
  await expect(page.locator('#prominent-appbar-sidebar')).toHaveCount(0);
  await expect(bar.locator('[data-testid="prominent-feedback"]')).toHaveCount(0);
});

test('T-005 Scroll Behavior starts with Hide enabled and keeps Lift available', async ({ page }) => {
  await openShowcase(page);
  const hide = page.getByRole('checkbox', { name: 'Hide' });
  const lift = page.getByRole('checkbox', { name: 'Lift' });
  await expect(hide).toBeChecked();
  await expect(lift).not.toBeChecked();
  await expect(lift).toBeEnabled();
});

test('Prominent AppBar search stays within its configured responsive width', async ({ page }) => {
  await openShowcase(page);
  const bar = page.locator('.showcase-prominent-appbar');
  const search = bar.locator('.appbar-search-box');
  await expect(search).toHaveCount(1);
  await search.locator('.appbar-search-toggle').click();
  await expect(search.locator('input.e-input')).toBeVisible();
  await expect(search).toHaveAttribute('style', /width:\s*170px/);

  const readSearchWidth = () => search.evaluate((element) => element.getBoundingClientRect().width);
  await expect.poll(readSearchWidth).toBeGreaterThan(40);
  const desktopWidth = await readSearchWidth();
  expect(desktopWidth).toBeGreaterThan(40);
  expect(desktopWidth).toBeLessThanOrEqual(170);

  await page.setViewportSize({ width: 320, height: 900 });
  await expect.poll(readSearchWidth).toBeGreaterThan(40);
  const mobileBounds = await search.evaluate((element) => {
    const searchRect = element.getBoundingClientRect();
    const bar = element.closest<HTMLElement>('.e-appbar');
    if (!bar) {
      throw new Error('The AppBar containing the search box was not rendered.');
    }

    const barRect = bar.getBoundingClientRect();
    return {
      width: searchRect.width,
      left: searchRect.left,
      right: searchRect.right,
      barLeft: barRect.left,
      barRight: barRect.right,
      barOverflow: bar.scrollWidth - bar.clientWidth,
    };
  });
  expect(mobileBounds.barOverflow, `AppBar horizontal overflow at 320px: ${mobileBounds.barOverflow}px`)
    .toBeLessThanOrEqual(1);
  expect(mobileBounds.width).toBeGreaterThan(40);
  expect(mobileBounds.width).toBeLessThanOrEqual(170);
  expect(mobileBounds.left, `search left edge at 320px: ${mobileBounds.left}px`)
    .toBeGreaterThanOrEqual(mobileBounds.barLeft - 1);
  expect(mobileBounds.right, `search right edge at 320px: ${mobileBounds.right}px`)
    .toBeLessThanOrEqual(mobileBounds.barRight + 1);
});

test('Lift-on-scroll uses a stronger shadow tier and resets at the top', async ({ page }) => {
  await openShowcase(page);
  const area = page.locator('.showcase-scroll-area');
  const lift = page.getByRole('checkbox', { name: 'Lift' });
  const bar = area.locator('.e-appbar');
  const initialShadow = await bar.evaluate((element) => getComputedStyle(element).boxShadow);
  await area.evaluate((element) => {
    element.scrollTop = 80;
  });
  await expect.poll(() => area.evaluate((element) => element.scrollTop)).toBe(80);
  await lift.check();
  await expect(bar).toHaveClass(/e-appbar-lifted/);
  await expect.poll(() => bar.evaluate((element) => getComputedStyle(element).boxShadow))
    .toContain('0px 8px 16px');

  const liftedShadow = await bar.evaluate((element) => getComputedStyle(element).boxShadow);
  expect(liftedShadow).not.toBe(initialShadow);
  const firstOpacity = await bar.evaluate((element) => {
    const shadow = getComputedStyle(element).boxShadow;
    const alpha = shadow.match(/color\(srgb\s+[^/]+\/\s*(\d*(?:\.\d+)?)\)/i)
      ?? shadow.match(/rgba?\([^)]*,\s*(\d*(?:\.\d+)?)\)/i);
    return alpha ? Number(alpha[1]) : 1;
  });
  expect(firstOpacity).toBeGreaterThanOrEqual(0.22);

  await area.evaluate((element) => {
    element.scrollTop = 0;
  });
  await expect(bar).not.toHaveClass(/e-appbar-lifted/);
  await expect.poll(() => bar.evaluate((element) => getComputedStyle(element).boxShadow))
    .toBe(initialShadow);
});

test('AppBar demo buttons ripple from the pointer and inputs do not', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'no-preference' });
  await openShowcase(page);
  const button = page.locator('.appbar-showcase-demo .e-btn:enabled').first();
  await expect(button).toBeVisible();

  const buttonBounds = await button.boundingBox();
  expect(buttonBounds).not.toBeNull();
  const pointerX = buttonBounds!.x + 8;
  const pointerY = buttonBounds!.y + buttonBounds!.height - 8;

  await page.mouse.click(pointerX, pointerY);
  const ripple = button.locator('.e-appbar-ripple');
  await expect(ripple).toBeAttached();

  const origin = await ripple.evaluate((element) => {
    const wash = element as HTMLElement;
    const buttonRect = wash.parentElement!.getBoundingClientRect();
    return {
      left: Number.parseFloat(wash.style.left),
      top: Number.parseFloat(wash.style.top),
      buttonWidth: buttonRect.width,
      buttonHeight: buttonRect.height,
    };
  });
  expect(origin.left).toBeCloseTo(8, 0);
  expect(origin.top).toBeCloseTo(origin.buttonHeight - 8, 0);

  await expect(page.locator('.e-appbar-ripple')).toHaveCount(0, { timeout: 3000 });
  const searchBox = page.locator('.appbar-search-box').first();
  await searchBox.locator('.appbar-search-toggle').click();
  const search = searchBox.locator('input.e-input');
  await search.click();
  await expect(search).toBeFocused();
  await expect(page.locator('.e-appbar-ripple')).toHaveCount(0);
});

test('AppBar demo ripple is omitted for reduced motion and Ctrl+K hints are absent', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await openShowcase(page);
  const button = page.locator('.appbar-showcase-demo .e-btn:enabled').first();
  await button.click();
  await expect(button.locator('.e-appbar-ripple')).toHaveCount(0);
  await expect(page.locator('body')).not.toContainText(/Ctrl\+K/i);
});
