using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Represents a single declarative crumb inside an <see cref="SfBreadcrumb"/>.
    /// </summary>
    /// <remarks>
    /// Registers with the parent breadcrumb on initialize and unregisters on dispose. The item renders no markup of its
    /// own; the parent renders it inside the trail.
    /// </remarks>
    public class SfBreadcrumbItem : ComponentBase, IDisposable
    {
        private bool _registered;
        private bool _disposed;
        private string? _cssClass;
        private RenderFragment? _childContent;
        private Dictionary<string, object>? _htmlAttributes;

        /// <summary>
        /// Gets or sets the visible label of the crumb.
        /// </summary>
        /// <value>A display string, or <see langword="null"/>.</value>
        [Parameter]
        public string? Text { get; set; }

        /// <summary>
        /// Gets or sets the navigation target for the crumb when navigation is enabled.
        /// </summary>
        /// <value>A relative or absolute URL, or <see langword="null"/>.</value>
        [Parameter]
        [SuppressMessage("Design", "CA1056:URI-like properties should not be strings", Justification = "API.md fixes Url as string? so relative URLs bind directly.")]
        public string? Url { get; set; }

        /// <summary>
        /// Gets or sets the CSS class string used to render an optional icon.
        /// </summary>
        /// <value>One or more CSS class names, or <see langword="null"/>.</value>
        [Parameter]
        public string? IconCss { get; set; }

        /// <summary>
        /// Gets or sets whether the crumb is non-interactive.
        /// </summary>
        /// <value>The default is <see langword="false"/>.</value>
        [Parameter]
        public bool Disabled { get; set; }

        /// <summary>
        /// Gets or sets an optional stable identity for the crumb.
        /// </summary>
        /// <value>An object key, or <see langword="null"/>.</value>
        [Parameter]
        public object? ItemKey { get; set; }

        /// <summary>
        /// Gets or sets an optional id applied to the crumb's rendered item element.
        /// </summary>
        /// <value>An id string, or <see langword="null"/>.</value>
        [Parameter]
        public string? Id { get; set; }

        /// <summary>
        /// Gets or sets additional CSS class names for the item element.
        /// </summary>
        /// <value>Space-separated class names, or <see langword="null"/>.</value>
        [Parameter]
        public string? CssClass { get; set; }

        /// <summary>
        /// Gets or sets optional custom content for the crumb.
        /// </summary>
        /// <value>A <see cref="RenderFragment"/>; the default is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Gets or sets additional HTML attributes for the item element.
        /// </summary>
        /// <value>A dictionary of attributes, or <see langword="null"/>.</value>
        [Parameter(CaptureUnmatchedValues = true)]
        [SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Blazor requires a setter for [Parameter] dictionaries.")]
        public Dictionary<string, object>? HtmlAttributes { get; set; }

        [CascadingParameter]
        internal SfBreadcrumb? Owner { get; set; }

        /// <summary>The data model the parent renders and passes to templates and events.</summary>
        internal BreadcrumbItem Model { get; } = new();

        /// <inheritdoc />
        protected override void OnParametersSet()
        {
            bool changed = Sync();
            if (Owner is null || _disposed)
            {
                return;
            }
            if (!_registered)
            {
                _registered = true;
                Owner.RegisterItem(this);
            }
            else if (changed)
            {
                Owner.ItemChanged();
            }
        }

        /// <summary>Copies the parameters to <see cref="Model"/>; returns whether anything the parent renders changed.</summary>
        private bool Sync()
        {
            // Fragments and splatted dictionaries are new instances on every parent render; only a switch between present
            // and absent is a change, otherwise every render would request another one.
            bool fragmentsChanged = (_childContent is null) != (ChildContent is null) || (_htmlAttributes is null) != (HtmlAttributes is null);
            bool valuesChanged = !string.Equals(Model.Text, Text, StringComparison.Ordinal)
                || !string.Equals(Model.Url, Url, StringComparison.Ordinal)
                || !string.Equals(Model.IconCss, IconCss, StringComparison.Ordinal)
                || Model.Disabled != Disabled
                || !Equals(Model.ItemKey, ItemKey)
                || !string.Equals(Model.Id, Id, StringComparison.Ordinal)
                || !string.Equals(_cssClass, CssClass, StringComparison.Ordinal);
            Model.Text = Text;
            Model.Url = Url;
            Model.IconCss = IconCss;
            Model.Disabled = Disabled;
            Model.ItemKey = ItemKey;
            Model.Id = Id;
            _cssClass = CssClass;
            _childContent = ChildContent;
            _htmlAttributes = HtmlAttributes;
            return fragmentsChanged || valuesChanged;
        }

        /// <inheritdoc />
        protected override bool ShouldRender()
        {
            return false;
        }

        /// <summary>Unregisters the item from its parent exactly once.</summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>Unregisters the item from its parent exactly once.</summary>
        /// <param name="disposing"><see langword="true"/> when called from <see cref="Dispose()"/>.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            if (disposing && _registered)
            {
                Owner?.UnregisterItem(this);
            }
        }
    }
}
