import { test, expect, Page } from '@playwright/test';

const BASE = 'http://localhost:5000';
const FIXTURE = '#fx';

type TabNode = {
  role: string;
  id: string;
  controls: string;
  labelledby: string;
  selected: string;
  hidden: boolean;
  label: string;
};

async function snapshot(page: Page): Promise<TabNode[]> {
  return page.locator(FIXTURE).locator('[role=tablist],[role=tab],[role=tabpanel]').evaluateAll((elements) =>
    elements.map((element) => ({
      role: element.getAttribute('role') ?? '',
      id: element.id,
      controls: element.getAttribute('aria-controls') ?? '',
      labelledby: element.getAttribute('aria-labelledby') ?? '',
      selected: element.getAttribute('aria-selected') ?? '',
      hidden: element.hasAttribute('hidden'),
      label: element.getAttribute('aria-label') ?? '',
    })));
}

async function expectReferencesResolve(page: Page) {
  const broken = await page.locator(FIXTURE).evaluate((root) => {
    const unresolved: string[] = [];
    root.querySelectorAll('[aria-controls],[aria-labelledby]').forEach((element) => {
      for (const attribute of ['aria-controls', 'aria-labelledby']) {
        for (const id of (element.getAttribute(attribute) ?? '').split(/\s+/).filter(Boolean)) {
          if (document.querySelectorAll(`[id="${CSS.escape(id)}"]`).length !== 1) {
            unresolved.push(`${attribute}=${id}`);
          }
        }
      }
    });
    return unresolved;
  });
  expect(broken).toEqual([]);
}

function expectWellFormed(nodes: TabNode[]) {
  expect(nodes.filter((node) => node.role === 'tablist')).toEqual([
    expect.objectContaining({ label: 'Fixture sections' }),
  ]);
  const tabs = nodes.filter((node) => node.role === 'tab');
  const panels = nodes.filter((node) => node.role === 'tabpanel');
  expect(tabs).toHaveLength(4);
  expect(panels).toHaveLength(4);
  expect(tabs.filter((node) => node.selected === 'true')).toHaveLength(1);
  expect(panels.filter((node) => !node.hidden)).toHaveLength(1);
  for (const tab of tabs) {
    expect(panels.find((panel) => panel.id === tab.controls)?.labelledby).toBe(tab.id);
  }
}

test.describe('Tab - shared fixture hydration', () => {
  test('P-TBS-081 prerendered tab roles, IDs and panel references survive Interactive Server hydration', async ({ browser }) => {
    const staticContext = await browser.newContext({ javaScriptEnabled: false });
    const staticPage = await staticContext.newPage();
    await staticPage.goto(`${BASE}/tab`);
    const prerendered = await snapshot(staticPage);
    expectWellFormed(prerendered);
    await expectReferencesResolve(staticPage);
    await staticContext.close();

    const page = await browser.newPage();
    await page.goto(`${BASE}/tab`);
    await expect(page.locator('#tab-ready')).toHaveAttribute('data-ready', 'true', { timeout: 15000 });
    await page.waitForFunction(() =>
      performance.getEntriesByType('resource').some((entry) => entry.name.endsWith('scripts/tab.js')),
    );
    expect(await snapshot(page)).toEqual(prerendered);
    await expectReferencesResolve(page);

    const activity = page.locator(FIXTURE).getByRole('tab', { name: 'Activity' });
    await page.locator(FIXTURE).getByRole('tab', { name: 'Overview' }).focus();
    await page.keyboard.press('ArrowRight');
    await page.keyboard.press('Enter');
    await expect(activity).toHaveAttribute('aria-selected', 'true');
    await expect(page.locator('#selected-index')).toHaveText('1');
    await expect(page.locator('[role=tabpanel]:not([hidden])')).toContainText('Name');
    await page.context().close();
  });

  test('U-TBS-306 static tab markup stays readable when JavaScript is disabled', async ({ browser }) => {
    const context = await browser.newContext({ javaScriptEnabled: false });
    const page = await context.newPage();
    await page.goto(`${BASE}/tab`);

    const nodes = await snapshot(page);
    expectWellFormed(nodes);
    await expectReferencesResolve(page);
    await expect(page.locator('[role=tabpanel]:not([hidden])')).toContainText('Overview content');
    await context.close();
  });
});
