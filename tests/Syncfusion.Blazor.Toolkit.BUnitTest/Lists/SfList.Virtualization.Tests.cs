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
