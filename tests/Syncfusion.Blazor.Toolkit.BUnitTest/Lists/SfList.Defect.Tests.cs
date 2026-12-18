using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    [Collection("SfList persistence environment")]
    public class SfListDefectTests : BunitTestContext
    {
        private const string Item = "[data-testid='list-item']";

        public sealed record PersistenceItem(string Name);

        public sealed record NumericPersistenceItem(int Id, string Name);

        public sealed record ScrollItem(string Name)
        {
            public override string ToString() => "ScrollItem";
        }





        [Fact]
        public void Density_DenseClassIsPresentAndRowsHaveNoInlineMinHeight()
        {
            var dense = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.Density, ListDensity.Dense)
                .Add(list => list.DataSource, new[] { "A" }));
            Assert.Contains("e-list-dense", dense.Find("[data-testid='list-root']").ClassName);
            Assert.DoesNotContain("min-height", dense.Find(Item).GetAttribute("style") ?? string.Empty);
            var comfortable = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.DataSource, new[] { "A" }));
            Assert.DoesNotContain("e-list-dense", comfortable.Find("[data-testid='list-root']").ClassName);
        }

        [Fact]
        public void Virtualization_DoesNotRenderEveryItem()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.EnableVirtualization, true)
                .Add(list => list.Height, "200px")
                .Add(list => list.DataSource, Enumerable.Range(0, 200).Select(index => "Item " + index).ToArray()));
            Assert.Equal("200", cut.Find("[data-testid='list-virtual']").GetAttribute("data-count"));
            Assert.Contains("translateY", cut.Markup, StringComparison.Ordinal);
        }

        [Fact]
        public void Empty_ErrorStillWinsOverEmpty()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.HasError, true));

            Assert.NotNull(cut.Find("[data-testid='list-error']"));
            Assert.Empty(cut.FindAll("[data-testid='list-empty']"));
        }

        [Fact]
        public void EmptyState_UsesStatusSemanticsWithoutItemRole()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple));

            var empty = cut.Find("[data-testid='list-empty']");

            Assert.Equal("status", empty.GetAttribute("role"));
            Assert.Equal("polite", empty.GetAttribute("aria-live"));
            Assert.Null(empty.GetAttribute("aria-selected"));
            Assert.Null(empty.GetAttribute("aria-disabled"));
        }

        [Fact]
        public void CheckMode_SingleAndMultiple_DoNotNestCheckboxInOption()
        {
            foreach (ListSelectionMode mode in new[]
            {
                ListSelectionMode.Single,
                ListSelectionMode.Multiple
            })
            {
                var cut = RenderComponent<SfList<string>>(parameters => parameters
                    .Add(list => list.SelectionMode, mode)
                    .Add(list => list.CheckMode, ListCheckMode.Multiple)
                    .Add(list => list.DataSource, new[] { "A" }));

                var row = cut.Find(Item);
                Assert.Equal("grid", cut.Find("[data-testid='list-root']").GetAttribute("role"));
                Assert.Equal("row", row.GetAttribute("role"));
                Assert.Equal("false", row.GetAttribute("aria-selected"));
                Assert.Equal("gridcell", row.QuerySelector(".e-list-gridcell")?.GetAttribute("role"));
                Assert.NotNull(row.QuerySelector("[data-testid='list-checkbox']"));
            }
        }

        [Fact]
        public void CheckMode_None_UsesListitemWithCheckbox()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.None)
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A" }));

            var row = cut.Find(Item);
            Assert.Equal("listitem", row.GetAttribute("role"));
            Assert.NotNull(row.QuerySelector("[data-testid='list-checkbox']"));
        }

        [Fact]
        public void CheckMode_GroupedUsesGridRowGroupStructure()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.GroupSelector, item => item == "A" ? "One" : "Two"));

            Assert.Equal("grid", cut.Find("[data-testid='list-root']").GetAttribute("role"));
            Assert.Equal(2, cut.FindAll("[data-testid='list-group'][role='rowgroup']").Count);
            Assert.All(cut.FindAll("[data-testid='list-group'] [role='columnheader']"), header =>
                Assert.False(string.IsNullOrWhiteSpace(header.TextContent)));
            Assert.All(cut.FindAll(Item), row =>
            {
                Assert.Equal("row", row.GetAttribute("role"));
                Assert.Equal("gridcell", row.QuerySelector(".e-list-gridcell")?.GetAttribute("role"));
            });
        }

        [Fact]
        public void Drag_PointerReorderRaisesStartDropAndDropped()
        {
            var order = new List<string>();
            string[] source = ["A", "B", "C"];
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, source)
                .Add(list => list.DragStart, _ => order.Add("start"))
                .Add(list => list.OnDrop, _ => order.Add("drop"))
                .Add(list => list.Dropped, _ => order.Add("dropped")));
            cut.FindAll(Item)[0].TriggerEvent("onpointerdown", new PointerEventArgs());
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 10, ClientY = 10 });
            cut.FindAll(Item)[2].TriggerEvent("onpointerup", new PointerEventArgs());
            Assert.Equal(new[] { "start", "drop", "dropped" }, order);
            Assert.Equal("B", cut.FindAll("[data-testid='list-item-text']")[0].TextContent);
            Assert.Equal("A", cut.FindAll("[data-testid='list-item-text']")[2].TextContent);
        }

        [Fact]
        public void Drag_FilteringEnabledQueryUnset_ReordersRenderedWindowAndPreservesCallbackOrder()
        {
            var order = new List<string>();
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B", "C" })
                .Add(list => list.DragStart, _ => order.Add("start"))
                .Add(list => list.OnDrop, _ => order.Add("drop"))
                .Add(list => list.Dropped, _ => order.Add("dropped")));

            cut.FindAll(Item)[0].TriggerEvent("onpointerdown", new PointerEventArgs());
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 10, ClientY = 10 });
            cut.FindAll(Item)[2].TriggerEvent("onpointerup", new PointerEventArgs());

            Assert.Equal(new[] { "start", "drop", "dropped" }, order);
            Assert.Equal(new[] { "B", "C", "A" }, cut.FindAll("[data-testid='list-item-text']")
                .Select(item => item.TextContent).ToArray());
        }

        [Fact]
        public async Task Drag_CustomFilteredQuery_ReordersCachedMembershipWithoutFilteringAgain()
        {
            int filteringCalls = 0;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "Alpha", "Beta", "Gamma" })
                .Add(list => list.Filtering, EventCallback.Factory.Create<ListFilteringEventArgs<string>>(this, args =>
                {
                    filteringCalls++;
                    args.Result = new[] { "Beta", "Alpha" };
                    return Task.CompletedTask;
                })));

            await cut.InvokeAsync(() => cut.Find("[data-testid='list-filter']").Input("a"));
            cut.WaitForAssertion(() =>
            {
                Assert.Equal(1, filteringCalls);
                Assert.Equal(new[] { "Beta", "Alpha" }, cut.FindAll("[data-testid='list-item-text']")
                    .Select(item => item.TextContent).ToArray());
            });

            cut.FindAll(Item)[0].TriggerEvent("onpointerdown", new PointerEventArgs());
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 10, ClientY = 10 });
            cut.FindAll(Item)[1].TriggerEvent("onpointerup", new PointerEventArgs());

            Assert.Equal(new[] { "Alpha", "Beta" }, cut.FindAll("[data-testid='list-item-text']")
                .Select(item => item.TextContent).ToArray());
            Assert.Equal(1, filteringCalls);
        }

        [Fact]
        public void Drag_CancelPreventsDropped()
        {
            int dropped = 0;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.OnDrop, args => args.Cancel = true)
                .Add(list => list.Dropped, _ => dropped++));
            cut.FindAll(Item)[0].TriggerEvent("onpointerdown", new PointerEventArgs());
            cut.FindAll(Item)[1].TriggerEvent("onpointerup", new PointerEventArgs());
            Assert.Equal(0, dropped);
            Assert.Equal("A", cut.FindAll("[data-testid='list-item-text']")[0].TextContent);
        }

        [Fact]
        public async Task Persistence_SavesSelectedAndCheckedStringValuesWithoutExplicitKey()
        {
            Environment.SetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE", "1");
            try
            {
                var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/base.js");
                module.Setup<string?>("getLocalStorageItem", _ => true).SetResult(null);
                module.SetupVoid("setLocalStorageItem").SetVoidResult();
                var cut = RenderComponent<SfList<string>>(parameters => parameters
                    .Add(list => list.Id, "saved")
                    .Add(list => list.EnablePersistence, true)
                    .Add(list => list.SelectionMode, ListSelectionMode.Single)
                    .Add(list => list.CheckMode, ListCheckMode.Multiple)
                    .Add(list => list.DataSource, new[] { "A", "B" }));
                await cut.InvokeAsync(() => cut.FindAll(Item)[1].Click());
                await cut.InvokeAsync(() => cut.FindAll(Item)[1]
                    .QuerySelector("[data-testid='list-checkbox']")!
                    .TriggerEvent("onchange", new ChangeEventArgs { Value = true }));

                var save = JSInterop.Invocations.Last(call => call.Identifier == "setLocalStorageItem");
                Assert.Equal("List:saved", save.Arguments[0]?.ToString());
                Assert.Contains("\"selected\":[\"B\"]", save.Arguments[1]?.ToString());
                Assert.Contains("\"checked\":[\"B\"]", save.Arguments[1]?.ToString());
            }
            finally
            {
                Environment.SetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE", null);
            }
        }

        [Fact]
        public async Task Persistence_RestoresStringSelectionWithoutExplicitKey()
        {
            Environment.SetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE", "1");
            try
            {
                var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/base.js");
                module.Setup<string?>("getLocalStorageItem", _ => true)
                    .SetResult("{\"selected\":[\"B\"],\"checked\":[\"B\"],\"focused\":\"B\",\"expanded\":[],\"order\":[],\"sort\":0,\"query\":null,\"css\":null}");
                var cut = RenderComponent<SfList<string>>(parameters => parameters
                    .Add(list => list.Id, "restore-string")
                    .Add(list => list.EnablePersistence, true)
                    .Add(list => list.SelectionMode, ListSelectionMode.Single)
                    .Add(list => list.CheckMode, ListCheckMode.Multiple)
                    .Add(list => list.DataSource, new[] { "A", "B" }));

                cut.WaitForAssertion(() =>
                {
                    Assert.Equal("true", cut.FindAll(Item)[1].GetAttribute("aria-selected"));
                    Assert.Equal("true", cut.FindAll("[data-testid='list-checkbox']")[1].GetAttribute("aria-checked"));
                });
            }
            finally
            {
                Environment.SetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE", null);
            }
        }



        [Fact]
        public async Task Persistence_SavesEmptyStringIdentityWithoutExplicitKey()
        {
            Environment.SetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE", "1");
            try
            {
                var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/base.js");
                module.Setup<string?>("getLocalStorageItem", _ => true).SetResult(null);
                module.SetupVoid("setLocalStorageItem").SetVoidResult();
                var cut = RenderComponent<SfList<string>>(parameters => parameters
                    .Add(list => list.Id, "empty-string")
                    .Add(list => list.EnablePersistence, true)
                    .Add(list => list.SelectionMode, ListSelectionMode.Single)
                    .Add(list => list.DataSource, new[] { string.Empty, "B" }));

                await cut.InvokeAsync(() => cut.FindAll(Item)[0].Click());

                var save = JSInterop.Invocations.Last(call => call.Identifier == "setLocalStorageItem");
                Assert.Contains("\"selected\":[\"\"]", save.Arguments[1]?.ToString());
            }
            finally
            {
                Environment.SetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE", null);
            }
        }



        [Fact]
        public async Task Persistence_KeepsConfiguredComplexItemKey()
        {
            Environment.SetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE", "1");
            try
            {
                var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/base.js");
                module.Setup<string?>("getLocalStorageItem", _ => true).SetResult(null);
                module.SetupVoid("setLocalStorageItem").SetVoidResult();
                var cut = RenderComponent<SfList<PersistenceItem>>(parameters => parameters
                    .Add(list => list.Id, "complex-save")
                    .Add(list => list.EnablePersistence, true)
                    .Add(list => list.SelectionMode, ListSelectionMode.Single)
                    .Add(list => list.TextField, nameof(PersistenceItem.Name))
                    .Add(list => list.ValueField, nameof(PersistenceItem.Name))
                    .Add(list => list.DataSource, new[] { new PersistenceItem("A"), new PersistenceItem("B") }));

                await cut.InvokeAsync(() => cut.FindAll(Item)[1].Click());

                var save = JSInterop.Invocations.Last(call => call.Identifier == "setLocalStorageItem");
                Assert.Contains("\"selected\":[\"B\"]", save.Arguments[1]?.ToString());
            }
            finally
            {
                Environment.SetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE", null);
            }
        }

        [Fact]
        public void Persistence_RestoresObjectOrderWithNumericKeys()
        {
            Environment.SetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE", "1");
            try
            {
                var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/base.js");
                module.Setup<string?>("getLocalStorageItem", _ => true)
                    .SetResult("{\"order\":[\"2\",\"1\"]}");
                var cut = RenderComponent<SfList<NumericPersistenceItem>>(parameters => parameters
                    .Add(list => list.Id, "numeric-order")
                    .Add(list => list.EnablePersistence, true)
                    .Add(list => list.AllowDragAndDrop, true)
                    .Add(list => list.TextField, nameof(NumericPersistenceItem.Name))
                    .Add(list => list.ValueField, nameof(NumericPersistenceItem.Id))
                    .Add(list => list.DataSource, new[]
                    {
                        new NumericPersistenceItem(1, "A"),
                        new NumericPersistenceItem(2, "B")
                    }));

                cut.WaitForAssertion(() =>
                    Assert.Equal(new[] { "B", "A" },
                        cut.FindAll("[data-testid='list-item-text']").Select(element => element.TextContent).ToArray()));
            }
            finally
            {
                Environment.SetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE", null);
            }
        }

        [Fact]
        public async Task ClearSelection_NotifiesControlledParent()
        {
            var host = RenderComponent<ControlledSelectionHost>(parameters => parameters
                .Add(component => component.Initial, new[] { "A" }));
            await host.InvokeAsync(() => host.FindComponent<SfList<string>>().Instance.ClearSelection());
            host.WaitForAssertion(() => Assert.True(host.Instance.BindCount >= 1));
            Assert.NotEqual("true", host.FindAll(Item)[0].GetAttribute("aria-selected"));
        }

        [Fact]
        public async Task SelectAll_NotifiesControlledParent()
        {
            var host = RenderComponent<ControlledSelectionHost>(parameters => parameters
                .Add(component => component.Initial, Array.Empty<string>()));
            await host.InvokeAsync(() => host.FindComponent<SfList<string>>().Instance.SelectAll());
            host.WaitForAssertion(() => Assert.Equal(1, host.Instance.BindCount));
            Assert.Equal(3, host.FindAll(Item).Count(node => node.GetAttribute("aria-selected") == "true"));
        }

        [Fact]
        public void ControlledMultiple_ClickRaisesSelectionPipelineForEveryItem()
        {
            var host = RenderComponent<ControlledSelectionEventsHost>();

            host.FindAll(Item)[0].Click();
            host.FindAll(Item)[1].Click();

            Assert.Equal(new[]
            {
                "changing", "bind", "changed", "click:A",
                "changing", "bind", "changed", "click:B"
            }, host.Instance.Events);
            Assert.Equal("true", host.FindAll(Item)[0].GetAttribute("aria-selected"));
            Assert.Equal("true", host.FindAll(Item)[1].GetAttribute("aria-selected"));
        }

        [Fact]
        public void ControlledSelection_InitiallySelectedNestedChildRendersSelected()
        {
            var host = RenderComponent<ControlledNestedSelectionHost>();

            host.Find("[data-testid='list-expand']").Click();

            var child = host.FindAll(Item)[1];
            Assert.Contains("e-list-item-selected", child.ClassName);
            Assert.Equal("true", child.GetAttribute("aria-selected"));
        }

        [Fact]
        public async Task FocusAsync_InvokesBrowserFocus()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.SetupVoid("focus", _ => true);
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A" }));
            await cut.InvokeAsync(() => cut.Instance.FocusAsync());
            Assert.Contains(module.Invocations, call => call.Identifier == "focus");
        }

        [Fact]
        public async Task ScrollIntoViewAsync_InvokesBrowserScroll()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.SetupVoid("scrollIntoView", _ => true);
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.DataSource, new[] { "A", "B" }));
            await cut.InvokeAsync(() => cut.Instance.ScrollIntoViewAsync("B"));
            Assert.Contains(module.Invocations, call => call.Identifier == "scrollIntoView");
        }

        [Fact]
        public async Task ScrollIntoViewAsync_UnkeyedComplexItemUsesRenderedRowKey()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.SetupVoid("scrollIntoView", _ => true);
            var items = new[] { new ScrollItem("A"), new ScrollItem("B") };
            var cut = RenderComponent<SfList<ScrollItem>>(parameters => parameters
                .Add(list => list.DataSource, items));

            await cut.InvokeAsync(() => cut.Instance.ScrollIntoViewAsync(items[1]));

            var invocation = Assert.Single(module.Invocations, call => call.Identifier == "scrollIntoView");
            var renderedRows = cut.FindAll(Item);
            Assert.Equal(renderedRows[1].GetAttribute("data-key"), invocation.Arguments[1]?.ToString());
            Assert.NotEqual(renderedRows[0].GetAttribute("data-key"), invocation.Arguments[1]?.ToString());
            Assert.DoesNotContain(module.Invocations, call => call.Identifier == "focus");
        }





        [Fact]
        public async Task ScrollIntoViewAsync_ConfiguredKeyUsesRenderedKey()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.SetupVoid("scrollIntoView", _ => true);
            var items = new[] { new ScrollItem("A"), new ScrollItem("B") };
            var cut = RenderComponent<SfList<ScrollItem>>(parameters => parameters
                .Add(list => list.DataSource, items)
                .Add(list => list.ItemKey, item => item.Name));

            await cut.InvokeAsync(() => cut.Instance.ScrollIntoViewAsync(items[1]));

            var invocation = Assert.Single(module.Invocations, call => call.Identifier == "scrollIntoView");
            Assert.Equal("B", invocation.Arguments[1]?.ToString());
            Assert.Equal("B", cut.FindAll(Item)[1].GetAttribute("data-key"));
        }

        [Fact]
        public void Checks_ParentClearUpdatesRenderedState()
        {
            var host = RenderComponent<ControlledCheckHost>(parameters => parameters
                .Add(component => component.Initial, new[] { "A" }));
            Assert.Contains("e-list-item-checked", host.FindAll(Item)[0].ClassName);
            host.Instance.Replace(Array.Empty<string>());
            host.Render();
            Assert.DoesNotContain("e-list-item-checked", host.FindAll(Item)[0].ClassName);
            Assert.Equal(0, host.Instance.BindCount);
        }

        private sealed class ControlledSelectionEventsHost : ComponentBase
        {
            private IEnumerable<string>? _selected;

            public List<string> Events { get; } = [];

            protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
            {
                builder.OpenComponent<SfList<string>>(0);
                builder.AddAttribute(1, "SelectionMode", ListSelectionMode.Multiple);
                builder.AddAttribute(2, "DataSource", new[] { "A", "B" });
                builder.AddAttribute(3, "SelectedValues", _selected);
                builder.AddAttribute(4, "SelectedValuesChanged", EventCallback.Factory.Create<IEnumerable<string>?>(this, next =>
                {
                    Events.Add("bind");
                    _selected = next;
                }));
                builder.AddAttribute(5, "SelectionChanging", EventCallback.Factory.Create<ListSelectionChangingEventArgs<string>>(this, _ => Events.Add("changing")));
                builder.AddAttribute(6, "SelectionChanged", EventCallback.Factory.Create<ListSelectionChangedEventArgs<string>>(this, _ => Events.Add("changed")));
                builder.AddAttribute(7, "OnItemClick", EventCallback.Factory.Create<ListItemClickEventArgs<string>>(this, args => Events.Add("click:" + args.Item)));
                builder.CloseComponent();
            }
        }

        private sealed class ControlledNestedSelectionHost : ComponentBase
        {
            private readonly SelectionNode _child = new() { Id = 2, Text = "Child" };
            private readonly SelectionNode _parent;
            private readonly IEnumerable<SelectionNode> _selected;

            public ControlledNestedSelectionHost()
            {
                _parent = new SelectionNode { Id = 1, Text = "Parent", Children = [_child] };
                _selected = [_child];
            }

            protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
            {
                builder.OpenComponent<SfList<SelectionNode>>(0);
                builder.AddAttribute(1, "SelectionMode", ListSelectionMode.Multiple);
                builder.AddAttribute(2, "DataSource", new[] { _parent });
                builder.AddAttribute(3, "TextField", "Text");
                builder.AddAttribute(4, "ValueField", "Id");
                builder.AddAttribute(5, "ChildItemsField", "Children");
                builder.AddAttribute(6, "SelectedValues", _selected);
                builder.AddAttribute(7, "SelectedValuesChanged", EventCallback.Factory.Create<IEnumerable<SelectionNode>?>(this, _ => { }));
                builder.CloseComponent();
            }
        }

        private sealed class SelectionNode
        {
            public int Id { get; set; }

            public string Text { get; set; } = string.Empty;

            public List<SelectionNode>? Children { get; set; }
        }
    }

    public sealed class ControlledCheckHost : ComponentBase
    {
        private IEnumerable<string>? _checked;

        [Parameter]
        public IEnumerable<string>? Initial { get; set; }

        public int BindCount { get; private set; }

        protected override void OnParametersSet()
        {
            _checked ??= Initial;
        }

        public void Replace(IEnumerable<string>? next)
        {
            _checked = next;
        }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<SfList<string>>(0);
            builder.AddAttribute(1, "CheckMode", ListCheckMode.Multiple);
            builder.AddAttribute(2, "SelectionMode", ListSelectionMode.Multiple);
            builder.AddAttribute(3, "DataSource", new[] { "A", "B" });
            builder.AddAttribute(4, "SelectedValues", new[] { "A" });
            builder.AddAttribute(5, "SelectedValuesChanged", EventCallback.Factory.Create<IEnumerable<string>?>(this, _ => { }));
            builder.AddAttribute(6, "CheckedValues", _checked);
            builder.AddAttribute(7, "CheckedValuesChanged", EventCallback.Factory.Create<IEnumerable<string>?>(this, next =>
            {
                BindCount++;
                _checked = next;
            }));
            builder.CloseComponent();
        }
    }
}
