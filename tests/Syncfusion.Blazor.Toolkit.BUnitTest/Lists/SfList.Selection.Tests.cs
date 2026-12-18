using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListSelectionTests : BunitTestContext
    {
        private const string Item = "[data-testid='list-item']";
        private const string Root = "[data-testid='list-root']";

        [Fact]
        public void U043_Multiple_SelectsMany()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B" }));
            cut.FindAll(Item)[0].Click();
            cut.FindAll(Item)[1].Click();
            Assert.Equal(2, cut.FindAll(Item).Count(node => node.GetAttribute("aria-selected") == "true"));
        }

        [Fact]
        public void U044_SelectedValue_BindUpdates()
        {
            string? bound = null;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.SelectedValueChanged, value => bound = value));
            cut.FindAll(Item)[1].Click();
            Assert.Equal("B", bound);
        }

        [Fact]
        public void U045_SelectedValues_SnapshotsInput()
        {
            var source = new List<string> { "A" };
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.SelectedValues, source));
            source.Add("B");
            cut.Render();
            Assert.NotEqual("true", cut.FindAll(Item)[1].GetAttribute("aria-selected"));
        }

        [Fact]
        public void U046_ChangingRunsBeforeCommit()
        {
            var order = new List<string>();
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.SelectionChanging, _ => order.Add("changing"))
                .Add(list => list.SelectionChanged, _ => order.Add("changed")));
            cut.Find(Item).Click();
            Assert.Equal(new[] { "changing", "changed" }, order);
        }

        [Fact]
        public void U047_CancelBlocksChanged()
        {
            int changed = 0;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.SelectionChanging, args => args.Cancel = true)
                .Add(list => list.SelectionChanged, _ => changed++));
            cut.Find(Item).Click();
            Assert.Equal(0, changed);
            Assert.NotEqual("true", cut.Find(Item).GetAttribute("aria-selected"));
        }

        [Fact]
        public void U049_DisabledNeverSelected()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.DisabledSelector, _ => true));
            cut.Find(Item).Click();
            Assert.NotEqual("true", cut.Find(Item).GetAttribute("aria-selected"));
        }

        [Fact]
        public void U050_ShiftRange_SkipsDisabled()
        {
            var cut = RenderComponent<SfList<Probe>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, new[] { new Probe("A", false), new Probe("B", true), new Probe("C", false) })
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.DisabledSelector, item => item.Disabled));
            cut.FindAll(Item)[0].Click();
            cut.FindAll(Item)[2].Click(new MouseEventArgs { ShiftKey = true });
            Assert.Equal("true", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
            Assert.NotEqual("true", cut.FindAll(Item)[1].GetAttribute("aria-selected"));
            Assert.Equal("true", cut.FindAll(Item)[2].GetAttribute("aria-selected"));
        }

        [Fact]
        public void U051_CtrlTogglesOnlyInMultiple()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B" }));
            cut.FindAll(Item)[0].Click(new MouseEventArgs { CtrlKey = true });
            cut.FindAll(Item)[0].Click(new MouseEventArgs { CtrlKey = true });
            Assert.NotEqual("true", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
        }

        [Fact]
        public void U052_SelectAll_OnlyMultiple()
        {
            var multiple = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.DisabledSelector, item => item == "B"));
            multiple.Instance.SelectAll();
            Assert.Equal("true", multiple.FindAll(Item)[0].GetAttribute("aria-selected"));
            Assert.NotEqual("true", multiple.FindAll(Item)[1].GetAttribute("aria-selected"));
            var single = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A" }));
            single.Instance.SelectAll();
            Assert.NotEqual("true", single.Find(Item).GetAttribute("aria-selected"));
        }

        [Fact]
        public void SelectAll_NestedSelector_SelectsEveryEnabledDescendant()
        {
            IReadOnlyList<NestedProbe>? selected = null;
            var source = new[]
            {
                new NestedProbe("P1", false,
                [
                    new NestedProbe("C1", false,
                    [
                        new NestedProbe("G1", false, [])
                    ]),
                    new NestedProbe("C2", true, [])
                ]),
                new NestedProbe("P2", false, [])
            };
            var cut = RenderComponent<SfList<NestedProbe>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, source)
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.ChildItemsSelector, item => item.Children)
                .Add(list => list.DisabledSelector, item => item.Disabled)
                .Add(list => list.SelectedValuesChanged, values => selected = values?.ToArray()));

            cut.Instance.SelectAll();

            Assert.Equal(new[] { "P1", "C1", "G1", "P2" }, selected?.Select(item => item.Name));
            Assert.DoesNotContain(selected ?? [], item => item.Name == "C2");
        }

        [Fact]
        public void SelectAll_NestedField_SelectsEveryEnabledDescendant()
        {
            IReadOnlyList<NestedProbe>? selected = null;
            var source = new[]
            {
                new NestedProbe("P1", false,
                [
                    new NestedProbe("C1", false,
                    [
                        new NestedProbe("G1", false, [])
                    ])
                ])
            };
            var cut = RenderComponent<SfList<NestedProbe>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Multiple)
                .Add(list => list.DataSource, source)
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.ChildItemsField, nameof(NestedProbe.Children))
                .Add(list => list.DisabledSelector, item => item.Disabled)
                .Add(list => list.SelectedValuesChanged, values => selected = values?.ToArray()));

            cut.Instance.SelectAll();

            Assert.Equal(new[] { "P1", "C1", "G1" }, selected?.Select(item => item.Name));
        }

        [Fact]
        public void U053_ClearSelection_NoOpWhenNone()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.None)
                .Add(list => list.DataSource, new[] { "A" }));
            cut.Instance.ClearSelection();
            Assert.Null(cut.Find(Item).GetAttribute("aria-selected"));
        }

        [Fact]
        public void U054_ControlledValue_NotOverwritten()
        {
            var host = RenderComponent<ControlledSelectionHost>(parameters => parameters.Add(component => component.Initial, new[] { "A" }));
            host.FindAll(Item)[1].Click();
            Assert.Equal(1, host.Instance.BindCount);
            Assert.Equal("true", host.FindAll(Item)[0].GetAttribute("aria-selected"));
            Assert.Equal("true", host.FindAll(Item)[1].GetAttribute("aria-selected"));
        }

        [Fact]
        public void U055_SelectionSurvivesRefreshByKey()
        {
            var cut = RenderComponent<SfList<Probe>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { new Probe("A", false) })
                .Add(list => list.ItemKey, item => item.Name)
                .Add(list => list.TextSelector, item => item.Name));
            cut.Find(Item).Click();
            cut.SetParametersAndRender(parameters => parameters.Add(list => list.DataSource, new[] { new Probe("A", false) }));
            Assert.Equal("true", cut.Find(Item).GetAttribute("aria-selected"));
        }

        [Fact]
        public void U056_SingleClearsOnlyThroughApi()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A", "B" }));
            cut.FindAll(Item)[0].Click();
            cut.FindAll(Item)[0].Click();
            Assert.Equal("true", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
            cut.Instance.ClearSelection();
            Assert.NotEqual("true", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
        }

        [Fact]
        public void U057_OnItemClick_IncludesItem()
        {
            string? seen = null;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.OnItemClick, args => seen = args.Item));
            cut.Find(Item).Click();
            Assert.Equal("A", seen);
        }

        [Fact]
        public void U059_LoadingSuppressesActivation()
        {
            int clicks = 0;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.IsLoading, true)
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.OnItemClick, _ => clicks++));
            Assert.Empty(cut.FindAll(Item));
            Assert.Equal(0, clicks);
        }

        [Fact]
        public void U060_EventOrder()
        {
            var order = new List<string>();
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.SelectionChanging, _ => order.Add("changing"))
                .Add(list => list.SelectedValueChanged, _ => order.Add("bind"))
                .Add(list => list.SelectionChanged, _ => order.Add("changed")));
            cut.Find(Item).Click();
            Assert.Equal(new[] { "changing", "bind", "changed" }, order);
        }

        public sealed record Probe(string Name, bool Disabled);

        public sealed record NestedProbe(string Name, bool Disabled, List<NestedProbe> Children);
    }
}
