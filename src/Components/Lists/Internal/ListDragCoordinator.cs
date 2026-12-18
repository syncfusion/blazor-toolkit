namespace Syncfusion.Blazor.Toolkit.Internal
{
    /// <summary>Describes the drag that is currently active between lists.</summary>
    internal sealed class ListDragSession
    {
        /// <summary>Gets the list that started the drag.</summary>
        public required object Source { get; init; }

        /// <summary>Gets the closed item type of the source list.</summary>
        public required Type ItemType { get; init; }

        /// <summary>Gets the ordered batch as an <c>IReadOnlyList&lt;TItem&gt;</c>.</summary>
        public required object Items { get; init; }

        /// <summary>Gets the keys of the batch in the same order.</summary>
        public required IReadOnlyList<object?> Keys { get; init; }

        /// <summary>Gets the index in <see cref="Items"/> of the item whose row started the drag.</summary>
        public required int PrimaryIndex { get; init; }

        /// <summary>Gets the last pointer x position.</summary>
        public double PointerX { get; internal set; }

        /// <summary>Gets the last pointer y position.</summary>
        public double PointerY { get; internal set; }

        /// <summary>Gets whether touch feedback is rendered directly by the browser.</summary>
        public bool IsTouch { get; init; }
    }

    /// <summary>Holds the active list drag so that lists in one scope can exchange items. Scoped service.</summary>
    internal sealed class ListDragCoordinator
    {
        /// <summary>Gets the active drag, or <see langword="null"/>.</summary>
        public ListDragSession? Current { get; private set; }

        /// <summary>Raised after a drag begins, the pointer moves or the drag ends.</summary>
        public event Action? Changed;

        /// <summary>Starts a drag session. An earlier session is ended first.</summary>
        public void Begin<TItem>(object source, IReadOnlyList<TItem> items, IReadOnlyList<object?> keys, int primaryIndex, double pointerX, double pointerY, bool isTouch = false)
        {
            End();
            Current = new ListDragSession
            {
                Source = source,
                ItemType = typeof(TItem),
                Items = items,
                Keys = keys,
                PrimaryIndex = primaryIndex,
                PointerX = pointerX,
                PointerY = pointerY,
                IsTouch = isTouch
            };
            Changed?.Invoke();
        }

        /// <summary>Records the pointer position of the active drag.</summary>
        public void UpdatePointer(double pointerX, double pointerY, bool notify = true)
        {
            if (Current is null || (Current.PointerX == pointerX && Current.PointerY == pointerY))
            {
                return;
            }

            Current.PointerX = pointerX;
            Current.PointerY = pointerY;
            if (notify)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>Returns the batch only when the active drag has exactly the item type <typeparamref name="TItem"/>.</summary>
        public bool TryGetItems<TItem>(out IReadOnlyList<TItem> items)
        {
            if (Current is { } session && session.ItemType == typeof(TItem) && session.Items is IReadOnlyList<TItem> typed)
            {
                items = typed;
                return true;
            }

            items = [];
            return false;
        }

        /// <summary>Ends the active drag, if any.</summary>
        public void End()
        {
            if (Current is null)
            {
                return;
            }

            Current = null;
            Changed?.Invoke();
        }
    }
}
