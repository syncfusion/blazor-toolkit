using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfAppBarContextual
    {
        #region Members

        /// <summary>
        /// Gets or sets a value that indicates whether this content replaces the host bar.
        /// </summary>
        /// <value><see langword="true"/> to show the content. The default value is <see langword="false"/>.</value>
        [Parameter]
        public bool Visible { get; set; }

        /// <summary>
        /// Gets or sets the content shown in the host bar.
        /// </summary>
        /// <value>A <see cref="RenderFragment"/>. The default value is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Gets or sets additional CSS class names applied to the contextual content wrapper in the host.
        /// </summary>
        /// <value>
        /// One or more space-separated class names. The default value is <see langword="null"/>.
        /// The class <c>e-appbar-contextual-content</c> is always present and is not replaced.
        /// </value>
        /// <remarks>
        /// The companion renders no element at its own position. These classes are applied only to
        /// <c>div.e-appbar-contextual-content</c> inside the host.
        /// </remarks>
        [Parameter]
        public string? CssClass { get; set; }

        /// <summary>
        /// Gets or sets unmatched HTML attributes applied to the contextual content wrapper in the host.
        /// </summary>
        /// <value>
        /// A dictionary of attribute names and values. The default value is <see langword="null"/>.
        /// </value>
        /// <remarks>
        /// <c>id</c> and <c>data-testid</c> are reserved and are not copied.
        /// A <c>class</c> entry is merged with <see cref="CssClass"/>.
        /// </remarks>
        [Parameter(CaptureUnmatchedValues = true)]
        [SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Blazor requires a setter for [Parameter] dictionaries.")]
        public Dictionary<string, object>? HtmlAttributes { get; set; }

        #endregion
    }
}
