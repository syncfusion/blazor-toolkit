using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;

namespace Syncfusion.Blazor.Toolkit.Tests
{
    internal static class StaticHtmlRenderer
    {
        private sealed class NoJsRuntime : IJSRuntime
        {
            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
                throw new InvalidOperationException("Static server rendering has no JavaScript runtime: " + identifier);

            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
                throw new InvalidOperationException("Static server rendering has no JavaScript runtime: " + identifier);
        }

        private sealed class StaticNavigationManager : NavigationManager
        {
            public StaticNavigationManager()
            {
                Initialize("http://localhost/", "http://localhost/");
            }

            protected override void NavigateToCore(string uri, bool forceLoad)
            {
                Initialize(BaseUri, ToAbsoluteUri(uri).AbsoluteUri);
            }
        }

        public static async Task<string> RenderAsync<TComponent>(IReadOnlyDictionary<string, object?> parameters)
            where TComponent : IComponent
        {
            ServiceCollection services = new();
            services.AddLogging();
            services.AddSingleton<IJSRuntime>(new NoJsRuntime());
            services.AddSingleton<NavigationManager>(new StaticNavigationManager());
            services.AddSyncfusionBlazorToolkit();

            await using ServiceProvider provider = services.BuildServiceProvider();
            await using HtmlRenderer renderer = new(provider, NullLoggerFactory.Instance);

            return await renderer.Dispatcher.InvokeAsync(async () =>
            {
                HtmlRootComponent root = await renderer.RenderComponentAsync<TComponent>(
                    ParameterView.FromDictionary(new Dictionary<string, object?>(parameters)));
                return root.ToHtmlString();
            });
        }
    }
}
