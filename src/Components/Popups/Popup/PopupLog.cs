using Microsoft.Extensions.Logging;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Diagnostics 7100–7110 for <see cref="SfPopup"/>. Messages carry only the popup id, the anchor kind and the
    /// destination (R16.5); never selector text, content, attributes or coordinates.
    /// </summary>
    /// <exclude />
    internal static class PopupLog
    {
        /// <summary>Diagnostic ids, in the order of <c>Spec.md</c> §17.2.</summary>
        internal enum Id
        {
            AnchorNotFound = 7100,
            AnchorAmbiguous = 7101,
            HostMissing = 7102,
            HostDuplicate = 7103,
            InvalidRectangle = 7104,
            AnimationNormalized = 7105,
            UnknownEnumValue = 7106,
            HostIdRequired = 7107,
            PositionFailed = 7108,
            InvalidSelector = 7109,
            InvalidCssValue = 7110,
        }

        private static readonly Dictionary<Id, Action<ILogger, string, string, PopupRenderMode, Exception?>> _messages = new()
        {
            [Id.AnchorNotFound] = Define(Id.AnchorNotFound, "PopupAnchorNotFound", "the anchor was not found."),
            [Id.AnchorAmbiguous] = Define(Id.AnchorAmbiguous, "PopupAnchorAmbiguous", "the selector matches more than one element."),
            [Id.HostMissing] = Define(Id.HostMissing, "PopupHostMissing", "no matching popup host is registered."),
            [Id.HostDuplicate] = Define(Id.HostDuplicate, "PopupHostDuplicate", "more than one matching popup host is registered."),
            [Id.InvalidRectangle] = Define(Id.InvalidRectangle, "PopupInvalidRectangle", "the anchor geometry is not finite or has a negative size."),
            [Id.AnimationNormalized] = Define(Id.AnimationNormalized, "PopupAnimationNormalized", "a negative animation duration or delay was replaced by zero."),
            [Id.UnknownEnumValue] = Define(Id.UnknownEnumValue, "PopupUnknownEnumValue", "an undefined enum value was replaced by its default."),
            [Id.HostIdRequired] = Define(Id.HostIdRequired, "PopupHostIdRequired", "HostId is required for the Host destination."),
            [Id.PositionFailed] = Define(Id.PositionFailed, "PopupPositionFailed", "positioning failed."),
            [Id.InvalidSelector] = Define(Id.InvalidSelector, "PopupInvalidSelector", "the selector is not valid CSS."),
            [Id.InvalidCssValue] = Define(Id.InvalidCssValue, "PopupInvalidCssValue", "a size value was rejected and not written."),
        };

        /// <summary>Writes one diagnostic with the permitted fields only.</summary>
        internal static void Write(ILogger logger, Id id, string popupId, PopupAnchor? anchor, PopupRenderMode renderMode)
        {
            string kind = anchor is null ? "None" : anchor.Kind.ToString();
            _messages[id](logger, popupId, kind, renderMode, null);
        }

        private static Action<ILogger, string, string, PopupRenderMode, Exception?> Define(Id id, string name, string text)
        {
            return LoggerMessage.Define<string, string, PopupRenderMode>(
                LogLevel.Warning,
                new EventId((int)id, name),
                "Popup {PopupId}, anchor {AnchorKind}, destination {RenderMode}: " + text);
        }
    }
}
