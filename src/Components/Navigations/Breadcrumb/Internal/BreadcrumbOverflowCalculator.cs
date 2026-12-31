namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>The overflow control a layout renders.</summary>
    internal enum BreadcrumbOverflowControl
    {
        None,
        HiddenIndicator,
        Collapsed,
        Menu,
    }

    /// <summary>Widths reported by <c>breadcrumb.js</c> for one layout pass, in CSS pixels.</summary>
    internal sealed class BreadcrumbMeasurement
    {
        /// <summary>Gets or sets the inline size available to the list.</summary>
        public double Available { get; set; }

        /// <summary>Gets or sets the width of every item, separator included, in collection order.</summary>
        public double[] Items { get; set; } = [];

        /// <summary>Gets or sets the width of the overflow control.</summary>
        public double Control { get; set; }

        /// <summary>Gets or sets whether the Scroll region content is wider than the region.</summary>
        public bool Overflowing { get; set; }
    }

    /// <summary>
    /// The visible and hidden item indexes of one layout.
    /// </summary>
    internal sealed record BreadcrumbLayout(IReadOnlyList<int> Visible, IReadOnlyList<int> Hidden, BreadcrumbOverflowControl Control)
    {
        internal bool HasHidden => Hidden.Count > 0;
    }

    /// <summary>
    /// Decides which items are visible for an overflow mode, an item count, <c>MaxItems</c> and optional measured widths
    /// (Spec TBC-OVF-001–TBC-OVF-011, TBC-OVF-033). Pure, so every rule is unit-tested.
    /// </summary>
    internal static class BreadcrumbOverflowCalculator
    {
        internal static int NormalizeMaxItems(int maxItems)
        {
            return maxItems < 0 ? 0 : maxItems;
        }

        internal static BreadcrumbOverflowMode NormalizeMode(BreadcrumbOverflowMode mode)
        {
            return Enum.IsDefined(mode) ? mode : BreadcrumbOverflowMode.None;
        }

        internal static BreadcrumbLayout Calculate(BreadcrumbOverflowMode mode, int count, int maxItems, BreadcrumbMeasurement? measurement, int activeIndex = -1)
        {
            mode = NormalizeMode(mode);
            maxItems = NormalizeMaxItems(maxItems);
            int endpoint = count == 0 ? -1 : activeIndex < 0 ? count - 1 : Math.Clamp(activeIndex, 0, count - 1);
            int pathCount = endpoint + 1;
            BreadcrumbMeasurement? pathMeasurement = PrefixMeasurement(measurement, count, pathCount);
            double[]? widths = pathMeasurement?.Items;
            double available = pathMeasurement?.Available ?? 0;

            return mode switch
            {
                BreadcrumbOverflowMode.Hidden => Hidden(count, maxItems, endpoint),
                BreadcrumbOverflowMode.Collapsed => Collapsed(pathCount, maxItems, widths, available),
                BreadcrumbOverflowMode.Menu => Menu(pathCount, maxItems, widths, available, pathMeasurement?.Control ?? 0),
                BreadcrumbOverflowMode.None => All(pathCount),
                BreadcrumbOverflowMode.Wrap => All(pathCount),
                BreadcrumbOverflowMode.Scroll => All(pathCount),
                _ => All(pathCount),
            };
        }

        private static BreadcrumbMeasurement? PrefixMeasurement(BreadcrumbMeasurement? measurement, int count, int pathCount)
        {
            return measurement is null || measurement.Items.Length != count
                ? null
                : new BreadcrumbMeasurement
                {
                    Available = measurement.Available,
                    Control = measurement.Control,
                    Overflowing = measurement.Overflowing,
                    Items = measurement.Items[..pathCount],
                };
        }

        private static BreadcrumbLayout All(int count)
        {
            return new BreadcrumbLayout(Range(0, count), [], BreadcrumbOverflowControl.None);
        }

        private static BreadcrumbLayout Hidden(int count, int maxItems, int activeIndex)
        {
            int endpoint = Math.Clamp(activeIndex, -1, count - 1);
            int pathCount = endpoint + 1;
            if (maxItems == 0 || pathCount <= maxItems)
            {
                return new BreadcrumbLayout(Range(0, pathCount), [], BreadcrumbOverflowControl.None);
            }

            if (maxItems == 1)
            {
                return new BreadcrumbLayout(Range(0, 1), Range(1, endpoint), endpoint > 0 ? BreadcrumbOverflowControl.HiddenIndicator : BreadcrumbOverflowControl.None);
            }

            int tailStart = endpoint - maxItems + 2;
            int[] visible = [0, .. Range(tailStart, maxItems - 1)];
            int[] hiddenAncestors = Range(1, tailStart - 1);
            return new BreadcrumbLayout(visible, hiddenAncestors, hiddenAncestors.Length > 0 ? BreadcrumbOverflowControl.HiddenIndicator : BreadcrumbOverflowControl.None);
        }

        private static BreadcrumbLayout Collapsed(int count, int maxItems, double[]? widths, double available)
        {
            if (count < 3)
            {
                return All(count);
            }
            bool byCount = maxItems > 0 && count > maxItems;
            bool byWidth = widths is not null && widths.Sum() > available;
            return byCount || byWidth
                ? new BreadcrumbLayout([0, count - 1], Range(1, count - 2), BreadcrumbOverflowControl.Collapsed)
                : All(count);
        }

        private static BreadcrumbLayout Menu(int count, int maxItems, double[]? widths, double available, double control)
        {
            if (count < 3)
            {
                return All(count);
            }
            bool byCount = maxItems > 0 && count > maxItems;
            bool byWidth = widths is not null && widths.Sum() > available;
            if (!byCount && !byWidth)
            {
                return All(count);
            }

            // First and last always show; items are added from the end toward the start while they fit (TBC-OVF-033).
            int limit = maxItems > 0 ? Math.Max(maxItems, 2) : count;
            double used = widths is null ? 0 : widths[0] + widths[count - 1] + control;
            int shown = 2;
            int firstVisibleTail = count - 1;
            for (int i = count - 2; i >= 1; i--)
            {
                if (shown >= limit || (widths is not null && used + widths[i] > available))
                {
                    break;
                }
                used += widths is null ? 0 : widths[i];
                shown++;
                firstVisibleTail = i;
            }

            if (firstVisibleTail == 1)
            {
                return All(count);
            }
            List<int> visible = [0, .. Range(firstVisibleTail, count - firstVisibleTail)];
            return new BreadcrumbLayout(visible, Range(1, firstVisibleTail - 1), BreadcrumbOverflowControl.Menu);
        }

        private static int[] Range(int start, int count)
        {
            return count <= 0 ? [] : [.. Enumerable.Range(start, count)];
        }
    }

    /// <summary>Resolves the active item index (Spec TBC-ACTIVE-001–TBC-ACTIVE-006).</summary>
    internal static class BreadcrumbActiveResolver
    {
        /// <returns>The active index, or <c>-1</c> when a non-blank value matches no item.</returns>
        internal static int Resolve(IReadOnlyList<BreadcrumbItem> items, string? activeItem)
        {
            if (string.IsNullOrWhiteSpace(activeItem))
            {
                return items.Count - 1;
            }
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i].Url, activeItem, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].ItemKey is { } key && string.Equals(key.ToString(), activeItem, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>The value <c>ActiveItemChanged</c> reports for an item: Url, else ItemKey text, else null.</summary>
        internal static string? ValueOf(BreadcrumbItem item)
        {
            return !string.IsNullOrEmpty(item.Url) ? item.Url : item.ItemKey?.ToString();
        }
    }
}
