using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Tab
{
    /// <summary>A data-bound tab record used by the SfTab tests.</summary>
    public sealed record TabRecord(string Key, string Title, bool Off = false, bool Shown = true, bool Pin = false)
    {
        public string Body => Title + " body";
    }

    /// <summary>Counts live instances, to prove which panels are mounted.</summary>
    public sealed class PanelProbe : ComponentBase
    {
        private static int s_next;
        private readonly int _instance = Interlocked.Increment(ref s_next);

        [Parameter]
        public string Name { get; set; } = string.Empty;

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", "probe");
            builder.AddAttribute(2, "data-name", Name);
            builder.AddAttribute(3, "data-instance", _instance);
            builder.AddContent(4, Name);
            builder.CloseElement();
        }
    }

    /// <summary>Collects log messages so diagnostics can be asserted.</summary>
    public sealed class CaptureLoggerFactory(List<string> sink) : Microsoft.Extensions.Logging.ILoggerFactory, Microsoft.Extensions.Logging.ILogger
    {
        public void AddProvider(Microsoft.Extensions.Logging.ILoggerProvider provider)
        {
        }

        public Microsoft.Extensions.Logging.ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;

        public void Log<TState>(Microsoft.Extensions.Logging.LogLevel logLevel, Microsoft.Extensions.Logging.EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            sink.Add(formatter(state, exception));
        }

        public void Dispose()
        {
        }
    }

    public abstract class TabTestBase : BunitTestContext
    {
        /// <summary>Routes component logging into a list. Call before the first render.</summary>
        protected List<string> CaptureLogs()
        {
            List<string> sink = [];
            // The service container owns and disposes the factory.
            Services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(_ => new CaptureLoggerFactory(sink));
            return sink;
        }

        protected const string ModulePath = "./_content/Syncfusion.Blazor.Toolkit/scripts/tab.js";

        /// <summary>The popup.js module of the SfPopup that hosts the "More tabs" menu.</summary>
        protected const string PopupModulePath = "./_content/Syncfusion.Blazor.Toolkit/scripts/popup.js";

        protected TabTestBase()
        {
            // A popup that cannot be positioned rolls its open back, so the mocked engine reports a placement.
            PopupModule = JSInterop.SetupModule(PopupModulePath);
            PopupModule.Mode = JSRuntimeMode.Loose;
            PopupModule.Setup<string>("position", _ => true).SetResult("{\"status\":\"ok\",\"placement\":\"BottomEnd\",\"sequence\":0}");
        }

        /// <summary>Gets the mocked popup.js module.</summary>
        protected BunitJSModuleInterop PopupModule { get; }

        /// <summary>Gets the callbacks the overflow SfPopup registered with popup.js.</summary>
        internal PopupInterop PopupCallbacks()
        {
            object? reference = PopupModule.Invocations["attach"][^1].Arguments[2];
            return Xunit.Assert.IsType<Microsoft.JSInterop.DotNetObjectReference<PopupInterop>>(reference).Value;
        }

        protected static readonly string[] Headers = ["Alpha", "Beta", "Gamma", "Delta"];

        /// <summary>Builds declarative SfTabItem children.</summary>
        protected static RenderFragment Declare(params (string? Id, string Header, bool Disabled)[] items)
        {
            return builder =>
            {
                foreach ((string? id, string header, bool disabled) in items)
                {
                    builder.OpenComponent<SfTabItem>(0);
                    builder.SetKey(id ?? header);
                    if (id is not null)
                    {
                        builder.AddAttribute(1, nameof(SfTabItem.Id), id);
                    }
                    builder.AddAttribute(2, nameof(SfTabItem.Header), header);
                    builder.AddAttribute(3, nameof(SfTabItem.Disabled), disabled);
                    builder.AddAttribute(4, nameof(SfTabItem.ChildContent), (RenderFragment)(content =>
                    {
                        content.OpenComponent<PanelProbe>(0);
                        content.AddAttribute(1, nameof(PanelProbe.Name), header);
                        content.CloseComponent();
                    }));
                    builder.CloseComponent();
                }
            };
        }

        protected static (string? Id, string Header, bool Disabled)[] Four(params int[] disabled)
        {
            return [.. Headers.Select((header, index) => ((string?)header.ToLowerInvariant(), header, disabled.Contains(index)))];
        }

        protected IRenderedComponent<SfTab<object>> RenderDeclared(Action<ComponentParameterCollectionBuilder<SfTab<object>>>? configure = null, params (string? Id, string Header, bool Disabled)[] items)
        {
            return Render<SfTab<object>>(parameters =>
            {
                _ = parameters.Add(p => p.AriaLabel, "Sections").Add(p => p.ChildContent, Declare(items.Length == 0 ? Four() : items));
                configure?.Invoke(parameters);
            });
        }

        protected static List<TabRecord> Records(int count = 4)
        {
            return [.. Enumerable.Range(0, count).Select(index => new TabRecord("k" + index, "Tab " + index))];
        }

        protected IRenderedComponent<SfTab<TabRecord>> RenderBound(IEnumerable<TabRecord> items, Action<ComponentParameterCollectionBuilder<SfTab<TabRecord>>>? configure = null)
        {
            return Render<SfTab<TabRecord>>(parameters =>
            {
                _ = parameters.Add(p => p.AriaLabel, "Records")
                    .Add(p => p.Items, items)
                    .Add(p => p.ItemKey, record => record.Key)
                    .Add(p => p.HeaderSelector, record => record.Title)
                    .Add(p => p.DisabledSelector, record => record.Off)
                    .Add(p => p.VisibleSelector, record => record.Shown)
                    .Add(p => p.PinnedSelector, record => record.Pin)
                    .Add(p => p.ContentSelector, record => builder => builder.AddContent(0, record.Body));
                configure?.Invoke(parameters);
            });
        }

        protected static string[] SelectedFlags<T>(IRenderedComponent<SfTab<T>> cut)
        {
            return [.. cut.FindAll("[role=tab]").Select(tab => tab.GetAttribute("aria-selected") ?? string.Empty)];
        }

        protected static string? VisiblePanelText<T>(IRenderedComponent<SfTab<T>> cut)
        {
            return cut.FindAll("[role=tabpanel]").Where(panel => !panel.HasAttribute("hidden")).Select(panel => panel.TextContent.Trim()).SingleOrDefault();
        }

        /// <summary>The interop identifier bUnit records for ElementReference.FocusAsync.</summary>
        protected const string FocusIdentifier = "Blazor._internal.domWrapper.focus";

        protected static string? RovingTab<T>(IRenderedComponent<SfTab<T>> cut)
        {
            return cut.FindAll("[role=tab]").Where(tab => tab.GetAttribute("tabindex") == "0").Select(tab => tab.TextContent.Trim()).SingleOrDefault();
        }
    }
}
