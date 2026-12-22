using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    /// <summary>Covers public members named in API.md that earlier tests did not exercise.</summary>
    public class SfListMissingApiTests : BunitTestContext
    {
        private const string Item = "[data-testid='list-item']";

        [Fact]
        public void EmptyTemplate_ReplacesBuiltInEmptyState()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.EmptyTemplate, builder => builder.AddMarkupContent(0, "<span data-testid='custom-empty'>None</span>")));
            Assert.Equal("None", cut.Find("[data-testid='custom-empty']").TextContent);
            Assert.Empty(cut.FindAll(".e-list-item"));
        }

        [Fact]
        public void LoadingTemplate_ReplacesBuiltInLoading()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.IsLoading, true)
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.LoadingTemplate, builder => builder.AddMarkupContent(0, "<span data-testid='custom-loading'>Wait</span>")));
            Assert.Equal("Wait", cut.Find("[data-testid='custom-loading']").TextContent);
            Assert.Empty(cut.FindAll(Item));
        }

        [Fact]
        public void ErrorTemplate_WinsOverLoadingTemplate()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.IsLoading, true)
                .Add(list => list.HasError, true)
                .Add(list => list.LoadingTemplate, builder => builder.AddMarkupContent(0, "<span data-testid='custom-loading'>Wait</span>"))
                .Add(list => list.ErrorTemplate, builder => builder.AddMarkupContent(0, "<span data-testid='custom-error'>Failed</span>")));
            Assert.Equal("Failed", cut.Find("[data-testid='custom-error']").TextContent);
            Assert.Empty(cut.FindAll("[data-testid='custom-loading']"));
        }

        [Fact]
        public void QueryChanged_AndPlaceholder_FollowFilterInput()
        {
            string? bound = "seed";
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.DataSource, new[] { "Alpha", "Beta" })
                .Add(list => list.FilterBarPlaceholder, "Find")
                .Add(list => list.Query, bound)
                .Add(list => list.QueryChanged, value => bound = value));
            Assert.Equal("Find", cut.Find("[data-testid='list-filter']").GetAttribute("placeholder"));
            cut.Find("[data-testid='list-filter']").Input("Be");
            Assert.Equal("Be", bound);
            Assert.Equal("Beta", cut.Find("[data-testid='list-item-text']").TextContent);
        }

        [Fact]
        public void IgnoreCase_False_RequiresExactCase()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.IgnoreCase, false)
                .Add(list => list.Query, "al")
                .Add(list => list.DataSource, new[] { "Alpha", "al" }));
            Assert.Equal("al", cut.Find("[data-testid='list-item-text']").TextContent);
        }

        [Fact]
        public void IgnoreAccent_MatchesBaseLetters()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.IgnoreAccent, true)
                .Add(list => list.Query, "cafe")
                .Add(list => list.DataSource, new[] { "café", "tea" }));
            Assert.Equal("café", cut.Find("[data-testid='list-item-text']").TextContent);
        }

        [Fact]
        public void KeyComparer_TreatsDistinctKeyObjectsAsEqual()
        {
            var cut = RenderComponent<SfList<Probe>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { new Probe("A", false) })
                .Add(list => list.ItemKey, item => new KeyBox(item.Name))
                .Add(list => list.KeyComparer, new KeyBoxComparer())
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.SelectedValue, new Probe("A", false))
                .Add(list => list.SelectedValueChanged, _ => { }));
            Assert.Equal("true", cut.Find(Item).GetAttribute("aria-selected"));
        }















        [Fact]
        public void FocusAsync_SetsActiveItem_AndScrollIntoViewRejectsNull()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A", "B" }));
            cut.InvokeAsync(() => cut.Instance.FocusAsync().AsTask());
            cut.WaitForAssertion(() => Assert.Equal("0", cut.FindAll(Item)[0].GetAttribute("tabindex")));
            Assert.Throws<ArgumentNullException>(() => cut.Instance.ScrollIntoViewAsync(null!));
            cut.InvokeAsync(() => cut.Instance.ScrollIntoViewAsync("B").AsTask());
            cut.WaitForAssertion(() => Assert.Equal("0", cut.FindAll(Item)[1].GetAttribute("tabindex")));
        }

        private sealed record Probe(string Name, bool Disabled);

        private sealed class KeyBox(string value)
        {
            public string Value { get; } = value;
        }

        private sealed class KeyBoxComparer : System.Collections.IEqualityComparer
        {
            public new bool Equals(object? left, object? right)
            {
                return string.Equals((left as KeyBox)?.Value, (right as KeyBox)?.Value, StringComparison.Ordinal);
            }

            public int GetHashCode(object obj)
            {
                return (obj as KeyBox)?.Value.GetHashCode(StringComparison.Ordinal) ?? 0;
            }
        }
    }
}
