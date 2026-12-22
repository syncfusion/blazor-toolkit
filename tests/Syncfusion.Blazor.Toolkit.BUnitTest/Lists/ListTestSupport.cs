using System.Collections;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    /// <summary>Counts enumerations so a test can prove a path did not walk an incoming collection.</summary>
    public sealed class CountingEnumerable<T> : IEnumerable<T>
    {
        private readonly IReadOnlyList<T> _items;

        public CountingEnumerable(IEnumerable<T> items)
        {
            _items = items.ToArray();
        }

        public int EnumerationCount { get; private set; }

        public IEnumerator<T> GetEnumerator()
        {
            EnumerationCount++;
            return _items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>Parent host that re-renders without changing the list bind callback.</summary>
    public sealed class UncontrolledRerenderHost : ComponentBase
    {
        [Parameter]
        public IEnumerable<string>? Incoming { get; set; }

        [Parameter]
        public int Generation { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<SfList<string>>(0);
            builder.AddAttribute(1, "SelectionMode", ListSelectionMode.Multiple);
            builder.AddAttribute(2, "DataSource", new[] { "A", "B", "C" });
            builder.AddAttribute(3, "SelectedValues", Incoming);
            builder.CloseComponent();
        }
    }

    /// <summary>Controlled host. The bind callback locks the selection path.</summary>
    public sealed class ControlledSelectionHost : ComponentBase
    {
        private IEnumerable<string>? _selected;

        [Parameter]
        public IEnumerable<string>? Initial { get; set; }

        [Parameter]
        public int BindCount { get; set; }

        public IEnumerable<string>? Selected => _selected;

        protected override void OnParametersSet()
        {
            _selected ??= Initial;
        }

        public void Replace(IEnumerable<string>? next)
        {
            _selected = next;
            _ = InvokeAsync(StateHasChanged);
        }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<SfList<string>>(0);
            builder.AddAttribute(1, "SelectionMode", ListSelectionMode.Multiple);
            builder.AddAttribute(2, "DataSource", new[] { "A", "B", "C" });
            builder.AddAttribute(3, "SelectedValues", _selected);
            builder.AddAttribute(4, "SelectedValuesChanged", EventCallback.Factory.Create<IEnumerable<string>?>(this, OnChanged));
            builder.CloseComponent();
        }

        private void OnChanged(IEnumerable<string>? next)
        {
            BindCount++;
            _selected = next;
            _ = InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>Selectable item with nested interactive content.</summary>
    public sealed class NestedInteractiveHost : ComponentBase
    {
        public int ButtonClicks { get; private set; }

        public bool BoxChecked { get; private set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<SfList<string>>(0);
            builder.AddAttribute(1, "SelectionMode", ListSelectionMode.Single);
            builder.AddAttribute(2, "DataSource", new[] { "A" });
            builder.AddAttribute(3, "ItemTemplate", (RenderFragment<string>)(item => nested =>
            {
                nested.OpenElement(0, "input");
                nested.AddAttribute(1, "type", "checkbox");
                nested.AddAttribute(2, "data-testid", "nested-checkbox");
                nested.AddAttribute(3, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, _ => BoxChecked = true));
                nested.CloseElement();
                nested.OpenElement(4, "button");
                nested.AddAttribute(5, "type", "button");
                nested.AddAttribute(6, "data-testid", "nested-button");
                nested.AddAttribute(7, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, _ => ButtonClicks++));
                nested.AddContent(8, "Act");
                nested.CloseElement();
                nested.OpenElement(9, "a");
                nested.AddAttribute(10, "href", "#detail");
                nested.AddAttribute(11, "data-testid", "nested-link");
                nested.AddContent(12, "Detail");
                nested.CloseElement();
                nested.OpenElement(13, "span");
                nested.AddAttribute(14, "data-testid", "nested-template");
                nested.AddContent(15, item);
                nested.CloseElement();
            }));
            builder.CloseComponent();
        }
    }

    /// <summary>Parent host whose selection callback exercises ComponentBase event handling.</summary>
    public sealed class SelectionChangingHost : ComponentBase
    {
        public int SelectionChangingCount { get; private set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<SfList<string>>(0);
            builder.AddAttribute(1, "SelectionMode", ListSelectionMode.Single);
            builder.AddAttribute(2, "DataSource", new[] { "A" });
            builder.AddAttribute(3, "ItemTemplate", (RenderFragment<string>)(item => content =>
            {
                content.OpenElement(0, "span");
                content.AddAttribute(1, "data-testid", "item-template-content");
                content.AddContent(2, item);
                content.CloseElement();
            }));
            builder.AddAttribute(4, "SelectionChanging",
                EventCallback.Factory.Create<ListSelectionChangingEventArgs<string>>(this, OnSelectionChanging));
            builder.CloseComponent();
        }

        private void OnSelectionChanging(ListSelectionChangingEventArgs<string> _)
        {
            SelectionChangingCount++;
        }
    }
}
