using Bunit;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListNestedReorderTests : BunitTestContext
    {
        const string ItemSelector = "[data-testid='list-item']";

        [Fact]
        public async Task Drag_ChildItemsField_KeylessReordersOnlySameParentAndPreservesRowState()
        {
            await AssertNestedSiblingReorderAsync(useSelector: false);
        }

        [Fact]
        public async Task Drag_ChildItemsSelector_KeylessReordersOnlySameParentAndPreservesRowState()
        {
            await AssertNestedSiblingReorderAsync(useSelector: true);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Expand_KeylessParents_ExpandsOnlyRequestedParent(bool useSelector)
        {
            TreeRow firstParent = Row("P", Row("A"));
            TreeRow secondParent = Row("Q", Row("B"));
            var cut = RenderList([firstParent, secondParent], useSelector, keyless: true);

            Expand(cut, "P");

            Assert.Equal(new[] { "P", "A", "Q" }, RenderedNames(cut));
            Assert.Equal(new[] { "A" }, firstParent.Children!.Select(item => item.Id));
            Assert.Equal(new[] { "B" }, secondParent.Children!.Select(item => item.Id));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Expand_KeylessRepeatedChildReference_PreservesBothRows(bool useSelector)
        {
            TreeRow repeated = Row("A");
            TreeRow parent = Row("P", repeated, repeated);
            var cut = RenderList([parent], useSelector, keyless: true);

            Expand(cut, "P");

            Assert.Equal(new[] { "P", "A", "A" }, RenderedNames(cut));
            Assert.Equal(2, cut.FindAll(ItemSelector).Count(item =>
                string.Equals(item.QuerySelector("[data-testid='list-item-text']")!.TextContent, "A", StringComparison.Ordinal)));
        }

        [Fact]
        public async Task Drag_CrossParentChild_DoesNotCommitOrReorderEitherSiblingCollection()
        {
            int onDropCount = 0;
            int droppedCount = 0;
            TreeRow firstParent = Row("P", Row("A"), Row("B"));
            TreeRow secondParent = Row("Q", Row("C"), Row("D"));
            TreeRow[] source = [firstParent, secondParent];
            var cut = RenderList(source, useSelector: true,
                onDrop: _ => onDropCount++,
                dropped: _ => droppedCount++);

            Expand(cut, "P");
            Expand(cut, "Q");
            await DragAsync(cut, "A", "D");

            Assert.Equal(new[] { "P", "A", "B", "Q", "C", "D" }, RenderedNames(cut));
            Assert.Equal(new[] { "A", "B" }, firstParent.Children!.Select(item => item.Id));
            Assert.Equal(new[] { "C", "D" }, secondParent.Children!.Select(item => item.Id));
            Assert.Equal(new[] { "P", "Q" }, source.Select(item => item.Id));
            Assert.Equal(0, onDropCount);
            Assert.Equal(0, droppedCount);
        }

        [Fact]
        public async Task Drag_ParentToChild_DoesNotCommitOrReorderSource()
        {
            int onDropCount = 0;
            int droppedCount = 0;
            TreeRow parent = Row("P", Row("A"));
            TreeRow[] source = [parent];
            var cut = RenderList(source, useSelector: true,
                onDrop: _ => onDropCount++,
                dropped: _ => droppedCount++);

            Expand(cut, "P");
            await DragAsync(cut, "P", "A");

            Assert.Equal(new[] { "P", "A" }, RenderedNames(cut));
            Assert.Equal(new[] { "A" }, parent.Children!.Select(item => item.Id));
            Assert.Equal(0, onDropCount);
            Assert.Equal(0, droppedCount);
        }

        [Fact]
        public async Task Drag_CrossGroupSiblings_DoesNotCommitOrReorderSource()
        {
            int onDropCount = 0;
            int droppedCount = 0;
            TreeRow first = Row("A", group: "Group A");
            TreeRow second = Row("B", group: "Group B");
            TreeRow parent = Row("P", first, second);
            var cut = RenderList([parent], useSelector: true,
                groupSelector: item => item.Group,
                onDrop: _ => onDropCount++,
                dropped: _ => droppedCount++);

            Expand(cut, "P");
            await DragAsync(cut, "A", "B");

            Assert.Equal(new[] { "P", "A", "B" }, RenderedNames(cut));
            Assert.Equal(new[] { "A", "B" }, parent.Children!.Select(item => item.Id));
            Assert.Equal(0, onDropCount);
            Assert.Equal(0, droppedCount);
        }

        [Fact]
        public async Task Drag_TopLevelCrossGroup_DoesNotCommitOrChangeRootOrder()
        {
            int onDropCount = 0;
            int droppedCount = 0;
            TreeRow[] source = [Row("A", group: "Group A"), Row("B", group: "Group B")];
            var cut = RenderList(source, useSelector: true,
                groupSelector: item => item.Group,
                onDrop: _ => onDropCount++,
                dropped: _ => droppedCount++);

            await DragAsync(cut, "A", "B");

            Assert.Equal(new[] { "A", "B" }, RenderedNames(cut));
            Assert.Equal(new[] { "A", "B" }, source.Select(item => item.Id));
            Assert.Equal(0, onDropCount);
            Assert.Equal(0, droppedCount);
        }

        [Fact]
        public async Task Drag_TopLevelSameGroup_PreservesOrderAndCallbackContract()
        {
            var callbacks = new List<string>();
            ListDropEventArgs<TreeRow>? proposedDrop = null;
            ListDroppedEventArgs<TreeRow>? committedDrop = null;
            string[]? renderedAtDrop = null;
            TreeRow[] source = [Row("A", group: "Same"), Row("B", group: "Same")];
            IRenderedComponent<SfList<TreeRow>>? cut = null;
            cut = RenderList(source, useSelector: true,
                groupSelector: item => item.Group,
                dragStart: _ => callbacks.Add("start"),
                onDrop: args =>
                {
                    callbacks.Add("drop");
                    proposedDrop = args;
                    renderedAtDrop = RenderedNames(cut!);
                },
                dropped: args =>
                {
                    callbacks.Add("dropped");
                    committedDrop = args;
                });

            await DragAsync(cut, "A", "B");

            Assert.Empty(callbacks);
            Assert.Null(proposedDrop);
            Assert.Null(committedDrop);
            Assert.Null(renderedAtDrop);
            Assert.Equal(new[] { "A", "B" }, RenderedNames(cut));
            Assert.Equal(new[] { "A", "B" }, source.Select(item => item.Id));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Drag_NestedConfiguredWithNullOrEmptyChildren_NeverStartsOrDrops(bool useSelector)
        {
            var events = new List<string>();
            TreeRow[] source = [Row("A"), Row("B")];
            source[1].Children = [];
            var cut = RenderList(source, useSelector,
                dragStart: _ => events.Add("start"),
                onDrop: _ => events.Add("drop"),
                dropped: _ => events.Add("dropped"));

            await FindItem(cut, "A").TriggerEventAsync("onpointerdown", new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 10 });
            await FindItem(cut, "A").TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 40, ClientY = 10 });

            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));
            Assert.Empty(cut.FindAll(".e-list-item-drop-target"));
            await FindItem(cut, "B").TriggerEventAsync("onpointerup", new PointerEventArgs { Button = 0, ClientX = 50, ClientY = 10 });
            Assert.Empty(events);
            Assert.Equal(new[] { "A", "B" }, RenderedNames(cut));
        }

        [Fact]
        public async Task AltArrow_NestedConfiguredList_DoesNotReorder()
        {
            TreeRow[] source = [Row("A"), Row("B")];
            var cut = RenderList(source, useSelector: true);

            await FindItem(cut, "A").TriggerEventAsync("onfocus", new Microsoft.AspNetCore.Components.Web.FocusEventArgs());
            await cut.Find("[data-testid='list-root']").TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowDown", AltKey = true });

            Assert.Equal(new[] { "A", "B" }, RenderedNames(cut));
        }

        async Task AssertNestedSiblingReorderAsync(bool useSelector)
        {
            TreeRow expandedChild = Row("A", Row("A1"));
            TreeRow firstParent = Row("P", expandedChild, Row("B"), Row("C"));
            TreeRow unrelatedParent = Row("Q", Row("Q1"));
            TreeRow[] source = [firstParent, unrelatedParent];
            TreeRow[] originalChildren = [.. firstParent.Children!];
            var cut = RenderList(source, useSelector, selection: true, keyless: true);

            Expand(cut, "P");
            Expand(cut, "A");
            FindItem(cut, "A").Click();

            await DragAsync(cut, "A", "C");

            Assert.Equal(new[] { "P", "A", "A1", "B", "C", "Q" }, RenderedNames(cut));
            Assert.Equal(new[] { "P", "Q" }, source.Select(item => item.Id));
            Assert.Equal(originalChildren.Select(item => item.Id), firstParent.Children!.Select(item => item.Id));
            Assert.Equal("true", FindItem(cut, "A").GetAttribute("aria-selected"));
            Assert.Equal("true", FindItem(cut, "A").QuerySelector("[data-testid='list-expand']")!.GetAttribute("aria-expanded"));
            Assert.Equal(new[] { "Q1" }, unrelatedParent.Children!.Select(item => item.Id));
        }

        IRenderedComponent<SfList<TreeRow>> RenderList(
            IReadOnlyList<TreeRow> source,
            bool useSelector,
            Func<TreeRow, string?>? groupSelector = null,
            bool selection = false,
            bool keyless = false,
            Action<ListDragStartEventArgs<TreeRow>>? dragStart = null,
            Action<ListDropEventArgs<TreeRow>>? onDrop = null,
            Action<ListDroppedEventArgs<TreeRow>>? dropped = null)
        {
            return RenderComponent<SfList<TreeRow>>(parameters =>
            {
                parameters
                    .Add(list => list.AllowDragAndDrop, true)
                    .Add(list => list.DataSource, source)
                    .Add(list => list.TextSelector, item => item.Id);

                if (!keyless)
                {
                    parameters.Add(list => list.ItemKey, item => item.Id);
                }

                if (useSelector)
                {
                    parameters.Add(list => list.ChildItemsSelector, item => item.Children);
                }
                else
                {
                    parameters.Add(list => list.ChildItemsField, nameof(TreeRow.Children));
                }

                if (groupSelector is not null)
                {
                    parameters.Add(list => list.GroupSelector, groupSelector);
                }

                if (selection)
                {
                    parameters.Add(list => list.SelectionMode, ListSelectionMode.Single);
                }

                if (dragStart is not null)
                {
                    parameters.Add(list => list.DragStart, dragStart);
                }

                if (onDrop is not null)
                {
                    parameters.Add(list => list.OnDrop, onDrop);
                }

                if (dropped is not null)
                {
                    parameters.Add(list => list.Dropped, dropped);
                }
            });
        }

        static void Expand(IRenderedComponent<SfList<TreeRow>> cut, string name)
        {
            FindItem(cut, name).QuerySelector("[data-testid='list-expand']")!.Click();
        }

        static async Task DragAsync(IRenderedComponent<SfList<TreeRow>> cut, string source, string target)
        {
            await FindItem(cut, source).TriggerEventAsync("onpointerdown",
                new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 10 });
            await FindItem(cut, source).TriggerEventAsync("onpointermove",
                new PointerEventArgs { ClientX = 20, ClientY = 10 });
            await FindItem(cut, target).TriggerEventAsync("onpointerup",
                new PointerEventArgs { Button = 0, ClientX = 30, ClientY = 10 });
        }

        static IElement FindItem(IRenderedComponent<SfList<TreeRow>> cut, string name)
        {
            return cut.FindAll(ItemSelector).Single(item =>
                string.Equals(item.QuerySelector("[data-testid='list-item-text']")!.TextContent, name, StringComparison.Ordinal));
        }

        static string[] RenderedNames(IRenderedComponent<SfList<TreeRow>> cut)
        {
            return cut.FindAll("[data-testid='list-item'] [data-testid='list-item-text']")
                .Select(item => item.TextContent)
                .ToArray();
        }

        static TreeRow Row(string id, params TreeRow[] children)
        {
            return new TreeRow(id, null, children.Length == 0 ? null : [.. children]);
        }

        static TreeRow Row(string id, string? group, params TreeRow[] children)
        {
            return new TreeRow(id, group, children.Length == 0 ? null : [.. children]);
        }

        public sealed class TreeRow(string id, string? group, List<TreeRow>? children)
        {
            public string Id { get; set; } = id;

            public string? Group { get; set; } = group;

            public List<TreeRow>? Children { get; set; } = children;
        }
    }
}
