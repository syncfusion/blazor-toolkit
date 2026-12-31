namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Specifies how <see cref="SfBreadcrumb"/> displays items when the trail exceeds
    /// <see cref="SfBreadcrumb.MaxItems"/> or the available container width.
    /// </summary>
    public enum BreadcrumbOverflowMode
    {
        /// <summary>
        /// Shows all items on a single line without overflow UI.
        /// </summary>
        None = 0,

        /// <summary>
        /// Shows up to the maximum visible items and hides the remainder until the user navigates toward hidden levels.
        /// </summary>
        Hidden = 1,

        /// <summary>
        /// Shows the first and last items and hides intermediate items behind a collapsed control.
        /// Expanding the control reveals the full path.
        /// </summary>
        Collapsed = 2,

        /// <summary>
        /// Shows the items that fit in the available space and places remaining items in an overflow menu.
        /// </summary>
        Menu = 3,

        /// <summary>
        /// Wraps items onto multiple lines when the trail exceeds the container width.
        /// </summary>
        Wrap = 4,

        /// <summary>
        /// Enables horizontal scrolling when the trail exceeds the container width.
        /// </summary>
        Scroll = 5
    }

    /// <summary>Specifies why a Breadcrumb overflow surface is being closed.</summary>
    public enum BreadcrumbOverflowCloseReason
    {
        /// <summary>The component or its parameters requested the close.</summary>
        Programmatic,

        /// <summary>The overflow trigger was activated.</summary>
        TriggerClick,

        /// <summary>The Escape key was pressed.</summary>
        Escape,

        /// <summary>A pointer press occurred outside the trigger and menu.</summary>
        OutsideClick,

        /// <summary>A menu item was activated.</summary>
        ItemActivated,

        /// <summary>Tab or Shift+Tab was pressed while focus was in the menu.</summary>
        Tab
    }

    /// <summary>Specifies the built-in visual treatment of a Breadcrumb trail.</summary>
    public enum BreadcrumbAppearance
    {
        /// <summary>Uses a filled surface treatment.</summary>
        Solid,

        /// <summary>Uses a transparent surface with a visible border.</summary>
        Outline,

        /// <summary>Uses a softly tinted surface.</summary>
        Subtle,

        /// <summary>Uses a transparent surface until an interactive state is present.</summary>
        Ghost
    }

    /// <summary>Specifies the decoration applied to built-in URL links.</summary>
    public enum BreadcrumbLinkDecoration
    {
        /// <summary>Does not underline built-in URL links.</summary>
        None,

        /// <summary>Underlines built-in URL links at rest.</summary>
        Underline,

        /// <summary>Underlines built-in URL links while hovered.</summary>
        UnderlineOnHover
    }

    /// <summary>Specifies the Toolkit theme color family used by a Breadcrumb trail.</summary>
    public enum BreadcrumbThemeColor
    {
        /// <summary>Uses the primary semantic color family.</summary>
        Primary,

        /// <summary>Uses the success semantic color family.</summary>
        Success,

        /// <summary>Uses the warning semantic color family.</summary>
        Warning,

        /// <summary>Uses the danger semantic color family.</summary>
        Danger,

        /// <summary>Uses the Fluent neutral text, surface, and border color tokens.</summary>
        Default
    }

    /// <summary>Specifies the built-in text and icon size of a Breadcrumb trail.</summary>
    public enum BreadcrumbSize
    {
        /// <summary>Uses a 12-pixel text size.</summary>
        Small,

        /// <summary>Uses a 14-pixel text size.</summary>
        Medium,

        /// <summary>Uses an 18-pixel text size.</summary>
        Large,

        /// <summary>Uses a 22-pixel text size.</summary>
        ExtraLarge
    }

    /// <summary>Specifies how built-in Breadcrumb item icons and text are displayed.</summary>
    public enum BreadcrumbDisplayMode
    {
        /// <summary>Shows an available icon followed by visible text.</summary>
        IconAndText,

        /// <summary>Shows an available icon while retaining supplied text for assistive technology.</summary>
        IconOnly,

        /// <summary>Shows text and omits the icon.</summary>
        TextOnly
    }
}
