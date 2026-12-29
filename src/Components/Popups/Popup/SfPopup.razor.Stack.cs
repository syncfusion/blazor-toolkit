using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfPopup
    {
        #region Stack Fields

        /// <exclude />
        /// <summary>Open popups declared inside this one, in the order they opened (Spec §9).</summary>
        private readonly List<SfPopup> _openChildren = [];

        /// <exclude />
        /// <summary>Completes when the children closed by the last close have raised their <see cref="Closed"/>.</summary>
        private Task _childrenClosed = Task.CompletedTask;

        /// <exclude />
        private bool _renderBackdrop;

        #endregion

        #region Stack Members

        /// <exclude />
        /// <summary>The popup whose content declares this one, or <see langword="null"/>.</summary>
        [CascadingParameter]
        private SfPopup? ParentPopup { get; set; }

        #endregion

        #region Stack Methods

        /// <exclude />
        /// <summary>
        /// Handles Escape, an outside press or a backdrop press that popup.js routed to this popup as the topmost
        /// entry. A request whose switch is off, or one that arrives while closed, does nothing (Spec §9).
        /// </summary>
        internal Task HandleDismissAsync(string reason)
        {
            PopupCloseReason? close = reason switch
            {
                "Escape" when CloseOnEscape => PopupCloseReason.Escape,
                "OutsideClick" when DismissOnOutsideClick => PopupCloseReason.OutsideClick,
                "BackdropClick" when DismissOnOutsideClick => PopupCloseReason.BackdropClick,
                _ => null,
            };
            return close is null || !_isOpen || IsDisposed
                ? Task.CompletedTask
                : RequestAsync(false, close.Value, CancellationToken.None).AsTask();
        }

        /// <exclude />
        /// <summary>Tracks the open state of this popup in its parent, for the close cascade.</summary>
        private void TrackInParent(bool open)
        {
            if (ParentPopup is null)
            {
                return;
            }

            _ = ParentPopup._openChildren.Remove(this);
            if (open)
            {
                ParentPopup._openChildren.Add(this);
            }
        }

        /// <exclude />
        /// <summary>Starts the close of every open child, newest first (Spec §9, D14).</summary>
        private Task CloseOpenChildren()
        {
            if (_openChildren.Count == 0)
            {
                return Task.CompletedTask;
            }

            List<Task> closes = [];
            for (int i = _openChildren.Count - 1; i >= 0; i--)
            {
                closes.Add(_openChildren[i].CloseForParentAsync());
            }

            _openChildren.Clear();
            return Task.WhenAll(closes);
        }

        /// <exclude />
        /// <summary>
        /// The forced close of a child whose parent closed: no <see cref="Closing"/> and no hide animation, a bound
        /// <see cref="VisibleChanged"/> is told <see langword="false"/> without waiting, and <see cref="Closed"/> is
        /// raised with <see cref="PopupCloseReason.ParentClosed"/> after this popup's own children. It is raised now,
        /// not after the next render, because the parent's close may dispose this popup in that render.
        /// </summary>
        private async Task CloseForParentAsync()
        {
            if (!_isOpen || IsDisposed)
            {
                return;
            }

            _generation++;
            _waitingTicket++;
            _pendingTarget = null;
            Commit(false, PopupCloseReason.ParentClosed, motion: false);
            _finalEventPending = false;
            BuildRenderState();
            StateHasChanged();
            if (VisibleChanged.HasDelegate)
            {
                _ = VisibleChanged.InvokeAsync(false);
            }

            await _childrenClosed.ConfigureAwait(true);
            await Closed.InvokeAsync(new PopupClosedEventArgs { Reason = PopupCloseReason.ParentClosed }).ConfigureAwait(true);
        }

        #endregion
    }
}
