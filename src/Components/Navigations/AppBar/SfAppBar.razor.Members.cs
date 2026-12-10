using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfAppBar
    {
        #region Members

        /// <summary>
        /// Gets or sets the edge the bar occupies.
        /// </summary>
        /// <value>
        /// An <see cref="AppBarPosition"/> value. The default is <see cref="AppBarPosition.Top"/>.
        /// Changing this value recreates the host element.
        /// </value>
        [Parameter]
        public AppBarPosition Position { get; set; } = AppBarPosition.Top;

        /// <summary>
        /// Gets or sets the minimum block size of the bar.
        /// </summary>
        /// <value>An <see cref="AppBarMode"/> value. The default is <see cref="AppBarMode.Regular"/>.</value>
        [Parameter]
        public AppBarMode Mode { get; set; } = AppBarMode.Regular;

        /// <summary>
        /// Gets or sets how the bar participates in document flow.
        /// </summary>
        /// <value>An <see cref="AppBarPlacement"/> value. The default is <see cref="AppBarPlacement.Static"/>.</value>
        [Parameter]
        public AppBarPlacement Placement { get; set; } = AppBarPlacement.Static;

        /// <summary>
        /// Gets or sets the color role of the bar.
        /// </summary>
        /// <value>An <see cref="AppBarColor"/> value. The default is <see cref="AppBarColor.Default"/>.</value>
        [Parameter]
        public AppBarColor Color { get; set; } = AppBarColor.Default;

        /// <summary>
        /// Gets or sets a value that indicates whether the bar has inline padding.
        /// </summary>
        /// <value><see langword="true"/> to keep the gutters. The default value is <see langword="true"/>.</value>
        [Parameter]
        public bool Gutters { get; set; } = true;

        /// <summary>
        /// Gets or sets a value that indicates whether content may wrap onto another line.
        /// </summary>
        /// <value><see langword="false"/> keeps a single line. The default value is <see langword="false"/>.</value>
        [Parameter]
        public bool WrapContent { get; set; }

        /// <summary>
        /// Gets or sets the shadow level from 0 through 5.
        /// </summary>
        /// <value>
        /// A level, or <see langword="null"/> to use the color's default.
        /// Values below 0 become 0. Values above 5 become 5. The default value is <see langword="null"/>.
        /// </value>
        [Parameter]
        public int? Elevation { get; set; }

        /// <summary>
        /// Gets or sets a value that indicates whether the bar pads for the device safe area.
        /// </summary>
        /// <value><see langword="true"/> to apply safe-area insets. The default value is <see langword="true"/>.</value>
        [Parameter]
        public bool SafeArea { get; set; } = true;

        /// <summary>
        /// Gets or sets the CSS border radius of the host element.
        /// </summary>
        /// <value>A CSS length or radius. The default value is <c>4px</c>.</value>
        [Parameter]
        public string? BorderRadius { get; set; } = "4px";

        /// <summary>
        /// Gets or sets a value that indicates whether the bar renders a back button.
        /// </summary>
        /// <value>
        /// <see langword="true"/> to render the button when <see cref="LeadingContent"/> is not set.
        /// The default value is <see langword="false"/>.
        /// </value>
        [Parameter]
        public bool ShowBack { get; set; }

        /// <summary>
        /// Gets or sets the accessible name of the back button.
        /// </summary>
        /// <value>
        /// The button name. A blank value uses the localized <c>AppBar_Back</c> resource, then "Back".
        /// The default value is <see langword="null"/>.
        /// </value>
        [Parameter]
        public string? BackLabel { get; set; }

        /// <summary>
        /// Gets or sets the plain-text title.
        /// </summary>
        /// <value>The title text. The default value is <see langword="null"/>. Ignored when <see cref="TitleContent"/> is set.</value>
        [Parameter]
        public string? Title { get; set; }

        /// <summary>
        /// Gets or sets custom title content.
        /// </summary>
        /// <value>A <see cref="RenderFragment"/>. The default value is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? TitleContent { get; set; }

        /// <summary>
        /// Gets or sets the plain-text subtitle.
        /// </summary>
        /// <value>The subtitle text. The default value is <see langword="null"/>. It is never placed inside the title heading.</value>
        [Parameter]
        public string? Subtitle { get; set; }

        /// <summary>
        /// Gets or sets the heading level of a plain-text title.
        /// </summary>
        /// <value>
        /// A level from 1 through 6 renders a heading. <see langword="null"/> renders a <c>div</c>.
        /// The default value is <see langword="null"/>.
        /// </value>
        [Parameter]
        public int? TitleLevel { get; set; }

        /// <summary>
        /// Gets or sets content rendered before the title.
        /// </summary>
        /// <value>
        /// A <see cref="RenderFragment"/>. When set, the back button is not rendered.
        /// The default value is <see langword="null"/>.
        /// </value>
        [Parameter]
        public RenderFragment? LeadingContent { get; set; }

        /// <summary>
        /// Gets or sets the commands and other content of the bar.
        /// </summary>
        /// <value>A <see cref="RenderFragment"/>. The default value is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Gets or sets a value that indicates whether a contextual companion may replace the bar content.
        /// </summary>
        /// <value><see langword="true"/> to host <see cref="SfAppBarContextual"/>. The default value is <see langword="false"/>.</value>
        [Parameter]
        public bool Contextual { get; set; }

        /// <summary>
        /// Gets or sets a value that indicates whether the bar raises its shadow after the scroll target leaves the top.
        /// </summary>
        /// <value><see langword="true"/> to lift on scroll. The default value is <see langword="false"/>.</value>
        [Parameter]
        public bool LiftOnScroll { get; set; }

        /// <summary>
        /// Gets or sets a value that indicates whether the bar hides after a downward scroll past its own height.
        /// </summary>
        /// <value><see langword="true"/> to hide on scroll. The default value is <see langword="false"/>. The bar stays available to assistive technology.</value>
        [Parameter]
        public bool HideOnScroll { get; set; }

        /// <summary>
        /// Gets or sets the element that owns the scroll events.
        /// </summary>
        /// <value>An element reference. The default uses the nearest scrollport, then the document.</value>
        [Parameter]
        public ElementReference? ScrollTarget { get; set; }

        /// <summary>
        /// Gets or sets the inline-start inset, used to clear a docked drawer.
        /// </summary>
        /// <value>A CSS length. The default value is <see langword="null"/>.</value>
        [Parameter]
        public string? DrawerInsetStart { get; set; }

        /// <summary>
        /// Gets or sets the inline-end inset.
        /// </summary>
        /// <value>A CSS length. The default value is <see langword="null"/>.</value>
        [Parameter]
        public string? DrawerInsetEnd { get; set; }

        /// <summary>
        /// Gets or sets the element id.
        /// </summary>
        /// <value>The id. When omitted, a stable generated id is used. This value wins over an author <c>id</c> attribute.</value>
        [Parameter]
        public string? Id { get; set; }

        /// <summary>
        /// Gets or sets additional CSS class names for the host element.
        /// </summary>
        /// <value>One or more space-separated class names. The default value is <see langword="null"/>.</value>
        [Parameter]
        public string? CssClass { get; set; }

        /// <summary>
        /// Gets or sets additional HTML attributes for the host element.
        /// </summary>
        /// <value>
        /// A dictionary of attribute names and values. <c>class</c> and <c>style</c> are merged.
        /// <c>id</c> and <c>data-testid</c> are reserved.
        /// </value>
        [Parameter(CaptureUnmatchedValues = true)]
        [SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Blazor requires a setter for [Parameter] dictionaries.")]
        public Dictionary<string, object>? HtmlAttributes { get; set; }

        #endregion
    }
}
