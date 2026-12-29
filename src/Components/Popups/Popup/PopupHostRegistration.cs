using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Rendered inside <see cref="SfPopupHost"/> and disposed with it. Its disposal releases the host's registration
    /// and closes the popups the host renders, so the public host type needs no disposal member.
    /// </summary>
    /// <exclude />
    internal sealed class PopupHostRegistration : ComponentBase, IDisposable
    {
        /// <summary>Gets or sets the host whose lifetime this component tracks.</summary>
        [Parameter, EditorRequired]
        public SfPopupHost Host { get; set; } = default!;

        /// <inheritdoc />
        protected override bool ShouldRender()
        {
            return false;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Host.Release();
        }
    }
}
