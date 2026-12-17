using Microsoft.Extensions.Logging;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfAppBarContextual
    {
        private static readonly Action<ILogger, Exception?> _logMissingContextualHost =
            LoggerMessage.Define(
                LogLevel.Warning,
                new EventId(0, nameof(_logMissingContextualHost)),
                "SfAppBarContextual: No app bar with Contextual set is rendered; the contextual content is not shown.");

        private static readonly Action<ILogger, string, Exception?> _logNoFocusableElement =
            LoggerMessage.Define<string>(
                LogLevel.Warning,
                new EventId(1, nameof(_logNoFocusableElement)),
                "SfAppBarContextual: The contextual content has no focusable element; focus could not be moved into app bar '{AppBarId}'.");

        private bool _warnedNoFocusableElement;

        /// <exclude />
        internal void WarnNoFocusableElement(string appBarId)
        {
            if (_warnedNoFocusableElement)
            {
                return;
            }

            _warnedNoFocusableElement = true;
            if (SfAppBar.IsDevelopmentEnvironment(Services) && Logger is not null)
            {
                _logNoFocusableElement(Logger, appBarId, null);
            }
        }

        #region LifeCycle Methods

        /// <exclude />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender).ConfigureAwait(false);

            // Visibility is applied after an interactive render only, so a prerendered or static page never shows
            // contextual content. The stack order is the order in which Visible was observed to become true.
            if (!IsDisposed && Visible != IsShown)
            {
                IsShown = Visible;
                if (Visible)
                {
                    ShownSequenceValue = ContextualRegistry.NextShownSequence();
                }

                ContextualRegistry.RegisterCompanion(this);
            }

            if (Visible && !ContextualRegistry.HasContextualHost && !_warnedWithoutContextualHost)
            {
                _warnedWithoutContextualHost = true;
                if (SfAppBar.IsDevelopmentEnvironment(Services) && Logger is not null)
                {
                    _logMissingContextualHost(Logger, null);
                }
            }
        }

        /// <exclude />
        protected override async ValueTask DisposeAsyncCore()
        {
            ContextualRegistry.UnregisterCompanion(this);
            await base.DisposeAsyncCore().ConfigureAwait(false);
        }

        #endregion
    }
}
