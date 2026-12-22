using System.Text.RegularExpressions;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListRtlExpanderStylesTests : BunitTestContext
    {
        [Fact]
        public void ExpanderMarkers_RtlOverridesOnlyCollapsedState()
        {
            string stylesheet = File.ReadAllText(Path.Combine(
                FindRepositoryRoot(), "src", "Components", "Lists", "SfList.razor.css"));

            CssRule ltrCollapsedRule = FindRule(stylesheet, ".e-list-expand::before");
            Assert.Equal(
                new[] { ".e-list-expand::before", "::deep .e-list-expand::before" },
                ltrCollapsedRule.Selectors);
            Assert.Equal("▸", ltrCollapsedRule.Content);

            CssRule rtlCollapsedRule = FindRule(stylesheet,
                "[dir=\"rtl\"] .e-list-expand[aria-expanded=\"false\"]::before");
            Assert.Equal(
                new[]
                {
                    "[dir=\"rtl\"] .e-list-expand[aria-expanded=\"false\"]::before",
                    "[dir=\"rtl\"] ::deep .e-list-expand[aria-expanded=\"false\"]::before"
                },
                rtlCollapsedRule.Selectors);
            Assert.Equal("◂", rtlCollapsedRule.Content);

            CssRule expandedRule = FindRule(stylesheet,
                ".e-list-expand[aria-expanded=\"true\"]::before");
            Assert.Equal(
                new[]
                {
                    ".e-list-expand[aria-expanded=\"true\"]::before",
                    "::deep .e-list-expand[aria-expanded=\"true\"]::before"
                },
                expandedRule.Selectors);
            Assert.Equal("▾", expandedRule.Content);
        }

        private static CssRule FindRule(string stylesheet, string selector)
        {
            foreach (Match match in Regex.Matches(stylesheet,
                         @"(?s)(?<selectors>[^{}]+)\{(?<declarations>[^{}]*)\}"))
            {
                string[] selectors = match.Groups["selectors"].Value
                    .Split(',')
                    .Select(value => value.Trim())
                    .ToArray();

                if (!selectors.Contains(selector, StringComparer.Ordinal))
                {
                    continue;
                }

                Match content = Regex.Match(
                    match.Groups["declarations"].Value,
                    @"\bcontent\s*:\s*""(?<value>[^""]*)""\s*;");
                Assert.True(content.Success, $"The CSS rule for {selector} must declare a quoted content marker.");
                return new CssRule(selectors, content.Groups["value"].Value);
            }

            throw new Xunit.Sdk.XunitException($"Could not find a CSS rule for selector {selector}.");
        }

        private static string FindRepositoryRoot()
        {
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (directory is not null &&
                   !File.Exists(Path.Combine(directory.FullName, "src", "Syncfusion.Blazor.Toolkit.csproj")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName
                ?? throw new DirectoryNotFoundException("Could not locate the repository root.");
        }

        private sealed record CssRule(string[] Selectors, string Content);
    }
}
