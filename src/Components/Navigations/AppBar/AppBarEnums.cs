namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Places an <see cref="SfAppBar"/> at the top or bottom of its container.
    /// </summary>
    public enum AppBarPosition
    {
        /// <summary>
        /// Places the bar at the top. The host element is a <c>header</c>.
        /// </summary>
        Top = 0,

        /// <summary>
        /// Places the bar at the bottom. The host element is a <c>footer</c>.
        /// </summary>
        Bottom = 1,
    }

    /// <summary>
    /// Sets the minimum block size of an <see cref="SfAppBar"/>.
    /// </summary>
    public enum AppBarMode
    {
        /// <summary>
        /// A 56px bar.
        /// </summary>
        Regular = 0,

        /// <summary>
        /// A 112px bar.
        /// </summary>
        Prominent = 1,

        /// <summary>
        /// A 48px bar.
        /// </summary>
        Dense = 2,
    }

    /// <summary>
    /// Sets how an <see cref="SfAppBar"/> participates in document flow.
    /// </summary>
    public enum AppBarPlacement
    {
        /// <summary>
        /// The bar stays in normal flow.
        /// </summary>
        Static = 0,

        /// <summary>
        /// The bar stays in flow and sticks to the scrollport edge.
        /// </summary>
        Sticky = 1,

        /// <summary>
        /// The bar is removed from flow and pinned to the viewport edge.
        /// </summary>
        Fixed = 2,
    }

    /// <summary>
    /// Sets the color role of an <see cref="SfAppBar"/>.
    /// </summary>
    public enum AppBarColor
    {
        /// <summary>
        /// The content surface color. The default elevation is 2.
        /// </summary>
        Default = 0,

        /// <summary>
        /// The primary theme color. The default elevation is 0.
        /// </summary>
        Primary = 1,

        /// <summary>
        /// The secondary theme color. The default elevation is 0.
        /// </summary>
        Secondary = 2,

        /// <summary>
        /// The success theme color. The default elevation is 0.
        /// </summary>
        Success = 3,

        /// <summary>
        /// The information theme color. The default elevation is 0.
        /// </summary>
        Info = 4,

        /// <summary>
        /// The warning theme color. The default elevation is 0.
        /// </summary>
        Warning = 5,

        /// <summary>
        /// The danger theme color. The default elevation is 0.
        /// </summary>
        Danger = 6,

        /// <summary>
        /// No own background or shadow. The bar inherits the parent colors. The default elevation is 0.
        /// </summary>
        Inherit = 7,

        /// <summary>
        /// A transparent background with no shadow. The default elevation is 0.
        /// </summary>
        Transparent = 8,
    }
}
