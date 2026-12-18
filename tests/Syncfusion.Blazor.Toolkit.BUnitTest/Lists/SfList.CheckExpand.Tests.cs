using Bunit;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListCheckExpandTests : BunitTestContext
    {
        private const string Item = "[data-testid='list-item']";

        [Fact]
        public void U062_CheckedValues_Bind()
        {
            IReadOnlyList<string>? bound = null;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.CheckedValuesChanged, value => bound = value?.ToArray()));
            cut.Find("[data-testid='list-checkbox']").Change(true);
            Assert.Equal(new[] { "A" }, bound);
        }

        [Fact]
        public void U064_DisabledNotCheckable()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.CheckMode, ListCheckMode.Multiple)
                .Add(list => list.DataSource, new[] { "A" })
                .Add(list => list.DisabledSelector, _ => true));
            cut.Find("[data-testid='list-checkbox']").Change(true);
            Assert.DoesNotContain("e-list-item-checked", cut.Find(Item).ClassName);
        }

        [Fact]
        public void U065_ExpandedShowsNested()
        {
            var parent = new Node("P", new[] { new Node("C", null) });
            var cut = RenderComponent<SfList<Node>>(parameters => parameters
                .Add(list => list.DataSource, new[] { parent })
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.ChildItemsSelector, item => item.Children));
            Assert.Equal(1, cut.FindAll(Item).Count);
            cut.Find("[data-testid='list-expand']").Click();
            Assert.Equal(2, cut.FindAll(Item).Count);
            Assert.Equal("true", cut.Find("[data-testid='list-expand']").GetAttribute("aria-expanded"));
        }









        [Fact]
        public void U070_NestedDepthRenders()
        {
            var root = new Node("1", new[] { new Node("2", new[] { new Node("3", null) }) });
            var cut = RenderComponent<SfList<Node>>(parameters => parameters
                .Add(list => list.DataSource, new[] { root })
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.ChildItemsSelector, item => item.Children)
                .Add(list => list.ItemTemplate, item =>
                {
                    return builder =>
                    {
                        builder.OpenElement(0, "span");
                        builder.AddAttribute(1, "data-testid", "list-item-text");
                        builder.AddContent(2, item.Name);
                        builder.CloseElement();
                    };
                }));
            cut.Find("[data-testid='list-expand']").Click();
            cut.FindAll("[data-testid='list-expand']")[1].Click();
            Assert.Equal(3, cut.FindAll("[data-testid='list-item-text']").Count);
        }

        [Fact]
        public void U074_CollapsedChildrenRemoved()
        {
            var parent = new Node("P", new[] { new Node("C", null) });
            var cut = RenderComponent<SfList<Node>>(parameters => parameters
                .Add(list => list.DataSource, new[] { parent })
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.ChildItemsSelector, item => item.Children));
            cut.Find("[data-testid='list-expand']").Click();
            cut.Find("[data-testid='list-expand']").Click();
            Assert.Equal(1, cut.FindAll(Item).Count);
        }

        [Fact]
        public void U095_DepthCapStops()
        {
            Node? current = new Node("leaf", null);
            for (int index = 0; index < 40; index++)
            {
                current = new Node("n" + index, new[] { current });
            }

            var cut = RenderComponent<SfList<Node>>(parameters => parameters
                .Add(list => list.DataSource, new[] { current! })
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.ChildItemsSelector, item => item.Children));
            int expands = 0;
            while (cut.FindAll("[data-testid='list-expand']").Count > expands && expands < 40)
            {
                cut.FindAll("[data-testid='list-expand']")[expands].Click();
                expands++;
            }

            Assert.True(cut.FindAll(Item).Count <= 33);
        }

        public sealed class Node
        {
            public Node(string name, IEnumerable<Node>? children)
            {
                Name = name;
                Children = children;
            }

            public string Name { get; }

            public IEnumerable<Node>? Children { get; }
        }
    }
}
