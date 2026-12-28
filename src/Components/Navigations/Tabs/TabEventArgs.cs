namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Provides data for the <see cref="SfTab{TItem}.Selecting"/> event. The event is cancellable.
    /// </summary>
    /// <typeparam name="TItem">The data-bound item type.</typeparam>
    public class TabSelectingEventArgs<TItem> : EventArgs
    {
        internal TabSelectingEventArgs(int selectingIndex, TItem? selectingItem, int previousIndex, TItem? previousItem)
        {
            SelectingIndex = selectingIndex;
            SelectingItem = selectingItem;
            PreviousIndex = previousIndex;
            PreviousItem = previousItem;
        }

        /// <summary>Gets the rendered index of the tab that is about to be selected.</summary>
        /// <value>A zero-based index.</value>
        public int SelectingIndex { get; }

        /// <summary>Gets the data item of the tab that is about to be selected.</summary>
        /// <value>The item, or <see langword="default"/> for declarative tabs.</value>
        public TItem? SelectingItem { get; }

        /// <summary>Gets the rendered index of the currently selected tab.</summary>
        /// <value>A zero-based index, or -1 when no tab is selected.</value>
        public int PreviousIndex { get; }

        /// <summary>Gets the data item of the currently selected tab.</summary>
        /// <value>The item, or <see langword="default"/> when none or declarative.</value>
        public TItem? PreviousItem { get; }

        /// <summary>Gets or sets a value indicating whether the selection is cancelled.</summary>
        /// <value><see langword="true"/> to keep the current selection. The default is <see langword="false"/>.</value>
        public bool Cancel { get; set; }
    }

    /// <summary>
    /// Provides data for the <see cref="SfTab{TItem}.Selected"/> event. The event is not cancellable.
    /// </summary>
    /// <typeparam name="TItem">The data-bound item type.</typeparam>
    public class TabSelectedEventArgs<TItem> : EventArgs
    {
        internal TabSelectedEventArgs(int selectedIndex, TItem? selectedItem, int previousIndex, TItem? previousItem)
        {
            SelectedIndex = selectedIndex;
            SelectedItem = selectedItem;
            PreviousIndex = previousIndex;
            PreviousItem = previousItem;
        }

        /// <summary>Gets the rendered index of the selected tab.</summary>
        /// <value>A zero-based index.</value>
        public int SelectedIndex { get; }

        /// <summary>Gets the data item of the selected tab.</summary>
        /// <value>The item, or <see langword="default"/> for declarative tabs.</value>
        public TItem? SelectedItem { get; }

        /// <summary>Gets the rendered index of the previously selected tab.</summary>
        /// <value>A zero-based index, or -1 when no tab was selected.</value>
        public int PreviousIndex { get; }

        /// <summary>Gets the data item of the previously selected tab.</summary>
        /// <value>The item, or <see langword="default"/> when none or declarative.</value>
        public TItem? PreviousItem { get; }
    }

    /// <summary>
    /// Provides data for the <see cref="SfTab{TItem}.Closing"/> event. The event is cancellable.
    /// </summary>
    /// <typeparam name="TItem">The data-bound item type.</typeparam>
    public class TabClosingEventArgs<TItem> : EventArgs
    {
        internal TabClosingEventArgs(int closingIndex, TItem? closingItem)
        {
            ClosingIndex = closingIndex;
            ClosingItem = closingItem;
        }

        /// <summary>Gets the rendered index of the tab that is about to close.</summary>
        /// <value>A zero-based index.</value>
        public int ClosingIndex { get; }

        /// <summary>Gets the data item of the tab that is about to close.</summary>
        /// <value>The item, or <see langword="default"/> for declarative tabs.</value>
        public TItem? ClosingItem { get; }

        /// <summary>Gets or sets a value indicating whether the close is cancelled.</summary>
        /// <value><see langword="true"/> to keep the tab. The default is <see langword="false"/>.</value>
        public bool Cancel { get; set; }
    }

    /// <summary>
    /// Provides data for the <see cref="SfTab{TItem}.Closed"/> event. The event is not cancellable.
    /// </summary>
    /// <typeparam name="TItem">The data-bound item type.</typeparam>
    public class TabClosedEventArgs<TItem> : EventArgs
    {
        internal TabClosedEventArgs(int closedIndex, TItem? closedItem)
        {
            ClosedIndex = closedIndex;
            ClosedItem = closedItem;
        }

        /// <summary>Gets the rendered index the tab had before it closed.</summary>
        /// <value>A zero-based index.</value>
        public int ClosedIndex { get; }

        /// <summary>Gets the data item of the closed tab.</summary>
        /// <value>The item, or <see langword="default"/> for declarative tabs.</value>
        public TItem? ClosedItem { get; }
    }

    /// <summary>
    /// Provides data for the <see cref="SfTab{TItem}.PinChanging"/> event. The event is cancellable.
    /// </summary>
    public class TabPinningEventArgs : EventArgs
    {
        internal TabPinningEventArgs(string itemId, bool isPinned)
        {
            ItemId = itemId;
            IsPinned = isPinned;
        }

        /// <summary>Gets the stable ID of the tab.</summary>
        /// <value>The tab ID.</value>
        public string ItemId { get; }

        /// <summary>Gets the requested pin state.</summary>
        /// <value><see langword="true"/> when the tab is being pinned.</value>
        public bool IsPinned { get; }

        /// <summary>Gets or sets a value indicating whether the pin change is cancelled.</summary>
        /// <value><see langword="true"/> to keep the current state. The default is <see langword="false"/>.</value>
        public bool Cancel { get; set; }
    }

    /// <summary>
    /// Provides data for the <see cref="SfTab{TItem}.PinnedChanged"/> event.
    /// </summary>
    public class TabPinnedEventArgs : EventArgs
    {
        internal TabPinnedEventArgs(string itemId, bool isPinned)
        {
            ItemId = itemId;
            IsPinned = isPinned;
        }

        /// <summary>Gets the stable ID of the tab.</summary>
        /// <value>The tab ID.</value>
        public string ItemId { get; }

        /// <summary>Gets the applied pin state.</summary>
        /// <value><see langword="true"/> when the tab is pinned.</value>
        public bool IsPinned { get; }
    }

    /// <summary>
    /// Provides data for the <see cref="SfTab{TItem}.Reordering"/> event. The event is cancellable.
    /// </summary>
    public class TabReorderingEventArgs : EventArgs
    {
        internal TabReorderingEventArgs(string itemId, int oldIndex, int newIndex)
        {
            ItemId = itemId;
            OldIndex = oldIndex;
            NewIndex = newIndex;
        }

        /// <summary>Gets the stable ID of the moved tab.</summary>
        /// <value>The tab ID.</value>
        public string ItemId { get; }

        /// <summary>Gets the current rendered index.</summary>
        /// <value>A zero-based index.</value>
        public int OldIndex { get; }

        /// <summary>Gets the requested rendered index.</summary>
        /// <value>A zero-based index.</value>
        public int NewIndex { get; }

        /// <summary>Gets or sets a value indicating whether the reorder is cancelled.</summary>
        /// <value><see langword="true"/> to keep the current order. The default is <see langword="false"/>.</value>
        public bool Cancel { get; set; }
    }

    /// <summary>
    /// Provides data for the <see cref="SfTab{TItem}.Reordered"/> event.
    /// </summary>
    public class TabReorderedEventArgs : EventArgs
    {
        internal TabReorderedEventArgs(IReadOnlyList<string> orderedItemIds, string movedItemId, int oldIndex, int newIndex)
        {
            OrderedItemIds = orderedItemIds;
            MovedItemId = movedItemId;
            OldIndex = oldIndex;
            NewIndex = newIndex;
        }

        /// <summary>Gets the stable IDs of all rendered tabs in their new order.</summary>
        /// <value>The ordered IDs.</value>
        public IReadOnlyList<string> OrderedItemIds { get; }

        /// <summary>Gets the stable ID of the moved tab.</summary>
        /// <value>The tab ID.</value>
        public string MovedItemId { get; }

        /// <summary>Gets the previous rendered index.</summary>
        /// <value>A zero-based index.</value>
        public int OldIndex { get; }

        /// <summary>Gets the new rendered index.</summary>
        /// <value>A zero-based index.</value>
        public int NewIndex { get; }
    }

    /// <summary>
    /// Provides data for the <see cref="SfTab{TItem}.PersistenceFailed"/> event.
    /// </summary>
    public class TabPersistenceFailedEventArgs : EventArgs
    {
        internal TabPersistenceFailedEventArgs(Exception exception, string operation)
        {
            Exception = exception;
            Operation = operation;
        }

        /// <summary>Gets the exception raised by the browser storage.</summary>
        /// <value>The storage exception.</value>
        public Exception Exception { get; }

        /// <summary>Gets the failed operation: <c>read</c> or <c>write</c>.</summary>
        /// <value>The operation name.</value>
        public string Operation { get; }
    }
}
