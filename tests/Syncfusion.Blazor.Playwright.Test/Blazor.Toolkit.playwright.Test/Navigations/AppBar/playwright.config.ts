import { defineConfig, devices } from '@playwright/test';
import { resolve } from 'node:path';

const browser = process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE;
const repositoryRoot = resolve(__dirname, '../../../../../');
const samplesProject = resolve(
  repositoryRoot,
  'tests/Syncfusion.Blazor.Playwright.Test/Blazor.Toolkit.Playwright.Samples/Blazor.Toolkit.Playwright.Samples.csproj',
);

export default defineConfig({
  testDir: '.',
  testMatch: ['functional.spec.ts', 'behavior.spec.ts', 'rendering.spec.ts', 'visual.spec.ts', 'showcase.spec.ts'],
  fullyParallel: false,
  retries: 0,
  workers: 1,
  reporter: [['list']],
  snapshotPathTemplate: '{testDir}/{testFileDir}/{testFileName}-snapshots/{arg}{ext}',
  use: { headless: true, trace: 'off' },
  projects: [{
    name: 'chromium',
    use: {
      ...devices['Desktop Chrome'],
      launchOptions: browser ? { executablePath: browser } : undefined,
    },
  }],
  webServer: {
    command: `dotnet run --project "${samplesProject}" -c Release --urls http://localhost:5000`,
    cwd: repositoryRoot,
    url: 'http://localhost:5000',
    reuseExistingServer: true,
    timeout: 300000,
  },
});
