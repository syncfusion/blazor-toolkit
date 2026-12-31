using Bunit;
using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Breadcrumb
{
    /// <summary>
    /// bUnit context for SfBreadcrumb tests. breadcrumb.js and popup.js are mocked in loose mode; <see cref="Measure"/>
    /// sets the widths breadcrumb.js reports.
    /// </summary>
    public class BreadcrumbTestBase : BunitTestContext
    {
        internal const string ModulePath = "./_content/Syncfusion.Blazor.Toolkit/scripts/breadcrumb.js";
        internal const string PopupModulePath = "./_content/Syncfusion.Blazor.Toolkit/scripts/popup.js";

        public BreadcrumbTestBase()
        {
            Module = JSInterop.SetupModule(ModulePath);
            Module.Mode = JSRuntimeMode.Loose;
            BunitJSModuleInterop popup = JSInterop.SetupModule(PopupModulePath);
            popup.Mode = JSRuntimeMode.Loose;
            JSInterop.Setup<bool>("isDevice").SetResult(false);
            popup.Setup<string>("position", _ => true).SetResult("{\"status\":\"ok\",\"placement\":\"BottomStart\",\"sequence\":0}");
        }

        /// <summary>Gets the mocked breadcrumb.js module.</summary>
        public BunitJSModuleInterop Module { get; }

        /// <summary>Makes breadcrumb.js report the given widths.</summary>
        internal void Measure(double available, double control, bool overflowing, params double[] items)
        {
            Module.Setup<BreadcrumbMeasurement>("measure", _ => true).SetResult(new BreadcrumbMeasurement
            {
                Available = available,
                Control = control,
                Overflowing = overflowing,
                Items = items,
            });
        }

        internal static List<BreadcrumbItem> Items(int count)
        {
            return [.. Enumerable.Range(0, count).Select(i => new BreadcrumbItem { Text = "Item " + i, Url = "/level" + i })];
        }

        internal IRenderedComponent<SfBreadcrumb> RenderBreadcrumb(Action<ComponentParameterCollectionBuilder<SfBreadcrumb>>? parameters = null)
        {
            return Render<SfBreadcrumb>(p =>
            {
                parameters?.Invoke(p);
            });
        }

        internal IRenderedComponent<SfBreadcrumb> RenderData(IEnumerable<BreadcrumbItem> items, Action<ComponentParameterCollectionBuilder<SfBreadcrumb>>? parameters = null)
        {
            return RenderBreadcrumb(p =>
            {
                p.Add(c => c.DataSource, items);
                parameters?.Invoke(p);
            });
        }

        internal static RenderFragment Declarative(params (string Text, string? Url)[] items)
        {
            return builder =>
            {
                int seq = 0;
                foreach ((string text, string? url) in items)
                {
                    builder.OpenComponent<SfBreadcrumbItem>(seq++);
                    builder.AddAttribute(seq++, nameof(SfBreadcrumbItem.Text), text);
                    builder.AddAttribute(seq++, nameof(SfBreadcrumbItem.Url), url);
                    builder.CloseComponent();
                }
            };
        }
    }
}
