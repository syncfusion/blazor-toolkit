namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>Provides data for <see cref="SfPopup.Opening"/>.</summary>
    public sealed class PopupOpeningEventArgs : EventArgs
    {
        /// <summary>Gets or sets whether the opening request is canceled.</summary>
        /// <value><see langword="true"/> to cancel the request. The default is <see langword="false"/>.</value>
        public bool Cancel { get; set; }
    }

    /// <summary>Provides notification after an opening transition completes.</summary>
    public sealed class PopupOpenedEventArgs : EventArgs
    {
    }

    /// <summary>Provides data for <see cref="SfPopup.Closing"/>.</summary>
    public sealed class PopupClosingEventArgs : EventArgs
    {
        /// <summary>Gets or sets whether the close request is canceled.</summary>
        /// <value><see langword="true"/> to cancel the request. The default is <see langword="false"/>.</value>
        public bool Cancel { get; set; }

        /// <summary>Gets the reason for the close request.</summary>
        /// <value>One of the <see cref="PopupCloseReason"/> values.</value>
        public PopupCloseReason Reason { get; init; }
    }

    /// <summary>Provides data for <see cref="SfPopup.Closed"/>.</summary>
    public sealed class PopupClosedEventArgs : EventArgs
    {
        /// <summary>Gets the reason the popup closed.</summary>
        /// <value>One of the <see cref="PopupCloseReason"/> values.</value>
        public PopupCloseReason Reason { get; init; }
    }

    /// <summary>Provides the requested and applied placements after a successful position calculation.</summary>
    public sealed class PopupPositionChangedEventArgs : EventArgs
    {
        /// <summary>Gets the requested placement supplied through <see cref="SfPopup.Placement"/>.</summary>
        /// <value>The requested placement, which may be <see cref="PopupPlacement.Auto"/>.</value>
        public PopupPlacement RequestedPlacement { get; init; }

        /// <summary>Gets the concrete placement after Auto resolution and collision handling.</summary>
        /// <value>The applied placement; never <see cref="PopupPlacement.Auto"/>.</value>
        public PopupPlacement ResolvedPlacement { get; init; }
    }
}
