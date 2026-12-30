using AngleSharp.Dom;
using Bunit;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListExternalDragTests : BunitTestContext
    {
        const string ItemSelector = "[data-testid='list-item']";

        [Fact]
        public void TouchDragInterop_OnlyExposesStartAndDropCallbacks()
        {
            string[] touchCallbacks = [.. typeof(SfList<Row>)
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(method => method.IsDefined(typeof(JSInvokableAttribute), inherit: false))
                .Select(method => method.Name)
                .Where(name => name.StartsWith("OnTouchDrag", StringComparison.Ordinal))
                .OrderBy(name => name, StringComparer.Ordinal)];

            Assert.Equal(new[] { "OnTouchDragEndAsync", "OnTouchDragStartAsync" }, touchCallbacks);
        }

        [Fact]
        public async Task TouchDragStart_RendersTheRazorPreviewOnce()
        {
            var cut = RenderComponent<SfList<string>>(p => p
                .Add(l => l.DataSource, new[] { "A", "B" })
                .Add(l => l.AllowDragAndDrop, true)
                .Add(l => l.ItemTemplate, item => builder =>
                {
                    builder.OpenElement(0, "strong");
                    builder.AddAttribute(1, "data-testid", "touch-template");
                    builder.AddContent(2, item);
                    builder.CloseElement();
                }));
            int renderCount = cut.RenderCount;

            await cut.Instance.OnTouchDragStartAsync("A", 10, 10);

            Assert.Equal(renderCount + 1, cut.RenderCount);
            Assert.Equal("A", cut.Find("[data-testid='list-drag-preview'] [data-testid='touch-template']").TextContent);
        }

        public sealed record Row(string Id, string? Group = null);

        public sealed class TwoListHost : ComponentBase
        {
            public List<Row> Left { get; set; } = [];

            public List<Row> Right { get; set; } = [];

            public List<Row>? Third { get; set; }

            public ListSelectionMode Mode { get; set; } = ListSelectionMode.Multiple;

            public bool Grouped { get; set; }

            public bool RightAllowsDrag { get; set; } = true;

            public List<string> Log { get; } = [];

            public ListDropEventArgs<Row>? LastDrop { get; private set; }

            public ListDroppedEventArgs<Row>? LastDropped { get; private set; }

            public bool CancelDrop { get; set; }

            protected override void BuildRenderTree(RenderTreeBuilder builder)
            {
                Render(builder, 0, "left", Left, true);
                Render(builder, 100, "right", Right, RightAllowsDrag);
                if (Third is not null)
                {
                    Render(builder, 200, "third", Third, true);
                }
            }

            void Render(RenderTreeBuilder b, int seq, string name, List<Row> data, bool drag)
            {
                b.OpenElement(seq, "section");
                b.AddAttribute(seq + 1, "id", name);
                b.OpenComponent<SfList<Row>>(seq + 2);
                b.AddAttribute(seq + 3, "DataSource", data);
                b.AddAttribute(seq + 4, "TextSelector", (Func<Row, string?>)(r => r.Id));
                b.AddAttribute(seq + 5, "ItemKey", (Func<Row, object>)(r => r.Id));
                b.AddAttribute(seq + 6, "AllowDragAndDrop", drag);
                b.AddAttribute(seq + 7, "SelectionMode", Mode);
                if (Grouped)
                {
                    b.AddAttribute(seq + 8, "GroupSelector", (Func<Row, string?>)(r => r.Group));
                }

                b.AddAttribute(seq + 9, "DragStart", EventCallback.Factory.Create<ListDragStartEventArgs<Row>>(this, a => Log.Add(name + ":start")));
                b.AddAttribute(seq + 10, "OnDrop", EventCallback.Factory.Create<ListDropEventArgs<Row>>(this, a =>
                {
                    Log.Add(name + ":drop");
                    LastDrop = a;
                    a.Cancel = CancelDrop;
                }));
                b.AddAttribute(seq + 11, "Dropped", EventCallback.Factory.Create<ListDroppedEventArgs<Row>>(this, a =>
                {
                    Log.Add(name + ":dropped");
                    LastDropped = a;
                }));
                b.CloseComponent();
                b.CloseElement();
            }
        }

        static Row[] Rows(params string[] ids) => [.. ids.Select(id => new Row(id))];

        IRenderedComponent<TwoListHost> Host(Row[] left, Row[] right, Action<TwoListHost>? setup = null, Row[]? third = null)
        {
            IRenderedComponent<TwoListHost> cut = RenderComponent<TwoListHost>();
            cut.Instance.Left = [.. left];
            cut.Instance.Right = [.. right];
            cut.Instance.Third = third is null ? null : new List<Row>(third);
            setup?.Invoke(cut.Instance);
            cut.Render();
            return cut;
        }

        static IElement Item(IRenderedComponent<TwoListHost> cut, string list, string name) =>
            cut.Find("#" + list).QuerySelectorAll(ItemSelector).Single(i =>
                i.QuerySelector("[data-testid='list-item-text']")!.TextContent == name);

        static string[] Names(IRenderedComponent<TwoListHost> cut, string list) =>
            [.. cut.Find("#" + list).QuerySelectorAll(ItemSelector).Select(i => i.QuerySelector("[data-testid='list-item-text']")!.TextContent)];

        static async Task StartDrag(IRenderedComponent<TwoListHost> cut, string list, string name)
        {
            await Item(cut, list, name).TriggerEventAsync("onpointerdown", new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 10 });
            await Item(cut, list, name).TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 30, ClientY = 10 });
        }

        static Task Release(IRenderedComponent<TwoListHost> cut, string list, string name) =>
            Item(cut, list, name).TriggerEventAsync("onpointerup", new PointerEventArgs { Button = 0, ClientX = 50, ClientY = 10 });

        [Fact]
        public async Task External_SingleItem_InsertsAfterTargetAndRoutesEvents()
        {
            var cut = Host(Rows("A", "B"), Rows("X", "Y"));
            await StartDrag(cut, "left", "A");
            await Item(cut, "right", "X").TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 40, ClientY = 10 });
            Assert.Contains("e-list-item-drop-target", Item(cut, "right", "X").ClassName);
            await Release(cut, "right", "X");

            Assert.Equal(new[] { "left:start", "right:drop", "right:dropped" }, cut.Instance.Log);
            Assert.True(cut.Instance.LastDrop!.IsExternal);
            Assert.True(cut.Instance.LastDrop.HasTarget);
            Assert.Equal(new object?[] { "X", "A", "Y" }, cut.Instance.LastDrop.OrderedKeys);
            Assert.True(cut.Instance.LastDropped!.IsExternal);
            Assert.Equal("A", cut.Instance.LastDropped.Item.Id);
            Assert.Equal(new[] { "A", "B" }, Names(cut, "left"));
            Assert.Equal(new[] { "X", "Y" }, Names(cut, "right"));
            Assert.Empty(cut.FindAll(".e-list-item-drop-target"));
            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));
        }

        [Fact]
        public async Task External_AppUpdatesCollections_RendersMovedItems()
        {
            var cut = Host(Rows("A", "B"), Rows("X"));
            await StartDrag(cut, "left", "A");
            await Release(cut, "right", "X");
            cut.Instance.Left = [.. cut.Instance.Left.Where(r => r.Id != "A")];
            cut.Instance.Right = [.. cut.Instance.Right, new Row("A")];
            cut.Render();

            Assert.Equal(new[] { "B" }, Names(cut, "left"));
            Assert.Equal(new[] { "X", "A" }, Names(cut, "right"));
        }

        [Fact]
        public async Task External_Batch_UsesDisplayOrderAndCancelIsAllOrNothing()
        {
            var cut = Host(Rows("A", "B", "C"), Rows("X", "Y"), h => h.CancelDrop = true);
            await Item(cut, "left", "C").TriggerEventAsync("onclick", new MouseEventArgs());
            await Item(cut, "left", "A").TriggerEventAsync("onclick", new MouseEventArgs());
            await StartDrag(cut, "left", "C");
            Assert.Equal("2", cut.Find("[data-testid='list-drag-badge']").TextContent);
            await Release(cut, "right", "X");

            Assert.Equal(new[] { "left:start", "right:drop" }, cut.Instance.Log);
            Assert.Equal(new[] { "A", "C" }, cut.Instance.LastDrop!.Items.Select(r => r.Id));
            Assert.Equal("C", cut.Instance.LastDrop.Item.Id);
            Assert.Equal(new object?[] { "X", "A", "C", "Y" }, cut.Instance.LastDrop.OrderedKeys);
            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));
        }

        [Fact]
        public async Task External_UnselectedItem_DragsOnlyThatItem()
        {
            var cut = Host(Rows("A", "B", "C"), Rows("X"));
            await Item(cut, "left", "A").TriggerEventAsync("onclick", new MouseEventArgs());
            await StartDrag(cut, "left", "C");
            await Release(cut, "right", "X");

            Assert.Equal(new[] { "C" }, cut.Instance.LastDrop!.Items.Select(r => r.Id));
        }

        [Fact]
        public async Task External_MixedGroupBatch_IsAcceptedAcrossGroups()
        {
            var cut = Host([new("A", "G1"), new("B", "G2")], [new("X", "G3")], h => h.Grouped = true);
            await Item(cut, "left", "A").TriggerEventAsync("onclick", new MouseEventArgs());
            await Item(cut, "left", "B").TriggerEventAsync("onclick", new MouseEventArgs());
            await StartDrag(cut, "left", "A");
            await Release(cut, "right", "X");

            Assert.Equal(new[] { "A", "B" }, cut.Instance.LastDropped!.Items.Select(r => r.Id));
            Assert.Contains("right:dropped", cut.Instance.Log);
        }

        [Fact]
        public async Task External_EmptyDestination_ReportsNoTarget()
        {
            var cut = Host(Rows("A", "B"), []);
            await StartDrag(cut, "left", "A");
            var empty = cut.Find("#right [data-testid='list-empty']");
            await empty.TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 40, ClientY = 10 });
            Assert.Contains("e-list-empty-drop-target", cut.Find("#right [data-testid='list-empty']").ClassName);
            await cut.Find("#right [data-testid='list-empty']").TriggerEventAsync("onpointerup", new PointerEventArgs { Button = 0 });

            Assert.False(cut.Instance.LastDrop!.HasTarget);
            Assert.Null(cut.Instance.LastDrop.Target);
            Assert.True(cut.Instance.LastDrop.IsExternal);
            Assert.Equal(new object?[] { "A" }, cut.Instance.LastDrop.OrderedKeys);
            Assert.Equal(new[] { "left:start", "right:drop", "right:dropped" }, cut.Instance.Log);
        }

        [Fact]
        public async Task External_EmptyDestinationCancel_RaisesNoDropped()
        {
            var cut = Host(Rows("A"), [], h => h.CancelDrop = true);
            await StartDrag(cut, "left", "A");
            await cut.Find("#right [data-testid='list-empty']").TriggerEventAsync("onpointerup", new PointerEventArgs { Button = 0 });

            Assert.Equal(new[] { "left:start", "right:drop" }, cut.Instance.Log);
            Assert.Empty(cut.FindAll(".e-list-empty-drop-target"));
        }

        [Fact]
        public async Task External_DisabledDestination_IsNotATarget()
        {
            var cut = Host(Rows("A"), Rows("X"), h => h.RightAllowsDrag = false);
            await StartDrag(cut, "left", "A");
            await Item(cut, "right", "X").TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 40, ClientY = 10 });
            Assert.DoesNotContain("e-list-item-drop-target", Item(cut, "right", "X").ClassName);
            await Release(cut, "right", "X");

            Assert.Equal(new[] { "left:start" }, cut.Instance.Log);
            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));
        }

        [Fact]
        public async Task External_ReleaseOutside_RaisesNoDropAndClearsFeedback()
        {
            var cut = Host(Rows("A"), Rows("X"));
            await StartDrag(cut, "left", "A");
            Assert.NotEmpty(cut.FindAll("[data-testid='list-drag-preview']"));
            await cut.Find("#right [data-testid='list-root']").TriggerEventAsync("onpointerup", new PointerEventArgs { Button = 0 });

            Assert.Equal(new[] { "left:start" }, cut.Instance.Log);
            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));
        }

        [Fact]
        public async Task External_DropIndicatorFollowsHoveredList()
        {
            var cut = Host(Rows("A", "B"), Rows("X"), third: Rows("Y"));
            await StartDrag(cut, "left", "A");

            await Item(cut, "left", "B").TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 35, ClientY = 10 });
            Assert.Contains("e-list-item-drop-target", Item(cut, "left", "B").ClassName);
            await Item(cut, "left", "B").TriggerEventAsync("onpointerleave", new PointerEventArgs());

            await Item(cut, "right", "X").TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 45, ClientY = 10 });
            Assert.DoesNotContain("e-list-item-drop-target", Item(cut, "left", "B").ClassName);
            Assert.Contains("e-list-item-drop-target", Item(cut, "right", "X").ClassName);
            await Item(cut, "right", "X").TriggerEventAsync("onpointerleave", new PointerEventArgs());

            await Item(cut, "third", "Y").TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 55, ClientY = 10 });

            Assert.DoesNotContain("e-list-item-drop-target", Item(cut, "left", "B").ClassName);
            Assert.DoesNotContain("e-list-item-drop-target", Item(cut, "right", "X").ClassName);
            Assert.Contains("e-list-item-drop-target", Item(cut, "third", "Y").ClassName);
            Assert.NotEmpty(cut.FindAll("[data-testid='list-drag-preview']"));
        }

        [Fact]
        public async Task External_LeavingEmptyDestinationClearsIndicatorWithoutEndingDrag()
        {
            var cut = Host(Rows("A"), [], third: Rows("Y"));
            await StartDrag(cut, "left", "A");

            await cut.Find("#right [data-testid='list-empty']").TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 40, ClientY = 10 });
            Assert.Contains("e-list-empty-drop-target", cut.Find("#right [data-testid='list-empty']").ClassName);
            await cut.Find("#right [data-testid='list-empty']").TriggerEventAsync("onpointerleave", new PointerEventArgs());

            Assert.DoesNotContain("e-list-empty-drop-target", cut.Find("#right [data-testid='list-empty']").ClassName);
            Assert.NotEmpty(cut.FindAll("[data-testid='list-drag-preview']"));

            await Item(cut, "third", "Y").TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 50, ClientY = 10 });

            Assert.Contains("e-list-item-drop-target", Item(cut, "third", "Y").ClassName);
        }

        [Fact]
        public async Task External_DifferentItemType_IsIgnored()
        {
            var cut = RenderComponent<ListPairHost>();
            await cut.Find("#a [data-testid='list-item']").TriggerEventAsync("onpointerdown", new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 10 });
            await cut.Find("#a [data-testid='list-item']").TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 40, ClientY = 10 });
            await cut.Find("#b [data-testid='list-item']").TriggerEventAsync("onpointerup", new PointerEventArgs { Button = 0 });

            Assert.Equal(0, cut.Instance.Drops);
        }

        public sealed class ListPairHost : ComponentBase
        {
            public int Drops { get; private set; }

            protected override void BuildRenderTree(RenderTreeBuilder b)
            {
                b.OpenElement(0, "div");
                b.AddAttribute(1, "id", "a");
                b.OpenComponent<SfList<string>>(2);
                b.AddAttribute(3, "DataSource", new[] { "A" });
                b.AddAttribute(4, "AllowDragAndDrop", true);
                b.CloseComponent();
                b.CloseElement();
                b.OpenElement(10, "div");
                b.AddAttribute(11, "id", "b");
                b.OpenComponent<SfList<int>>(12);
                b.AddAttribute(13, "DataSource", new[] { 1 });
                b.AddAttribute(14, "AllowDragAndDrop", true);
                b.AddAttribute(15, "OnDrop", EventCallback.Factory.Create<ListDropEventArgs<int>>(this, _ => Drops++));
                b.CloseComponent();
                b.CloseElement();
            }
        }

        [Fact]
        public async Task SameList_Batch_MovesAsOneBlockAfterTargetInsideBatch()
        {
            ListDropEventArgs<string>? drop = null;
            ListDroppedEventArgs<string>? dropped = null;
            var cut = RenderComponent<SfList<string>>(p => p
                .Add(l => l.DataSource, new[] { "A", "B", "C", "D" })
                .Add(l => l.AllowDragAndDrop, true)
                .Add(l => l.SelectionMode, ListSelectionMode.Multiple)
                .Add(l => l.OnDrop, a => drop = a)
                .Add(l => l.Dropped, a => dropped = a));
            cut.FindAll(ItemSelector)[0].Click();
            cut.FindAll(ItemSelector)[2].Click();

            await cut.FindAll(ItemSelector)[0].TriggerEventAsync("onpointerdown", new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 10 });
            await cut.FindAll(ItemSelector)[0].TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 30, ClientY = 10 });
            await cut.FindAll(ItemSelector)[2].TriggerEventAsync("onpointerup", new PointerEventArgs { Button = 0 });

            Assert.Equal(new[] { "B", "A", "C", "D" }, cut.FindAll("[data-testid='list-item-text']").Select(i => i.TextContent));
            Assert.False(drop!.IsExternal);
            Assert.True(drop.HasTarget);
            Assert.Equal(new[] { "A", "C" }, drop.Items);
            Assert.Equal(new[] { "A", "C" }, dropped!.Items);
            Assert.False(dropped.IsExternal);
        }

        [Fact]
        public async Task SameList_MixedGroupBatch_IsRejected()
        {
            int drops = 0;
            var cut = RenderComponent<SfList<Row>>(p => p
                .Add(l => l.DataSource, new[] { new Row("A", "G1"), new Row("B", "G1"), new Row("C", "G2") })
                .Add(l => l.TextSelector, r => r.Id)
                .Add(l => l.ItemKey, r => r.Id)
                .Add(l => l.GroupSelector, r => r.Group)
                .Add(l => l.AllowDragAndDrop, true)
                .Add(l => l.SelectionMode, ListSelectionMode.Multiple)
                .Add(l => l.OnDrop, _ => drops++));
            cut.FindAll(ItemSelector)[0].Click();
            cut.FindAll(ItemSelector)[2].Click();

            await cut.FindAll(ItemSelector)[0].TriggerEventAsync("onpointerdown", new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 10 });
            await cut.FindAll(ItemSelector)[0].TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 30, ClientY = 10 });
            await cut.FindAll(ItemSelector)[1].TriggerEventAsync("onpointerup", new PointerEventArgs { Button = 0 });

            Assert.Equal(0, drops);
        }

        [Fact]
        public async Task SameList_DragStartCancel_LeavesNoFeedback()
        {
            var cut = RenderComponent<SfList<string>>(p => p
                .Add(l => l.DataSource, new[] { "A", "B" })
                .Add(l => l.AllowDragAndDrop, true)
                .Add(l => l.DragStart, a => a.Cancel = true));
            var items = cut.FindAll(ItemSelector);
            await items[0].TriggerEventAsync("onpointerdown", new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 10 });
            await cut.FindAll(ItemSelector)[0].TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 30, ClientY = 10 });

            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));
        }

        [Fact]
        public async Task AltArrow_NeverMovesItemToAnotherList()
        {
            var cut = Host(Rows("A", "B"), Rows("X"));
            await Item(cut, "left", "A").TriggerEventAsync("onfocus", new Microsoft.AspNetCore.Components.Web.FocusEventArgs());
            await cut.Find("#left [data-testid='list-root']").TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowDown", AltKey = true });

            Assert.Equal(new[] { "X" }, Names(cut, "right"));
            Assert.Equal(2, Names(cut, "left").Length);
        }
    }
}
