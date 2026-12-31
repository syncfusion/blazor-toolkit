using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Hands an <see cref="SfPopup"/> surface to its <see cref="SfPopupHost"/>. It renders nothing itself; as a child of
    /// the popup it receives parameters on every popup render, so the host always renders the current surface through
    /// Blazor, without moving DOM nodes.
    /// </summary>
    /// <exclude />
    internal sealed class PopupPortal : ComponentBase, IDisposable
    {
        private SfPopupHost? _attachedHost;

        /// <summary>Gets or sets the host that renders the surface.</summary>
        [Parameter, EditorRequired]
        public SfPopupHost Host { get; set; } = default!;

        /// <summary>Gets or sets the popup that owns the surface.</summary>
        [Parameter, EditorRequired]
        public SfPopup Owner { get; set; } = default!;

        /// <summary>Gets or sets the surface to render.</summary>
        [Parameter, EditorRequired]
        public RenderFragment Surface { get; set; } = default!;

        /// <inheritdoc />
        protected override void OnParametersSet()
        {
            if (_attachedHost is not null && _attachedHost != Host)
            {
                _attachedHost.Detach(Owner);
            }

            _attachedHost = Host;
            Host.Attach(Owner, Surface);
        }

        /// <inheritdoc />
        protected override bool ShouldRender()
        {
            return false;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _attachedHost?.Detach(Owner);
            _attachedHost = null;
        }
    }
}
