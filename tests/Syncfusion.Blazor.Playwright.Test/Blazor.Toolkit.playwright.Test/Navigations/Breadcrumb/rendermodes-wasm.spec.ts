import { type BrowserContext, type Page } from '@playwright/test';
import { test, expect } from './helpers';

// WebAssembly and Auto render modes (TBC-AC-014, AC-016; Spec TBC-RM-001 – TBC-RM-003).
//
// The Playwright samples app hosts only Static SSR and Interactive Server, so these tests run against the main
// samples app, which hosts Server, WebAssembly and Auto. Start it first:
//
//   dotnet run --project samples/Blazor.Toolkit.Samples/Blazor.Toolkit.Samples.csproj -c Release --urls http://localhost:5010
//
// Set BREADCRUMB_SAMPLES_URL to use another address. The render mode is chosen by the `renderMode` cookie
// (InteractiveServer | InteractiveWebAssembly | InteractiveAuto), which App.razor reads on every document request.
// The culture comes from the `.AspNetCore.Culture` cookie (server) and sessionStorage `BlazorCulture` (WebAssembly).

const SAMPLES = process.env.BREADCRUMB_SAMPLES_URL ?? 'http://localhost:5010';
const PAGE = `${SAMPLES}/navigations/breadcrumb`;

type Mode = 'InteractiveWebAssembly' | 'InteractiveAuto';

/** Network facts of one page load: did a server circuit open, and did the .NET WebAssembly runtime download. */
interface Runtime {
  circuits: string[];
  wasm: string[];
}

async function useMode(context: BrowserContext, mode: Mode, culture?: string): Promise<void> {
  const cookies = [{ name: 'renderMode', value: mode, url: SAMPLES }];
  if (culture) {
    cookies.push({ name: '.AspNetCore.Culture', value: encodeURIComponent(`c=${culture}|uic=${culture}`), url: SAMPLES });
    await context.addInitScript((c) => sessionStorage.setItem('BlazorCulture', c), culture);
  }
  await context.addCookies(cookies);
}

async function open(page: Page): Promise<Runtime> {
  const runtime: Runtime = { circuits: [], wasm: [] };
  page.on('websocket', (ws) => { if (ws.url().includes('/_blazor')) runtime.circuits.push(ws.url()); });
  page.on('requestfinished', (r) => { if (/dotnet\.native\.[^/]*\.wasm$/.test(r.url())) runtime.wasm.push(r.url()); });
  // These unrelated shell assets are not shipped with the samples app.
  await page.route(/\/css\/(calendar|textbox)-demo\.css$/, (r) => r.fulfill({ status: 200, contentType: 'text/css', body: '' }));
  await page.route('https://syncfusion.boldagent.ai/**', (r) => r.fulfill({ status: 204, body: '' }));
  await page.goto(PAGE);
  await expect(page.locator('#bc-overflow-responsive')).toBeVisible();
  return runtime;
}

/** Activates the parent-bound Workspaces item and waits for the interactive runtime to update it. */
async function activateWorkspaces(page: Page): Promise<void> {
  const breadcrumb = page.locator('#bc-active-disabled-items');
  await expect(async () => {
    await breadcrumb.getByRole('button', { name: 'Workspaces' }).click();
    await expect(breadcrumb.locator('[aria-current="page"]')).toHaveText('Workspaces', { timeout: 1000 });
  }).toPass({ timeout: 30000 });
}

async function setCollapsedOverflow(page: Page): Promise<void> {
  const breadcrumb = page.locator('#bc-overflow-responsive');
  await expect(async () => {
    await page.locator('#bc-overflow-mode').selectOption('Collapsed');
    await expect(breadcrumb).toHaveClass(/e-breadcrumb-mode-collapsed/, { timeout: 1000 });
  }).toPass({ timeout: 30000 });
}

/** Auto picks WebAssembly only once its resources are fully downloaded; wait for that before leaving the page. */
async function waitForWasmCached(page: Page, runtime: Runtime): Promise<void> {
  await expect.poll(() => runtime.wasm.length, { timeout: 30000 }).toBeGreaterThan(0);
  await expect.poll(
    () => page.evaluate(() => typeof (globalThis as { getDotnetRuntime?: unknown }).getDotnetRuntime),
    { timeout: 30000 },
  ).toBe('function');
}

async function expectWasmOnly(page: Page, runtime: Runtime): Promise<void> {
  await expect.poll(() => runtime.wasm.length, { message: 'dotnet.native.wasm downloaded', timeout: 30000 }).toBeGreaterThan(0);
  expect(await page.evaluate(() => typeof (globalThis as { getDotnetRuntime?: unknown }).getDotnetRuntime)).toBe('function');
  expect(runtime.circuits, 'no Interactive Server circuit').toEqual([]);
}

test.describe('Breadcrumb WebAssembly and Auto render modes', () => {
  test('P-TBC-031 Interactive WASM updates the parent-bound ActiveItem on WebAssembly', async ({ page, context }) => {
    await useMode(context, 'InteractiveWebAssembly');
    const runtime = await open(page);
    expect(await page.locator('html').getAttribute('data-render-mode')).toBe('InteractiveWebAssembly');

    const breadcrumb = page.locator('#bc-active-disabled-items');
    await expect(breadcrumb).toHaveRole('navigation');
    await expect(breadcrumb).toHaveAttribute('aria-label', 'Workspace breadcrumb with active and disabled items');
    await expect(breadcrumb.locator('[aria-current="page"]')).toHaveText('Quarterly reports');

    await activateWorkspaces(page);
    await expectWasmOnly(page, runtime);
    expect(runtime.circuits, 'no Interactive Server circuit').toEqual([]);
    await expect(breadcrumb.locator('[aria-current="page"]')).toHaveText('Workspaces');
  });

  test('P-TBC-032 Auto server-first: the first visit runs on an Interactive Server circuit', async ({ page, context }) => {
    await useMode(context, 'InteractiveAuto');
    const runtime = await open(page);
    expect(await page.locator('html').getAttribute('data-render-mode')).toBe('InteractiveAuto');
    await expect(page.locator('#bc-active-disabled-items [aria-current="page"]')).toHaveText('Quarterly reports');

    await activateWorkspaces(page);
    await expect.poll(() => runtime.circuits.length, { message: 'first Auto visit opens a server circuit', timeout: 30000 })
      .toBeGreaterThan(0);
  });

  test('P-TBC-033 Auto subsequent visit recreates the breadcrumb on WebAssembly', async ({ page, context }) => {
    await useMode(context, 'InteractiveAuto');
    const first = await open(page);
    await activateWorkspaces(page);
    await expect.poll(() => first.circuits.length, { timeout: 30000 }).toBeGreaterThan(0);
    // Auto downloads the WebAssembly resources in the background during the server visit.
    await waitForWasmCached(page, first);
    await page.close();

    const next = await context.newPage();
    const runtime = await open(next);
    // A fresh instance: the in-page selection of the first visit is gone.
    await expect(next.locator('#bc-active-disabled-items [aria-current="page"]')).toHaveText('Quarterly reports');
    await activateWorkspaces(next);
    expect(runtime.circuits, 'subsequent Auto visit must not open a server circuit').toEqual([]);
    expect(await next.evaluate(() => typeof (globalThis as { getDotnetRuntime?: unknown }).getDotnetRuntime)).toBe('function');
  });

  test('P-TBC-158 Auto WebAssembly recreation restores parent ActiveItem and localized chrome, not consumer text', async ({ page, context }) => {
    await useMode(context, 'InteractiveAuto', 'de-DE');
    const first = await open(page);
    await activateWorkspaces(page);
    await expect.poll(() => first.circuits.length, { timeout: 30000 }).toBeGreaterThan(0);
    await setCollapsedOverflow(page);
    await expect(page.locator('#bc-overflow-responsive-overflow')).toHaveAttribute('aria-label', 'Weitere Brotkrümelelemente anzeigen');
    await waitForWasmCached(page, first);
    await page.close();

    const next = await context.newPage();
    const runtime = await open(next);
    const breadcrumb = next.locator('#bc-overflow-responsive');
    await expect(next.locator('#bc-active-disabled-items [aria-current="page"]')).toHaveText('Quarterly reports');
    expect(runtime.circuits).toEqual([]);

    // Toolkit-owned chrome follows the de-DE culture on the WebAssembly runtime.
    await setCollapsedOverflow(next);
    const overflow = next.locator('#bc-overflow-responsive-overflow');
    await expect(overflow).toHaveAttribute('aria-label', 'Weitere Brotkrümelelemente anzeigen');
    await expect(overflow).toHaveAttribute('aria-expanded', 'false');
    // Consumer text and consumer landmark names stay exactly as written.
    await expect(breadcrumb).toHaveAttribute('aria-label', 'Product category breadcrumb');
    await expect(breadcrumb.locator('ol.e-breadcrumb-list:not(.e-breadcrumb-measure) .e-breadcrumb-text').first()).toHaveText('Home');
    await expect(breadcrumb.locator('ol.e-breadcrumb-list:not(.e-breadcrumb-measure) .e-breadcrumb-text').last()).toHaveText('Enterprise 14');
  });

  test('SR-TBC-010 recreated Auto WebAssembly instance exposes the app-restored active item and landmark name', async ({ page, context }) => {
    await useMode(context, 'InteractiveAuto');
    const first = await open(page);
    await activateWorkspaces(page);
    await waitForWasmCached(page, first);
    await page.close();

    const next = await context.newPage();
    const runtime = await open(next);
    await expect(next.locator('#bc-active-disabled-items')).toMatchAriaSnapshot(`
      - navigation "Workspace breadcrumb with active and disabled items":
        - list:
          - listitem:
            - button "Home"
          - listitem:
            - button "Workspaces"
          - listitem:
            - button "Archive" [disabled]
          - listitem: Quarterly reports
    `);
    await expect(next.locator('#bc-active-disabled-items')).toHaveAttribute('aria-label', 'Workspace breadcrumb with active and disabled items');
    await expect(next.locator('#bc-active-disabled-items [aria-current="page"]')).toHaveText('Quarterly reports');
    await activateWorkspaces(next);
    expect(runtime.circuits).toEqual([]);
  });
});
