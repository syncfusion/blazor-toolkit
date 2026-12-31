using Bunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    /// <summary>
    /// bUnit context for SfPopup tests. JavaScript runs in loose mode; the popup.js module is
    /// mocked so tests can return a successful or failed position result and inspect the calls.
    /// </summary>
    public class PopupJsMock : BunitTestContext
    {
        internal const string ModulePath = "./_content/Syncfusion.Blazor.Toolkit/scripts/popup.js";

        public PopupJsMock()
        {
            PopupModule = JSInterop.SetupModule(ModulePath);
            PopupModule.Mode = JSRuntimeMode.Loose;
            JSInterop.Setup<bool>("isDevice").SetResult(false);
            PopupModule.Setup<string>("position", _ => true).SetResult(PositionOk("BottomStart"));
        }

        /// <summary>A successful position result as popup.js returns it.</summary>
        /// <param name="placement">The resolved placement.</param>
        /// <param name="sequence">The engine's placement sequence number at the time of the result.</param>
        internal static string PositionOk(string placement, int sequence = 0)
        {
            return "{\"status\":\"ok\",\"placement\":\"" + placement + "\",\"sequence\":" + sequence + "}";
        }

        /// <summary>A failed position result as popup.js returns it.</summary>
        internal static string PositionFailed(string status)
        {
            return "{\"status\":\"" + status + "\"}";
        }

        /// <summary>Gets the mocked popup.js module.</summary>
        public BunitJSModuleInterop PopupModule { get; }
    }
}
