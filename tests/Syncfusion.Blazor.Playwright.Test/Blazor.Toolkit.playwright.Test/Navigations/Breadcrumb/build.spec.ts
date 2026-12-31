import { execFileSync } from 'node:child_process';
import path from 'node:path';
import { expect, test } from '@playwright/test';

// Build checks B-TBC-001 – B-TBC-004 (TBC-AC-013, TBC-AC-015). Each test runs a real `dotnet build` and reads its
// diagnostics. NU1903 is a NuGet advisory on an existing package reference, not a compiler or analyzer diagnostic.

const root = path.resolve(__dirname, '../../../../..');
const library = path.join(root, 'src/Syncfusion.Blazor.Toolkit.csproj');
const samples = path.join(root, 'samples/Blazor.Toolkit.Samples.Client/Blazor.Toolkit.Samples.Client.csproj');

function build(project: string, configuration: string): string {
  // --no-incremental so every diagnostic is reported again; the console logger prints each one once per line.
  return execFileSync('dotnet', ['build', project, '-c', configuration, '--no-incremental', '-clp:NoSummary'], {
    cwd: root,
    encoding: 'utf-8',
    maxBuffer: 64 * 1024 * 1024,
  });
}

function diagnostics(output: string, kind: 'warning' | 'error'): string[] {
  const pattern = new RegExp(`: ${kind} ([A-Z]+[0-9]+)`);
  return output.split(/\r?\n/).filter((l) => pattern.test(l) && !l.includes(`${kind} NU1903`));
}

test.describe.configure({ mode: 'serial', timeout: 600_000 });

let release = '';

test.describe('Breadcrumb build', () => {
  test.beforeAll(() => {
    release = build(library, 'Release');
  });

  test('B-TBC-001 Release build completes with zero compiler errors and warnings', () => {
    expect(diagnostics(release, 'error')).toEqual([]);
    expect(diagnostics(release, 'warning')).toEqual([]);
  });

  test('B-TBC-002 XML documentation generation completes with zero CS1591 warnings', () => {
    expect(release.split(/\r?\n/).filter((l) => l.includes('CS1591'))).toEqual([]);
  });

  test('B-TBC-003 nullable and analyzer checks report no Breadcrumb warnings', () => {
    const breadcrumb = diagnostics(release, 'warning').filter((l) => /Breadcrumb/i.test(l));
    expect(breadcrumb.filter((l) => / warning (CS86[0-9]{2}|CS8[0-9]{3}|CA[0-9]+|IDE[0-9]+|BL[0-9]+)/.test(l))).toEqual([]);
    expect(breadcrumb).toEqual([]);
  });

  test('B-TBC-004 the sample project builds with the renamed SampleBreadcrumb and no SfBreadcrumb type clash', () => {
    const output = build(samples, 'Debug');
    expect(diagnostics(output, 'error')).toEqual([]);
    expect(output.split(/\r?\n/).filter((l) => /CS0104|CS0436|ambiguous/i.test(l) && /Breadcrumb/.test(l))).toEqual([]);
  });
});
