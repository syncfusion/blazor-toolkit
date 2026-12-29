using Microsoft.JSInterop;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// The callbacks appbar.js uses to open and close the overflow SfPopup in an interactive render.
    /// Kept internal so the AppBar public API does not change.
    /// </summary>
    internal sealed class AppBarOverflowInterop
    {
        private readonly SfAppBar _owner;

        internal AppBarOverflowInterop(SfAppBar owner)
        {
            _owner = owner;
        }

        /// <summary>The script opened or closed the overflow menu.</summary>
        /// <param name="open">Whether the menu is open.</param>
        [JSInvokable]
        public Task SetOverflowOpen(bool open)
        {
            return _owner.SetOverflowOpenAsync(open);
        }

        /// <summary>The script measured the overflow again while the menu is open.</summary>
        /// <returns>A task that completes when the popup has been placed again.</returns>
        [JSInvokable]
        public Task UpdateOverflowPosition()
        {
            return _owner.UpdateOverflowPositionAsync();
        }
    }
}
