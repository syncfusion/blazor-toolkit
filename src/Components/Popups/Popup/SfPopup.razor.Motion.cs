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
        /// <summary>
        /// Whether the attached root holds a hidden motion state: the end state of a hide, or the start state that
        /// popup.js set for a show before the surface was revealed.
        /// </summary>
        private bool _motionStateHeld;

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
        /// <param name="settings">The show or hide settings.</param>
        /// <param name="log">Whether replaced values are logged; <see langword="false"/> when the same motion is resolved again to run it.</param>
        private PopupAnimationSettings? ActiveMotion(PopupAnimationSettings? settings, bool log = true)
        {
            PopupAnimationSettings motion = PopupGeometry.Normalize(settings, out bool normalized);
            if (log && normalized)
            {
                PopupLog.Write(Logger, PopupLog.Id.AnimationNormalized, _resolvedId, Anchor, RenderMode);
            }

            PopupAnimationEffect effect = log
                ? DefinedOrLogged(motion.Effect, PopupAnimationEffect.None)
                : PopupGeometry.Defined(motion.Effect, PopupAnimationEffect.None, out _);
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
            string settings = SerializeMotion(motion);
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
        private static string SerializeMotion(PopupAnimationSettings motion)
        {
            return JsonSerializer.Serialize(
                new PopupMotionRequest { Effect = motion.Effect.ToString(), Duration = motion.Duration, Delay = motion.Delay },
                PopupInteropJsonContext.Default.PopupMotionRequest);
        }

        /// <exclude />
        /// <summary>
        /// The show motion to send with the pass that precedes the reveal, or <see langword="null"/>. popup.js sets its
        /// start state in that pass: the reveal and <see cref="AnimateAsync"/> reach the browser separately, and a frame
        /// painted between them would show the surface at rest, then hide it again.
        /// </summary>
        private string? PrepareShowMotion()
        {
            if (_positioned || !_finalEventPending || ActiveMotion(ShowAnimation, log: false) is not { } show)
            {
                return null;
            }

            _motionStateHeld = true;
            return SerializeMotion(show);
        }

        /// <exclude />
        /// <summary>
        /// Runs the show motion of an accepted open and returns whether <see cref="Opened"/> is still owed. Without a
        /// show motion, a root still holding a hidden motion state is returned to its shown state.
        /// </summary>
        private async Task<bool> RunShowMotionAsync()
        {
            bool reset = _motionStateHeld && _attached;
            _motionStateHeld = false;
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
            _motionStateHeld = true;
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
