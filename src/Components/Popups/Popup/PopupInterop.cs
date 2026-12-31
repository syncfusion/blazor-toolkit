using System.Text.Json.Serialization;
using Microsoft.JSInterop;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Callbacks from the popup.js engine to one <see cref="SfPopup"/>. Callbacks that arrive after the popup is
    /// disposed are ignored (PU-SEC, Spec §17.1).
    /// </summary>
    /// <exclude />
    internal sealed class PopupInterop
    {
        private readonly SfPopup _owner;

        private bool _disposed;

        internal PopupInterop(SfPopup owner)
        {
            _owner = owner;
        }

        /// <summary>The engine resolved a different placement during an observer-driven pass.</summary>
        /// <param name="placement">The concrete placement name.</param>
        /// <param name="sequence">The engine's placement sequence number; an older report than the last one seen is stale.</param>
        /// <returns>A task that completes when the change has been handled.</returns>
        [JSInvokable]
        public Task OnPlacementChanged(string placement, int sequence)
        {
            return _disposed ? Task.CompletedTask : _owner.HandleEnginePlacementAsync(placement, sequence);
        }

        /// <summary>The anchor was removed or hidden while the popup was open.</summary>
        /// <returns>A task that completes when the change has been handled.</returns>
        [JSInvokable]
        public Task OnAnchorLost()
        {
            return _disposed ? Task.CompletedTask : _owner.HandleAnchorLostAsync();
        }

        /// <summary>An observer-driven pass failed; the popup keeps its last position.</summary>
        /// <returns>A task that completes when the failure has been logged.</returns>
        [JSInvokable]
        public Task OnPositionFailed()
        {
            return _disposed ? Task.CompletedTask : _owner.HandleLaterFailureAsync();
        }

        /// <summary>The engine saw Escape, an outside press or a backdrop press for this popup as the topmost entry.</summary>
        /// <param name="reason"><c>Escape</c>, <c>OutsideClick</c> or <c>BackdropClick</c>.</param>
        /// <returns>A task that completes when the request has been handled.</returns>
        [JSInvokable]
        public Task OnDismissRequested(string reason)
        {
            return _disposed ? Task.CompletedTask : _owner.HandleDismissAsync(reason);
        }

        /// <summary>Stops forwarding callbacks to the owner.</summary>
        internal void Dispose()
        {
            _disposed = true;
        }
    }

    /// <summary>One positioning request, serialized as JSON for popup.js <c>position</c>.</summary>
    /// <exclude />
    internal sealed record PopupPositionRequest
    {
        public PopupAnchorKind AnchorKind { get; init; }

        public string? Selector { get; init; }

        public double? X { get; init; }

        public double? Y { get; init; }

        public double? Width { get; init; }

        public double? Height { get; init; }

        public PopupPlacement Placement { get; init; }

        public PopupCollision Collision { get; init; }

        public PopupCollisionBoundary Boundary { get; init; }

        public double Distance { get; init; }

        public double OffsetX { get; init; }

        public double OffsetY { get; init; }

        /// <summary>The minimum stacking level requested by <see cref="SfPopup.ZIndex"/>; the engine may raise it.</summary>
        public int ZIndex { get; init; }

        public PopupWidthMode WidthMode { get; init; }

        public bool HasWidth { get; init; }

        public string? MaxWidth { get; init; }

        public string? MaxHeight { get; init; }

        /// <summary>Whether the backdrop is rendered; the engine gives it the level below the surface.</summary>
        public bool ShowBackdrop { get; init; }

        /// <summary>Whether Escape on this entry, as the topmost, requests a close.</summary>
        public bool CloseOnEscape { get; init; }

        /// <summary>Whether an outside or backdrop press on this entry, as the topmost, requests a close.</summary>
        public bool DismissOnOutsideClick { get; init; }

        /// <summary>The id of the enclosing popup; the engine counts this popup as inside its parent.</summary>
        public string? ParentId { get; init; }

        /// <summary>The rendered root style. Blazor rewrites the whole attribute when it changes, so it starts a new pass.</summary>
        public string? Style { get; init; }
    }

    /// <summary>The JSON result of popup.js <c>position</c>.</summary>
    /// <exclude />
    internal sealed record PopupPositionResult
    {
        /// <summary><c>ok</c>, <c>anchorNotFound</c>, <c>anchorAmbiguous</c>, <c>invalidSelector</c>, <c>zeroBoundary</c> or <c>failed</c>.</summary>
        public string? Status { get; init; }

        public string? Placement { get; init; }

        /// <summary>The engine's placement sequence number after this pass.</summary>
        public int Sequence { get; init; }
    }

    /// <summary>The JSON settings of one popup.js <c>animate</c> call, already normalized (Spec §10).</summary>
    /// <exclude />
    internal sealed record PopupMotionRequest
    {
        /// <summary>The <see cref="PopupAnimationEffect"/> name; never <c>None</c>.</summary>
        public string? Effect { get; init; }

        /// <summary>The duration in ms, zero or more.</summary>
        public int Duration { get; init; }

        /// <summary>The delay in ms, zero or more.</summary>
        public int Delay { get; init; }
    }

    /// <summary>Source-generated JSON context for the popup.js payloads, so trimmed and AOT apps need no reflection.</summary>
    /// <exclude />
    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonSerializable(typeof(PopupPositionRequest))]
    [JsonSerializable(typeof(PopupPositionResult))]
    [JsonSerializable(typeof(PopupMotionRequest))]
    internal sealed partial class PopupInteropJsonContext : JsonSerializerContext
    {
    }
}
