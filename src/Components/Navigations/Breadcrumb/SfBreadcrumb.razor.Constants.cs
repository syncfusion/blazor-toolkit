using Microsoft.Extensions.Logging;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfBreadcrumb
    {
        private const string RootClass = "e-breadcrumb";
        private const string CollapsedKey = "__sf-breadcrumb-overflow";
        private const string ModulePath = "./_content/Syncfusion.Blazor.Toolkit/scripts/breadcrumb.js";

        private static readonly PopupAnimationSettings _menuShowAnimation = new() { Effect = PopupAnimationEffect.Fade, Duration = 150 };
        private static readonly PopupAnimationSettings _menuHideAnimation = new() { Effect = PopupAnimationEffect.Fade, Duration = 100 };

        private static readonly Action<ILogger, string, Exception?> _logMixedSources = LoggerMessage.Define<string>(
            LogLevel.Debug, new EventId(1, "BreadcrumbMixedSources"), "SfBreadcrumb {Id}: DataSource is set, so ChildContent is ignored.");

        private static readonly Action<ILogger, string, int, Exception?> _logNullItem = LoggerMessage.Define<string, int>(
            LogLevel.Debug, new EventId(2, "BreadcrumbNullItem"), "SfBreadcrumb {Id}: the null DataSource item at position {Position} is ignored.");
    }
}
