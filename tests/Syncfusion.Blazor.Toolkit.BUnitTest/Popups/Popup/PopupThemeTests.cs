using System.Text.Json;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    /// <summary>
    /// Direction (B-POPUP-167; Spec §11.6). popup.js reads the computed direction of the root on each pass, so the
    /// component sends logical placements unchanged and only adds the Toolkit RTL class when the Toolkit-wide setting
    /// asks for it; an inherited <c>dir</c> needs nothing from the component. Geometry is asserted in theme.spec.ts.
    /// </summary>
    public class PopupThemeTests : PopupJsMock
    {
        private const string Root = "[data-testid='popup-root']";

        private IRenderedComponent<SfPopup> Open()
        {
            return Render<SfPopup>(p => p
                .Add(x => x.Visible, true)
                .Add(x => x.Placement, PopupPlacement.BottomStart)
                .Add(x => x.ChildContent, b => b.AddContent(0, "Body")));
        }

        [Fact(DisplayName = "B-POPUP-167 Inherited RTL context updates logical placement")]
        public void InheritedRtl()
        {
            IRenderedComponent<SfPopup> ltr = Open();
            Assert.DoesNotContain("e-rtl", ltr.Find(Root).ClassList);
            Assert.False(ltr.Find(Root).HasAttribute("dir"));
            JsonElement request = JsonDocument.Parse((string)PopupModule.Invocations["position"][^1].Arguments[2]!).RootElement;
            Assert.Equal("BottomStart", request.GetProperty("placement").GetString());
            Assert.False(request.TryGetProperty("rtl", out _));
        }

        [Fact(DisplayName = "B-POPUP-167 The Toolkit-wide RTL setting adds e-rtl to the root and keeps the logical placement")]
        public void ToolkitRtl()
        {
            Services.AddScoped(_ => new SyncfusionBlazorToolkitService(Options.Create(new GlobalOptions { EnableRtl = true })));
            IRenderedComponent<SfPopup> rtl = Open();

            Assert.Contains("e-rtl", rtl.Find(Root).ClassList);
            JsonElement request = JsonDocument.Parse((string)PopupModule.Invocations["position"][^1].Arguments[2]!).RootElement;
            Assert.Equal("BottomStart", request.GetProperty("placement").GetString());
        }
    }
}
