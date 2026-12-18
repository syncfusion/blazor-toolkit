namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>Specifies whether a list selects nothing, one item, or many items.</summary>
    public enum ListSelectionMode
    {
        /// <summary>The list is passive and uses list semantics.</summary>
        None = 0,

        /// <summary>The list selects one item and uses listbox semantics.</summary>
        Single = 1,

        /// <summary>The list selects many items and uses listbox semantics.</summary>
        Multiple = 2,
    }

    /// <summary>Specifies the vertical density of a list.</summary>
    public enum ListDensity
    {
        /// <summary>Uses the default item height.</summary>
        Comfortable = 0,

        /// <summary>Uses a shorter item height.</summary>
        Dense = 1,
    }

    /// <summary>Specifies whether list items expose an independent check state.</summary>
    public enum ListCheckMode
    {
        /// <summary>Items are not checkable.</summary>
        None = 0,

        /// <summary>Items can be checked independently of selection.</summary>
        Multiple = 1,
    }

    /// <summary>Specifies the built-in text sort. <see cref="None"/> preserves source order.</summary>
    public enum ListSortOrder
    {
        /// <summary>Preserves source order.</summary>
        None = 0,

        /// <summary>Sorts display text in ascending order within each group.</summary>
        Ascending = 1,

        /// <summary>Sorts display text in descending order within each group.</summary>
        Descending = 2,
    }
}
