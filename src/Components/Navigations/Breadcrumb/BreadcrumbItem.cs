using System.Diagnostics.CodeAnalysis;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Represents one crumb in an <see cref="SfBreadcrumb"/> trail for data binding and templates.
    /// </summary>
    public class BreadcrumbItem
    {
        /// <summary>
        /// Gets or sets the visible label of the crumb.
        /// </summary>
        /// <value>A display string, or <see langword="null"/>.</value>
        public string? Text { get; set; }

        /// <summary>
        /// Gets or sets the navigation target for the crumb when navigation is enabled.
        /// </summary>
        /// <value>A relative or absolute URL, or <see langword="null"/>.</value>
        [SuppressMessage("Design", "CA1056:URI-like properties should not be strings", Justification = "API.md fixes Url as string? so relative URLs bind directly.")]
        public string? Url { get; set; }

        /// <summary>
        /// Gets or sets the CSS class string used to render an optional icon.
        /// </summary>
        /// <value>One or more CSS class names, or <see langword="null"/>.</value>
        public string? IconCss { get; set; }

        /// <summary>
        /// Gets or sets whether the crumb is non-interactive.
        /// </summary>
        /// <value>
        /// <see langword="true"/> if the crumb cannot be activated; otherwise <see langword="false"/>.
        /// </value>
        public bool Disabled { get; set; }

        /// <summary>
        /// Gets or sets an optional stable identity for the crumb.
        /// </summary>
        /// <value>An object key, or <see langword="null"/>.</value>
        public object? ItemKey { get; set; }

        /// <summary>
        /// Gets or sets an optional id associated with the crumb.
        /// </summary>
        /// <value>An id string, or <see langword="null"/>.</value>
        public string? Id { get; set; }
    }
}
