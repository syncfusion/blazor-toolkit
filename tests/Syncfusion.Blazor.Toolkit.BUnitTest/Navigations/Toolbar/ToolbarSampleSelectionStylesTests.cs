using System.Text.RegularExpressions;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Toolbar
{
    public class ToolbarSampleSelectionStylesTests
    {
        [Fact(DisplayName = "I-TB-019 Static SSR selected Toolbar sample options use checked-input selectors")]
        public void SelectedOptions_UseCheckedInputsWithoutActiveClassDependency()
        {
            string css = File.ReadAllText(SampleStylesheet());
            MatchCollection rules = Regex.Matches(
                css,
                @"(?<selectors>[^{}]+)\{(?<declarations>[^{}]*)\}");
            string[] toolbarSelectionSelectors = rules
                .Cast<Match>()
                .Where(rule => rule.Groups["declarations"].Value.Contains(
                    "background: var(--color-sf-primary)",
                    StringComparison.Ordinal))
                .SelectMany(rule => rule.Groups["selectors"].Value.Split(','))
                .Select(selector => selector.Trim())
                .Where(selector => selector.StartsWith(".toolbar-demo-page ::deep .tb-modes ", StringComparison.Ordinal)
                    || selector.StartsWith(".toolbar-demo-page ::deep .tb-orient-controls ", StringComparison.Ordinal))
                .ToArray();

            Assert.Contains(".toolbar-demo-page ::deep .tb-modes .e-btn-group input[type=\"radio\"]:checked:not(:disabled) + label.tb-mode.e-btn", toolbarSelectionSelectors);
            Assert.Contains(".toolbar-demo-page ::deep .tb-orient-controls .e-btn-group input[type=\"radio\"]:checked:not(:disabled) + label.tb-place.e-btn", toolbarSelectionSelectors);
            Assert.All(toolbarSelectionSelectors, selector =>
                Assert.DoesNotContain("e-active", selector, StringComparison.Ordinal));

            string[] hoveredSelectionSelectors = rules
                .Cast<Match>()
                .Where(rule => rule.Groups["declarations"].Value.Contains(
                    "background: var(--color-sf-primary) !important",
                    StringComparison.Ordinal))
                .SelectMany(rule => rule.Groups["selectors"].Value.Split(','))
                .Select(selector => selector.Trim())
                .ToArray();

            Assert.Contains(".toolbar-demo-page ::deep .tb-modes .e-btn-group input[type=\"radio\"]:checked:not(:disabled) + label.tb-mode.e-btn:hover", hoveredSelectionSelectors);
            Assert.Contains(".toolbar-demo-page ::deep .tb-orient-controls .e-btn-group input[type=\"radio\"]:checked:not(:disabled) + label.tb-place.e-btn:hover", hoveredSelectionSelectors);
        }

        private static string SampleStylesheet()
        {
            return Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory,
                "..", "..", "..", "..", "..",
                "samples", "Blazor.Toolkit.Samples.Client", "Pages", "Components",
                "Navigations", "Toolbar.razor.css"));
        }
    }
}
