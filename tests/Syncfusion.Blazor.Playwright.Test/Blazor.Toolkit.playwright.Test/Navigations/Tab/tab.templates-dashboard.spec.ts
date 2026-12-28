import { test, expect, Page } from '@playwright/test';

const BASE = 'http://localhost:5000';

async function load(page: Page) {
    await page.goto(`${BASE}/navigations/tab`);
    await expect(page.locator('#tab-ready[data-ready="true"]')).toBeAttached();
    await expect(page.getByTestId('tab-templates-demo')).toBeVisible();
    await expect(page.getByTestId('summary-cards')).toBeVisible();
}

async function selectTab(page: Page, name: string) {
    await page.getByTestId('tab-templates-demo')
        .getByRole('tab', { name: new RegExp(`^${name}(?:\\s|$)`) })
        .click();
}

test('dashboard template composes Toolkit widgets in all four tabs', async ({ page }) => {
    await load(page);

    await selectTab(page, 'Summary');
    const summaryCards = page.getByTestId('summary-cards');
    await expect(summaryCards).toBeVisible();
    await expect(summaryCards.locator('[data-testid="card-root"]')).toHaveCount(3);
    await expect(summaryCards).toContainText('Open Issues');
    await expect(summaryCards).toContainText('Completed Tasks');
    await expect(summaryCards).toContainText('Sprint Progress');
    await expect(summaryCards.locator('strong')).toHaveText(['38', '21', '64%']);

    await selectTab(page, 'Issues');
    await expect(page.getByTestId('issues-list')).toBeVisible();
    await expect(page.getByTestId('issues-list').locator('[data-testid="list-root"]')).toBeVisible();
    const issueRows = page.getByTestId('issues-list').locator('.issue-row');
    await expect(issueRows).toHaveCount(3);
    await expect(issueRows.nth(0)).toContainText('SF-418');
    await expect(issueRows.nth(0)).toContainText('Navigation regression');
    await expect(issueRows.nth(0)).toContainText('High');
    await expect(issueRows.nth(0)).toContainText('In progress');
    await expect(issueRows.nth(1)).toContainText('SF-423');
    await expect(issueRows.nth(1)).toContainText('Medium');
    await expect(issueRows.nth(1)).toContainText('Ready for review');
    await expect(issueRows.nth(2)).toContainText('SF-431');
    await expect(issueRows.nth(2)).toContainText('Low');
    await expect(issueRows.nth(2)).toContainText('Planned');
    const issueLayout = await page.getByTestId('issues-list').evaluate(root => ({
        containerWidth: root.clientWidth,
        listWidth: root.querySelector('[data-testid="list-root"]')!.getBoundingClientRect().width,
        rowWidth: root.querySelector('.issue-row')!.getBoundingClientRect().width
    }));
    expect(issueLayout.listWidth).toBeGreaterThanOrEqual(issueLayout.containerWidth * 0.9);
    expect(issueLayout.rowWidth).toBeGreaterThanOrEqual(issueLayout.listWidth * 0.95);

    await selectTab(page, 'Releases');
    await expect(page.getByTestId('releases-calendar')).toBeVisible();
    await expect(page.locator('#release-date-calendar')).toBeVisible();
    await expect(page.locator('#release-date-calendar')).toHaveAttribute('aria-label', 'Release date');
    await expect(page.locator('#release-time-picker')).toBeVisible();
    await expect(page.getByRole('combobox', { name: 'Release time' })).toBeVisible();
    await expect(page.getByTestId('release-schedule-summary'))
        .toHaveText('Scheduled for Sat, 18 Jul 2026 at 09:30');
    const releaseAlignment = await page.getByTestId('releases-calendar').evaluate(element => {
        const date = element.querySelector('.release-date-picker')!.getBoundingClientRect();
        const time = element.querySelector('.release-schedule')!.getBoundingClientRect();
        const summary = element.querySelector('.schedule-summary')!.getBoundingClientRect();
        return {
            columns: getComputedStyle(element).gridTemplateColumns.trim().split(/\s+/).length,
            horizontalGap: time.left - date.right,
            summaryOffset: Math.abs(summary.left - time.left)
        };
    });
    expect(releaseAlignment.columns).toBe(2);
    expect(releaseAlignment.horizontalGap).toBeLessThanOrEqual(32);
    expect(releaseAlignment.summaryOffset).toBeLessThanOrEqual(1);

    await selectTab(page, 'Team');
    await expect(page.getByTestId('team-list')).toBeVisible();
    await expect(page.getByTestId('team-list').locator('[data-testid="list-root"]')).toBeVisible();
    const teamRows = page.getByTestId('team-list').locator('.team-row');
    await expect(teamRows).toHaveCount(3);
    await expect(teamRows.nth(0)).toContainText('Priya Shah');
    await expect(teamRows.nth(0)).toContainText('Product Designer');
    await expect(teamRows.nth(0)).toContainText('2 assigned tasks');
    await expect(teamRows.nth(1)).toContainText('Miguel Santos');
    await expect(teamRows.nth(1)).toContainText('Accessibility Engineer');
    await expect(teamRows.nth(1)).toContainText('4 assigned tasks');
    await expect(teamRows.nth(2)).toContainText('Jordan Lee');
    await expect(teamRows.nth(2)).toContainText('Tab Component Engineer');
    await expect(teamRows.nth(2)).toContainText('3 assigned tasks');
    await expect(page.getByTestId('tab-templates-demo').getByText(/Loaded at/)).toHaveCount(0);
});

test('tab selection, lazy creation and kept-alive release schedule remain preserved', async ({ page }) => {
    await load(page);

    await expect(page.getByTestId('issues-list')).not.toBeAttached();
    await selectTab(page, 'Releases');
    await expect(page.locator('#release-date-calendar')).toBeVisible();
    await expect(page.locator('#release-time-picker')).toBeVisible();
    const dateCalendar = page.locator('#release-date-calendar');
    const timeInput = page.getByRole('combobox', { name: 'Release time' });
    await dateCalendar.getByRole('gridcell', { name: 'Calendar cell 20' }).click();
    await timeInput.fill('12:45');
    await timeInput.press('Enter');
    await expect(page.getByTestId('release-schedule-summary'))
        .toHaveText('Scheduled for Mon, 20 Jul 2026 at 12:45');

    await selectTab(page, 'Issues');
    await expect(page.getByTestId('issues-list')).toBeVisible();
    await selectTab(page, 'Releases');
    await expect(dateCalendar).toBeVisible();
    await expect(page.locator('#release-time-picker')).toBeVisible();
    await expect(timeInput).toHaveValue('12:45');
    await expect(page.getByTestId('release-schedule-summary'))
        .toHaveText('Scheduled for Mon, 20 Jul 2026 at 12:45');
    await expect(page.getByTestId('tab-templates-demo').getByText(/Loaded at/)).toHaveCount(0);
    await expect(page.getByTestId('tab-templates-demo')
        .getByRole('tab', { name: /^Releases(?:\s|$)/ }))
        .toHaveAttribute('aria-selected', 'true');
});

test('Tab demo fieldsets and Playground property buttons fit their available space', async ({ page }) => {
    await load(page);

    const propertyPanels = [
        page.getByTestId('tab-styles-demo').locator('.tab-demo-controls'),
        page.getByTestId('tab-overflow-demo').locator('.tab-demo-controls'),
        page.getByTestId('tab-orientation-demo').locator('.tab-demo-controls'),
        page.getByTestId('tab-disabled-demo').locator('.tab-demo-controls'),
        page.getByTestId('tab-closable-demo').locator('.tab-demo-controls'),
        page.getByTestId('tab-playground-demo').locator('.playground-properties')
    ];
    for (const viewportWidth of [1280, 320]) {
        await page.setViewportSize({ width: viewportWidth, height: 720 });
        for (const panel of propertyPanels) {
            if (await panel.evaluate(element => element.classList.contains('playground-properties'))) {
                const playgroundSettings = page.getByTestId('tab-playground-demo')
                    .getByRole('button', { name: /Tab properties$/ });
                if (await playgroundSettings.getAttribute('aria-expanded') === 'false') {
                    await playgroundSettings.click();
                }
            }
            await expect(panel).toBeVisible();
            expect(await panel.evaluate(element => getComputedStyle(element).borderTopWidth)).toBe('1px');
            for (const nestedGroup of await panel.locator('fieldset, .playground-property-toggle').all()) {
                expect(await nestedGroup.evaluate(element => getComputedStyle(element).borderTopWidth)).toBe('0px');
            }
        }
    }

    await page.setViewportSize({ width: 1280, height: 720 });
    const styles = await page.getByTestId('tab-styles-demo').evaluate(demo => {
        const panel = demo.querySelector('.tab-demo-controls') as HTMLElement;
        const panelStyle = getComputedStyle(panel);
        return {
            justifyContent: panelStyle.justifyContent,
            sections: Array.from(demo.querySelectorAll('fieldset')).map(fieldset => {
                const legend = fieldset.querySelector('legend')!.getBoundingClientRect();
                const labels = Array.from(fieldset.querySelectorAll('label')).map(label => label.getBoundingClientRect());
                const panelBounds = panel.getBoundingClientRect();
                const fieldsetBounds = fieldset.getBoundingClientRect();
                return {
                    headingAboveOptions: labels.every(label => legend.bottom <= label.top),
                    leftAligned: labels.every(label => label.left >= fieldsetBounds.left - 1),
                    fitsPanel: fieldsetBounds.left >= panelBounds.left && fieldsetBounds.right <= panelBounds.right,
                    hasNoOverflow: fieldset.scrollWidth <= fieldset.clientWidth
                };
            })
        };
    });
    expect(['flex-start', 'flow-start']).toContain(styles.justifyContent);
    expect(styles.sections).toHaveLength(2);
    expect(styles.sections.every(section => section.headingAboveOptions && section.leftAligned)).toBe(true);

    const wideRowLayout = await page.getByTestId('tab-styles-demo').evaluate(demo => {
        return Array.from(demo.querySelectorAll('fieldset')).map(fieldset => {
            const legend = fieldset.querySelector('legend')!.getBoundingClientRect();
            const labels = Array.from(fieldset.querySelectorAll('label')).map(label => label.getBoundingClientRect());
            return {
                headingGap: Math.min(...labels.map(label => label.top - legend.bottom)),
                optionTopSpread: Math.max(...labels.map(label => label.top)) - Math.min(...labels.map(label => label.top)),
                hasNoOverflow: fieldset.scrollWidth <= fieldset.clientWidth
            };
        });
    });
    expect(wideRowLayout.every(section => section.headingGap >= 0 && section.headingGap <= 16)).toBe(true);
    expect(wideRowLayout[0].optionTopSpread).toBeLessThanOrEqual(1);
    expect(wideRowLayout[1].optionTopSpread).toBeLessThanOrEqual(1);
    expect(wideRowLayout.every(section => section.hasNoOverflow), JSON.stringify(wideRowLayout)).toBe(true);

    await page.setViewportSize({ width: 768, height: 720 });
    const tabletStylesFit = await page.getByTestId('tab-styles-demo').evaluate(demo =>
        Array.from(demo.querySelectorAll('fieldset')).every(fieldset =>
            fieldset.scrollWidth <= fieldset.clientWidth));
    expect(tabletStylesFit).toBe(true);

    for (const viewportWidth of [375, 320]) {
        await page.setViewportSize({ width: viewportWidth, height: 720 });
        const narrowStyles = await page.getByTestId('tab-styles-demo').evaluate(demo => {
            const panel = demo.querySelector('.tab-demo-controls')!.getBoundingClientRect();
            return Array.from(demo.querySelectorAll('fieldset')).map(fieldset => {
                const bounds = fieldset.getBoundingClientRect();
                const legend = fieldset.querySelector('legend')!.getBoundingClientRect();
                const labels = Array.from(fieldset.querySelectorAll('label')).map(label => label.getBoundingClientRect());
                return {
                    fitsPanel: bounds.left >= panel.left - 1 && bounds.right <= panel.right + 1,
                    hasNoOverflow: fieldset.scrollWidth <= fieldset.clientWidth,
                    headingAboveOptions: labels.every(label => legend.bottom <= label.top),
                    headingGap: Math.min(...labels.map(label => label.top - legend.bottom))
                };
            });
        });
        expect(narrowStyles.every(section =>
            section.fitsPanel && section.hasNoOverflow && section.headingAboveOptions &&
            section.headingGap >= 0 && section.headingGap <= 16),
        JSON.stringify(narrowStyles)).toBe(true);
    }

    for (const viewportWidth of [1280, 768, 375, 320]) {
        await page.setViewportSize({ width: viewportWidth, height: 720 });
        const playground = page.getByTestId('tab-playground-demo');
        const settingsButton = playground.getByRole('button', { name: /Tab properties$/ });
        if (await settingsButton.getAttribute('aria-expanded') === 'false') {
            await settingsButton.click();
        }
        await expect(playground.locator('.playground-properties')).toBeVisible();
        const playgroundButtons = await playground
            .locator('.playground-action-row > .e-btn')
            .evaluateAll(elements => elements.map(element => {
                const bounds = element.getBoundingClientRect();
                const range = document.createRange();
                range.selectNodeContents(element);
                const textBounds = range.getBoundingClientRect();
                const textRects = Array.from(range.getClientRects());
                return {
                    width: bounds.width,
                    height: bounds.height,
                    textLineCount: textRects.length,
                    textFits: textRects.length === 1 &&
                        textBounds.left >= bounds.left - 1 &&
                        textBounds.right <= bounds.right + 1 &&
                        textBounds.top >= bounds.top - 1 &&
                        textBounds.bottom <= bounds.bottom + 1
                };
            }));
        expect(playgroundButtons.length).toBeGreaterThan(0);
        expect(playgroundButtons.every(button =>
            button.width >= 44 && button.height >= 44 && button.textLineCount === 1 && button.textFits),
            JSON.stringify(playgroundButtons)).toBe(true);
        const playgroundPanelFits = await playground.locator('.playground-properties').evaluate(element => {
            const bounds = element.getBoundingClientRect();
            const sidebar = element.closest('#tab-playground-properties') as HTMLElement;
            const sidebarBounds = sidebar?.getBoundingClientRect();
            return {
                hasNoOverflow: element.scrollWidth <= element.clientWidth,
                fitsSidebar: sidebarBounds
                    ? bounds.left >= sidebarBounds.left - 1 && bounds.right <= sidebarBounds.right + 1
                    : true,
                clientWidth: element.clientWidth,
                scrollWidth: element.scrollWidth
            };
        });
        expect(playgroundPanelFits.hasNoOverflow && playgroundPanelFits.fitsSidebar,
            `${viewportWidth}: ${JSON.stringify(playgroundPanelFits)}`).toBe(true);
    }

    await page.setViewportSize({ width: 1280, height: 720 });

    const closable = page.getByTestId('tab-closable-demo');
    const worksheetWidth = await closable.locator('.worksheet-options').evaluate(element =>
        element.getBoundingClientRect().width);
    expect(worksheetWidth).toBeLessThanOrEqual(280);

    const styleControls = page.getByTestId('tab-styles-demo').locator('.tab-demo-controls');
    const styleWidths = await styleControls.evaluate(element => {
        const panelWidth = element.getBoundingClientRect().width;
        return Array.from(element.querySelectorAll('fieldset'))
            .map(fieldset => fieldset.getBoundingClientRect().width / panelWidth);
    });
    expect(styleWidths).toHaveLength(2);
    expect(styleWidths.every(width => width < 0.5), JSON.stringify(styleWidths)).toBe(true);

    await page.setViewportSize({ width: 320, height: 720 });
    const narrowStyleLayout = await styleControls.evaluate(element => {
        const panel = element.getBoundingClientRect();
        return Array.from(element.querySelectorAll('fieldset')).map(fieldset => {
            const bounds = fieldset.getBoundingClientRect();
            return {
                fitsPanel: bounds.left >= panel.left && bounds.right <= panel.right,
                hasNoOverflow: fieldset.scrollWidth <= fieldset.clientWidth
            };
        });
    });
    expect(narrowStyleLayout).toHaveLength(2);
    expect(narrowStyleLayout.every(fieldset => fieldset.fitsPanel && fieldset.hasNoOverflow)).toBe(true);

    await page.setViewportSize({ width: 1280, height: 720 });
    await selectTab(page, 'Team');
    const teamTab = page.getByTestId('tab-templates-demo').getByRole('tab', { name: /^Team\b/ });
    await expect(teamTab.locator('.count')).toHaveText('3 alerts');
    await expect(page.getByTestId('team-list').locator('.team-row')).toHaveCount(3);

    await page.setViewportSize({ width: 520, height: 720 });
    const buttons = page.getByTestId('tab-playground-demo').locator('.playground-action-row > .e-btn');
    const buttonLayouts = await buttons.evaluateAll(elements => elements.map(element => {
        const button = element as HTMLButtonElement;
        const bounds = button.getBoundingClientRect();
        const range = document.createRange();
        range.selectNodeContents(button);
        const textBounds = range.getBoundingClientRect();
        return {
            width: bounds.width,
            height: bounds.height,
            textFits: textBounds.left >= bounds.left && textBounds.right <= bounds.right
        };
    }));
    expect(buttonLayouts.length).toBeGreaterThan(0);
    expect(buttonLayouts.every(button => button.width >= 44 && button.height >= 44 && button.textFits)).toBe(true);
});

test('Tab demo controls share the Style panel language and playground overflow note is below the preview', async ({ page }) => {
    await load(page);

    const styleControls = page.getByTestId('tab-styles-demo').locator('.tab-demo-controls');
    const overflowDemo = page.getByTestId('tab-overflow-demo');
    const overflowControls = overflowDemo.locator('.tab-demo-controls');
    const orientationControls = page.getByTestId('tab-orientation-demo').locator('.tab-demo-controls');
    const disabledControls = page.getByTestId('tab-disabled-demo').locator('.tab-demo-controls');
    const closableControls = page.getByTestId('tab-closable-demo').locator('.tab-demo-controls');
    const playground = page.getByTestId('tab-playground-demo');
    const playgroundControls = playground.locator('.playground-properties');
    const propertyPanels = [styleControls, overflowControls, orientationControls, disabledControls, closableControls, playgroundControls];
    const controlStyle = async (locator: typeof styleControls) => locator.evaluate(element => {
        const style = getComputedStyle(element);
        return {
            borderColor: style.borderTopColor,
            borderRadius: style.borderTopLeftRadius,
            padding: style.padding,
            background: style.backgroundColor,
            color: style.color
        };
    });
    for (const controls of propertyPanels) {
        await expect(controls).toHaveCSS('padding', '12px');
    }
    const typography = async (locator: typeof styleControls) => locator.evaluate(element => {
        const style = getComputedStyle(element);
        return {
            fontFamily: style.fontFamily,
            fontSize: style.fontSize,
            fontWeight: style.fontWeight,
            lineHeight: style.lineHeight
        };
    });
    expect(await controlStyle(overflowControls)).toEqual(await controlStyle(styleControls));
    expect(await controlStyle(orientationControls)).toEqual(await controlStyle(styleControls));
    expect(await controlStyle(disabledControls)).toEqual(await controlStyle(styleControls));
    expect(await controlStyle(closableControls)).toEqual(await controlStyle(styleControls));
    const styleTypography = await typography(styleControls);
    for (const controls of propertyPanels.slice(1)) {
        expect(await typography(controls)).toEqual(styleTypography);
    }
    const controlLayout = async (locator: typeof styleControls) => locator.evaluate(element => {
        const style = getComputedStyle(element);
        return { display: style.display, gap: style.gap, alignment: style.justifyContent };
    });
    expect(await controlLayout(overflowControls)).toEqual(await controlLayout(styleControls));
    expect(await controlLayout(orientationControls)).toEqual(await controlLayout(styleControls));
    expect(await controlLayout(disabledControls)).toEqual(await controlLayout(styleControls));
    expect(await controlLayout(closableControls)).toEqual(await controlLayout(styleControls));
    expect(await controlStyle(playgroundControls)).toEqual(await controlStyle(styleControls));
    const groupStyle = async (locator: typeof styleControls) => locator.evaluate(element => {
        const style = getComputedStyle(element);
        return {
            borderColor: style.borderTopColor,
            borderRadius: style.borderTopLeftRadius,
            padding: style.padding
        };
    });
    const styleGroup = await groupStyle(styleControls.locator('fieldset').first());
    for (const controls of [overflowControls, orientationControls, disabledControls, closableControls]) {
        for (const group of await controls.locator('fieldset').all()) {
            expect(await groupStyle(group)).toEqual(styleGroup);
        }
    }
    for (const group of await playground.locator('.playground-action-group, .playground-property-toggle').all()) {
        expect(await groupStyle(group)).toEqual(styleGroup);
    }

    await expect(overflowDemo.locator('.hint')).toHaveCount(0);
    const frameStyle = await overflowDemo.locator('.frame').evaluate(element => {
        const style = getComputedStyle(element);
        return { border: style.borderTopWidth, padding: style.padding };
    });
    expect(frameStyle).toEqual({ border: '0px', padding: '0px' });

    await expect(playground.locator('.playground-preview-pane').getByRole('tab')).toHaveCount(12);
    const note = page.locator('.playground-note [role="note"]');
    await expect(note).toContainText('Swipe gestures are horizontal');
    expect(await note.evaluate(element => element.closest('.playground-preview-pane') !== null)).toBe(false);
    expect(await note.evaluate(element => element.closest('.tab-playground-demo') !== null)).toBe(false);

    const lightColors = await controlStyle(styleControls);
    await page.getByRole('button', { name: 'Toggle theme' }).click();
    await expect.poll(() => page.locator('body').evaluate(element => element.classList.contains('e-dark-mode'))).toBe(true);
    const darkColors = await controlStyle(styleControls);
    expect(darkColors.background).not.toBe(lightColors.background);
    expect(darkColors.color).not.toBe(lightColors.color);
    for (const controls of propertyPanels.slice(1)) {
        expect(await controlStyle(controls)).toEqual(darkColors);
    }

    await page.emulateMedia({ forcedColors: 'active' });
    const systemColors = await page.evaluate(() => {
        const probe = document.createElement('span');
        document.body.appendChild(probe);
        const read = (color: string) => {
            probe.style.color = color;
            return getComputedStyle(probe).color;
        };
        const colors = { canvas: read('Canvas'), text: read('CanvasText') };
        probe.remove();
        return colors;
    });
    for (const controls of propertyPanels) {
        const forcedColors = await controls.evaluate(element => {
            const style = getComputedStyle(element);
            return { background: style.backgroundColor, color: style.color, border: style.borderTopColor };
        });
        expect(forcedColors).toEqual({
            background: systemColors.canvas,
            color: systemColors.text,
            border: systemColors.text
        });
    }
    for (const group of await playground.locator('.playground-action-group, .playground-property-toggle').all()) {
        expect(await group.evaluate(element => getComputedStyle(element).borderTopColor)).toBe(systemColors.text);
    }

    const styleLegendTypography = await typography(styleControls.locator('legend').first());
    for (const controls of [overflowControls, orientationControls, disabledControls, closableControls]) {
        for (const legend of await controls.locator('legend').all()) {
            expect(await typography(legend)).toEqual(styleLegendTypography);
        }
    }
    for (const heading of await playground.locator('.playground-action-group legend').all()) {
        expect(await typography(heading)).toEqual(styleLegendTypography);
    }
    const styleLabelTypography = await typography(styleControls.locator('label').first());
    for (const label of await playground.locator('.playground-property-toggle label').all()) {
        expect(await typography(label)).toEqual(styleLabelTypography);
    }

    await page.setViewportSize({ width: 320, height: 720 });
    const narrowPlayground = await playgroundControls.evaluate(element => ({
        clientWidth: element.clientWidth,
        scrollWidth: element.scrollWidth
    }));
    expect(narrowPlayground.scrollWidth).toBeLessThanOrEqual(narrowPlayground.clientWidth);
    const booking = page.getByTestId('tab-styles-demo').locator('.booking').first();
    const narrowPanel = await booking.evaluate(element => {
        const facts = element.querySelector('.facts')!;
        return {
            panelWidth: element.clientWidth,
            panelScrollWidth: element.scrollWidth,
            factsWidth: facts.clientWidth,
            factsScrollWidth: facts.scrollWidth,
            columns: getComputedStyle(facts).gridTemplateColumns.trim().split(/\s+/).length
        };
    });
    expect(narrowPanel.panelScrollWidth).toBeLessThanOrEqual(narrowPanel.panelWidth);
    expect(narrowPanel.factsScrollWidth).toBeLessThanOrEqual(narrowPanel.factsWidth);
    expect(narrowPanel.columns).toBe(1);
});

test('release controls stay within their panel on narrow layouts', async ({ page }) => {
    await load(page);
    await selectTab(page, 'Releases');
    await page.setViewportSize({ width: 320, height: 720 });

    const controls = page.getByTestId('releases-calendar');
    await expect(controls).toBeVisible();
    const width = await controls.evaluate(element => ({
        clientWidth: element.clientWidth,
        scrollWidth: element.scrollWidth
    }));

    expect(width.scrollWidth).toBeLessThanOrEqual(width.clientWidth);
});

test('Overflow property items remain centered and the note is outside CodePreview', async ({ page }) => {
    await load(page);

    const note = page.locator('.playground-note [role="note"]');
    await expect(note).toBeVisible();
    expect(await note.evaluate(element => element.closest('.code-preview-wrapper'))).toBeNull();

    for (const demoId of ['tab-overflow-demo']) {
        const demos = page.getByTestId(demoId);
        const alignments = await demos.locator('.tab-demo-controls').evaluate(panel => {
            const fieldsets = Array.from(panel.querySelectorAll('fieldset'));
            return fieldsets.map(fieldset => {
                const controls = fieldset.matches('.segmented')
                    ? Array.from(fieldset.querySelectorAll('.segment'))
                    : Array.from(fieldset.children).filter(child => child.tagName !== 'LEGEND');
                const rects = controls.map(control => control.getBoundingClientRect());
                const left = Math.min(...rects.map(rect => rect.left));
                const right = Math.max(...rects.map(rect => rect.right));
                const group = fieldset.getBoundingClientRect();
                return Math.abs((left + right) / 2 - (group.left + group.width / 2));
            });
        });
        expect(alignments.every(alignment => alignment <= 4), `${demoId} controls should be centered`).toBe(true);
    }

    const closeControl = page.getByTestId('tab-closable-demo').locator('.worksheet-close-control');
    const switchRows = [
        ...await page.locator('.playground-property-toggle').all(),
        closeControl
    ];
    for (const row of switchRows) {
        const alignment = await row.evaluate(element => {
            const label = element.querySelector('label')!.getBoundingClientRect();
            const control = element.querySelector('.e-switch-wrapper')!.getBoundingClientRect();
            return {
                centerDifference: Math.abs((label.top + label.height / 2) - (control.top + control.height / 2)),
                margin: getComputedStyle(element.querySelector('.e-switch-wrapper')!).margin
            };
        });
        expect(alignment.centerDifference).toBeLessThanOrEqual(1);
        expect(alignment.margin).toBe('0px');
    }
});

test('dashboard content fills and balances its panels with themed Summary accents', async ({ page }) => {
    await load(page);

    const summaryCards = page.getByTestId('summary-cards');
    const readAccents = () => summaryCards.locator('[data-testid="card-root"]').evaluateAll(cards =>
        cards.map(card => {
            const style = getComputedStyle(card);
            return {
                color: style.borderInlineStartColor,
                width: style.borderInlineStartWidth
            };
        }));
    const lightAccents = await readAccents();
    expect(lightAccents).toHaveLength(3);
    expect(lightAccents.every(accent => accent.width === '4px'), JSON.stringify(lightAccents)).toBe(true);
    expect(new Set(lightAccents.map(accent => accent.color)).size, JSON.stringify(lightAccents)).toBe(3);

    await page.getByRole('button', { name: 'Toggle theme' }).click();
    await expect.poll(() => page.locator('body').evaluate(element => element.classList.contains('e-dark-mode'))).toBe(true);
    const darkAccents = await readAccents();
    expect(darkAccents).not.toEqual(lightAccents);

    await page.emulateMedia({ forcedColors: 'active' });
    const systemText = await page.evaluate(() => {
        const probe = document.createElement('span');
        document.body.appendChild(probe);
        probe.style.color = 'CanvasText';
        const color = getComputedStyle(probe).color;
        probe.remove();
        return color;
    });
    const forcedAccents = await readAccents();
    expect(forcedAccents.every(accent => accent.color === systemText)).toBe(true);
    await page.emulateMedia({ forcedColors: 'none' });

    await selectTab(page, 'Issues');
    await expect(page.getByTestId('issues-list').locator('.field-label').first()).toBeHidden();
    const issueAlignment = await page.getByTestId('issues-list').evaluate(root => {
        const headers = Array.from(root.querySelectorAll('.issue-heading > span'));
        const cells = Array.from(root.querySelector('.issue-row')!.children);
        return headers.map((header, index) =>
            Math.abs(header.getBoundingClientRect().left - cells[index].getBoundingClientRect().left));
    });
    expect(issueAlignment.every(difference => difference <= 1), JSON.stringify(issueAlignment)).toBe(true);
    await page.setViewportSize({ width: 320, height: 720 });
    await expect(page.getByTestId('issues-list').locator('.field-label').first()).toBeVisible();
    const narrowIssues = await page.getByTestId('issues-list').evaluate(element => ({
        clientWidth: element.clientWidth,
        scrollWidth: element.scrollWidth
    }));
    expect(narrowIssues.scrollWidth).toBeLessThanOrEqual(narrowIssues.clientWidth);
    await page.setViewportSize({ width: 1280, height: 720 });

    await selectTab(page, 'Releases');
    const releaseCentering = await page.getByTestId('releases-calendar').evaluate(element => {
        const date = element.querySelector('.release-date-picker')!.getBoundingClientRect();
        const schedule = element.querySelector('.release-schedule')!.getBoundingClientRect();
        const container = element.getBoundingClientRect();
        return Math.abs(((date.left + schedule.right) / 2) - (container.left + container.width / 2));
    });
    expect(releaseCentering).toBeLessThanOrEqual(4);

    await selectTab(page, 'Team');
    const teamLayout = await page.getByTestId('team-list').evaluate(root => ({
        containerWidth: root.clientWidth,
        listWidth: root.querySelector('[data-testid="list-root"]')!.getBoundingClientRect().width,
        rowWidth: root.querySelector('.team-row')!.getBoundingClientRect().width
    }));
    expect(teamLayout.listWidth).toBeGreaterThanOrEqual(teamLayout.containerWidth * 0.9);
    expect(teamLayout.rowWidth).toBeGreaterThanOrEqual(teamLayout.listWidth * 0.95);
    await page.setViewportSize({ width: 320, height: 720 });
    const narrowTeam = await page.getByTestId('team-list').evaluate(element => ({
        clientWidth: element.clientWidth,
        scrollWidth: element.scrollWidth
    }));
    expect(narrowTeam.scrollWidth).toBeLessThanOrEqual(narrowTeam.clientWidth);
});

test('Tab property items align left and Closable switch aligns with its label', async ({ page }) => {
    await load(page);

    const alignedGroups = [
        { demo: page.getByTestId('tab-disabled-demo'), selector: 'label' },
        { demo: page.getByTestId('tab-closable-demo'), selector: '.worksheet-close-control label' },
        { demo: page.getByTestId('tab-orientation-demo'), selector: '.segments .segment' },
        { demo: page.getByTestId('tab-styles-demo'), selector: 'label' }
    ];
    for (const { demo, selector } of alignedGroups) {
        for (const fieldset of await demo.locator('fieldset').all()) {
            const itemInset = await fieldset.evaluate((group, itemSelector) => {
                const item = group.querySelector(itemSelector)!.getBoundingClientRect();
                return item.left - group.getBoundingClientRect().left;
            }, selector);
            expect(itemInset, `${selector} should align to the group's left inset`).toBeLessThanOrEqual(16);
        }
    }
});
