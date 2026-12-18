using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListVirtualizationTests : BunitTestContext
    {
        private const string Item = "[data-testid='list-item']";

        [Fact]
        public void UF9_GroupedVirtualization_RendersEveryItem()
        {
            var items = Enumerable.Range(0, 40).Select(index => new Row("Item " + index, index % 2 == 0 ? "A" : "B")).ToArray();
            var cut = RenderComponent<SfList<Row>>(parameters => parameters
                .Add(list => list.EnableVirtualization, true)
                .Add(list => list.DataSource, items)
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.GroupSelector, item => item.Group));
            Assert.Equal(40, cut.FindAll(Item).Count);
            Assert.DoesNotContain("virtualize", cut.Markup, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void U093_VirtualizationFlag_Locks()
        {
            var items = Enumerable.Range(0, 30).Select(index => "Item " + index).ToArray();
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.EnableVirtualization, false)
                .Add(list => list.DataSource, items));
            int before = cut.FindAll(Item).Count;
            cut.SetParametersAndRender(parameters => parameters.Add(list => list.EnableVirtualization, true));
            Assert.Equal(before, cut.FindAll(Item).Count);
        }

        [Fact]
        public void U099_VirtualizedDomSmallerThanCount()
        {
            var items = Enumerable.Range(0, 200).Select(index => "Item " + index).ToArray();
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.EnableVirtualization, true)
                .Add(list => list.DataSource, items)
                .Add(list => list.Height, "200px"));
            Assert.Contains("translateY", cut.Markup, StringComparison.Ordinal);
        }

        [Fact]
        public void T041_VirtualizedListRowsExposePositionAndSetSize()
        {
            var items = Enumerable.Range(0, 200).Select(index => "Item " + index).ToArray();
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.EnableVirtualization, true)
                .Add(list => list.DataSource, items)
                .Add(list => list.Height, "200px"));

            var rows = cut.FindAll(Item);
            Assert.NotEmpty(rows);
            Assert.All(rows, row =>
            {
                Assert.NotNull(row.GetAttribute("aria-posinset"));
                Assert.Equal("200", row.GetAttribute("aria-setsize"));
            });
        }

        [Fact]
        public void T041_VirtualizedGridRowsExposeRowIndexAndCountOnly()
        {
            var items = Enumerable.Range(0, 200).Select(index => "Item " + index).ToArray();
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.EnableVirtualization, true)
                .Add(list => list.DataSource, items)
                .Add(list => list.Height, "200px")
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.CheckMode, ListCheckMode.Multiple));

            var rows = cut.FindAll(Item);
            Assert.NotEmpty(rows);
            Assert.Equal("200", cut.Find("[data-testid='list-root']").GetAttribute("aria-rowcount"));
            Assert.All(rows, row =>
            {
                Assert.NotNull(row.GetAttribute("aria-rowindex"));
                Assert.Null(row.GetAttribute("aria-posinset"));
                Assert.Null(row.GetAttribute("aria-setsize"));
            });
        }

        [Fact]
        public void T041_NonVirtualizedRowsRemainWithoutVirtualizationMetadata()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.DataSource, new[] { "A", "B", "C" }));

            Assert.All(cut.FindAll(Item), row =>
            {
                Assert.Null(row.GetAttribute("aria-posinset"));
                Assert.Null(row.GetAttribute("aria-setsize"));
                Assert.Null(row.GetAttribute("aria-rowindex"));
            });
        }

        [Fact]
        public async Task T041_FilteredVirtualizedRowsUseFilteredSetPositions()
        {
            var items = Enumerable.Range(0, 100)
                .Select(index => index < 50 ? "Keep " + index : "Drop " + index)
                .ToArray();
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.EnableVirtualization, true)
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.DataSource, items)
                .Add(list => list.Height, "200px")
                .Add(list => list.SortOrder, ListSortOrder.Descending));

            await cut.InvokeAsync(() => cut.Find("[data-testid='list-filter']").Input("Keep"));

            var rows = cut.FindAll(Item);
            Assert.NotEmpty(rows);
            Assert.All(rows, row =>
            {
                Assert.NotNull(row.GetAttribute("aria-posinset"));
                Assert.Equal("50", row.GetAttribute("aria-setsize"));
            });
        }

        [Fact]
        public void U100_OffScreenSelectionRetained()
        {
            var items = Enumerable.Range(0, 80).Select(index => "Item " + index).ToArray();
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.EnableVirtualization, true)
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.SelectedValue, "Item 70")
                .Add(list => list.DataSource, items)
                .Add(list => list.Height, "80px"));
            cut.SetParametersAndRender(parameters => parameters.Add(list => list.DataSource, items.ToArray()));
            Assert.Equal("Item 70", cut.Instance.SelectedValue);
        }

        [Fact]
        public async Task U102_ScrollIntoView_NullThrows()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.DataSource, new[] { "A" }));
            await Assert.ThrowsAsync<ArgumentNullException>(async () => await cut.Instance.ScrollIntoViewAsync(null!));
        }

        [Fact]
        public async Task U090_DisposeTwice_DoesNotThrow()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.DataSource, new[] { "A" }));
            await cut.Instance.DisposeAsync();
            await cut.Instance.DisposeAsync();
        }













        public sealed record Row(string Name, string Group);
    }
}
