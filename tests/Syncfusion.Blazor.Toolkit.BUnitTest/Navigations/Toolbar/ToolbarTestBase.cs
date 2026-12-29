using Bunit;
using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Toolbar
{
    /// <summary>
    /// Shared helpers for the SfToolbar bUnit tests. Test names carry the TEST-MATRIX id (U-TB-xxx, I-TB-xxx).
    /// </summary>
    public abstract class ToolbarTestBase : BunitTestContext
    {
        protected const string Root = "[data-testid='toolbar-root']";

        /// <summary>The popup.js module of the shared SfPopup that hosts the overflow menu.</summary>
        protected const string PopupModulePath = "./_content/Syncfusion.Blazor.Toolkit/scripts/popup.js";

        protected ToolbarTestBase()
        {
            // The overflow menu is an SfPopup. A popup that cannot be positioned rolls its open back, so the
            // mocked engine reports a successful placement below the overflow control.
            PopupModule = JSInterop.SetupModule(PopupModulePath);
            PopupModule.Mode = JSRuntimeMode.Loose;
            PopupModule.Setup<string>("position", _ => true).SetResult(PopupPosition("BottomEnd"));
        }

        /// <summary>Gets the mocked popup.js module.</summary>
        protected BunitJSModuleInterop PopupModule { get; }

        /// <summary>A successful popup.js position result.</summary>
        protected static string PopupPosition(string placement)
        {
            return "{\"status\":\"ok\",\"placement\":\"" + placement + "\",\"sequence\":0}";
        }

        /// <summary>Gets the callbacks the overflow SfPopup registered with popup.js.</summary>
        internal PopupInterop PopupCallbacks()
        {
            object? reference = PopupModule.Invocations["attach"][^1].Arguments[2];
            return Xunit.Assert.IsType<Microsoft.JSInterop.DotNetObjectReference<PopupInterop>>(reference).Value;
        }

        /// <summary>Builds a child component fragment from parameter name and value pairs.</summary>
        protected static RenderFragment Comp<TComponent>(params (string Name, object? Value)[] parameters)
            where TComponent : IComponent
        {
            return Comp<TComponent>(null, parameters);
        }

        /// <summary>Builds a child component fragment with child content.</summary>
        protected static RenderFragment Comp<TComponent>(RenderFragment? children, params (string Name, object? Value)[] parameters)
            where TComponent : IComponent
        {
            return builder =>
            {
                int seq = 0;
                builder.OpenComponent<TComponent>(seq++);
                foreach ((string name, object? value) in parameters)
                {
                    builder.AddAttribute(seq++, name, value);
                }
                if (children is not null)
                {
                    builder.AddAttribute(seq++, "ChildContent", children);
                    if (typeof(TComponent) == typeof(ToolbarItem))
                    {
                        builder.AddAttribute(seq++, "Items", children);
                    }
                }
                builder.CloseComponent();
            };
        }

        protected static RenderFragment Compose(params RenderFragment[] fragments)
        {
            return builder =>
            {
                for (int i = 0; i < fragments.Length; i++)
                {
                    builder.AddContent(i, fragments[i]);
                }
            };
        }

        protected static RenderFragment Item(string text, params (string Name, object? Value)[] extra)
        {
            (string, object?)[] all = new (string, object?)[extra.Length + 1];
            all[0] = ("Text", text);
            Array.Copy(extra, 0, all, 1, extra.Length);
            return Comp<ToolbarItem>(all);
        }

        /// <summary>Renders an SfToolbar with the given declarative content and optional typed parameters.</summary>
        protected IRenderedComponent<SfToolbar> RenderToolbar(
            RenderFragment? content = null,
            Action<ComponentParameterCollectionBuilder<SfToolbar>>? configure = null)
        {
            return Render<SfToolbar>(p =>
            {
                if (content is not null)
                {
                    _ = p.AddChildContent(content);
                }
                configure?.Invoke(p);
            });
        }
    }
}
