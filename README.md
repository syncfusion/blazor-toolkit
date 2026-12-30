![Blazor_Toolkit_Banner](https://cdn.syncfusion.com/content/images/blazor-toolkit/blazor-toolkit-banner.png)
# Syncfusion® Toolkit for Blazor

The [**Syncfusion® Toolkit for Blazor**](https://www.syncfusion.com/blazor-toolkit) is a high-performance, open-source collection of lightweight UI components designed to accelerate Blazor application development (Server and WebAssembly). These controls help developers build modern, responsive, and feature-rich web applications faster, with clean code and excellent performance.

Built with community collaboration in mind, the toolkit incorporates user feedback and contributions to deliver practical, high-quality components that integrate seamlessly with the broader Syncfusion Blazor ecosystem. We welcome contributions across components, documentation, tests, accessibility, and performance.

[![NuGet](https://img.shields.io/nuget/v/Syncfusion.Blazor.Toolkit.svg?style=flat-square)](https://www.nuget.org/packages/Syncfusion.Blazor.Toolkit)
[![GitHub license](https://img.shields.io/badge/license-syncfusion/blazor-toolkit?style=flat-square&color=green)](https://github.com/syncfusion/blazor-toolkit/blob/main/LICENSE.txt)
[![GitHub stars](https://badgen.net/github/stars/syncfusion/blazor-toolkit?color=blue)](https://github.com/syncfusion/blazor-toolkit/stargazers)
[![Total Downloads](https://img.shields.io/nuget/dt/Syncfusion.Blazor.Toolkit?style=flat-square&color=green)](https://www.nuget.org/packages/Syncfusion.Blazor.Toolkit)
![Platforms](https://img.shields.io/badge/platform-Blazor-blue)
[![.NET 8](https://img.shields.io/badge/.NET%208%20%7C%20.NET%209%20%7C%20.NET%2010-5C2D91?logo=.net&logoColor=white)](https://dotnet.microsoft.com/en-us/download/dotnet)
[![Contributors](https://img.shields.io/github/contributors/syncfusion/blazor-toolkit?style=flat-square&color=blue&label=Contributors)](https://github.com/syncfusion/blazor-toolkit/graphs/contributors)
[![GitHub issues](https://img.shields.io/github/issues/syncfusion/blazor-toolkit?style=flat-square)](https://github.com/syncfusion/blazor-toolkit/issues)
[![GitHub pull requests](https://img.shields.io/github/issues-pr/syncfusion/blazor-toolkit?style=flat-square)](https://github.com/syncfusion/blazor-toolkit/pulls)

[![CI](https://img.shields.io/github/actions/workflow/status/syncfusion/blazor-toolkit/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/syncfusion/blazor-toolkit/actions/workflows/ci.yml)
[![CodeQL](https://img.shields.io/github/actions/workflow/status/syncfusion/blazor-toolkit/codeql.yml?branch=main&style=flat-square&label=CodeQL)](https://github.com/syncfusion/blazor-toolkit/actions/workflows/codeql.yml)
[![.NET 8 | 9 | 10](https://img.shields.io/badge/tested%20on-.NET%208%20%7C%209%20%7C%2010-512BD4?style=flat-square)](https://github.com/syncfusion/blazor-toolkit/actions/workflows/ci.yml)

> **MIT licensed · No eligibility check · WCAG + published VPAT · SBOM shipped · CodeQL-scanned · Trim/AOT ready · .NET 8 / 9 / 10**

![Blazor_Toolkit_product](https://cdn.syncfusion.com/content/images/blazor-toolkit/blazor-toolkit-demo.png)

## Is this really free? Yes.

The Syncfusion® Toolkit for Blazor is released under the **MIT License** — the same permissive license as other popular open-source Blazor libraries. There is **no eligibility check, no revenue cap, and no registration** required to use it.

- ✅ **Free for everyone** — individuals, startups, and enterprises alike.
- ✅ **No Community License gate** — the eligibility criteria that apply to the broader commercial Syncfusion suite do **not** apply to this package.
- ✅ **Use it in commercial and closed-source products** — MIT permits it.
- ✅ **A clean upgrade path, not a lock-in** — when you outgrow the toolkit (large-scale Data Grid, Pivot, Scheduler, document processing, and 100+ more controls), the commercial [Syncfusion Blazor suite](https://www.syncfusion.com/blazor-components) shares familiar API ergonomics, so moving up is an incremental step rather than a rewrite.

If you only ever use this toolkit, you never pay anything. That's the deal.

## Quick Contributor Start

Get the Syncfusion® Blazor Toolkit running locally in just a few steps.

### Clone and Build

Clone the repository and restore the required dependencies:

```bash
git clone https://github.com/syncfusion/blazor-toolkit.git
cd blazor-toolkit

dotnet restore
dotnet build ./src/Syncfusion.Blazor.Toolkit.slnx
```

### Open the Sample Applications

To explore, debug, and contribute to the toolkit, open the sample solution in Visual Studio:

```text
samples/Blazor.Toolkit.Samples.slnx
```

The sample applications provide a complete environment for testing components, validating changes, and understanding implementation patterns.

### Explore the Toolkit

Once the project is built, you can explore the toolkit through both the live demo site and the repository samples.

#### Live Demo Site

Browse interactive component examples and feature showcases:

👉 https://blazor.syncfusion.com/demos/toolkit/

The demo site includes:

- Component showcases and usage examples
- Feature demonstrations and configuration options
- Theme and styling previews
- Interactive experiences for validating component behavior

#### Repository Samples

The same component experiences are available in the repository's sample applications:

| Path | Purpose |
|------|---------|
| `samples/` | Host sample application |
| `samples/Blazor.Toolkit.Samples.Client` | Blazor WebAssembly sample project |
| `samples/Blazor.Toolkit.Samples.slnx` | Visual Studio solution for the sample applications |

These samples mirror the public demo site and provide a convenient environment for debugging, testing, and contributing improvements.

### Contributing

For contribution requirements, coding standards, pull request guidelines, and repository workflows, see the [Contributing Guide](https://github.com/syncfusion/blazor-toolkit/tree/main/.github/CONTRIBUTING.md).

## Ways to Contribute

We welcome contributions of all sizes:

- **Bug fixes** — Help us ship cleaner, more correct components
- **Documentation** — Improve XML docs, examples, and usage guides
- **Test coverage** — Add bUnit tests for components with low coverage
- **Accessibility** — Improve ARIA attributes, keyboard navigation, and screen reader support
- **Performance** — Profile rendering, reduce allocations, tighten JS interop
- **API review** — Give feedback on component APIs and patterns
- **Feature proposals** — Open a discussion before opening a PR for large changes

Not sure where to start? Look for issues labeled [`good first issue`](https://github.com/syncfusion/blazor-toolkit/issues?q=is%3Aopen+is%3Aissue+label%3A%22good+first+issue%22) or [`help wanted`](https://github.com/syncfusion/blazor-toolkit/issues?q=is%3Aopen+is%3Aissue+label%3Ahelp+wanted).

## Good First Issues

Looking for a place to start? Here are some examples of contributions we regularly accept:

- Fix incomplete or incorrect XML documentation on public API members
- Add bUnit tests for components with low test coverage
- Improve accessibility labels and ARIA attributes on existing components
- Tighten JavaScript interop scoping (reduce unnecessary `IJSRuntime` surface exposure)
- Refactor large enums or constants into domain-specific files
- Add missing `<example>` blocks in XML documentation comments

For a full list, see [open issues labeled good first issue](https://github.com/syncfusion/blazor-toolkit/issues?q=is%3Aopen+is%3Aissue+label%3A%22good+first+issue%22).

## Repository Structure

```
blazor-toolkit/
├── src/
│   ├── Base/                  # Shared infrastructure (ComponentBase, event callbacks, utilities)
│   ├── Components/            # UI components by domain (Buttons/, Calendars/, Charts/, Inputs/, Layout/, Navigations/, Popups/, Spinner/)
│   │   └── <Component>/       # Each component has its own folder (SfButton/, SfChart/, etc.)
│   ├── Data/                  # Shared data manager / adaptor infrastructure
│   └── wwwroot/               # Static assets (primarily JavaScript interop scripts)
├── samples/                   # Sample browser application
│   ├── Blazor.Toolkit.Samples/                   # Host app
│   ├── Blazor.Toolkit.Samples.Client/            # WASM client app
│   └── Blazor.Toolkit.Samples.slnx               # Solution to open in VS
├── tests/                     # Test suites
│   ├── Syncfusion.Blazor.Toolkit.BUnitTest/   # Component unit tests (bUnit + xUnit)
│   └── Syncfusion.Blazor.Playwright.Test/     # Browser automation and visual regression tests
└── .github/                   # Architecture, coding standards, and development documentation
```
> **Styles** — Component CSS is colocated as `.razor.css` (CSS isolation). Shared theme styles are delivered by `SfThemeRoot` at render time; separate toolkit theme CSS links are not required for the common case.

## Development Workflow

1. **Branch** — Create a branch from `main` blazor toolkit repository
2. **Change** — Make your change. All PRs target the `main` branch
3. **Test** — Run `dotnet test` and confirm no linter warnings before opening a PR
4. **PR** — Open a pull request against `main`. Fill out the PR template completely
5. **Review** — Two maintainers review. We aim to respond within 5 business days
6. **Merge** — PRs are merged after approval and passing CI checks

For full details on commit style, PR requirements, and review criteria, see the [Contributing Guide](https://github.com/syncfusion/blazor-toolkit/tree/main/.github/CONTRIBUTING.md).

## Framework Compatibility

| .NET Version | Blazor Server | Blazor WebAssembly | Blazor Auto | Support Policy |
|---|:---:|:---:|:---:|---|
| .NET 8 | ✅ | ✅ | ✅ | LTS — [see .NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) |
| .NET 9 | ✅ | ✅ | ✅ | STS — [see .NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) |
| .NET 10 | ✅ | ✅ | ✅ | LTS — [see .NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) |


## Components

| Category | Control | Description |
|----------|---------|-------------|
| Charts | Chart | Versatile charting component for rendering interactive data visualizations like line, bar, pie, and more with zooming, tooltips, and legends. |
| Buttons | Button | Customizable button with support for icons, predefined styles (primary, success, etc.), sizes, and states like disabled or loading. |
| Buttons | ButtonGroup | Groups multiple buttons together for unified styling and actions, ideal for toolbars or segmented controls. |
| Buttons | Chip | Standalone `SfChip` and data-bound or declarative `SfChipSet<TItem>` for compact labels, selection, removals. |
| Calendars | Calendar | Interactive monthly calendar view for date selection with navigation, multi-select, and range highlighting. |
| Calendars | DatePicker | Popup calendar input for selecting single dates with formatting, validation, and culture support. |
| Calendars | DateTime Picker | Combined date and time selector with calendar popup and time spinner for precise datetime input. |
| Calendars | TimePicker | Time selection input with spinner or list view, supporting 12/24-hour formats and intervals. |
| Buttons | Checkbox | Toggleable input for single or grouped selections with customizable labels, states, and indeterminate mode. |
| Buttons | Radio Button | Grouped selection control allowing single choice from options, with customizable appearance and accessibility support. |
| Buttons | Toggle Switch | On/off toggle control (like a switch) for boolean inputs, with customizable labels and states. |
| Inputs | File Upload | Drag-and-drop or browse file input with progress tracking, multiple file support, and validation. |
| Inputs | Numeric TextBox | Input for numeric values with formatting, spin buttons, decimals, min/max ranges, and culture support. |
| Inputs | TextArea | Multi-line text input with auto-resize, character counter, and floating label support. |
| Layout | Card | Composable content surface for presenting information and actions with header, media, body, action, footer, loading, clickable, and accessible layouts. |
| Navigations | Sidebar | Collapsible navigation or utility panel with Overlay, Push, and Shrink modes, responsive breakpoints, an optional mini rail, and keyboard/touch controls. |
| Navigations | Toolbar | Accessible command bar with horizontal or vertical layout, keyboard navigation, grouped or data-bound items, templates, and four overflow modes. |
| Popups | Dialog | Modal/popup window for alerts, forms, or confirmations with drag, resize, and animation support. |
| Popups | Popup | Standalone, reusable base component for displaying custom content in floating panels, flyouts, and overlays. Supports flexible positioning, collision handling, keyboard accessibility, screen readers, focus management, animations, and customizable sizing and visibility. |
| Popups | Tooltip | Lightweight popup that displays contextual information when users hover over, focus on, or interact with a target element, with customizable positioning and animation support. |
| Notification | Spinner | Loading indicator with customizable size, type, and overlay for async operations. |

## Skills and Component Guidance

The repository includes specialized skill files that document component usage patterns and implementation guidance for the major toolkit areas:

- [Buttons skill](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-buttons/SKILL.md)
- [Chip guidance](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-buttons/references/chips.md)
- [Calendars skill](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-calendars/SKILL.md)
- [Charts skill](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-charts/SKILL.md)
- [Inputs skill](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-inputs/SKILL.md)
- [Layout skill](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-layout/SKILL.md)
- [Navigations skill](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-navigations/SKILL.md)
- [Notifications skill](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-notifications/SKILL.md)
- [Popups skill](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/SKILL.md)
- [Popup component skill](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/popup/SKILL.md)

These skill files are intended to help contributors and maintainers understand the supported patterns, accessibility expectations, and implementation conventions for each toolkit area.

## Getting Started

There are two ways to get started with the Syncfusion Blazor Toolkit. Pick the option that best matches your workflow:

| Option | When to use it | Get started |
|--------|----------------|-------------|
| 🚀 **[Using Templates](#using-templates-recommended)** | Starting a new Blazor project. Pre-configured with the toolkit, theming, and project structure so you can build immediately. | [Install templates →](#using-templates-recommended) |
| 🔧 **[Manual Integration](#manual-integration)** | Adding the toolkit to an existing Blazor application. Four steps: install the package, register services, add the namespace import, and try a usage example. | [Manual setup →](#manual-integration) |

**Prerequisites**

- [Install .NET](https://dotnet.microsoft.com/download) (8.0 or later recommended)
- [Syncfusion Blazor Toolkit Documentation](https://blazor.syncfusion.com/documentation/toolkit/overview) (in active development — contributor-focused docs in [DEVELOPMENT.md](https://github.com/syncfusion/blazor-toolkit/tree/main/.github/DEVELOPMENT.md))
- [Development Guide](https://github.com/syncfusion/blazor-toolkit/tree/main/.github/DEVELOPMENT.md)

### Using Templates (Recommended)

The fastest way to get started is to scaffold a new Blazor application with the Syncfusion Blazor Toolkit using the [`Syncfusion.Blazor.Toolkit.Templates`](https://www.nuget.org/packages/Syncfusion.Blazor.Toolkit.Templates#readme-body-tab) package (also available on [GitHub Packages](https://github.com/syncfusion/blazor-toolkit-templates/pkgs/nuget/Syncfusion.Blazor.Toolkit.Templates)). The templates are pre-configured with the toolkit, theming, and a recommended project structure so you can start building immediately.

Install the templates and create a project:

```bash
# Install the templates
dotnet new install Syncfusion.Blazor.Toolkit.Templates

# Create a Blazor Web App
dotnet new blazortoolkitweb -o MyApp

# Or create a standalone Blazor WebAssembly app
dotnet new blazortoolkitwasm -o MyApp
```

After the project is created, run it from the root folder:

```bash
dotnet watch
```

For a full list of template options (interactive render mode, global interactivity, PWA support, and more), see the [`Syncfusion.Blazor.Toolkit.Templates`](https://www.nuget.org/packages/Syncfusion.Blazor.Toolkit.Templates#readme-body-tab) package README on NuGet or the [GitHub Packages](https://github.com/syncfusion/blazor-toolkit-templates/pkgs/nuget/Syncfusion.Blazor.Toolkit.Templates) listing.

### Manual Integration

Use this option when you want to add the Syncfusion Blazor Toolkit to an existing Blazor application. The setup has four steps: install the NuGet package, register the toolkit services, add the namespace import, and try a usage example.

> **Note** — Separate CSS links are no longer required. The necessary styles are automatically included through the NuGet package.

#### 1. Install the package

Install the Syncfusion Blazor Toolkit via NuGet: [Syncfusion.Blazor.Toolkit on NuGet](https://www.nuget.org/packages/Syncfusion.Blazor.Toolkit)

```bash
dotnet add package Syncfusion.Blazor.Toolkit
```

Alternatively, add it directly in your `.csproj` file:

```xml
<!-- Example version — prefer latest: https://www.nuget.org/packages/Syncfusion.Blazor.Toolkit -->
<PackageReference Include="Syncfusion.Blazor.Toolkit" Version="2.0.2" />
```

#### 2. Register services in `Program.cs`

To use the [Syncfusion® Blazor Toolkit](https://www.syncfusion.com/blazor-toolkit), register the Syncfusion Blazor Toolkit services in your `Program.cs` file as follows:

```csharp
using Syncfusion.Blazor.Toolkit;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(); // or AddInteractiveWebAssemblyComponents() for WASM

// Initialize the Syncfusion Blazor Toolkit by adding the below line of code
builder.Services.AddSyncfusionBlazorToolkit();

// Continue initializing your Blazor App here

var app = builder.Build();

// ... rest of your app configuration
```

#### 3. Add imports to `_Imports.razor`

Add the following imports to your `_Imports.razor` file:

```razor
@using Syncfusion.Blazor.Toolkit
```

#### 4. Try a usage example

Here's a quick example to get you started with one of the controls, such as the Chart:

The following Razor code demonstrates how to set up a basic `SfChart` using the [Syncfusion® Blazor Toolkit](https://www.syncfusion.com/blazor-toolkit). This code snippet should be included in a `.razor` page of your Blazor project. It sets up the necessary namespaces, binds data to the component, and configures the `SfChart` with two spline area series for comparing Online vs Retail sales data.

**Pages/ChartExample.razor**

```razor
@page "/chart-example"
@using Syncfusion.Blazor.Toolkit

<h3>Online vs Retails</h3>

<SfChart Height="330px" Title="Online vs Retails">
    <ChartPrimaryXAxis ValueType="Syncfusion.Blazor.Toolkit.ValueType.Category" />
    <ChartPrimaryYAxis Title="Sales in Units">
    </ChartPrimaryYAxis>
        <ChartSeries DataSource="@ChartData"
                     XName="X"
                     YName="Y"
                     Type="ChartSeriesType.SplineArea"
                     Name="Online"
                     Fill="#00BFFF"
                     Opacity="0.5" />
        <ChartSeries DataSource="@ChartData"
                     XName="X"
                     YName="Y1"
                     Type="ChartSeriesType.SplineArea"
                     Name="Retails"
                     Fill="#FF00CC80"
                     Opacity="0.5" />
    <ChartLegendSettings Visible="true"></ChartLegendSettings>
    <ChartTooltipSettings Enable="true"
                          Format="${point.x} : <b>${point.y} Units</b>" />
</SfChart>

@code {
    private List<ChartDataPoint> ChartData = new();

    protected override void OnInitialized()
    {
        ChartData = new List<ChartDataPoint>()
        {
            new ChartDataPoint { X = "Jan", Y = 35, Y1 = 28 },
            new ChartDataPoint { X = "Feb", Y = 28, Y1 = 35 },
            new ChartDataPoint { X = "Mar", Y = 34, Y1 = 32 },
            new ChartDataPoint { X = "Apr", Y = 32, Y1 = 44 },
            new ChartDataPoint { X = "May", Y = 40, Y1 = 32 },
            new ChartDataPoint { X = "Jun", Y = 32, Y1 = 35 },
            new ChartDataPoint { X = "Jul", Y = 35, Y1 = 41 },
            new ChartDataPoint { X = "Aug", Y = 55, Y1 = 48 },
            new ChartDataPoint { X = "Sep", Y = 38, Y1 = 52 },
            new ChartDataPoint { X = "Oct", Y = 30, Y1 = 34 },
            new ChartDataPoint { X = "Nov", Y = 25, Y1 = 36 },
            new ChartDataPoint { X = "Dec", Y = 32, Y1 = 40 }
        };
    }
}
```

Define a simple data model C# class named `ChartDataPoint` to represent a data point in your application.

**ChartDataPoint.cs**

```csharp
/// <summary>
/// Represents a data point for the Chart with monthly sales data.
/// </summary>
public class ChartDataPoint
{
    /// <summary>
    /// Gets or sets the month (X-axis value).
    /// </summary>
    public string X { get; set; }

    /// <summary>
    /// Gets or sets the online sales in units (Y-axis value).
    /// </summary>
    public double Y { get; set; }

    /// <summary>
    /// Gets or sets the retail sales in units (Y1-axis value).
    /// </summary>
    public double Y1 { get; set; }
}
```

## Support

For full support details (community channels, bug reports, security, code of conduct), see
[`.github/SUPPORT.md`](https://github.com/syncfusion/blazor-toolkit/tree/main/.github/SUPPORT.md).

- **[GitHub Issues](https://github.com/syncfusion/blazor-toolkit/issues)** — Bug reports and bug-fix PRs
- **[GitHub Discussions](https://github.com/syncfusion/blazor-toolkit/discussions)** — Ideas, questions, and feature proposals before opening a PR

Response time for community channels is best-effort; we aim to acknowledge within **5 business days** as documented in [SUPPORT.md](https://github.com/syncfusion/blazor-toolkit/tree/main/.github/SUPPORT.md).

### Commercial Support

- **[Syncfusion Blazor Components](https://www.syncfusion.com/blazor-components)** — Licensed commercial components with additional enterprise features and dedicated support.
- **Toolkit-specific inquiries** — For paid support, licensing, and toolkit-specific questions: [submit a ticket](https://blazortoolkit.syncfusion.com/support/tickets/).

## Contributing

Contributions are welcome! If you'd like to contribute, check out our [contributing guide](https://github.com/syncfusion/blazor-toolkit/tree/main/.github/CONTRIBUTING.md) for details on how to get started. Whether you find a bug, have a feature request, or want to submit code, we appreciate your help in improving the toolkit.

See the [Development Guide](https://github.com/syncfusion/blazor-toolkit/tree/main/.github/DEVELOPMENT.md) for more details about this repository and project structure.

Review our [Code of Conduct](https://github.com/syncfusion/blazor-toolkit/tree/main/.github/CODE_OF_CONDUCT.md) — all community interactions are expected to follow it.

## Contributors

This project exists thanks to all the people who contribute.

<img src="https://contrib.rocks/image?repo=syncfusion/blazor-toolkit" alt="Syncfusion Blazor Toolkit contributors" loading="lazy" />

## Accessibility

The toolkit aims to conform to **WCAG 2.2 Level AA**. See:

- [`.github/ACCESSIBILITY.md`](https://github.com/syncfusion/blazor-toolkit/tree/main/.github/ACCESSIBILITY.md) — conformance statement
- [`.github/accessibility/screen-reader-smoke.md`](https://github.com/syncfusion/blazor-toolkit/tree/main/.github/accessibility/screen-reader-smoke.md) — screen-reader smoke matrix
- [`docs/VPAT-2.5-INT.md`](https://github.com/syncfusion/blazor-toolkit/blob/main/docs/VPAT-2.5-INT.md) — formal VPAT 2.5

Known limitations are tracked as GitHub issues labelled `accessibility`.

## Changelog

Release history for the Syncfusion® Blazor Toolkit is maintained in [CHANGELOG.md](https://github.com/syncfusion/blazor-toolkit/blob/main/CHANGELOG.md). That file documents version-specific changes, improvements, bug fixes, and breaking changes for each release. Refer to it when upgrading or reviewing what changed between versions.

## Roadmap

Direction and priorities are in [ROADMAP.md](https://github.com/syncfusion/blazor-toolkit/blob/main/ROADMAP.md). Chart remains the flagship, quality gates come before breadth, and **no Data Grid is planned**. Items listed there are exploration only — not a release schedule or compatibility guarantee.

## Migration (2.0)

For namespace, API, and theme migration in 2.0, see:

- [docs/API-COMPATIBILITY.md](https://github.com/syncfusion/blazor-toolkit/blob/main/docs/API-COMPATIBILITY.md)
- [docs/API-BREAK-INVENTORY.md](https://github.com/syncfusion/blazor-toolkit/blob/main/docs/API-BREAK-INVENTORY.md)

Also review [CHANGELOG.md](https://github.com/syncfusion/blazor-toolkit/blob/main/CHANGELOG.md) under `[2.0.0]`.

## About Syncfusion®

Founded in 2001 and headquartered in Morrisville, NC, Syncfusion® 63K+ enterprise customers and 2M+ developers, including large financial institutions, Fortune 500 companies, and global IT consultancies.
 
Today, we provide 1,600+ UI components for web ([Blazor](https://www.syncfusion.com/blazor-components?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), [ASP.NET Core](https://www.syncfusion.com/aspnet-core-ui-controls?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), [ASP.NET MVC](https://www.syncfusion.com/aspnet-mvc-ui-controls?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), [JavaScript](https://www.syncfusion.com/javascript-ui-controls?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), [Angular](https://www.syncfusion.com/angular-ui-components?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), [React](https://www.syncfusion.com/react-ui-components?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), [Vue](https://www.syncfusion.com/vue-ui-components?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), and [Flutter](https://www.syncfusion.com/flutter-widgets?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget)), mobile ([.NET MAUI](https://www.syncfusion.com/maui-controls?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), [Flutter](https://www.syncfusion.com/flutter-widgets?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), [UWP](https://www.syncfusion.com/uwp-ui-controls?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), and [JavaScript](https://www.syncfusion.com/javascript-ui-controls?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget)), and desktop development ([WinForms](https://www.syncfusion.com/winforms-ui-controls?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), [WPF](https://www.syncfusion.com/wpf-ui-controls?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), [WinUI](https://www.syncfusion.com/winui-controls?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget), [Flutter](https://www.syncfusion.com/flutter-widgets?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget) and [UWP](https://www.syncfusion.com/uwp-ui-controls?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget)).
___

[sales@syncfusion.com](mailto:sales@syncfusion.com?Subject=Syncfusion%20Blazor%20Toolkit%20-%20NuGet) | [www.syncfusion.com](https://www.syncfusion.com?utm_source=nuget&utm_medium=listing&utm_campaign=blazor-toolkit-nuget) | Toll Free: 1-888-9 DOTNET