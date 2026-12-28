namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Specifies how <see cref="SfTab{TItem}"/> handles tab headers that do not fit in the header strip.
    /// </summary>
    public enum TabOverflowMode
    {
        /// <summary>
        /// Selects <see cref="Scroll"/> when the measured tab-header inline size is at least 256 CSS pixels;
        /// otherwise selects <see cref="Popup"/>.
        /// </summary>
        Auto,

        /// <summary>
        /// Keeps all headers in one horizontal strip with previous and next scroll buttons.
        /// </summary>
        Scroll,

        /// <summary>
        /// Keeps the fitting headers in the strip and lists the remaining headers in a "More tabs" menu.
        /// </summary>
        Popup,
    }

    /// <summary>
    /// Specifies the side of the content on which <see cref="SfTab{TItem}"/> places its tab headers.
    /// </summary>
    public enum TabOrientation
    {
        /// <summary>
        /// Places a horizontal header strip above the content. This is the default.
        /// </summary>
        Top,

        /// <summary>
        /// Places a horizontal header strip below the content.
        /// </summary>
        Bottom,

        /// <summary>
        /// Places a vertical header strip on the left of the content, or on the right in right-to-left layouts.
        /// </summary>
        Left,

        /// <summary>
        /// Places a vertical header strip on the right of the content, or on the left in right-to-left layouts.
        /// </summary>
        Right,
    }

    /// <summary>
    /// Specifies the browser storage used to persist the selected tab ID.
    /// </summary>
    public enum TabStatePersistence
    {
        /// <summary>
        /// The selected tab is not persisted.
        /// </summary>
        None,

        /// <summary>
        /// The selected tab ID is stored in session storage.
        /// </summary>
        Session,

        /// <summary>
        /// The selected tab ID is stored in local storage.
        /// </summary>
        Local,
    }

    /// <summary>
    /// Specifies where the selected tab ID is written in the page URL.
    /// </summary>
    public enum TabUrlBindingMode
    {
        /// <summary>
        /// The URL is not used.
        /// </summary>
        None,

        /// <summary>
        /// The selected tab ID replaces the URL fragment.
        /// </summary>
        Hash,

        /// <summary>
        /// The selected tab ID is written to the query parameter named by <see cref="SfTab{TItem}.UrlParameterName"/>.
        /// Other query values and the fragment are preserved.
        /// </summary>
        Query,
    }

    /// <summary>
    /// Specifies how a URL update affects the browser history.
    /// </summary>
    public enum TabUrlUpdateMode
    {
        /// <summary>
        /// Replaces the current history entry.
        /// </summary>
        Replace,

        /// <summary>
        /// Adds a new history entry.
        /// </summary>
        Push,
    }

    /// <summary>
    /// Specifies the appearance of the tab headers.
    /// </summary>
    public enum TabHeaderStyle
    {
        /// <summary>
        /// Renders an indicator below the selected header.
        /// </summary>
        Default,

        /// <summary>
        /// Fills the selected header.
        /// </summary>
        Fill,

        /// <summary>
        /// Applies a background to the selected header and keeps inactive headers visually separate.
        /// </summary>
        Background,
    }
}
