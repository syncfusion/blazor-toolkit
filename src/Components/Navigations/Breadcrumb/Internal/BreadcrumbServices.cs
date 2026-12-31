using System.Globalization;
using Microsoft.Extensions.Localization;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Scoped counter for generated <see cref="SfBreadcrumb"/> root ids (Spec TBC-MODEL-009). One instance per circuit or
    /// request gives prerender and hydration the same sequence.
    /// </summary>
    internal sealed class BreadcrumbIdService
    {
        private int _next;

        internal string NextId()
        {
            return "sf-breadcrumb-" + (++_next).ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Toolkit-owned Breadcrumb labels with invariant fallback (Spec TBC-ARIA-002, TBC-RTL-004).</summary>
    internal static class BreadcrumbResources
    {
        internal const string LabelKey = "Breadcrumb_Label";
        internal const string ShowMoreKey = "Breadcrumb_ShowMore";
        internal const string ScrollRegionKey = "Breadcrumb_ScrollRegion";

        internal const string LabelFallback = "Breadcrumb";
        internal const string ShowMoreFallback = "Show more breadcrumb items";
        internal const string ScrollRegionFallback = "Scrollable breadcrumb trail";

        internal static string Get(IStringLocalizer? localizer, string key, string fallback)
        {
            if (localizer is not null)
            {
                LocalizedString localized = localizer[key];
                if (!localized.ResourceNotFound && !string.IsNullOrEmpty(localized.Value))
                {
                    return localized.Value;
                }
            }
            return fallback;
        }
    }
}
