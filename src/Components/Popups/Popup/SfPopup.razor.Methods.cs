namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfPopup
    {
        #region Public Methods

        /// <summary>Requests opening through the standard visibility lifecycle.</summary>
        /// <param name="cancellationToken">A token that cancels the request before it is committed.</param>
        /// <returns>A task that completes when the request has been accepted, rejected or forwarded to <see cref="VisibleChanged"/>.</returns>
        /// <exception cref="ObjectDisposedException">The component has been disposed.</exception>
        public ValueTask ShowAsync(CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            return RequestAsync(true, PopupCloseReason.Programmatic, cancellationToken);
        }

        /// <summary>Requests closing through the standard visibility lifecycle.</summary>
        /// <param name="reason">The reason for the close request.</param>
        /// <param name="cancellationToken">A token that cancels the request before it is committed.</param>
        /// <returns>A task that completes when the request has been accepted, rejected or forwarded to <see cref="VisibleChanged"/>.</returns>
        /// <exception cref="ObjectDisposedException">The component has been disposed.</exception>
        public ValueTask HideAsync(PopupCloseReason reason = PopupCloseReason.Programmatic, CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            return RequestAsync(false, reason, cancellationToken);
        }

        /// <summary>Requests the opposite of the latest committed or pending visibility state through the standard lifecycle.</summary>
        /// <param name="cancellationToken">A token that cancels the request before it is committed.</param>
        /// <returns>A task that completes when the request has been accepted, rejected or forwarded to <see cref="VisibleChanged"/>.</returns>
        /// <remarks>A close request uses <see cref="PopupCloseReason.Programmatic"/>.</remarks>
        /// <exception cref="ObjectDisposedException">The component has been disposed.</exception>
        public ValueTask ToggleAsync(CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            return RequestAsync(!(_pendingTarget ?? _isOpen), PopupCloseReason.Programmatic, cancellationToken);
        }

        /// <summary>Schedules a coalesced position update in the next animation frame.</summary>
        /// <param name="cancellationToken">A token that cancels the request.</param>
        /// <returns>A task that completes when the update has been scheduled. It does nothing while the popup is closed.</returns>
        /// <exception cref="ObjectDisposedException">The component has been disposed.</exception>
        public ValueTask UpdatePositionAsync(CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            return cancellationToken.IsCancellationRequested || !_isOpen
                ? ValueTask.CompletedTask
                : SchedulePositionAsync();
        }

        #endregion
    }
}
