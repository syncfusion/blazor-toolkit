using Syncfusion.Blazor.Toolkit.Internal;
namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Merges author attributes for AppBar host elements.
    /// </summary>
    /// <remarks>
    /// <c>class</c> and <c>style</c> are merged. <c>id</c> and <c>data-testid</c> are reserved for the component.
    /// Every other captured attribute is passed through, including <c>role</c> and <c>aria-label</c>.
    /// </remarks>
    internal static class AppBarAttributes
    {
        /// <exclude />
        internal static string MergeClass(string componentClass, string? cssClass, IReadOnlyDictionary<string, object>? htmlAttributes)
        {
            return CardAttributes.MergeClass(componentClass, cssClass, htmlAttributes);
        }

        /// <exclude />
        internal static Dictionary<string, object> Filter(IReadOnlyDictionary<string, object>? htmlAttributes)
        {
            Dictionary<string, object> filtered = CardAttributes.Filter(htmlAttributes);
            foreach (string key in filtered.Keys.Where(key =>
                string.Equals(key, "id", StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, "data-testid", StringComparison.OrdinalIgnoreCase)).ToArray())
            {
                _ = filtered.Remove(key);
            }

            return filtered;
        }
    }
}
