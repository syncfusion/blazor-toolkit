using System.Reflection;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    public class PopupApiTests
    {
        private static readonly Dictionary<Type, string[]> EnumInventory = new()
        {
            [typeof(InitialFocusBehavior)] = ["Automatic=0", "None=1"],
            [typeof(PopupAnchorKind)] = ["Element=0", "Selector=1", "ClientPoint=2", "VirtualRectangle=3", "Viewport=4"],
            [typeof(PopupPlacement)] = ["Auto=0", "Top=1", "TopStart=2", "TopEnd=3", "Bottom=4", "BottomStart=5", "BottomEnd=6", "Left=7", "LeftStart=8", "LeftEnd=9", "Right=10", "RightStart=11", "RightEnd=12", "Center=13"],
            [typeof(PopupCollision)] = ["None=0", "Flip=1", "Fit=2", "FlipFit=3"],
            [typeof(PopupCollisionBoundary)] = ["Viewport=0", "ClippingAncestors=1"],
            [typeof(PopupRenderMode)] = ["Inline=0", "DocumentBody=1", "Host=2"],
            [typeof(PopupContentMode)] = ["DestroyOnClose=0", "KeepMounted=1", "Lazy=2"],
            [typeof(PopupAnimationEffect)] = ["None=0", "Fade=1", "Scale=2", "FadeScale=3", "SlideTop=4", "SlideBottom=5", "SlideLeft=6", "SlideRight=7"],
            [typeof(PopupWidthMode)] = ["Intrinsic=0", "MatchAnchor=1", "AtLeastAnchor=2"],
            [typeof(PopupCloseReason)] = ["Programmatic=0", "Escape=1", "OutsideClick=2", "BackdropClick=3", "ParentClosed=4", "Navigation=5"],
        };

        private static readonly string[] HostParameters = ["CssClass", "HtmlAttributes", "Id", "RenderToBody"];

        private static readonly string[] PopupMethods = ["HideAsync", "ShowAsync", "ToggleAsync", "UpdatePositionAsync"];

        private static readonly string[] PopupParameters =
        [
            "Visible", "VisibleChanged", "Anchor", "Placement", "Collision", "CollisionBoundary", "Distance", "OffsetX", "OffsetY", "ZIndex",
            "WidthMode", "Width", "Height", "MinWidth", "MinHeight", "MaxWidth", "MaxHeight", "ShowBackdrop",
            "DismissOnOutsideClick", "CloseOnEscape", "RenderMode", "HostId", "ContentMode", "ShowAnimation", "HideAnimation",
            "Id", "Role", "InitialFocusBehavior", "InitialFocusTarget", "AriaLabel", "AriaLabelledBy", "AriaDescribedBy", "CssClass", "Style", "HtmlAttributes",
            "HeaderTemplate", "ContentTemplate", "FooterTemplate", "ChildContent", "Opening", "Opened", "Closing", "Closed",
            "PositionChanged",
        ];

        [Fact(DisplayName = "C-POPUP-004 Public API baseline and the API and API-XML inventory agree exactly")]
        public void PublicInventory_MatchesApiMd()
        {
            foreach ((Type type, string[] expected) in EnumInventory)
            {
                string[] actual = Enum.GetValues(type).Cast<object>().Select(v => $"{v}={(int)v}").ToArray();
                Assert.Equal(expected, actual);
            }

            Assert.True(typeof(SfPopup).IsSubclassOf(typeof(SfBaseComponent)));
            Assert.Equal(typeof(ComponentBase), typeof(SfPopupHost).BaseType);
            Assert.True(typeof(PopupAnchor).IsSealed);
            Assert.True(typeof(PopupRectangle).IsValueType);
            Assert.True(typeof(PopupAnimationSettings).IsSealed);
            foreach (Type args in new[] { typeof(PopupOpeningEventArgs), typeof(PopupOpenedEventArgs), typeof(PopupClosingEventArgs), typeof(PopupClosedEventArgs), typeof(PopupPositionChangedEventArgs) })
            {
                Assert.True(args.IsSealed);
                Assert.Equal(typeof(EventArgs), args.BaseType);
            }

            string[] parameters = typeof(SfPopup).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(p => p.GetCustomAttribute<ParameterAttribute>() is not null)
                .Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            Assert.Equal(PopupParameters.OrderBy(n => n, StringComparer.Ordinal).ToArray(), parameters);

            string[] hostParameters = typeof(SfPopupHost).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(p => p.GetCustomAttribute<ParameterAttribute>() is not null)
                .Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            Assert.Equal(HostParameters, hostParameters);
            Assert.NotNull(typeof(SfPopupHost).GetProperty("Id")!.GetCustomAttribute<EditorRequiredAttribute>());

            string[] methods = typeof(SfPopup).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName).Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            Assert.Equal(PopupMethods, methods);
            Assert.Equal(typeof(ValueTask), typeof(SfPopup).GetMethod("HideAsync")!.ReturnType);
            ParameterInfo[] hide = typeof(SfPopup).GetMethod("HideAsync")!.GetParameters();
            Assert.Equal(PopupCloseReason.Programmatic, hide[0].DefaultValue);
            Assert.Equal(typeof(CancellationToken), hide[1].ParameterType);

            Assert.NotNull(typeof(SfPopup).GetProperty("ZIndex"));
            Assert.Null(typeof(SfPopup).GetProperty("EnableRtl"));
        }

        [Fact(DisplayName = "B-POPUP-193 The public API has no EnableRtl member")]
        public void NoEnableRtl()
        {
            Assert.Empty(typeof(SfPopup).GetMember("EnableRtl"));
            Assert.Empty(typeof(SfPopupHost).GetMember("EnableRtl"));
        }

        [Fact(DisplayName = "B-POPUP-198 A public int ZIndex parameter defaults to 1000; the coordinator's level stays internal")]
        public void PublicZIndex()
        {
            PropertyInfo? zIndex = typeof(SfPopup).GetProperty("ZIndex", BindingFlags.Public | BindingFlags.Instance);
            Assert.NotNull(zIndex);
            Assert.Equal(typeof(int), zIndex!.PropertyType);
            Assert.NotNull(zIndex.GetCustomAttribute<ParameterAttribute>());
            Assert.Equal(1000, new SfPopup().ZIndex);
        }

        [Fact(DisplayName = "B-POPUP-001 Defaults: closed, Auto, FlipFit, Viewport, Inline, DestroyOnClose, no dismissal and no motion")]
        public async Task Defaults_MatchApiMd()
        {
            await using SfPopup popup = new();
            Assert.False(popup.Visible);
            Assert.Null(popup.Anchor);
            Assert.Equal(PopupPlacement.Auto, popup.Placement);
            Assert.Equal(PopupCollision.FlipFit, popup.Collision);
            Assert.Equal(PopupCollisionBoundary.Viewport, popup.CollisionBoundary);
            Assert.Equal(0, popup.Distance);
            Assert.Equal(0, popup.OffsetX);
            Assert.Equal(0, popup.OffsetY);
            Assert.Equal(PopupWidthMode.Intrinsic, popup.WidthMode);
            Assert.Equal(PopupRenderMode.Inline, popup.RenderMode);
            Assert.Equal(PopupContentMode.DestroyOnClose, popup.ContentMode);
            Assert.False(popup.ShowBackdrop);
            Assert.False(popup.DismissOnOutsideClick);
            Assert.True(popup.CloseOnEscape);
            Assert.Equal(new PopupAnimationSettings(), popup.ShowAnimation);
            Assert.Equal(new PopupAnimationSettings(), popup.HideAnimation);
            Assert.Null(popup.Id);
            Assert.Equal("dialog", popup.Role);
            Assert.Equal(InitialFocusBehavior.Automatic, popup.InitialFocusBehavior);
            Assert.Equal(typeof(InitialFocusBehavior), typeof(SfPopup).GetProperty(nameof(SfPopup.InitialFocusBehavior))!.PropertyType);
            Assert.Equal(typeof(ElementReference), typeof(SfPopup).GetProperty(nameof(SfPopup.InitialFocusTarget))!.PropertyType);
            Assert.Null(popup.Width);
            Assert.Null(popup.HtmlAttributes);
            Assert.Null(popup.ChildContent);

            SfPopupHost host = new();
            Assert.Equal(string.Empty, host.Id);
            Assert.False(host.RenderToBody);
        }
    }
}
