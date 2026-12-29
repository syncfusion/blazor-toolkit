using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Declares one tab of an <see cref="SfTab{TItem}"/>. The item renders nothing itself: the parent
    /// tab renders its header and panel.
    /// </summary>
    /// <remarks>
    /// A non-empty <see cref="Id"/> is the stable identity of the tab. It is required when the parent
    /// enables URL binding, persistence, pinning, or reordering.
    /// </remarks>
    public sealed partial class SfTabItem : ComponentBase, IDisposable
    {
        [CascadingParameter]
        internal ITabHost? Host { get; set; }

        /// <summary>Gets or sets the plain-text header.</summary>
        /// <value>The header text. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? Header { get; set; }

        /// <summary>Gets or sets the tab panel content.</summary>
        /// <value>The content. The default is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>Gets or sets the header template. It overrides <see cref="Header"/> when present.</summary>
        /// <value>The template. The default is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? HeaderTemplate { get; set; }

        /// <summary>Gets or sets the content template. It overrides <see cref="ChildContent"/> when present.</summary>
        /// <value>The template. The default is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? ContentTemplate { get; set; }

        /// <summary>Gets or sets a value indicating whether the tab cannot be selected.</summary>
        /// <value><see langword="true"/> to disable the tab. The default is <see langword="false"/>.</value>
        [Parameter]
        public bool Disabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the tab is rendered.</summary>
        /// <value><see langword="false"/> to omit the tab. The default is <see langword="true"/>.</value>
        [Parameter]
        public bool Visible { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether the tab can be closed when the parent enables close.</summary>
        /// <value>The default is <see langword="true"/>.</value>
        [Parameter]
        public bool Closable { get; set; } = true;

        /// <summary>Gets or sets the initial pin state. The caller-owned value remains authoritative when it changes.</summary>
        /// <value>The default is <see langword="false"/>.</value>
        [Parameter]
        public bool Pinned { get; set; }

        /// <summary>Gets or sets additional CSS classes for the tab header.</summary>
        /// <value>The classes. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? CssClass { get; set; }

        /// <summary>Gets or sets the stable ID of the tab.</summary>
        /// <value>The ID. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? Id { get; set; }

        /// <summary>Gets the fallback identity used when <see cref="Id"/> is empty.</summary>
        internal string? FallbackKey { get; set; }

        /// <exclude />
        protected override void OnInitialized()
        {
            if (Host is null)
            {
                throw new InvalidOperationException($"{nameof(SfTabItem)} must be placed inside an SfTab.");
            }
            Host.Register(this);
        }

        /// <exclude />
        protected override void OnParametersSet()
        {
            // Fragments are read lazily by the parent, so only the scalar state decides whether the
            // parent must rebuild; this keeps a parent re-render from looping through its children.
            (string?, string?, bool, bool, bool, bool, string?) state = (Header, Id, Disabled, Visible, Closable, Pinned, CssClass);
            if (!_hasState || state != _state)
            {
                _state = state;
                _hasState = true;
                Host?.ItemChanged(this);
            }
        }

        private (string?, string?, bool, bool, bool, bool, string?) _state;
        private bool _hasState;

        /// <exclude />
        public void Dispose()
        {
            Host?.Unregister(this);
        }
    }

    internal interface ITabHost
    {
        void Register(SfTabItem item);

        void Unregister(SfTabItem item);

        void ItemChanged(SfTabItem item);
    }
}
