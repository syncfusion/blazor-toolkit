namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Input validation and normalization shared by <see cref="SfPopup"/> and the popup service.
    /// </summary>
    /// <exclude />
    internal static class PopupGeometry
    {
        /// <summary>
        /// Returns whether a point or rectangle anchor holds finite values and a non-negative size (R16.4).
        /// Other anchor kinds carry no geometry and are always valid here.
        /// </summary>
        internal static bool IsValid(PopupAnchor? anchor)
        {
            if (anchor is null)
            {
                return true;
            }

            switch (anchor.Kind)
            {
                case PopupAnchorKind.ClientPoint:
                    return double.IsFinite(anchor.ClientX ?? double.NaN) && double.IsFinite(anchor.ClientY ?? double.NaN);
                case PopupAnchorKind.VirtualRectangle:
                    PopupRectangle r = anchor.Rectangle.GetValueOrDefault();
                    return anchor.Rectangle.HasValue
                        && double.IsFinite(r.X) && double.IsFinite(r.Y)
                        && double.IsFinite(r.Width) && double.IsFinite(r.Height)
                        && r.Width >= 0 && r.Height >= 0;
                case PopupAnchorKind.Element:
                case PopupAnchorKind.Selector:
                case PopupAnchorKind.Viewport:
                default:
                    return true;
            }
        }

        /// <summary>
        /// Returns the settings with a negative duration or delay replaced by zero (R3, diagnostic 7105).
        /// </summary>
        internal static PopupAnimationSettings Normalize(PopupAnimationSettings? settings, out bool normalized)
        {
            settings ??= new PopupAnimationSettings();
            normalized = settings.Duration < 0 || settings.Delay < 0;
            return normalized
                ? settings with { Duration = Math.Max(0, settings.Duration), Delay = Math.Max(0, settings.Delay) }
                : settings;
        }

        /// <summary>
        /// Returns <paramref name="value"/> when it is a defined enum member, otherwise <paramref name="fallback"/> (diagnostic 7106).
        /// </summary>
        internal static TEnum Defined<TEnum>(TEnum value, TEnum fallback, out bool fellBack)
            where TEnum : struct, Enum
        {
            fellBack = !Enum.IsDefined(value);
            return fellBack ? fallback : value;
        }
    }
}
