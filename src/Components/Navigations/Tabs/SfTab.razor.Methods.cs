using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfTab<TItem>
    {
        private static readonly Action<ILogger, string, Exception?> _diagnosticMessage =
            LoggerMessage.Define<string>(LogLevel.Warning, new EventId(1, "SfTabDiagnostic"), "{Message}");

        internal string ListId => ScopeId + "-tablist";

        internal string MenuId => ScopeId + "-menu";

        #region Methods

        internal string TabId(TabEntry entry)
        {
            return ScopeId + "-tab-" + entry.Key;
        }

        internal string PanelId(TabEntry entry)
        {
            return ScopeId + "-panel-" + entry.Key;
        }

        private TabEntry? FindView(string? key)
        {
            return key is null ? null : _view.Find(entry => string.Equals(entry.Key, key, StringComparison.Ordinal));
        }

        private int ViewIndex(string? key)
        {
            return key is null ? -1 : _view.FindIndex(entry => string.Equals(entry.Key, key, StringComparison.Ordinal));
        }

        private static bool IsSelectable(TabEntry? entry)
        {
            return entry is not null && !entry.Disabled;
        }

        private TabEntry? FirstSelectable()
        {
            return _view.Find(entry => !entry.Disabled);
        }

        internal string GetString(string key, string fallback)
        {
            IStringLocalizer? localizer = ServiceProvider.GetService<IStringLocalizer>();
            if (localizer is null)
            {
                return fallback;
            }
            LocalizedString value = localizer[key];
            return value.ResourceNotFound || string.IsNullOrEmpty(value.Value) ? fallback : value.Value;
        }

        internal string Format(string key, string fallback, string header)
        {
            return string.Format(CultureInfo.CurrentCulture, GetString(key, fallback), header);
        }

        private void LogDiagnostic(string message)
        {
            ILogger? logger = ServiceProvider.GetService<ILoggerFactory>()?.CreateLogger("Syncfusion.Blazor.Toolkit.SfTab");
            if (logger is not null)
            {
                _diagnosticMessage(logger, message, null);
            }
        }

        #endregion
    }
}
