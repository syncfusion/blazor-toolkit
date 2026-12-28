using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Pushes the following AppBar content to the opposite edge.
    /// </summary>
    /// <remarks>
    /// The spacer is hidden from assistive technology. It is not a command and does not take focus.
    /// </remarks>
    /// <example>
    /// <code><![CDATA[
    /// <SfAppBar Title="Inbox">
    ///     <AppBarSpacer />
    ///     <SfButton Content="Sign in" />
    /// </SfAppBar>
    /// ]]></code>
    /// </example>
    public partial class AppBarSpacer : ComponentBase
    {
        private const string RegionClass = "e-appbar-spacer";

        /// <exclude />
        private string _class = RegionClass;

        /// <summary>
        /// Gets or sets additional CSS class names for the spacer.
        /// </summary>
        /// <value>One or more space-separated class names. The default value is <see langword="null"/>.</value>
        [Parameter]
        public string? CssClass { get; set; }

        /// <exclude />
        protected override void OnParametersSet()
        {
            _class = string.IsNullOrWhiteSpace(CssClass) ? RegionClass : RegionClass + " " + CssClass.Trim();
        }

        /// <exclude />
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", _class);
            builder.AddAttribute(2, "aria-hidden", "true");
            builder.AddAttribute(3, "data-testid", "appbar-spacer");
            builder.CloseElement();
        }
    }
}
