using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.JSInterop;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Tab
{
    /// <summary>Static audits of the Tab sources: CSS isolation and interop surface.</summary>
    public partial class TabBuildAuditTests
    {
        private static string TabFolder => Path.Combine(TabRenderingTests.FindRepositoryRoot(), "src", "Components", "Navigations", "Tabs");

        [GeneratedRegex(@"(?m)^\s*([^@{}\s/*][^{}]*)\{")]
        private static partial Regex RulePattern();

        [GeneratedRegex(@"::deep\s+\.([\w-]+)")]
        private static partial Regex DeepTargetPattern();

        // Child components SfTab hands classes to: SfButton controls and the SfPopup that hosts the "More tabs" menu.
        [GeneratedRegex(@"(?s)<SfButton\b(.*?)</SfButton>|<SfPopup\b([^>]*)>")]
        private static partial Regex ButtonPattern();

        [GeneratedRegex(@"(?s)/\*.*?\*/")]
        private static partial Regex CommentPattern();

        [GeneratedRegex(@"e-tab-[\w-]+")]
        private static partial Regex TabClassPattern();

        [Fact(DisplayName = "B-TBS-008 every Tab .razor has an isolated .razor.css, rules use e-tab classes, no Tab rule is global and ::deep only targets content rendered by child SfButtons")]
        public void CssIsolation()
        {
            string[] razors = Directory.GetFiles(TabFolder, "*.razor");
            Assert.NotEmpty(razors);
            Assert.All(razors, razor => Assert.True(File.Exists(razor + ".css"), "missing isolated stylesheet for " + Path.GetFileName(razor)));

            // Classes SfTab hands to child SfButtons (CssClass) or renders inside them.
            string markup = File.ReadAllText(Path.Combine(TabFolder, "SfTab.razor"));
            HashSet<string> projected = [.. ButtonPattern().Matches(markup)
                .SelectMany(button => TabClassPattern().Matches(button.Groups[1].Value + button.Groups[2].Value).Select(m => m.Value))];
            Assert.Contains("e-tab-control", projected);

            foreach (string css in Directory.GetFiles(TabFolder, "*.razor.css"))
            {
                string text = CommentPattern().Replace(File.ReadAllText(css), string.Empty);
                Assert.All(DeepTargetPattern().Matches(text), deep => Assert.Contains(deep.Groups[1].Value, projected));
                foreach (Match rule in RulePattern().Matches(text))
                {
                    string selector = rule.Groups[1].Value.Trim();
                    if (selector.StartsWith("from", StringComparison.Ordinal) || selector.StartsWith("to", StringComparison.Ordinal) || selector.EndsWith('%'))
                    {
                        continue;
                    }
                    Assert.All(selector.Split(','), part => Assert.Contains(".e-tab", part, StringComparison.Ordinal));
                }
            }

            string wwwroot = Path.Combine(TabRenderingTests.FindRepositoryRoot(), "src", "wwwroot");
            IEnumerable<string> globals = Directory.GetFiles(wwwroot, "*.css", SearchOption.AllDirectories);
            Assert.All(globals, global => Assert.DoesNotContain(".e-tab-", File.ReadAllText(global), StringComparison.Ordinal));
        }

        [Fact(DisplayName = "AC-TBS-071 AC-TBS-072 D11 D12 Fluent light is the default (no prefers-color-scheme switch), dark comes only from e-dark-mode, and the ripple is off under reduced motion")]
        public void ThemeDefaultsAndRipple()
        {
            string css = CommentPattern().Replace(File.ReadAllText(Path.Combine(TabFolder, "SfTab.razor.css")), string.Empty);
            Assert.DoesNotContain("prefers-color-scheme", css, StringComparison.Ordinal);
            Assert.Contains(".e-tab.e-dark-mode,", css, StringComparison.Ordinal);
            Assert.Contains(".e-dark-mode .e-tab {", css, StringComparison.Ordinal);
            Assert.Contains("var(--color-sf-content-bg-color, #fafafa)", css, StringComparison.Ordinal);
            Assert.Contains("var(--color-sf-primary, #0f6cbd)", css, StringComparison.Ordinal);
            Assert.Matches(@"(?s)@media \(prefers-reduced-motion: reduce\) \{.*?\.e-tab-ripple \{\s*display: none;", css);

            string script = File.ReadAllText(Path.Combine(TabRenderingTests.FindRepositoryRoot(), "src", "wwwroot", "scripts", "tab.js"));
            Assert.Contains("prefers-reduced-motion: reduce", script, StringComparison.Ordinal);
            Assert.Contains("header.removeEventListener('pointerdown', state.onHeaderPointerDown)", script.Replace("state.header", "header", StringComparison.Ordinal), StringComparison.Ordinal);
        }

        [Fact(DisplayName = "V-TBS-002 the theme offers no compact density, so Tab has no density API or density stylesheet variant")]
        public void NoCompactDensity()
        {
            // V-TBS-002 applies only "if offered by theme"; this guards the not-applicable result.
            Assert.DoesNotContain(typeof(SfTab<>).GetProperties(), property => property.Name.Contains("Density", StringComparison.Ordinal));
            foreach (string css in Directory.GetFiles(TabFolder, "*.css"))
            {
                string text = CommentPattern().Replace(File.ReadAllText(css), string.Empty);
                Assert.DoesNotMatch("(?i)compact|density|e-bigger|e-small", text);
            }
        }

        [Fact(DisplayName = "B-TBS-009 no public [JSInvokable] surface, no eval or new Function in tab.js, and the script is only loaded after render")]
        public void InteropSurface()
        {
            Assembly assembly = typeof(SfTab<>).Assembly;
            Type[] tabTypes = [.. assembly.GetTypes().Where(t => t.Namespace == "Syncfusion.Blazor.Toolkit" && (t.Name.StartsWith("SfTab", StringComparison.Ordinal) || t.Name.StartsWith("Tab", StringComparison.Ordinal) || t.DeclaringType?.Name.StartsWith("SfTab", StringComparison.Ordinal) == true))];
            Assert.NotEmpty(tabTypes);
            foreach (Type type in tabTypes)
            {
                bool invokable = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Any(m => m.GetCustomAttribute<JSInvokableAttribute>() is not null);
                if (invokable)
                {
                    // Invokable methods may live only on a non-public callback type.
                    Assert.False(type.IsVisible, type.FullName + " exposes [JSInvokable] publicly");
                }
            }

            string script = File.ReadAllText(Path.Combine(TabRenderingTests.FindRepositoryRoot(), "src", "wwwroot", "scripts", "tab.js"));
            Assert.DoesNotContain("eval(", script, StringComparison.Ordinal);
            Assert.DoesNotContain("new Function", script, StringComparison.Ordinal);
            Assert.DoesNotContain("innerHTML", script, StringComparison.Ordinal);

            // The after-render hook lives in the LifeCycle partial since the source split.
            string interop = File.ReadAllText(Path.Combine(TabFolder, "SfTab.razor.LifeCycle.cs"));
            int import = interop.IndexOf("\"import\"", StringComparison.Ordinal);
            int hook = interop.IndexOf("OnAfterScriptRenderedAsync", StringComparison.Ordinal);
            Assert.True(hook >= 0 && import > hook, "the module must be imported only from the after-render hook");
        }
    }
}
