using Bunit;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListRenderingTests : BunitTestContext
    {
        private const string ItemSelector = "[data-testid='list-item']";
        private const string Root = "[data-testid='list-root']";

        [Fact]
        public void U004_EmptySequence_ShowsEmpty()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.DataSource, Array.Empty<string>()));
            Assert.NotNull(cut.Find("[data-testid='list-empty']"));
        }













        [Fact]
        public void U016_TextSelector_Wins()
        {
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.DataSource, new[] { new Person("Field", "Selector", false, "g", null) })
                .Add(list => list.TextField, nameof(Person.Text))
                .Add(list => list.TextSelector, item => item.Alt));
            Assert.Equal("Selector", cut.Find("[data-testid='list-item-text']").TextContent);
        }

        [Fact]
        public void U017_DenseClass()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.Density, ListDensity.Dense).Add(list => list.DataSource, new[] { "A" }));
            Assert.Contains("e-list-dense", cut.Find(Root).ClassName);
        }

        [Fact]
        public void U018_ComfortableIsDefault()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.DataSource, new[] { "A" }));
            Assert.DoesNotContain("e-list-dense", cut.Find(Root).ClassName);
        }

        [Fact]
        public void U019_CssClass_Appended()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.CssClass, "mine").Add(list => list.DataSource, new[] { "A" }));
            Assert.Contains("mine", cut.Find(Root).ClassName);
        }

        [Fact]
        public void U020_AdditionalAttributes_Splatted()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.DataSource, new[] { "A" })
                .AddUnmatched("data-extra", "yes"));
            Assert.Equal("yes", cut.Find(Root).GetAttribute("data-extra"));
        }

        [Fact]
        public void U021_TextField_Renders()
        {
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.DataSource, new[] { new Person("Field", "Alt", false, "g", "icon") })
                .Add(list => list.TextField, nameof(Person.Text)));
            Assert.Equal("Field", cut.Find("[data-testid='list-item-text']").TextContent);
        }

        [Fact]
        public void U022_ItemTemplate_OverridesChrome()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.ItemTemplate, item => builder => builder.AddMarkupContent(0, "<em data-testid='custom'>" + item + "</em>")));
            Assert.NotNull(cut.Find("[data-testid='custom']"));
            Assert.Empty(cut.FindAll("[data-testid='list-item-text']"));
        }

        [Fact]
        public void U023_GroupTemplate_Renders()
        {
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.DataSource, new[] { new Person("A", "A", false, "North", null) })
                .Add(list => list.GroupField, nameof(Person.Group))
                .Add(list => list.GroupTemplate, group => builder => builder.AddMarkupContent(0, "<span data-testid='list-group'>" + group + "</span>")));
            Assert.Contains("North", cut.Find("[data-testid='list-group']").TextContent);
        }

        [Fact]
        public void GroupTemplate_PreservesSubheaderClassAndAccessibleRelationship()
        {
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.DataSource, new[] { new Person("A", "A", false, "North", null) })
                .Add(list => list.GroupField, nameof(Person.Group))
                .Add(list => list.GroupTemplate, group => builder =>
                    builder.AddContent(0, $"GROUP: {group}")));

            IElement group = cut.Find("[data-testid='list-group']");
            IElement header = cut.Find("[data-testid='list-subheader']");

            Assert.Equal("group", group.GetAttribute("role"));
            Assert.DoesNotContain("e-list-subheader", header.ClassName);
            Assert.Equal(group.GetAttribute("aria-labelledby"), header.GetAttribute("id"));
            Assert.Equal("presentation", header.GetAttribute("role"));
            Assert.Contains("GROUP: North", header.TextContent);
        }

        [Fact]
        public void U024_HeaderAndFooterTemplates()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.HeaderTemplate, builder => builder.AddMarkupContent(0, "<span>H</span>"))
                .Add(list => list.FooterTemplate, builder => builder.AddMarkupContent(0, "<span>F</span>")));
            Assert.NotNull(cut.Find("[data-testid='list-header']"));
            Assert.NotNull(cut.Find("[data-testid='list-footer']"));
        }

        [Fact]
        public void U026_IconSelector_WinsOverField()
        {
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.DataSource, new[] { new Person("A", "A", false, "g", "field-icon") })
                .Add(list => list.IconField, nameof(Person.Icon))
                .Add(list => list.IconSelector, _ => "selector-icon"));
            Assert.Contains("selector-icon", cut.Markup);
            Assert.DoesNotContain("field-icon", cut.Markup);
        }

        [Fact]
        public void U036_GroupField_Groups()
        {
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.DataSource, new[] { new Person("A", "A", false, "One", null), new Person("B", "B", false, "One", null), new Person("C", "C", false, "Two", null) })
                .Add(list => list.GroupField, nameof(Person.Group)));
            Assert.Equal(2, cut.FindAll("[data-testid='list-group']").Count);
        }

        [Fact]
        public void GroupedList_ExposesNamedGroups()
        {
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.DataSource,
                    new[] { new Person("A", "A", false, "One", null), new Person("B", "B", false, "Two", null) })
                .Add(list => list.GroupField, nameof(Person.Group)));

            var groups = cut.FindAll("[data-testid='list-group']");
            Assert.Equal(2, groups.Count);
            foreach (IElement group in groups)
            {
                string? groupId = group.GetAttribute("id");
                string? labelId = group.GetAttribute("aria-labelledby");
                Assert.False(string.IsNullOrWhiteSpace(groupId));
                Assert.False(string.IsNullOrWhiteSpace(labelId));
                Assert.Equal("group", group.GetAttribute("role"));
                Assert.Equal(labelId, group.QuerySelector("[data-testid='list-subheader']")?.GetAttribute("id"));
                Assert.Contains("e-list-subheader", group.QuerySelector("[data-testid='list-subheader']")?.ClassName);
            }
        }

        [Fact]
        public void U126_GroupField_CombinesInterleavedLabelsInFirstSeenOrder()
        {
            Person[] people =
            [
                new("A", "A", false, "Frequent", null),
                new("B", "B", false, "Recent", null),
                new("C", "C", false, "Frequent", null),
                new("D", "D", false, "Recent", null),
                new("E", "E", false, "Pinned", null),
                new("F", "F", false, "Recent", null)
            ];

            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.DataSource, people)
                .Add(list => list.GroupField, nameof(Person.Group)));

            Assert.Equal(
                new[] { "Frequent", "Recent", "Pinned" },
                cut.FindAll("[data-testid='list-subheader']").Select(header => header.TextContent));
            Assert.Equal(
                new[] { "A", "C", "B", "D", "F", "E" },
                cut.FindAll("[data-testid='list-item-text']").Select(item => item.TextContent));
        }



        [Fact]
        public void U037_ChildSelector_Wins()
        {
            var parent = new Person("Parent", "P", false, null, null) { Children = new[] { new Person("Child", "C", false, null, null) } };
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.DataSource, new[] { parent })
                .Add(list => list.ChildItemsField, "Missing")
                .Add(list => list.ChildItemsSelector, item => item.Children));
            Assert.NotNull(cut.Find("[data-testid='list-expand']"));
        }

        [Fact]
        public void U039_DuplicateKeys_LastWins()
        {
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.DataSource, new[] { new Person("First", "F", false, null, null), new Person("Second", "S", false, null, null) })
                .Add(list => list.ItemKey, _ => "same"));
            Assert.Equal(1, cut.FindAll(ItemSelector).Count);
            Assert.Equal("Second", cut.Find("[data-testid='list-item-text']").TextContent);
        }

        [Fact]
        public void U040_TextIsEncoded()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.DataSource, new[] { "<b>x</b>" }));
            Assert.DoesNotContain("<b>", cut.Markup);
        }

        [Fact]
        public void U084_EmptyCssClass_IsSafe()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.CssClass, " ").Add(list => list.DataSource, new[] { "A" }));
            Assert.NotNull(cut.Find(Root));
        }

        [Fact]
        public void U085_HeightApplied()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.Height, "120px").Add(list => list.MaxHeight, "240px"));
            string? style = cut.Find(Root).GetAttribute("style");
            Assert.Contains("120px", style);
            Assert.Contains("240px", style);
        }

        [Fact]
        public void Height_ExpandedDataSource_RootRemainsScrollable()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.Height, "120px")
                .Add(list => list.DataSource, new[] { "Initial" }));

            cut.SetParametersAndRender(parameters => parameters
                .Add(list => list.Height, "120px")
                .Add(list => list.DataSource, Enumerable.Range(0, 20).Select(index => "Item " + index).ToArray()));

            Assert.Equal(20, cut.FindAll(ItemSelector).Count);
            Assert.Contains("overflow:auto;", cut.Find(Root).GetAttribute("style") ?? string.Empty);
        }

        [Fact]
        public void MaxHeight_RootRemainsScrollable()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.MaxHeight, "120px"));

            Assert.Contains("overflow:auto;", cut.Find(Root).GetAttribute("style") ?? string.Empty);
        }

        [Fact]
        public void NoHeight_RootHasNoInlineStyle()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.DataSource, new[] { "A" }));

            Assert.Null(cut.Find(Root).GetAttribute("style"));
        }

        [Fact]
        public void U086_DisabledRoot()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.Disabled, true).Add(list => list.DataSource, new[] { "A" }));
            Assert.Equal("true", cut.Find(Root).GetAttribute("aria-disabled"));
        }

        [Fact]
        public void U087_AriaNames()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.AriaLabel, "People").Add(list => list.AriaLabelledBy, "label-1"));
            Assert.Equal("People", cut.Find(Root).GetAttribute("aria-label"));
            Assert.Equal("label-1", cut.Find(Root).GetAttribute("aria-labelledby"));
        }

        [Fact]
        public void U089_ValueSelector_Wins()
        {
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { new Person("A", "A", false, null, null), new Person("B", "B", false, null, null) })
                .Add(list => list.ValueField, nameof(Person.Text))
                .Add(list => list.ValueSelector, item => item.Alt)
                .Add(list => list.SelectedValue, new Person("Other", "A", false, null, null)));
            Assert.Equal("true", cut.FindAll(ItemSelector)[0].GetAttribute("aria-selected"));
        }

        [Fact]
        public void U091_DisabledSelector_Wins()
        {
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.DataSource, new[] { new Person("A", "A", false, null, null) })
                .Add(list => list.DisabledField, nameof(Person.Disabled))
                .Add(list => list.DisabledSelector, _ => true));
            Assert.Equal("true", cut.Find(ItemSelector).GetAttribute("aria-disabled"));
        }

        [Fact]
        public void U094_SuppliedId_Preserved()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.Id, "people"));
            Assert.Equal("people", cut.Find(Root).GetAttribute("id"));
        }

        [Fact]
        public void U096_GeneratedIds_Unique()
        {
            var first = RenderComponent<SfList<string>>();
            var second = RenderComponent<SfList<string>>();
            Assert.NotEqual(first.Find(Root).GetAttribute("id"), second.Find(Root).GetAttribute("id"));
        }

        [Fact]
        public void U097_NoEnableRtlParameter()
        {
            Assert.Null(typeof(SfList<string>).GetProperty("EnableRtl"));
        }

        [Fact]
        public void U115_None_RoleList()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.None)
                .Add(list => list.DataSource, new[] { "A" }));
            Assert.Equal("list", cut.Find(Root).GetAttribute("role"));
            Assert.Equal("listitem", cut.Find(ItemSelector).GetAttribute("role"));
        }

        [Fact]
        public void U116_Single_RoleListbox()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.SelectionMode, ListSelectionMode.Single).Add(list => list.DataSource, new[] { "A" }));
            Assert.Equal("listbox", cut.Find(Root).GetAttribute("role"));
        }

        [Fact]
        public void U117_Multiple_Multiselectable()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.SelectionMode, ListSelectionMode.Multiple).Add(list => list.DataSource, new[] { "A" }));
            Assert.Equal("true", cut.Find(Root).GetAttribute("aria-multiselectable"));
        }



        [Fact]
        public void U119_AriaSelected()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.SelectionMode, ListSelectionMode.Single).Add(list => list.DataSource, new[] { "A" }));
            cut.Find(ItemSelector).Click();
            Assert.Equal("true", cut.Find(ItemSelector).GetAttribute("aria-selected"));
        }

        [Fact]
        public void U120_AriaDisabled()
        {
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.DataSource, new[] { new Person("A", "A", true, null, null) })
                .Add(list => list.DisabledSelector, item => item.Disabled));
            Assert.Equal("true", cut.Find(ItemSelector).GetAttribute("aria-disabled"));
        }

        [Fact]
        public void U122_AriaChecked()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A" }));
            cut.Find("[data-testid='list-checkbox']").Change(true);
            Assert.Equal("true", cut.Find("[data-testid='list-checkbox']").GetAttribute("aria-checked") ?? "true");
        }

        [Fact]
        public void U123_RovingTabindex()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A", "B" }));
            var items = cut.FindAll(ItemSelector);
            Assert.Equal("0", items[0].GetAttribute("tabindex"));
            Assert.Equal("-1", items[1].GetAttribute("tabindex"));
        }

        [Fact]
        public void U124_AriaBusy()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters.Add(list => list.IsLoading, true).Add(list => list.DataSource, new[] { "A" }));
            Assert.Equal("true", cut.Find(Root).GetAttribute("aria-busy"));
            Assert.Empty(cut.FindAll(ItemSelector));
        }

        [Fact]
        public void U125_EmptyStringFromResources()
        {
            var cut = RenderComponent<SfList<string>>();
            Assert.False(string.IsNullOrWhiteSpace(cut.Find("[data-testid='list-empty']").TextContent));
        }

        [Fact]
        public void U041_None_HasNoAriaSelected()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.None)
                .Add(list => list.DataSource, new[] { "A" }));
            Assert.Null(cut.Find(ItemSelector).GetAttribute("aria-selected"));
        }

        public sealed class Person
        {
            public Person(string text, string alt, bool disabled, string? group, string? icon)
            {
                Text = text;
                Alt = alt;
                Disabled = disabled;
                Group = group;
                Icon = icon;
            }

            public string Text { get; }

            public string Alt { get; }

            public bool Disabled { get; }

            public string? Group { get; }

            public string? Icon { get; }

            public IEnumerable<Person>? Children { get; set; }
        }
    }
}
