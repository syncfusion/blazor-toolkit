using Bunit;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListDenseIndentationTests : BunitTestContext
    {
        [Fact]
        public void DenseNestedRows_PreserveIndentationPadding()
        {
            var cut = RenderComponent<SfList<NestedListItem>>(parameters => parameters
                .Add(list => list.Density, ListDensity.Dense)
                .Add(list => list.DataSource, new[]
                {
                    new NestedListItem
                    {
                        Text = "Parent",
                        Children = [new NestedListItem { Text = "Child" }]
                    }
                })
                .Add(list => list.TextField, nameof(NestedListItem.Text))
                .Add(list => list.ChildItemsField, nameof(NestedListItem.Children)));

            Assert.Contains("e-list-dense", cut.Find("[data-testid='list-root']").ClassName);
            cut.Find("[data-testid='list-expand']").Click();

            var child = cut.FindAll("[data-testid='list-item']")
                .Single(item => item.TextContent.Contains("Child", StringComparison.Ordinal));
            Assert.Equal("--e-list-indent-level:1", child.GetAttribute("style"));

            string stylesheet = File.ReadAllText(Path.Combine(
                FindRepositoryRoot(), "src", "Components", "Lists", "SfList.razor.css"));
            Assert.Contains(
                "padding-inline-start: calc(0.75rem + (var(--e-list-indent-level, 0) * 2.5rem))",
                stylesheet,
                StringComparison.Ordinal);
            Assert.Contains("--e-list-item-min-height: 32px;", stylesheet, StringComparison.Ordinal);
            Assert.Contains("--e-list-item-padding: 0.25rem 0.75rem;", stylesheet, StringComparison.Ordinal);

            int denseRowsStart = stylesheet.IndexOf(".e-list-dense .e-list-item,", StringComparison.Ordinal);
            bool resetsPadding = false;
            if (denseRowsStart >= 0)
            {
                int declarationsStart = stylesheet.IndexOf('{', denseRowsStart);
                int declarationsEnd = stylesheet.IndexOf('}', declarationsStart);
                string declarations = stylesheet.Substring(
                    declarationsStart + 1,
                    declarationsEnd - declarationsStart - 1);
                resetsPadding = declarations
                    .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
                    .Any(line => line.TrimStart().StartsWith("padding:", StringComparison.Ordinal));
            }

            Assert.False(resetsPadding, "Dense row styles must not reset nested inline-start indentation.");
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

        private sealed class NestedListItem
        {
            public string Text { get; set; } = string.Empty;

            public List<NestedListItem>? Children { get; set; }
        }
    }
}
