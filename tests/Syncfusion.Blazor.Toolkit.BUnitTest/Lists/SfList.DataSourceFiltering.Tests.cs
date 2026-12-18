using Bunit;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListDataSourceFilteringTests : BunitTestContext
    {
        private const string ItemText = "[data-testid='list-item-text']";

        [Fact]
        public void Filtering_EmptyQueryRefreshesWhenDataSourceIsReplaced()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.DataSource, new[] { "Old item" }));

            Assert.Equal(new[] { "Old item" }, cut.FindAll(ItemText).Select(item => item.TextContent));

            cut.SetParametersAndRender(parameters => parameters
                .Add(list => list.DataSource, new[] { "New item" }));

            Assert.Equal(new[] { "New item" }, cut.FindAll(ItemText).Select(item => item.TextContent));
        }

        [Fact]
        public void Filtering_UnchangedQueryRefreshesWhenDataSourceIsReplaced()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.Query, "Ap")
                .Add(list => list.DataSource, new[] { "Apple", "Banana" }));

            Assert.Equal(new[] { "Apple" }, cut.FindAll(ItemText).Select(item => item.TextContent));

            cut.SetParametersAndRender(parameters => parameters
                .Add(list => list.DataSource, new[] { "Apricot", "Banana" }));

            Assert.Equal(new[] { "Apricot" }, cut.FindAll(ItemText).Select(item => item.TextContent));
        }

        [Fact]
        public void Filtering_CustomFilterRerunsWhenDataSourceIsReplaced()
        {
            string[] source = ["Apple", "Banana"];
            int filterCount = 0;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.Query, "Ap")
                .Add(list => list.DataSource, source)
                .Add(list => list.Filtering, args =>
                {
                    filterCount++;
                    args.Result = source.Where(item => item.StartsWith(args.Query!, StringComparison.Ordinal));
                }));

            cut.WaitForAssertion(() =>
                Assert.Equal(new[] { "Apple" }, cut.FindAll(ItemText).Select(item => item.TextContent)));
            Assert.Equal(1, filterCount);

            source = ["Apricot", "Banana"];
            cut.SetParametersAndRender(parameters => parameters
                .Add(list => list.DataSource, source));

            cut.WaitForAssertion(() =>
                Assert.Equal(new[] { "Apricot" }, cut.FindAll(ItemText).Select(item => item.TextContent)));
            Assert.Equal(2, filterCount);
        }
    }
}
