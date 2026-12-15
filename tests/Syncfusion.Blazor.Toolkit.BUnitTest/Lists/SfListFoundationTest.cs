using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Syncfusion.Blazor.Toolkit;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    [Collection("SfList persistence environment")]
    public class SfListFoundationTest : BunitTestContext
    {
        private const string Root = "[data-testid='list-root']";
        private const string Item = "[data-testid='list-item']";

        [Fact]
        public void U001_NullDataSource_ShowsEmpty()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.None));
            var empty = cut.Find("[data-testid='list-empty']");

            Assert.Equal("status", empty.GetAttribute("role"));
            Assert.Equal("polite", empty.GetAttribute("aria-live"));
            Assert.Contains("No items to display.", empty.TextContent);
            Assert.Null(cut.Find(Root).GetAttribute("role"));
            Assert.DoesNotContain(
                cut.FindAll("[role='list'], [role='listbox'], [role='tree'], [role='grid']"),
                collection => collection.QuerySelector("[data-testid='list-empty']") is not null);
        }

        [Fact]
        public void EmptyTemplate_RendersInsidePoliteStatusOutsideCollection()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.EmptyTemplate, builder => builder.AddContent(0, "Custom empty")));
            var empty = cut.Find("[data-testid='list-empty']");

            Assert.Equal("status", empty.GetAttribute("role"));
            Assert.Equal("polite", empty.GetAttribute("aria-live"));
            Assert.Equal("Custom empty", empty.TextContent);
            Assert.DoesNotContain(
                cut.FindAll("[role='list'], [role='listbox'], [role='tree'], [role='grid']"),
                collection => collection.QuerySelector("[data-testid='list-empty']") is not null);
        }

        [Fact]
        public void U002_ErrorWinsOverLoading()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.IsLoading, true)
                .Add(list => list.HasError, true)
                .Add(list => list.DataSource, new[] { "A" }));
            Assert.NotNull(cut.Find("[data-testid='list-error']"));
            Assert.Empty(cut.FindAll(Item));
        }

        [Fact]
        public void U006_SelectorWinsOverField()
        {
            var cut = RenderComponent<SfList<ListProbe>>(parameters => parameters
                .Add(list => list.DataSource, new[] { new ListProbe("id", "Field", "Selector") })
                .Add(list => list.TextField, nameof(ListProbe.FieldText))
                .Add(list => list.TextSelector, item => item.SelectorText));
            Assert.Equal("Selector", cut.Find("[data-testid='list-item-text']").TextContent);
        }

        [Fact]
        public void U042_SingleSelect_SetsOptionRole()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A", "B" }));
            Assert.Equal("listbox", cut.Find(Root).GetAttribute("role"));
            Assert.Equal("option", cut.Find(Item).GetAttribute("role"));
            cut.FindAll(Item)[1].Click();
            Assert.Contains("e-list-item-selected", cut.FindAll(Item)[1].ClassName);
        }

        [Fact]
        public void ItemTemplate_ContentClick_SelectsTheContainingRow()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.Setup<bool>("isInteractiveTemplateClick", _ => true).SetResult(false);
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.ItemTemplate, item => builder =>
                {
                    builder.OpenElement(0, "span");
                    builder.AddAttribute(1, "data-testid", "item-template-content");
                    builder.AddContent(2, item);
                    builder.CloseElement();
                }));

            cut.FindAll("[data-testid='item-template-content']")[1].Click();

            Assert.Equal("false", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
            Assert.Equal("true", cut.FindAll(Item)[1].GetAttribute("aria-selected"));
        }

        [Fact]
        public async Task ItemTemplate_DelayedInterop_InvokesSelectionChangingOnRendererDispatcher()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            var hitTest = module.Setup<bool>("isInteractiveTemplateClick", _ => true);
            var host = RenderComponent<SelectionChangingHost>();

            Task click = host.Find("[data-testid='item-template-content']").ClickAsync(new MouseEventArgs());
            await Task.Run(() => hitTest.SetResult(false));
            await click;

            Assert.Equal(1, host.Instance.SelectionChangingCount);
            Assert.Equal("true", host.FindAll(Item)[0].GetAttribute("aria-selected"));
        }

        [Fact]
        public void U061_CheckDoesNotSelect()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.SelectionMode, ListSelectionMode.None)
                .Add(list => list.DataSource, new[] { "A" }));
            cut.Find("[data-testid='list-checkbox']").Change(true);
            Assert.DoesNotContain("e-list-item-selected", cut.Find(Item).ClassName);
            Assert.Contains("e-list-item-checked", cut.Find(Item).ClassName);
        }

        [Fact]
        public void U200_FilteringOff_ShowsEveryItem()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.DataSource, new[] { "Alpha", "Beta" })
                .Add(list => list.Query, "Alpha"));
            Assert.Empty(cut.FindAll("[data-testid='list-filter']"));
            Assert.Equal(2, cut.FindAll(Item).Count);
        }

        [Fact]
        public void U201_QueryFiltersBeforeRender()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.Query, "be")
                .Add(list => list.DataSource, new[] { "Alpha", "Beta" }));
            Assert.Equal("Beta", cut.Find("[data-testid='list-item-text']").TextContent);
        }

        [Fact]
        public void U202_FilteringToNoResults_UpdatesPersistentAnnouncement()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.SelectionMode, ListSelectionMode.None)
                .Add(list => list.DataSource, new[] { "Apple", "Banana" }));
            var announcement = cut.Find("[data-testid='filter-announcement']");

            Assert.Empty(announcement.TextContent.Trim());

            cut.Find("[data-testid='list-filter']")
                .TriggerEvent("oninput", new ChangeEventArgs { Value = "1" });

            Assert.Equal("No items to display.", announcement.TextContent.Trim());
            Assert.Equal("No items to display.", cut.Find("[data-testid='list-empty']").TextContent.Trim());
            Assert.Null(cut.Find("[data-testid='list-empty']").GetAttribute("role"));
        }

        [Fact]
        public void U211_ReorderDoesNotMutateSource()
        {
            string[] source = ["A", "B", "C"];
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, source));
            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown", AltKey = true });
            Assert.Equal(new[] { "A", "B", "C" }, source);
            Assert.Equal("B", cut.FindAll("[data-testid='list-item-text']")[0].TextContent);
        }

        public sealed record ListProbe(string Id, string FieldText, string SelectorText);

        [Fact]
        public void UF3_SingleReactivation_DoesNotRaiseOrRebuild()
        {
            int changing = 0;
            int changed = 0;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.SelectionChanging, _ => changing++)
                .Add(list => list.SelectionChanged, _ => changed++));
            cut.FindAll(Item)[0].Click();
            int afterFirstChanging = changing;
            int afterFirstChanged = changed;
            string selectedClass = cut.FindAll(Item)[0].ClassName;
            cut.FindAll(Item)[0].Click();
            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "Enter" });
            var item = cut.FindAll(Item)[0];
            Assert.Equal(afterFirstChanging, changing);
            Assert.Equal(afterFirstChanged, changed);
            Assert.Equal("true", item.GetAttribute("aria-selected"));
            Assert.Contains("e-list-item-selected", item.ClassName);
            Assert.Equal(selectedClass, item.ClassName);
            Assert.Equal(1, cut.FindAll(Item).Count(node => node.ClassName.Contains("e-list-item-selected")));
        }

        [Fact]
        public void UF11_SingleEntries_KeepOneItemSet()
        {
            int changing = 0;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A", "B", "C" })
                .Add(list => list.SelectionChanging, _ => changing++));
            cut.FindAll(Item)[0].Click();
            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
            int afterMove = changing;
            cut.Find(Root).KeyDown(new KeyboardEventArgs { Key = "Enter" });
            Assert.Equal(afterMove, changing);
            Assert.Equal(1, cut.FindAll(Item).Count(node => node.GetAttribute("aria-selected") == "true"));
            Assert.DoesNotContain(cut.FindAll(Item), node => node.GetAttribute("aria-selected") == "false" && node.ClassName.Contains("e-list-item-selected"));
        }

        [Fact]
        public void UF4_MultiplePlainClick_TogglesWithoutModifier()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B" }));
            cut.FindAll(Item)[0].Click();
            Assert.Equal("true", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
            cut.FindAll(Item)[0].Click();
            Assert.NotEqual("true", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
            Assert.DoesNotContain("e-list-item-selected", cut.FindAll(Item)[0].ClassName);
        }

        [Fact]
        public void UF5_CheckDoesNotChangeSelection()
        {
            IEnumerable<string>? selected = null;
            IEnumerable<string>? checks = null;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.SelectedValuesChanged, value => selected = value)
                .Add(list => list.CheckedValuesChanged, value => checks = value));
            cut.Find("[data-testid='list-checkbox']").Change(true);
            Assert.Null(selected);
            Assert.NotNull(checks);
            Assert.NotEqual("true", cut.Find(Item).GetAttribute("aria-selected"));
            cut.Find(Item).Click();
            Assert.Equal("true", cut.Find(Item).GetAttribute("aria-selected"));
            Assert.Contains("A", checks!);
        }

        [Fact]
        public void UF6_UncontrolledPath_DoesNotEnumerateIncoming()
        {
            var incoming = new CountingEnumerable<string>(new[] { "C" });
            var host = RenderComponent<UncontrolledRerenderHost>(parameters => parameters
                .Add(component => component.Incoming, incoming)
                .Add(component => component.Generation, 1));
            var list = host.FindComponent<SfList<string>>();
            list.Find(Item).Click();
            int afterClick = incoming.EnumerationCount;
            host.SetParametersAndRender(parameters => parameters
                .Add(component => component.Incoming, incoming)
                .Add(component => component.Generation, 2));
            Assert.Equal(afterClick, incoming.EnumerationCount);
            Assert.Contains("e-list-item-selected", host.Find(Item).ClassName);
        }

        [Fact]
        public void UF6_EquivalentReorderedKeySet_DoesNotMutateOrCallback()
        {
            var first = new CountingEnumerable<string>(new[] { "A", "B" });
            var host = RenderComponent<ControlledSelectionHost>(parameters => parameters
                .Add(component => component.Initial, first));
            int afterLock = first.EnumerationCount;
            var reordered = new CountingEnumerable<string>(new[] { "B", "A" });
            host.Instance.Replace(reordered);
            host.Render();
            Assert.True(reordered.EnumerationCount <= 1);
            Assert.Equal(0, host.Instance.BindCount);
            Assert.Equal(2, host.FindAll(Item).Count(node => node.GetAttribute("aria-selected") == "true"));
            Assert.True(afterLock >= 0);
        }

        [Fact]
        public void UF6_DifferentControlledKeySet_ReplacesWithoutCallback()
        {
            var host = RenderComponent<ControlledSelectionHost>(parameters => parameters
                .Add(component => component.Initial, new[] { "A" }));
            host.Instance.Replace(new[] { "B" });
            host.Render();
            Assert.Equal(0, host.Instance.BindCount);
            Assert.NotEqual("true", host.FindAll(Item)[0].GetAttribute("aria-selected"));
            Assert.Equal("true", host.FindAll(Item)[1].GetAttribute("aria-selected"));
        }

        [Fact]
        public void UF7_SyncIsSilent_PublicPipelineStillCallbacks()
        {
            int selectedChanged = 0;
            int valuesChanged = 0;
            int checksChanged = 0;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.SelectedValues, new[] { "A" })
                .Add(list => list.SelectedValuesChanged, _ => valuesChanged++)
                .Add(list => list.CheckedValues, new[] { "A" })
                .Add(list => list.CheckedValuesChanged, _ => checksChanged++));
            cut.SetParametersAndRender(parameters => parameters
                .Add(list => list.SelectedValues, new[] { "B", "A" })
                .Add(list => list.CheckedValues, new[] { "A" }));
            Assert.Equal(0, valuesChanged);
            Assert.Equal(0, checksChanged);
            cut.FindAll(Item)[1].Click();
            Assert.True(valuesChanged > 0);
            cut.Instance.ClearSelection();
            cut.Instance.SelectAll();
            var single = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.SelectedValueChanged, _ => selectedChanged++));
            single.Find(Item).Click();
            Assert.True(selectedChanged > 0);
        }

        [Fact]
        public void UF10_NestedInteractive_StaysTabbableAndDoesNotSelect()
        {
            var module = JSInterop.SetupModule("./_content/Syncfusion.Blazor.Toolkit/scripts/list.js");
            module.Setup<bool>("isInteractiveTemplateClick", _ => true).SetResult(true);
            var host = RenderComponent<NestedInteractiveHost>();
            var button = host.Find("[data-testid='nested-button']");
            var link = host.Find("[data-testid='nested-link']");
            Assert.Equal("0", button.GetAttribute("tabindex") ?? "0");
            Assert.Equal("0", link.GetAttribute("tabindex") ?? "0");
            button.Click();
            link.Click();
            host.Find("[data-testid='nested-checkbox']").Change(true);
            Assert.Equal(1, host.Instance.ButtonClicks);
            Assert.True(host.Instance.BoxChecked);
            Assert.NotEqual("true", host.Find(Item).GetAttribute("aria-selected"));
        }

        [Fact]
        public void UF12_StaticRender_DoesNotCallStorage()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.Id, "static-list")
                .Add(list => list.SelectionMode, ListSelectionMode.None)
                .Add(list => list.EnablePersistence, true)
                .Add(list => list.DataSource, new[] { "A" }));
            Assert.Equal("list", cut.Find(Root).GetAttribute("role"));
            Assert.NotEmpty(cut.FindAll(Item));
            Assert.Empty(JSInterop.Invocations.Where(call =>
                call.Identifier.Contains("localStorage", StringComparison.OrdinalIgnoreCase)
                || call.Identifier.Contains("LocalStorage", StringComparison.Ordinal)
                || call.Identifier.Contains("sessionStorage", StringComparison.OrdinalIgnoreCase)));
        }
    }
}
