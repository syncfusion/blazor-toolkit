using System.Text.Json;
using Microsoft.JSInterop;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfPopup
    {
        #region Motion Fields

        /// <exclude />
        /// <summary>The hide motion a close committed and the next after-render runs, or <see langword="null"/>.</summary>
        private PopupAnimationSettings? _hideMotion;

        /// <exclude />
        /// <summary>Whether the surface stays shown for a running hide motion (Spec §10).</summary>
        private bool _hiding;

        /// <exclude />
        /// <summary>Changes with every commit, so a motion that ends after a newer request is ignored.</summary>
        private int _motionTicket;

        /// <exclude />
        /// <summary>Whether a hide motion ran on the attached root, which then holds its hidden end state.</summary>
        private bool _hideMotionApplied;

        #endregion

        #region Motion Methods

        /// <exclude />
        /// <summary>Whether the surface is shown: open, or closing behind a hide motion.</summary>
        private bool Shown => _isOpen || _hiding;

        /// <exclude />
        /// <summary>
        /// The motion to run for <paramref name="settings"/>, or <see langword="null"/> when there is none: effect None,
        /// zero duration and delay, or <see cref="GlobalAnimationMode.Disable"/>, which is treated like reduced motion.
        /// A negative duration or delay is replaced by zero and logged with 7105. popup.js applies
        /// <c>prefers-reduced-motion</c> and bounds the wait.
        /// </summary>
        private PopupAnimationSettings? ActiveMotion(PopupAnimationSettings? settings)
        {
            PopupAnimationSettings motion = PopupGeometry.Normalize(settings, out bool normalized);
            if (normalized)
            {
                PopupLog.Write(Logger, PopupLog.Id.AnimationNormalized, _resolvedId, Anchor, RenderMode);
            }

            PopupAnimationEffect effect = DefinedOrLogged(motion.Effect, PopupAnimationEffect.None);
            bool enabled = SyncfusionService?.IsAnimationEnabled() ?? true;
            return effect == PopupAnimationEffect.None || (motion.Duration == 0 && motion.Delay == 0) || !enabled
                ? null
                : motion with { Effect = effect };
        }

        /// <exclude />
        /// <summary>
        /// Runs one show or hide motion in popup.js and returns whether this popup still wants its result: it is not
        /// disposed and no newer request was committed meanwhile. A failed call counts as a finished motion (R3.7).
        /// </summary>
        private async Task<bool> AnimateAsync(string phase, PopupAnimationSettings motion)
        {
            int ticket = _motionTicket;
            string settings = JsonSerializer.Serialize(
                new PopupMotionRequest { Effect = motion.Effect.ToString(), Duration = motion.Duration, Delay = motion.Delay },
                PopupInteropJsonContext.Default.PopupMotionRequest);
            try
            {
                // The hide animation Promise must be awaited before the renderer unmounts the surface.
                IJSObjectReference? promiseModule = _popupInProcessModule ?? _popupJsModule;
                await InvokeVoidAsync(promiseModule, null, "animate", _resolvedId, phase, settings).ConfigureAwait(true);
            }
            catch (InvalidOperationException e) when (e.InnerException is JSException)
            {
                // SfBaseComponent.InvokeVoidAsync wraps script errors.
                // A motion that cannot run must not hold the lifecycle (PU-MOT-040).
            }

            return ticket == _motionTicket && !IsDisposed;
        }

        /// <exclude />
        /// <summary>
        /// Runs the show motion of an accepted open and returns whether <see cref="Opened"/> is still owed. Without a
        /// show motion, a root still holding the end state of an interrupted hide is returned to its shown state.
        /// </summary>
        private async Task<bool> RunShowMotionAsync()
        {
            bool reset = _hideMotionApplied && _attached;
            _hideMotionApplied = false;
            if (ActiveMotion(ShowAnimation) is { } show)
            {
                return await AnimateAsync("show", show).ConfigureAwait(true);
            }

            if (reset)
            {
                await InvokeVoidAsync(_popupJsModule, _popupInProcessModule, "resetMotion", _resolvedId).ConfigureAwait(true);
            }

            return true;
        }

        /// <exclude />
        /// <summary>
        /// Runs the hide motion a close committed, then unmounts. Returns <see langword="true"/> while a hide motion
        /// owns this after-render, so the detach and <see cref="Closed"/> wait for the render that removes the surface.
        /// </summary>
        private async Task<bool> RunHideMotionAsync()
        {
            if (_hideMotion is not { } motion)
            {
                return _hiding;
            }

            _hideMotion = null;
            _hideMotionApplied = true;
            if (!await AnimateAsync("hide", motion).ConfigureAwait(true))
            {
                return true;
            }

            _hiding = false;
            UnmountForClose();
            BuildRenderState();
            StateHasChanged();
            return true;
        }

        #endregion
    }
}
