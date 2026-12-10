using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    [Collection("SfList persistence environment")]
    public class SfListOptInTests : BunitTestContext
    {
        private const string Item = "[data-testid='list-item']";
        private const string Root = "[data-testid='list-root']";

        [Fact]
        public void FilteringAndDragEnabledInitially_RendersDataSourceItems()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "Alpha", "Beta" }));

            Assert.NotNull(cut.Find("[data-testid='list-filter']"));
            Assert.Equal(new[] { "Alpha", "Beta" }, cut.FindAll("[data-testid='list-item-text']")
                .Select(item => item.TextContent).ToArray());
        }

        [Fact]
        public async Task Filtering_CanceledQueries_PreservePreviouslyDisplayedWindow()
        {
            Func<ListFilteringEventArgs<string>, Task> filtering = args =>
            {
                if (args.Query == "a")
                {
                    args.Result = new[] { "Beta" };
                }
                else
                {
                    args.Cancel = true;
                }

                return Task.CompletedTask;
            };
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.DataSource, new[] { "Alpha", "Beta", "Gamma" })
                .Add(list => list.Filtering, EventCallback.Factory.Create<ListFilteringEventArgs<string>>(this, filtering)));

            await cut.InvokeAsync(() => cut.Find("[data-testid='list-filter']").Input("x"));
            cut.WaitForAssertion(() => Assert.Equal(new[] { "Alpha", "Beta", "Gamma" },
                cut.FindAll("[data-testid='list-item-text']").Select(item => item.TextContent).ToArray()));

            await cut.InvokeAsync(() => cut.Find("[data-testid='list-filter']").Input("a"));
            cut.WaitForAssertion(() => Assert.Equal(new[] { "Beta" },
                cut.FindAll("[data-testid='list-item-text']").Select(item => item.TextContent).ToArray()));

            await cut.InvokeAsync(() => cut.Find("[data-testid='list-filter']").Input("g"));
            cut.WaitForAssertion(() => Assert.Equal(new[] { "Beta" },
                cut.FindAll("[data-testid='list-item-text']").Select(item => item.TextContent).ToArray()));
        }

        [Fact]
        public async Task Filtering_CanceledQuery_RemainsCanceledWhenSortChanges()
        {
            string[] source = ["Gamma", "Alpha", "Beta"];
            Func<ListFilteringEventArgs<string>, Task> filtering = args =>
            {
                args.Cancel = true;
                return Task.CompletedTask;
            };
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.DataSource, source)
                .Add(list => list.Filtering, EventCallback.Factory.Create<ListFilteringEventArgs<string>>(this, filtering)));

            await cut.InvokeAsync(() => cut.Find("[data-testid='list-filter']").Input("ga"));
            cut.WaitForAssertion(() => Assert.Equal(source, cut.FindAll("[data-testid='list-item-text']")
                .Select(item => item.TextContent).ToArray()));

            cut.SetParametersAndRender(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.DataSource, source)
                .Add(list => list.Filtering, EventCallback.Factory.Create<ListFilteringEventArgs<string>>(this, filtering))
                .Add(list => list.SortOrder, ListSortOrder.Ascending));

            Assert.Equal(new[] { "Alpha", "Beta", "Gamma" }, cut.FindAll("[data-testid='list-item-text']")
                .Select(item => item.TextContent).ToArray());
        }

        [Fact]
        public async Task Filtering_NoncanceledQueryWithoutResult_UsesBuiltInFiltering()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.DataSource, new[] { "Alpha", "Beta", "Gamma" })
                .Add(list => list.Filtering, EventCallback.Factory.Create<ListFilteringEventArgs<string>>(this, _ => Task.CompletedTask)));

            await cut.InvokeAsync(() => cut.Find("[data-testid='list-filter']").Input("be"));

            cut.WaitForAssertion(() => Assert.Equal(new[] { "Beta" },
                cut.FindAll("[data-testid='list-item-text']").Select(item => item.TextContent).ToArray()));
        }

        [Fact]
        public async Task Filtering_NestedChildItemsField_ShowsDeepMatchesAndRestoresExpansion()
        {
            await AssertNestedFilteringAsync(useSelector: false);
        }

        [Fact]
        public async Task Filtering_NestedChildItemsSelector_ShowsDeepMatchesAndRestoresExpansion()
        {
            await AssertNestedFilteringAsync(useSelector: true);
        }

        private async Task AssertNestedFilteringAsync(bool useSelector)
        {
            FilterNode[] source =
            [
                new("World",
                [
                    new("Asia",
                    [
                        new("South Asia", [new("India", null), new("Nepal", null)]),
                        new("East Asia", [new("Japan", null)])
                    ]),
                    new("Africa", [new("Kenya", null)])
                ]),
                new("Europe", [new("France", null), new("Germany", null)])
            ];
            var cut = RenderComponent<SfList<FilterNode>>(parameters =>
            {
                parameters.Add(list => list.AllowFiltering, true)
                    .Add(list => list.DataSource, source)
                    .Add(list => list.TextSelector, item => item.Name);
                if (useSelector)
                {
                    parameters.Add(list => list.ChildItemsSelector, item => item.Children);
                }
                else
                {
                    parameters.Add(list => list.ChildItemsField, nameof(FilterNode.Children));
                }
            });

            ListNode(cut, "Europe").QuerySelector("[data-testid='list-expand']")!.Click();
            await cut.InvokeAsync(() => cut.Find("[data-testid='list-filter']").Input("India"));

            cut.WaitForAssertion(() => Assert.Equal(
                new[] { "World", "Asia", "South Asia", "India" },
                cut.FindAll(Item).Select(row => row.TextContent.Trim()).ToArray()));
            Assert.DoesNotContain("Japan", cut.Markup);
            Assert.DoesNotContain("Kenya", cut.Markup);
            Assert.DoesNotContain("Europe", cut.Markup);
            Assert.DoesNotContain("Nepal", cut.Markup);

            await cut.InvokeAsync(() => cut.Find("[data-testid='list-filter']").Input(string.Empty));

            cut.WaitForAssertion(() =>
            {
                string[] visible = cut.FindAll(Item).Select(row => row.TextContent.Trim()).ToArray();
                Assert.Contains("Europe", visible);
                Assert.Contains("France", visible);
                Assert.Contains("Germany", visible);
                Assert.DoesNotContain("Asia", visible);
            });
        }

        private static AngleSharp.Dom.IElement ListNode(IRenderedComponent<SfList<FilterNode>> cut, string text)
        {
            return cut.FindAll(Item).Single(row => row.TextContent.Trim() == text);
        }

        [Fact]
        public async Task UF1_LatestUserQueryWins_BothOrders()
        {
            var gate = new TaskCompletionSource<ListFilteringEventArgs<string>>();
            int calls = 0;
            Func<ListFilteringEventArgs<string>, Task> filtering = args =>
            {
                calls++;
                if (calls == 1)
                {
                    return gate.Task.ContinueWith(_ =>
                    {
                        args.Result = new[] { "Alpha" };
                    });
                }

                args.Result = new[] { "Beta", "Missing" };
                return Task.CompletedTask;
            };
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.DataSource, new[] { "Alpha", "Beta", "Gamma" })
                .Add(list => list.Filtering, EventCallback.Factory.Create<ListFilteringEventArgs<string>>(this, filtering)));
            await cut.InvokeAsync(() => cut.Find("[data-testid='list-filter']").Input("a"));
            await cut.InvokeAsync(() => cut.Find("[data-testid='list-filter']").Input("b"));
            gate.SetResult(new ListFilteringEventArgs<string>());
            cut.WaitForAssertion(() => Assert.Equal("Beta", cut.Find("[data-testid='list-item-text']").TextContent));
            Assert.DoesNotContain("Missing", cut.Markup);
            int after = calls;
            await cut.InvokeAsync(() => cut.Find("[data-testid='list-filter']").Input("b"));
            Assert.Equal(after, calls);
        }

        [Fact]
        public async Task UF1_ParameterQuery_LatestWinsWhenEarlierCompletesLast()
        {
            var first = new TaskCompletionSource();
            int calls = 0;
            Func<ListFilteringEventArgs<string>, Task> filtering = args =>
            {
                calls++;
                if (calls == 1)
                {
                    return first.Task.ContinueWith(_ => { args.Result = new[] { "Alpha" }; });
                }

                args.Result = new[] { "Beta" };
                return Task.CompletedTask;
            };
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.DataSource, new[] { "Alpha", "Beta" })
                .Add(list => list.Filtering, EventCallback.Factory.Create<ListFilteringEventArgs<string>>(this, filtering)));
            cut.SetParametersAndRender(parameters => parameters.Add(list => list.Query, "a"));
            cut.SetParametersAndRender(parameters => parameters.Add(list => list.Query, "b"));
            first.SetResult();
            cut.WaitForAssertion(() => Assert.Equal("Beta", cut.Find("[data-testid='list-item-text']").TextContent));
        }

        [Fact]
        public async Task Filtering_SourceReplacementRerunsCustomFilterAndDropsStaleResult()
        {
            var staleFilter = new TaskCompletionSource();
            int calls = 0;
            Func<ListFilteringEventArgs<string>, Task> filtering = args =>
            {
                calls++;
                if (calls == 1)
                {
                    return staleFilter.Task.ContinueWith(_ => args.Result = new[] { "Alpha" });
                }

                args.Result = new[] { "Beta" };
                return Task.CompletedTask;
            };
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.Query, "a")
                .Add(list => list.DataSource, new List<string> { "Alpha" })
                .Add(list => list.Filtering, EventCallback.Factory.Create<ListFilteringEventArgs<string>>(this, filtering)));

            cut.SetParametersAndRender(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.Query, "a")
                .Add(list => list.DataSource, new List<string> { "Beta" }));

            cut.WaitForAssertion(() => Assert.Equal("Beta", cut.Find("[data-testid='list-item-text']").TextContent));
            Assert.Equal(2, calls);
            staleFilter.SetResult();
            cut.WaitForAssertion(() => Assert.Equal("Beta", cut.Find("[data-testid='list-item-text']").TextContent));

            cut.SetParametersAndRender(parameters => parameters.Add(list => list.SortOrder, ListSortOrder.Ascending));

            Assert.Equal(2, calls);
        }

        [Fact]
        public void UF2_FilterOff_DoesNotHide()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, false)
                .Add(list => list.Query, "Alpha")
                .Add(list => list.DataSource, new[] { "Alpha", "Beta" }));
            Assert.Empty(cut.FindAll("[data-testid='list-filter']"));
            Assert.Equal(2, cut.FindAll(Item).Count);
        }

        [Fact]
        public void UF8_StaticRender_DoesNotReadStorage()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.Id, "persist")
                .Add(list => list.EnablePersistence, true)
                .Add(list => list.DataSource, new[] { "A", "B" }));
            Assert.Empty(StorageCalls());
        }

        [Fact]
        public void UF8_RestoreOrder_ReadThenRestoreThenSilentSync()
        {
            Environment.SetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE", "1");
            try
            {
                RestoreThenSilentSync();
            }
            finally
            {
                Environment.SetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE", null);
            }
        }

        private void RestoreThenSilentSync()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/base.js");
            module.Setup<string?>("getLocalStorageItem", _ => true).SetResult("{\"selected\":[\"B\"],\"checked\":[],\"expanded\":[],\"focused\":\"B\"}");
            int changed = 0;
            var incoming = new CountingEnumerable<string>(new[] { "A" });
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.Id, "persist")
                .Add(list => list.EnablePersistence, true)
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.SelectedValue, "A")
                .Add(list => list.SelectionChanged, _ => changed++));
            Assert.NotEmpty(StorageCalls());
            Assert.Equal(0, changed);
            cut.SetParametersAndRender(parameters => parameters.Add(list => list.SelectedValues, incoming));
            Assert.Equal(0, incoming.EnumerationCount);
        }

        [Fact]
        public void U202_CustomFilter_DropsUnknown()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.Query, "a")
                .Add(list => list.DataSource, new[] { "Alpha" })
                .Add(list => list.Filtering, EventCallback.Factory.Create<ListFilteringEventArgs<string>>(this, (ListFilteringEventArgs<string> args) =>
                {
                    args.Result = new[] { "Alpha", "Other" };
                    return Task.CompletedTask;
                })));
            Assert.Equal(1, cut.FindAll(Item).Count);
            Assert.DoesNotContain("Other", cut.Markup);
        }

        [Fact]
        public void U203_SortNone_PreservesOrder()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SortOrder, ListSortOrder.None)
                .Add(list => list.DataSource, new[] { "b", "a" }));
            Assert.Equal(new[] { "b", "a" }, cut.FindAll("[data-testid='list-item-text']").Select(node => node.TextContent).ToArray());
        }

        [Fact]
        public void U204_Ascending_StableWithinGroup()
        {
            var cut = RenderComponent<SfList<Row>>(parameters => parameters
                .Add(list => list.SortOrder, ListSortOrder.Ascending)
                .Add(list => list.DataSource, new[] { new Row("b", "G"), new Row("a", "G"), new Row("c", "H") })
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.GroupSelector, item => item.Group)
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.CheckedValues, new[] { new Row("b", "G") })
                .Add(list => list.Comparer, EqualityComparer<Row>.Default));
            Assert.Equal("a", cut.FindAll("[data-testid='list-item-text']")[0].TextContent);
        }

        [Fact]
        public void U210_DragOff_IgnoresAltArrow()
        {
            string[] source = ["A", "B"];
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, false)
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, source));
            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown", AltKey = true });
            Assert.Equal("A", cut.FindAll("[data-testid='list-item-text']")[0].TextContent);
            Assert.Equal(new[] { "A", "B" }, source);
        }

        [Fact]
        public void U212_DropOnDisabled_DoesNotRaiseDropped()
        {
            int dropped = 0;
            var cut = RenderComponent<SfList<Probe>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { new Probe("A", false), new Probe("B", true) })
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.DisabledSelector, item => item.Disabled)
                .Add(list => list.Dropped, _ => dropped++));
            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown", AltKey = true });
            Assert.Equal(0, dropped);
        }

        [Fact]
        public void U214_MissingId_SkipsStorage()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.EnablePersistence, true)
                .Add(list => list.DataSource, new[] { "A" }));
            Assert.Empty(StorageCalls());
        }

        private IEnumerable<string> StorageCalls()
        {
            return JSInterop.Invocations
                .Select(call => call.Identifier)
                .Where(identifier => identifier.Contains("Storage", StringComparison.OrdinalIgnoreCase)
                    || identifier.Contains("localStorage", StringComparison.OrdinalIgnoreCase));
        }

        public sealed record Row(string Name, string Group);

        public sealed record Probe(string Name, bool Disabled);

        private sealed record FilterNode(string Name, FilterNode[]? Children);
    }
}
