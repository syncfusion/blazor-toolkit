namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfBreadcrumb
    {
        #region Public methods

        /// <summary>
        /// Moves keyboard focus to the first focusable crumb or overflow control, if any.
        /// </summary>
        /// <returns>A <see cref="ValueTask"/> that represents the asynchronous operation.</returns>
        /// <remarks>No-op when the breadcrumb contains no focusable descendant.</remarks>
        public async ValueTask FocusAsync()
        {
            if (IsDisposed || !_interactive)
            {
                return;
            }
            await InvokeModuleAsync("focusFirst", _rootElement).ConfigureAwait(true);
        }

        /// <summary>Requests that the overflow surface opens.</summary>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        /// <exception cref="ObjectDisposedException">The component has been disposed.</exception>
        public ValueTask ShowOverflowAsync()
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            return new ValueTask(RequestAsync(true, BreadcrumbOverflowCloseReason.Programmatic, FocusIntent.None));
        }

        /// <summary>Requests that the overflow surface closes with the Programmatic reason.</summary>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        /// <exception cref="ObjectDisposedException">The component has been disposed.</exception>
        public ValueTask HideOverflowAsync()
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            return new ValueTask(RequestAsync(false, BreadcrumbOverflowCloseReason.Programmatic, FocusIntent.None));
        }

        /// <summary>Requests that the overflow surface toggles its current state.</summary>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        /// <exception cref="ObjectDisposedException">The component has been disposed.</exception>
        public ValueTask ToggleOverflowAsync()
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            return new ValueTask(RequestAsync(!_open, BreadcrumbOverflowCloseReason.Programmatic, FocusIntent.None));
        }

        #endregion
    }
}
