using Bunit;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListIntegrationTests : BunitTestContext
    {
        private const string Item = "[data-testid='list-item']";

        [Fact]
        public void I001_TwoLists_IndependentSelection()
        {
            var first = Render<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A", "B" }));
            var second = Render<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A", "B" }));
            first.FindAll(Item)[0].Click();
            Assert.NotEqual("true", second.FindAll(Item)[0].GetAttribute("aria-selected"));
        }

        [Fact]
        public void I002_DataSourceSwap_DoesNotThrow()
        {
            var cut = Render<SfList<string>>(parameters => parameters.Add(list => list.DataSource, new[] { "A" }));
            cut.Render(parameters => parameters.Add(list => list.DataSource, new[] { "B", "C" }));
            Assert.Equal(2, cut.FindAll(Item).Count);
        }

        [Fact]
        public void I003_NullDataNull_FollowsTemplates()
        {
            var cut = Render<SfList<string>>();
            Assert.NotNull(cut.Find("[data-testid='list-empty']"));
            cut.Render(parameters => parameters.Add(list => list.DataSource, new[] { "A" }));
            Assert.Empty(cut.FindAll("[data-testid='list-empty']"));
            cut.Render(parameters => parameters.Add(list => list.DataSource, (IEnumerable<string>?)null));
            Assert.NotNull(cut.Find("[data-testid='list-empty']"));
        }

        [Fact]
        public void I004_LoadingToggle_Safe()
        {
            var cut = Render<SfList<string>>(parameters => parameters.Add(list => list.DataSource, new[] { "A" }));
            cut.Render(parameters => parameters.Add(list => list.IsLoading, true));
            Assert.NotNull(cut.Find("[data-testid='list-loading']"));
            cut.Render(parameters => parameters.Add(list => list.IsLoading, false));
            Assert.NotEmpty(cut.FindAll(Item));
        }

        [Fact]
        public void I005_ParentRerender_KeepsUncontrolledSelection()
        {
            var incoming = new CountingEnumerable<string>(new[] { "C" });
            var host = Render<UncontrolledRerenderHost>(parameters => parameters
                .Add(component => component.Incoming, incoming)
                .Add(component => component.Generation, 1));
            host.Find(Item).Click();
            host.Render(parameters => parameters.Add(component => component.Generation, 2));
            Assert.Contains("e-list-item-selected", host.Find(Item).ClassName);
        }

        [Fact]
        public void I006_NestedSelection_Isolated()
        {
            var cut = Render<SfList<Node>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { new Node("P", new[] { new Node("C", null) }) })
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.ChildItemsSelector, item => item.Children));
            cut.Find("[data-testid='list-expand']").Click();
            cut.FindAll(Item)[1].Click();
            Assert.NotEqual("true", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
            Assert.Equal("true", cut.FindAll(Item)[1].GetAttribute("aria-selected"));
        }

        [Fact]
        public void I007_GroupAndVirtualization_FullRender()
        {
            var items = Enumerable.Range(0, 12).Select(index => new Row("N" + index, "G")).ToArray();
            var cut = Render<SfList<Row>>(parameters => parameters
                .Add(list => list.EnableVirtualization, true)
                .Add(list => list.DataSource, items)
                .Add(list => list.GroupSelector, item => item.Group)
                .Add(list => list.TextSelector, item => item.Name));
            Assert.Equal(12, cut.FindAll(Item).Count);
        }

        [Fact]
        public void I011_DataSourceUpdate_AddsItemToExistingGroup()
        {
            List<Row> rows = [new("A", "Frequent"), new("B", "Recent")];
            var cut = Render<SfList<Row>>(parameters => parameters
                .Add(list => list.DataSource, rows)
                .Add(list => list.GroupSelector, item => item.Group)
                .Add(list => list.TextSelector, item => item.Name));

            rows.Add(new("C", "Frequent"));
            cut.Render(parameters => parameters
                .Add(list => list.DataSource, rows)
                .Add(list => list.GroupSelector, item => item.Group)
                .Add(list => list.TextSelector, item => item.Name));

            Assert.Equal(
                new[] { "Frequent", "Recent" },
                cut.FindAll("[data-testid='list-subheader']").Select(header => header.TextContent));
            Assert.Equal(
                new[] { "A", "C", "B" },
                cut.FindAll(Item).Select(item => item.QuerySelector("[data-testid='list-item-text']")!.TextContent));
        }

        [Fact]
        public void I012_FilteringWithEmptyQuery_RefreshesWhenDataSourceIsReplaced()
        {
            List<string> initial = ["Before"];
            List<string> replacement = ["After"];
            var cut = Render<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.Query, string.Empty)
                .Add(list => list.DataSource, initial));

            cut.Render(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.Query, string.Empty)
                .Add(list => list.DataSource, replacement));

            Assert.Equal(new[] { "After" },
                cut.FindAll("[data-testid='list-item-text']").Select(item => item.TextContent));
        }

        [Fact]
        public void I013_FilteringWithUnchangedQuery_RefreshesWhenDataSourceIsReplaced()
        {
            List<string> initial = ["Alpha"];
            List<string> replacement = ["Gamma"];
            var cut = Render<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.Query, "a")
                .Add(list => list.DataSource, initial));

            cut.Render(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.Query, "a")
                .Add(list => list.DataSource, replacement));

            Assert.Equal(new[] { "Gamma" },
                cut.FindAll("[data-testid='list-item-text']").Select(item => item.TextContent));
        }

        [Fact]
        public void I010_ErrorThenRecoverThenSelect()
        {
            var cut = Render<SfList<string>>(parameters => parameters
                .Add(list => list.HasError, true)
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A" }));
            Assert.NotNull(cut.Find("[data-testid='list-error']"));
            cut.Render(parameters => parameters.Add(list => list.HasError, false));
            cut.Find(Item).Click();
            Assert.Equal("true", cut.Find(Item).GetAttribute("aria-selected"));
        }

        public sealed record Node(string Name, IEnumerable<Node>? Children);

        public sealed record Row(string Name, string Group);
    }
}
