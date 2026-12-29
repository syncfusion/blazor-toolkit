namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfPopup
    {
        #region Constants

        /// <exclude />
        private const string RootClass = "e-popup";

        /// <exclude />
        /// <summary>Added when the Toolkit-wide RTL setting is on; an inherited <c>dir</c> needs no class.</summary>
        private const string RtlClass = "e-rtl";

        /// <exclude />
        private const string HiddenClass = "e-popup-hidden";

        /// <exclude />
        /// <summary>Keeps an open surface invisible, but laid out for measurement, until its first position is written.</summary>
        private const string PositioningClass = "e-popup-positioning";

        /// <exclude />
        /// <summary>Static SSR and prerender output: normal document flow, no positioning, backdrop or motion (R16.7).</summary>
        private const string StaticClass = "e-popup-static";

        /// <exclude />
        /// <summary>Attribute keys the component renders itself; dictionary entries with these keys are not splatted.</summary>
        private static readonly HashSet<string> _reservedAttributes = new(StringComparer.OrdinalIgnoreCase)
        {
            "class", "style", "data-testid", "hidden", "inert",
        };

        /// <exclude />
        /// <summary>Fragments that make a size value unsafe to write as one CSS declaration value (PU-SEC-030).</summary>
        private static readonly string[] _unsafeSizeTokens = [";", "{", "}", "<", ">", "\\", "url(", "expression("];

        #endregion
    }
}
