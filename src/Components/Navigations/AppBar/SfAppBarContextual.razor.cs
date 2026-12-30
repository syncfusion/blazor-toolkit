using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Supplies content that replaces an <see cref="SfAppBar"/> while <see cref="Visible"/> is true.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The companion renders no element at its own position. The earliest registered <see cref="SfAppBar"/> with
    /// <c>Contextual</c> set renders <see cref="ChildContent"/> in place of its own content, which stays rendered,
    /// hidden and inert, so child state is kept.
    /// </para>
    /// <para>When more than one companion is visible, the one that most recently became visible wins.
    /// Visibility is applied in an interactive render mode only; a prerendered or static page shows the bar's own content.</para>
    /// </remarks>
    /// <example>
    /// <code><![CDATA[
    /// <SfAppBar Contextual="true" Title="Photos" />
    /// <SfAppBarContextual Visible="true">
    ///     <SfButton Content="Delete" />
    /// </SfAppBarContextual>
    /// ]]></code>
    /// </example>
    public partial class SfAppBarContextual : SfBaseComponent
    {
        #region Fields

        /// <exclude />
        private bool _warnedWithoutContextualHost;

        /// <exclude />
        private long ShownSequenceValue { get; set; }

        #endregion

        /// <exclude />
        internal long ShownSequence => ShownSequenceValue;

        /// <exclude />
        internal bool IsShown { get; private set; }

        /// <exclude />
        [Inject]
        private AppBarContextualRegistry ContextualRegistry { get; set; } = default!;

        /// <exclude />
        [Inject]
        private IServiceProvider Services { get; set; } = default!;

        /// <exclude />
        [Inject]
        private ILogger<SfAppBarContextual>? Logger { get; set; }
    }
}
