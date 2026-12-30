using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Syncfusion.Blazor.Toolkit;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListKeyboardTests : BunitTestContext
    {
        private const string Root = "[data-testid='list-root']";
        private const string Item = "[data-testid='list-item']";

        [Fact]
        public void T020_DataBound_NoValueField_UsesRovingTabIndex()
        {
            var cut = RenderComponent<SfList<KeyboardRow>>(parameters => parameters
                .Add(list => list.DataSource, new[]
                {
                    new KeyboardRow("A"),
                    new KeyboardRow("B"),
                    new KeyboardRow("C")
                }));

            var rows = cut.FindAll(Item);
            Assert.Equal("0", rows[0].GetAttribute("tabindex"));
            Assert.Equal("-1", rows[1].GetAttribute("tabindex"));
            Assert.Equal("-1", rows[2].GetAttribute("tabindex"));
        }



        [Fact]
        public void T020_DataBound_ArrowDown_MovesFocusedRowWithoutValueField()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.SetupVoid("focus", _ => true);
            var cut = RenderComponent<SfList<KeyboardRow>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, new[]
                {
                    new KeyboardRow("A"),
                    new KeyboardRow("B")
                }));

            cut.FindAll(Item)[0].Click();
            cut.FindAll(Item)[0].Focus();
            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

            cut.WaitForAssertion(() =>
            {
                Assert.Equal("-1", cut.FindAll(Item)[0].GetAttribute("tabindex"));
                Assert.Equal("0", cut.FindAll(Item)[1].GetAttribute("tabindex"));
                Assert.Equal("true", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
                Assert.Equal("false", cut.FindAll(Item)[1].GetAttribute("aria-selected"));
                Assert.DoesNotContain("e-list-item-focused", cut.FindAll(Item)[0].ClassName);
                Assert.Contains("e-list-item-focused", cut.FindAll(Item)[1].ClassName);
            });

            var focus = Assert.Single(module.Invocations.Where(invocation => invocation.Identifier == "focus"));
            Assert.Equal(cut.Find(Root).GetAttribute("id"), focus.Arguments[0]);
            Assert.Equal(cut.FindAll(Item)[1].GetAttribute("data-key"), focus.Arguments[1]);
        }

        [Fact]
        public void T020_Grouped_ArrowDownMovesFocusInRenderedOrder()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.SetupVoid("focus", _ => true);
            var cut = RenderComponent<SfList<KeyboardRow>>(parameters => parameters
                .Add(list => list.GroupField, "Group")
                .Add(list => list.TextSelector, item => item.Text)
                .Add(list => list.ItemKey, item => item.Text)
                .Add(list => list.DataSource, new[]
                {
                    new KeyboardRow("Apple", "Fruit"),
                    new KeyboardRow("Carrot", "Veg"),
                    new KeyboardRow("Date", "Fruit"),
                    new KeyboardRow("Eggplant", "Veg"),
                    new KeyboardRow("Banana", "Fruit"),
                    new KeyboardRow("Orange", "Fruit")
                }));

            var rows = cut.FindAll(Item);
            Assert.Equal("Apple|Date|Banana|Orange|Carrot|Eggplant",
                string.Join("|", rows.Select(row => row.QuerySelector("[data-testid='list-item-text']")?.TextContent ?? string.Empty)));

            rows[0].Click();
            rows = cut.FindAll(Item);
            rows[0].Focus();
            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

            cut.WaitForAssertion(() =>
            {
                rows = cut.FindAll(Item);
                var focused = Assert.Single(rows.Where(row => (row.ClassName ?? string.Empty).Contains("e-list-item-focused", StringComparison.Ordinal)));
                Assert.Equal("Date", (focused.TextContent ?? string.Empty).Trim());
                Assert.Equal("0", focused.GetAttribute("tabindex"));
            });

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });

            cut.WaitForAssertion(() =>
            {
                var focused = Assert.Single(cut.FindAll(Item)
                    .Where(row => (row.ClassName ?? string.Empty).Contains("e-list-item-focused", StringComparison.Ordinal)));
                Assert.Equal("Apple", (focused.TextContent ?? string.Empty).Trim());
            });
        }



        [Fact]
        public void T020_DataBound_DirectFocus_UpdatesActiveRowWithoutSelecting()
        {
            var cut = RenderComponent<SfList<KeyboardRow>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[]
                {
                    new KeyboardRow("A"),
                    new KeyboardRow("B")
                }));

            var rows = cut.FindAll(Item);
            Assert.Equal("-1", cut.Find(Root).GetAttribute("tabindex"));
            Assert.Equal("0", rows[0].GetAttribute("tabindex"));
            Assert.Equal("-1", rows[1].GetAttribute("tabindex"));
            rows[0].Focus();

            cut.WaitForAssertion(() =>
            {
                var focusedRows = cut.FindAll(Item);
                Assert.Contains("e-list-item-focused", focusedRows[0].ClassName);
                Assert.DoesNotContain("e-list-item-focused", focusedRows[1].ClassName);
                Assert.Equal("false", focusedRows[0].GetAttribute("aria-selected"));
            });
        }

        [Fact]
        public void T043_Blur_ClearsFocusedClassAndRetainsActiveTabStop()
        {
            var cut = RenderComponent<SfList<KeyboardRow>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, new[]
                {
                    new KeyboardRow("A"),
                    new KeyboardRow("B")
                }));

            cut.FindAll(Item)[0].Focus();
            cut.WaitForAssertion(() =>
                Assert.Contains("e-list-item-focused", cut.FindAll(Item)[0].ClassName));

            cut.FindAll(Item)[0].Blur();

            var rows = cut.FindAll(Item);
            Assert.DoesNotContain("e-list-item-focused", rows[0].ClassName);
            Assert.Equal("0", rows[0].GetAttribute("tabindex"));
            Assert.Equal("-1", rows[1].GetAttribute("tabindex"));
        }

        [Fact]
        public async Task T043_DragReorder_BlurOfReusedRowClearsFocusedClassAndRetainsActiveTabStop()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B", "C" }));

            cut.FindAll(Item)[0].Focus();
            await cut.FindAll(Item)[0].TriggerEventAsync("onpointerdown",
                new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 10 });
            await cut.FindAll(Item)[0].TriggerEventAsync("onpointermove",
                new PointerEventArgs { ClientX = 20, ClientY = 10 });
            await cut.FindAll(Item)[2].TriggerEventAsync("onpointerup",
                new PointerEventArgs { Button = 0, ClientX = 30, ClientY = 10 });

            cut.WaitForAssertion(() =>
            {
                var rows = cut.FindAll(Item);
                Assert.Equal(new[] { "B", "C", "A" },
                    rows.Select(row => row.QuerySelector("[data-testid='list-item-text']")?.TextContent).ToArray());
                Assert.Contains("e-list-item-focused", rows[2].ClassName);
                Assert.Equal("0", rows[2].GetAttribute("tabindex"));
            });

            await cut.FindAll(Item)[0].TriggerEventAsync("onblur", EventArgs.Empty);

            var blurredRows = cut.FindAll(Item);
            Assert.All(blurredRows, row => Assert.DoesNotContain("e-list-item-focused", row.ClassName));
            Assert.Equal("0", blurredRows[2].GetAttribute("tabindex"));
            Assert.All(blurredRows, row => Assert.Equal("false", row.GetAttribute("aria-selected")));
        }

        [Fact]
        public void T043_BlankRootPointerDown_ClearsFocusedClassAndRetainsActiveTabStop()
        {
            var cut = RenderComponent<SfList<KeyboardRow>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, new[]
                {
                    new KeyboardRow("A"),
                    new KeyboardRow("B")
                }));

            cut.FindAll(Item)[0].Focus();
            cut.WaitForAssertion(() =>
                Assert.Contains("e-list-item-focused", cut.FindAll(Item)[0].ClassName));

            cut.Find(Root).TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0 });

            var rows = cut.FindAll(Item);
            Assert.DoesNotContain("e-list-item-focused", rows[0].ClassName);
            Assert.Equal("0", rows[0].GetAttribute("tabindex"));
            Assert.Equal("-1", rows[1].GetAttribute("tabindex"));
        }



        [Fact]
        public void T020_SingleMode_ArrowDown_SelectsActiveItem()
        {
            IEnumerable<KeyboardRow>? selected = null;
            var cut = RenderComponent<SfList<KeyboardRow>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[]
                {
                    new KeyboardRow("A"),
                    new KeyboardRow("B")
                })
                .Add(list => list.SelectedValueChanged, value => selected = value is null ? null : new[] { value }));

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

            Assert.Equal("B", selected?.Single().Text);
            Assert.Equal("true", cut.FindAll(Item)[1].GetAttribute("aria-selected"));
        }

        [Fact]
        public void T020_SingleMode_ArrowNavigationAnnouncesSelectedItem()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.SetupVoid("focus", _ => true).SetVoidResult();
            var cut = RenderComponent<SfList<KeyboardRow>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[]
                {
                    new KeyboardRow("A"),
                    new KeyboardRow("B")
                }));

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

            var announcement = cut.Find("[data-testid='list-announcement']");
            Assert.Equal("B selected, item 2", announcement.TextContent.Trim());
            Assert.Equal("status", announcement.GetAttribute("role"));
            Assert.Equal("polite", announcement.GetAttribute("aria-live"));
            Assert.Equal("true", announcement.GetAttribute("aria-atomic"));

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });

            Assert.Equal("A selected, item 1", announcement.TextContent.Trim());
            Assert.Equal("false", cut.FindAll(Item)[1].GetAttribute("aria-selected"));
            Assert.Equal("true", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
        }

        [Fact]
        public void T020_SingleMode_ArrowAtBoundaryAnnouncesNewSelection()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.SetupVoid("focus", _ => true).SetVoidResult();
            var cut = RenderComponent<SfList<KeyboardRow>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { new KeyboardRow("A") }));

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

            Assert.Equal(
                "A selected, item 1",
                cut.Find("[data-testid='list-announcement']").TextContent.Trim());
            Assert.Equal("true", cut.Find(Item).GetAttribute("aria-selected"));
        }

        [Fact]
        public void T021_AltArrowReorder_AnnouncesMovedItemAndPosition()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.SelectionMode, ListSelectionMode.None)
                .Add(list => list.DataSource, new[] { "A", "B", "C" }));

            cut.FindAll(Item)[0].Focus();
            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowUp", AltKey = true });

            Assert.Equal(new[] { "A", "B", "C" }, cut.FindAll(Item)
                .Select(row => row.QuerySelector("[data-testid='list-item-text']")?.TextContent ?? string.Empty)
                .ToArray());
            var announcement = cut.Find("[data-testid='list-announcement']");
            Assert.Empty(announcement.TextContent.Trim());

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown", AltKey = true });

            Assert.Equal("A moved to position 2 of 3", announcement.TextContent.Trim());

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown", AltKey = true });

            Assert.Equal(new[] { "B", "C", "A" }, cut.FindAll(Item)
                .Select(row => row.QuerySelector("[data-testid='list-item-text']")?.TextContent ?? string.Empty)
                .ToArray());
            Assert.Equal("A moved to position 3 of 3", announcement.TextContent.Trim());
        }

        [Fact]
        public void T020_MultipleMode_ShiftArrowDown_ExtendsSelection()
        {
            IEnumerable<KeyboardRow>? selected = null;
            var cut = RenderComponent<SfList<KeyboardRow>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, new[]
                {
                    new KeyboardRow("A"),
                    new KeyboardRow("B")
                })
                .Add(list => list.SelectedValuesChanged, value => selected = value));

            cut.FindAll(Item)[0].Click();
            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown", ShiftKey = true });

            Assert.Equal(2, selected?.Count());
            Assert.Equal("true", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
            Assert.Equal("true", cut.FindAll(Item)[1].GetAttribute("aria-selected"));
            Assert.Empty(cut.FindAll("[data-testid='list-announcement']"));
        }

        [Fact]
        public void T020_MultipleMode_ActiveFocusIsDistinctFromSelection_AndActivationKeepsSelectedClass()
        {
            var cut = RenderComponent<SfList<KeyboardRow>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, new[]
                {
                    new KeyboardRow("A"),
                    new KeyboardRow("B")
                }));

            var rows = cut.FindAll(Item);
            rows[0].Click();
            Assert.Contains("e-list-item-selected", cut.FindAll(Item)[0].ClassName);

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
            rows = cut.FindAll(Item);
            Assert.Contains("e-list-item-selected", rows[0].ClassName);
            Assert.DoesNotContain("e-list-item-focused", rows[0].ClassName);
            Assert.Contains("e-list-item-focused", rows[1].ClassName);
            Assert.DoesNotContain("e-list-item-selected", rows[1].ClassName);

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "Enter" });
            rows = cut.FindAll(Item);
            Assert.Contains("e-list-item-selected", rows[0].ClassName);
            Assert.Contains("e-list-item-selected", rows[1].ClassName);
            Assert.Contains("e-list-item-focused", rows[1].ClassName);
        }

        [Fact]
        public void T020_CheckMode_SpaceTogglesChecksWithoutChangingSelection()
        {
            IEnumerable<string>? selected = null;
            IEnumerable<string>? checks = null;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.SelectedValuesChanged, value => selected = value)
                .Add(list => list.CheckedValuesChanged, value => checks = value));

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = " " });

            Assert.Null(selected);
            Assert.Equal(new[] { "A" }, checks);
        }

        [Fact]
        public void T020_CheckMode_RowSpaceAnnouncesState_WithoutNativeCheckboxAnnouncement()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A" }));

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = " " });

            var status = Assert.Single(cut.FindAll("[role='status']"));
            Assert.Equal("A checked", status.TextContent);
            Assert.Contains("e-list-sr-only", status.ClassName);
            Assert.Equal("polite", status.GetAttribute("aria-live"));
            Assert.Equal("true", status.GetAttribute("aria-atomic"));

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = " " });
            Assert.Equal("A unchecked", cut.Find("[role='status']").TextContent);

            var checkbox = cut.Find("[data-testid='list-checkbox']");
            checkbox.KeyDown(new KeyboardEventArgs { Key = " " });
            checkbox.Change(true);
            Assert.Equal("A unchecked", cut.Find("[role='status']").TextContent);
        }

        [Fact]
        public void T020_NoCheckMode_SpaceActivatesActiveItem()
        {
            string? selected = null;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.CheckMode, ListCheckMode.None)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.SelectedValueChanged, value => selected = value));

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = " " });

            Assert.Equal("A", selected);
            Assert.Equal("true", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
        }

        [Fact]
        public void T020_Checkbox_ArrowDownMovesActiveRow()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.None)
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B" }));

            cut.Find("[data-testid='list-checkbox']")
                .KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

            Assert.Equal("-1", cut.FindAll(Item)[0].GetAttribute("tabindex"));
            Assert.Equal("0", cut.FindAll(Item)[1].GetAttribute("tabindex"));
        }

        [Fact]
        public async Task T022_Nested_RightArrow_ExpandsFocusedParentAndKeepsFocus()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.Setup<bool>("isRtl", _ => true).SetResult(false);
            NestedKeyboardRow parent = new("Parent", new NestedKeyboardRow("Child"));
            var cut = RenderNestedList(parent);
            var parentRow = cut.Find(Item);

            Assert.Equal("tree", cut.Find(Root).GetAttribute("role"));
            Assert.Equal("treeitem", parentRow.GetAttribute("role"));
            Assert.Equal("false", parentRow.GetAttribute("aria-expanded"));

            parentRow.Focus();
            await cut.Find(Root).TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowRight" });

            Assert.Equal("true", cut.Find(Item).GetAttribute("aria-expanded"));
            Assert.Equal("0", cut.Find(Item).GetAttribute("tabindex"));
            Assert.Contains("e-list-item-focused", cut.Find(Item).ClassName);
            Assert.Equal(2, cut.FindAll(Item).Count);
            var expandedParent = cut.Find(Item);
            var childGroup = cut.Find("[data-testid='list-nested']");
            string? childGroupId = childGroup.GetAttribute("id");
            Assert.Equal("group", childGroup.GetAttribute("role"));
            Assert.False(string.IsNullOrWhiteSpace(childGroupId));
            Assert.Equal(childGroupId, expandedParent.GetAttribute("aria-owns"));
        }

        [Fact]
        public async Task T022_Nested_LeftArrow_CollapsesFocusedParentAndKeepsFocus()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.Setup<bool>("isRtl", _ => true).SetResult(false);
            NestedKeyboardRow parent = new("Parent", new NestedKeyboardRow("Child"));
            var cut = RenderNestedList(parent);
            await cut.Find("[data-testid='list-expand']").TriggerEventAsync("onclick", new MouseEventArgs());
            cut.Find(Item).Focus();

            await cut.Find(Root).TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowLeft" });

            Assert.Equal("false", cut.Find(Item).GetAttribute("aria-expanded"));
            Assert.Equal("0", cut.Find(Item).GetAttribute("tabindex"));
            Assert.Contains("e-list-item-focused", cut.Find(Item).ClassName);
            Assert.Single(cut.FindAll(Item));
        }

        [Fact]
        public async Task T029_RTL_LeftArrowExpandsFocusedParentAndKeepsFocus()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.Setup<bool>("isRtl", _ => true).SetResult(true);
            NestedKeyboardRow parent = new("Parent", new NestedKeyboardRow("Child"));
            var cut = RenderNestedList(parent);
            var parentRow = cut.Find(Item);

            parentRow.Focus();
            await cut.Find(Root).TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowLeft" });

            Assert.Equal("true", cut.Find(Item).GetAttribute("aria-expanded"));
            Assert.Equal("0", cut.Find(Item).GetAttribute("tabindex"));
            Assert.Contains("e-list-item-focused", cut.Find(Item).ClassName);
            Assert.Equal(2, cut.FindAll(Item).Count);
        }

        [Fact]
        public async Task T029_RTL_RightArrowCollapsesFocusedParentAndKeepsFocus()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.Setup<bool>("isRtl", _ => true).SetResult(true);
            NestedKeyboardRow parent = new("Parent", new NestedKeyboardRow("Child"));
            var cut = RenderNestedList(parent);
            await cut.Find("[data-testid='list-expand']").TriggerEventAsync("onclick", new MouseEventArgs());
            cut.Find(Item).Focus();

            await cut.Find(Root).TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowRight" });

            Assert.Equal("false", cut.Find(Item).GetAttribute("aria-expanded"));
            Assert.Equal("0", cut.Find(Item).GetAttribute("tabindex"));
            Assert.Contains("e-list-item-focused", cut.Find(Item).ClassName);
            Assert.Single(cut.FindAll(Item));
        }

        [Fact]
        public async Task T029_RTL_LeftArrow_DelayedDirectionInterop_ExpandsFocusedParent()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            var rtlLookup = module.Setup<bool>("isRtl", _ => true);
            NestedKeyboardRow parent = new("Parent", new NestedKeyboardRow("Child"));
            var cut = RenderNestedList(parent);
            cut.Find(Item).Focus();

            Task keyDown = cut.Find(Root).TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowLeft" });
            await Task.Run(() => rtlLookup.SetResult(true));
            await keyDown;

            Assert.Equal("true", cut.Find(Item).GetAttribute("aria-expanded"));
            Assert.Equal(2, cut.FindAll(Item).Count);
            Assert.Equal("0", cut.Find(Item).GetAttribute("tabindex"));
        }

        [Fact]
        public async Task T029_RTL_RightArrow_DelayedDirectionInterop_CollapsesFocusedParent()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            var rtlLookup = module.Setup<bool>("isRtl", _ => true);
            NestedKeyboardRow parent = new("Parent", new NestedKeyboardRow("Child"));
            var cut = RenderNestedList(parent);
            await cut.Find("[data-testid='list-expand']").TriggerEventAsync("onclick", new MouseEventArgs());
            cut.Find(Item).Focus();

            Task keyDown = cut.Find(Root).TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowRight" });
            await Task.Run(() => rtlLookup.SetResult(true));
            await keyDown;

            Assert.Equal("false", cut.Find(Item).GetAttribute("aria-expanded"));
            Assert.Single(cut.FindAll(Item));
            Assert.Equal("0", cut.Find(Item).GetAttribute("tabindex"));
        }

        [Fact]
        public async Task T022_Nested_EnterAndSpace_DoNotExpandParent()
        {
            NestedKeyboardRow parent = new("Parent", new NestedKeyboardRow("Child"));
            var cut = RenderNestedList(parent);
            cut.Find(Item).Focus();

            await cut.Find(Root).TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "Enter" });
            await cut.Find(Root).TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = " " });

            Assert.Equal("false", cut.Find(Item).GetAttribute("aria-expanded"));
            Assert.Single(cut.FindAll(Item));
        }

        [Fact]
        public async Task T022_Nested_Checkbox_RetainsKeyboardControlAndCallback()
        {
            NestedKeyboardRow parent = new("Parent", new NestedKeyboardRow("Child"));
            int changeCount = 0;
            var cut = RenderComponent<SfList<NestedKeyboardRow>>(parameters => parameters
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { parent })
                .Add(list => list.TextSelector, item => item.Text)
                .Add(list => list.ChildItemsSelector, item => item.Children)
                .Add(list => list.CheckedValuesChanged, _ => changeCount++));
            var checkbox = cut.Find("[data-testid='list-checkbox']");

            Assert.Equal("checkbox", checkbox.GetAttribute("type"));
            Assert.Null(checkbox.GetAttribute("tabindex"));

            await checkbox.TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = " " });
            checkbox.Change(true);

            Assert.Equal(1, changeCount);
            Assert.Equal("true", checkbox.GetAttribute("aria-checked"));
            Assert.Single(cut.FindAll(Item));
        }

        [Fact]
        public void T022_FlatList_RetainsListboxSemantics()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.DataSource, new[] { "A", "B" }));

            Assert.Equal("listbox", cut.Find(Root).GetAttribute("role"));
            Assert.All(cut.FindAll(Item), row =>
            {
                Assert.Equal("option", row.GetAttribute("role"));
                Assert.Null(row.GetAttribute("aria-expanded"));
            });
        }

        [Fact]
        public void T029_FlatHorizontalArrows_DoNotQueryDirection()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.Setup<bool>("isRtl", _ => true).SetResult(true);
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.DataSource, new[] { "A", "B" }));

            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });

            Assert.DoesNotContain(module.Invocations,
                invocation => invocation.Identifier == "isRtl");
        }

        [Fact]
        public void T021_DataBound_SpaceTogglesFocusedCheckOnce_AndEnablesScrollPrevention()
        {
            int changeCount = 0;
            IEnumerable<string>? checks = null;
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.SetupVoid("preventSpaceScroll", _ => true).SetVoidResult();
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.CheckedValuesChanged, value =>
                {
                    changeCount++;
                    checks = value;
                }));

            cut.FindAll(Item)[0].Focus();
            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = " " });

            Assert.Equal(1, changeCount);
            Assert.NotNull(checks);
            Assert.Equal(new[] { "A" }, checks);
            Assert.Equal("true", cut.FindAll("[data-testid='list-checkbox']")[0].GetAttribute("aria-checked"));
            var preventSpaceScroll = Assert.Single(module.Invocations
                .Where(invocation => invocation.Identifier == "preventSpaceScroll"));
            Assert.Equal(cut.Find(Root).GetAttribute("id"), preventSpaceScroll.Arguments[0]);
        }



        [Fact]
        public void T021_Checklist_RetriesScrollPreventionAfterInteropFailure()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.SetupVoid("preventSpaceScroll", _ => true)
                .SetException(new JSDisconnectedException("The circuit is reconnecting."));
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B" }));

            Assert.Single(module.Invocations.Where(invocation => invocation.Identifier == "preventSpaceScroll"));

            cut.FindAll(Item)[0].Click();

            Assert.Equal(2, module.Invocations.Count(invocation => invocation.Identifier == "preventSpaceScroll"));
        }

        [Fact]
        public void T021_Checkbox_SpaceUsesNativeChangeWithoutListKeyToggle()
        {
            int changeCount = 0;
            IEnumerable<string>? checks = null;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.CheckedValuesChanged, value =>
                {
                    changeCount++;
                    checks = value;
                }));
            var checkbox = cut.Find("[data-testid='list-checkbox']");

            checkbox.KeyDown(new KeyboardEventArgs { Key = " " });

            Assert.Equal(0, changeCount);
            checkbox.Change(true);

            Assert.Equal(1, changeCount);
            Assert.NotNull(checks);
            Assert.Equal(new[] { "A" }, checks);
        }

        private IRenderedComponent<SfList<NestedKeyboardRow>> RenderNestedList(NestedKeyboardRow parent)
        {
            return RenderComponent<SfList<NestedKeyboardRow>>(parameters => parameters
                .Add(list => list.DataSource, new[] { parent })
                .Add(list => list.TextSelector, item => item.Text)
                .Add(list => list.ChildItemsSelector, item => item.Children));
        }

        private sealed class NestedKeyboardRow
        {
            public NestedKeyboardRow(string text, params NestedKeyboardRow[] children)
            {
                Text = text;
                Children = children;
            }

            public string Text { get; }

            public IReadOnlyList<NestedKeyboardRow> Children { get; }
        }

        private sealed class KeyboardRow
        {
            public KeyboardRow(string text, string? group = null)
            {
                Text = text;
                Group = group;
            }

            public string Text { get; }

            public string? Group { get; }

            public override string ToString() => "Duplicate";
        }
    }
}
