using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Syncfusion.Blazor.Toolkit;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Inputs.NumericTextBox
{
    public class ClearButtonFocusTests : BunitTestContext
    {
        [Fact(Timeout = 10000)]
        public void ClearButton_IsFocusable_WhenValueExists()
        {
            var cut = RenderComponent<SfNumericTextBox<int?>>(p => p
                .Add(x => x.ShowClearButton, true)
                .Add(x => x.Value, 10));

            var clear = cut.Find("button.e-close");
            Assert.NotNull(clear);
            Assert.Equal("0", clear.GetAttribute("tabindex"));
        }

        [Fact(Timeout = 10000)]
        public async Task ClearButton_IsFocusable_AfterFocusAndJavascriptCallback()
        {
            var focusCount = 0;
            var cut = RenderComponent<SfNumericTextBox<int?>>(p => p
                .Add(x => x.ShowClearButton, true)
                .Add(x => x.Value, 10)
                .Add(x => x.OnFocus, (NumericFocusEventArgs<int?> _) => focusCount++));

            cut.Find("input").Focus();
            await cut.Instance.UpdateFocusInputAsync();

            var clear = cut.Find("button.e-close");
            Assert.Equal(1, focusCount);
            Assert.Equal("0", clear.GetAttribute("tabindex"));
            Assert.DoesNotContain("e-clear-icon-hide", clear.ClassList);
        }

        [Fact(Timeout = 10000)]
        public void Blur_WithoutFocusSession_PreservesValue()
        {
            var cut = RenderComponent<SfNumericTextBox<int?>>(p => p
                .Add(x => x.ShowClearButton, true)
                .Add(x => x.Value, 10));

            cut.Find("input").Blur();

            Assert.Equal(10, cut.Instance.Value);
        }

        [Fact(Timeout = 10000)]
        public async Task ExplicitClear_RemainsNullAfterBlur()
        {
            var cut = RenderComponent<SfNumericTextBox<int?>>(p => p
                .Add(x => x.ShowClearButton, true)
                .Add(x => x.Value, 10));

            await cut.Find("button.e-close").ClickAsync(new MouseEventArgs());
            cut.Find("input").Blur();

            Assert.Null(cut.Instance.Value);
        }

        [Fact(Timeout = 10000)]
        public async Task ClearButton_EnterRestoresInputFocus()
        {
            var cut = RenderComponent<SfNumericTextBox<int?>>(p => p
                .Add(x => x.ShowClearButton, true)
                .Add(x => x.Value, 10));

            int focusCallsBefore = JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus");

            await cut.Find("button.e-close").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

            int focusCallsAfter = JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus");
            Assert.True(focusCallsAfter > focusCallsBefore);
        }

        [Fact(Timeout = 10000)]
        public void ClearButton_IsFocusable_AfterClearAndReentry()
        {
            var cut = RenderComponent<SfNumericTextBox<int?>>(p => p
                .Add(x => x.ShowClearButton, true)
                .Add(x => x.Value, 10));

            cut.Find("button.e-close").MouseDown();
            cut.Find("input").Input("5");

            var clear = cut.Find("button.e-close");
            Assert.NotNull(clear);
            Assert.Equal("0", clear.GetAttribute("tabindex"));
        }
    }
}