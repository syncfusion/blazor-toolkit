namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Provides data for the <see cref="SfBreadcrumb.OnItemClick"/> event.
    /// </summary>
    /// <remarks>
    /// Raised when a crumb is activated. Set <see cref="Cancel"/> to <see langword="true"/>
    /// to prevent built-in navigation when navigation is enabled.
    /// </remarks>
    public class BreadcrumbItemClickEventArgs : EventArgs
    {
        /// <summary>
        /// Gets the crumb that was activated.
        /// </summary>
        public BreadcrumbItem Item { get; init; } = default!;

        /// <summary>
        /// Gets the zero-based index of the crumb within the current items collection.
        /// </summary>
        public int Index { get; init; }

        /// <summary>
        /// Gets whether the activated crumb is the active (current) item.
        /// </summary>
        /// <value>
        /// <see langword="true"/> if the crumb is the current page item; otherwise <see langword="false"/>.
        /// </value>
        public bool IsActiveItem { get; init; }

        /// <summary>
        /// Gets or sets whether built-in navigation should be cancelled.
        /// </summary>
        /// <value>
        /// <see langword="true"/> to cancel navigation; otherwise <see langword="false"/>.
        /// </value>
        public bool Cancel { get; set; }
    }

    /// <summary>Provides data for a cancellable request to open Breadcrumb overflow.</summary>
    public class BreadcrumbOverflowOpeningEventArgs : EventArgs
    {
        /// <summary>Gets or sets whether the requested open operation is cancelled.</summary>
        public bool Cancel { get; set; }
    }

    /// <summary>Notifies that Breadcrumb overflow has opened.</summary>
    public class BreadcrumbOverflowOpenedEventArgs : EventArgs
    {
    }

    /// <summary>Provides data for a cancellable request to close Breadcrumb overflow.</summary>
    public class BreadcrumbOverflowClosingEventArgs : EventArgs
    {
        /// <summary>Gets the reason for the requested close.</summary>
        public BreadcrumbOverflowCloseReason Reason { get; init; }

        /// <summary>Gets or sets whether the requested close operation is cancelled.</summary>
        public bool Cancel { get; set; }
    }

    /// <summary>Notifies that Breadcrumb overflow has closed.</summary>
    public class BreadcrumbOverflowClosedEventArgs : EventArgs
    {
        /// <summary>Gets the reason for the completed close.</summary>
        public BreadcrumbOverflowCloseReason Reason { get; init; }
    }

}
