using System.Text;

namespace Syncfusion.Blazor.Toolkit.Internal
{
    /// <summary>Builds the visible item window. Header, footer, filter, empty, loading, and error stay outside it.</summary>
    /// <typeparam name="TItem">The type of the data item.</typeparam>
    internal static class ListPipeline<TItem>
    {
        /// <summary>Filters the full source by display text. Case and accent rules follow the public filter parameters.</summary>
        public static IReadOnlyList<TItem> Filter(IReadOnlyList<TItem> source, string? query, Func<TItem, string> text, bool ignoreCase = true, bool ignoreAccent = false)
        {
            if (string.IsNullOrEmpty(query))
            {
                return source;
            }

            string needle = Normalize(query, ignoreCase, ignoreAccent);
            List<TItem> matched = new(source.Count);
            foreach (TItem item in source)
            {
                if (Normalize(text(item), ignoreCase, ignoreAccent).Contains(needle, StringComparison.Ordinal))
                {
                    matched.Add(item);
                }
            }

            return matched;
        }

        public static string Normalize(string? value, bool ignoreCase, bool ignoreAccent)
        {
            string text = value ?? string.Empty;
            if (ignoreAccent)
            {
                string form = text.Normalize(NormalizationForm.FormD);
                System.Text.StringBuilder builder = new(form.Length);
                foreach (char character in form)
                {
                    if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    {
                        _ = builder.Append(character);
                    }
                }

                text = builder.ToString().Normalize(NormalizationForm.FormC);
            }

            return ignoreCase ? text.ToUpperInvariant() : text;
        }

        /// <summary>Keeps only source items from a custom filter result. Unknown items are dropped.</summary>
        public static IReadOnlyList<TItem> IntersectSource(IEnumerable<TItem>? result, IReadOnlyList<TItem> source, Func<TItem, object?> key, Func<object?, object?, bool> equals)
        {
            if (result is null)
            {
                return source;
            }

            List<TItem> kept = [];
            foreach (TItem candidate in result)
            {
                object? candidateKey = key(candidate);
                foreach (TItem item in source)
                {
                    if (equals(key(item), candidateKey))
                    {
                        kept.Add(item);
                        break;
                    }
                }
            }

            return kept;
        }

        /// <summary>Sorts stably within each group. <see cref="ListSortOrder.None"/> preserves source order.</summary>
        public static IReadOnlyList<TItem> Sort(IReadOnlyList<TItem> source, ListSortOrder order, Func<TItem, string> text, Func<TItem, string?> group)
        {
            if (order == ListSortOrder.None || source.Count < 2)
            {
                return source;
            }

            StringComparer comparer = StringComparer.OrdinalIgnoreCase;
            return [.. source
                .Select((item, index) => (item, index))
                .GroupBy(entry => group(entry.item) ?? string.Empty, StringComparer.Ordinal)
                .SelectMany(grouped => order == ListSortOrder.Descending
                    ? grouped.OrderByDescending(entry => text(entry.item), comparer).ThenBy(entry => entry.index)
                    : grouped.OrderBy(entry => text(entry.item), comparer).ThenBy(entry => entry.index))
                .Select(entry => entry.item)];
        }

        /// <summary>Groups items by label while preserving first-seen group order and source order within each group.</summary>
        public static IReadOnlyList<ListGroup<TItem>> Group(IReadOnlyList<TItem> source, Func<TItem, string?> group)
        {
            return [.. source
                .GroupBy(item => group(item), StringComparer.Ordinal)
                .Select(grouped =>
                {
                    ListGroup<TItem> result = new(grouped.Key);
                    result.Items.AddRange(grouped);
                    return result;
                })];
        }
    }

    /// <summary>One labeled run of items.</summary>
    /// <typeparam name="TItem">The type of the data item.</typeparam>
    internal sealed class ListGroup<TItem>(string? label)
    {
        public string? Label { get; } = label;

        public List<TItem> Items { get; } = [];
    }
}
