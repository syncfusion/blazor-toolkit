using Microsoft.AspNetCore.Components.Web;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>Provides data for a cancellable selection change.</summary>
    /// <typeparam name="TItem">The type of the data item.</typeparam>
    public sealed class ListSelectionChangingEventArgs<TItem> : EventArgs
    {
        /// <summary>Gets or sets whether the selection change is cancelled.</summary>
        public bool Cancel { get; set; }

        /// <summary>Gets items added to the selection.</summary>
        public IReadOnlyList<TItem> AddedItems { get; init; } = [];

        /// <summary>Gets items removed from the selection.</summary>
        public IReadOnlyList<TItem> RemovedItems { get; init; } = [];

        /// <summary>Gets the proposed selection.</summary>
        public IReadOnlyList<TItem> SelectedItems { get; init; } = [];
    }

    /// <summary>Provides data after a selection change is committed.</summary>
    /// <typeparam name="TItem">The type of the data item.</typeparam>
    public sealed class ListSelectionChangedEventArgs<TItem> : EventArgs
    {
        /// <summary>Gets items added to the selection.</summary>
        public IReadOnlyList<TItem> AddedItems { get; init; } = [];

        /// <summary>Gets items removed from the selection.</summary>
        public IReadOnlyList<TItem> RemovedItems { get; init; } = [];

        /// <summary>Gets the selection after the change.</summary>
        public IReadOnlyList<TItem> SelectedItems { get; init; } = [];
    }

    /// <summary>Provides data when a list item is activated.</summary>
    /// <typeparam name="TItem">The type of the data item.</typeparam>
    public sealed class ListItemClickEventArgs<TItem> : EventArgs
    {
        /// <summary>Gets the activated item.</summary>
        public required TItem Item { get; init; }

        /// <summary>Gets the original pointer event arguments.</summary>
        public required MouseEventArgs OriginalArgs { get; init; }

        /// <summary>Gets whether the item is selected after activation.</summary>
        public bool IsSelected { get; init; }

        /// <summary>Gets whether the item is checked after activation.</summary>
        public bool IsChecked { get; init; }
    }

    /// <summary>Provides data for a cancellable filter.</summary>
    /// <typeparam name="TItem">The type of the data item.</typeparam>
    public sealed class ListFilteringEventArgs<TItem> : EventArgs
    {
        /// <summary>Gets the current query.</summary>
        public string? Query { get; init; }

        /// <summary>Gets or sets whether the built-in filter is cancelled.</summary>
        public bool Cancel { get; set; }

        /// <summary>Gets or sets a view over the original source. Items not in the source are ignored.</summary>
        public IEnumerable<TItem>? Result { get; set; }
    }

    /// <summary>Provides data before a drag starts.</summary>
    /// <typeparam name="TItem">The type of the data item.</typeparam>
    public sealed class ListDragStartEventArgs<TItem> : EventArgs
    {
        /// <summary>Gets the item whose row started the drag (the primary dragged item).</summary>
        public required TItem Item { get; init; }

        /// <summary>Gets the dragged batch in source display order. It holds only <see cref="Item"/> unless a selected item was dragged in multiple selection mode.</summary>
        public IReadOnlyList<TItem> Items { get; init; } = [];

        /// <summary>Gets the item key. An index is never identity.</summary>
        public object? Key { get; init; }

        /// <summary>Gets or sets whether the drag is cancelled.</summary>
        public bool Cancel { get; set; }
    }

    /// <summary>Provides data before a drop is committed, within the same list or from another list.</summary>
    /// <typeparam name="TItem">The type of the data item.</typeparam>
    public sealed class ListDropEventArgs<TItem> : EventArgs
    {
        /// <summary>Gets the item whose row started the drag (the primary dragged item).</summary>
        public required TItem Item { get; init; }

        /// <summary>Gets the dragged batch in source display order.</summary>
        public IReadOnlyList<TItem> Items { get; init; } = [];

        /// <summary>Gets the target item. It is <see langword="default"/> when <see cref="HasTarget"/> is <see langword="false"/>.</summary>
        public required TItem Target { get; init; }

        /// <summary>Gets whether the drop has a target row. It is <see langword="false"/> when the destination list is empty.</summary>
        public bool HasTarget { get; init; } = true;

        /// <summary>Gets whether the items come from another list.</summary>
        public bool IsExternal { get; init; }

        /// <summary>
        /// Gets the proposed display order as keys. For a same-list drop it is the complete resulting order.
        /// For an external drop it is the proposed order of the destination list only.
        /// </summary>
        public IReadOnlyList<object?> OrderedKeys { get; init; } = [];

        /// <summary>Gets or sets whether the drop is cancelled.</summary>
        public bool Cancel { get; set; }
    }

    /// <summary>Provides data after a drop is committed. An external drop is reported on the destination list only.</summary>
    /// <typeparam name="TItem">The type of the data item.</typeparam>
    public sealed class ListDroppedEventArgs<TItem> : EventArgs
    {
        /// <summary>Gets the item whose row started the drag (the primary dragged item).</summary>
        public TItem Item { get; init; } = default!;

        /// <summary>Gets the dragged batch in source display order.</summary>
        public IReadOnlyList<TItem> Items { get; init; } = [];

        /// <summary>Gets whether the items come from another list.</summary>
        public bool IsExternal { get; init; }

        /// <summary>Gets the committed display order as keys. For an external drop it is the proposed order of the destination list.</summary>
        public IReadOnlyList<object?> OrderedKeys { get; init; } = [];
    }
}
