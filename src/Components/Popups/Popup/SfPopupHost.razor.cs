using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Renders <see cref="SfPopup"/> content at a named or document-body destination.
    /// </summary>
    /// <remarks>
    /// Place one host with <see cref="RenderToBody"/> set in the application shell, at document-body level, for
    /// <see cref="PopupRenderMode.DocumentBody"/>. A host without <see cref="RenderToBody"/> serves
    /// <see cref="PopupRenderMode.Host"/> through <see cref="SfPopup.HostId"/>. The host renders popup content through
    /// Blazor at its own location; JavaScript never moves popup markup.
    /// </remarks>
    /// <example>
    /// <code><![CDATA[
    /// <SfPopupHost Id="popup-body" RenderToBody="true" />
    /// ]]></code>
    /// </example>
    public partial class SfPopupHost : ComponentBase
    {
        /// <summary>Gets or sets the unique, stable host identifier.</summary>
        /// <value>The host id. The default is <see cref="string.Empty"/>.</value>
        [Parameter, EditorRequired]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets whether this is the unique body-level host.</summary>
        /// <value><see langword="true"/> for the document-body host. The default is <see langword="false"/>.</value>
        [Parameter]
        public bool RenderToBody { get; set; }

        /// <summary>Gets or sets additional host CSS classes.</summary>
        /// <value>A space-separated class list. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? CssClass { get; set; }

        /// <summary>Gets or sets additional host attributes.</summary>
        /// <value>An attribute dictionary. The default is <see langword="null"/>.</value>
        [Parameter]
        [SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Blazor requires a setter for [Parameter] dictionaries.")]
        public Dictionary<string, object>? HtmlAttributes { get; set; }

        /// <exclude />
        /// <summary>The surfaces of the attached popups, in attach order.</summary>
        private readonly List<(SfPopup Owner, RenderFragment Surface)> _surfaces = [];

        /// <exclude />
        private bool _disposed;

        /// <exclude />
        [Inject]
        internal PopupService PopupService { get; set; } = default!;

        /// <exclude />
        protected override void OnInitialized()
        {
            PopupService.RegisterHost(this);
        }

        /// <exclude />
        /// <summary>Renders <paramref name="surface"/> for <paramref name="owner"/>, replacing the fragment it gave before.</summary>
        internal void Attach(SfPopup owner, RenderFragment surface)
        {
            if (_disposed)
            {
                return;
            }

            int index = _surfaces.FindIndex(entry => entry.Owner == owner);
            if (index < 0)
            {
                _surfaces.Add((owner, surface));
            }
            else
            {
                _surfaces[index] = (owner, surface);
            }

            StateHasChanged();
        }

        /// <exclude />
        internal void Detach(SfPopup owner)
        {
            if (!_disposed && _surfaces.RemoveAll(entry => entry.Owner == owner) > 0)
            {
                StateHasChanged();
            }
        }

        /// <exclude />
        /// <summary>Releases the registration and closes the attached popups, newest first (Spec §5.1).</summary>
        internal void Release()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            PopupService.UnregisterHost(this);
            for (int i = _surfaces.Count - 1; i >= 0; i--)
            {
                _surfaces[i].Owner.OnHostRemoved(this);
            }

            _surfaces.Clear();
        }

        /// <exclude />
        private void RenderRegistration(RenderTreeBuilder builder)
        {
            builder.OpenComponent<PopupHostRegistration>(0);
            builder.AddComponentParameter(1, nameof(PopupHostRegistration.Host), this);
            builder.CloseComponent();
        }
    }
}
