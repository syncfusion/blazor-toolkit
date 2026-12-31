namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Scoped coordinator shared by every <see cref="SfPopup"/> in one circuit or WebAssembly app.
    /// </summary>
    /// <remarks>
    /// Generated ids are numbered in creation order per scope, so the same render produces the same ids during
    /// prerender and after hydration (PU-RM-020). The host registry serves <see cref="PopupRenderMode.DocumentBody"/>
    /// and <see cref="PopupRenderMode.Host"/>. Stack ordering and dismissal arbitration are added by later steps.
    /// </remarks>
    /// <exclude />
    internal sealed class PopupService
    {
        private readonly List<SfPopupHost> _hosts = [];

        private int _lastId;

        /// <summary>Raised after a host registers, so a popup waiting for its destination can resolve it.</summary>
        internal event Action? HostRegistered;

        /// <summary>Returns the next generated popup id, <c>sf-popup-1</c>, <c>sf-popup-2</c> and so on.</summary>
        internal string NextId()
        {
            _lastId++;
            return "sf-popup-" + _lastId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Adds a host to the registry.</summary>
        internal void RegisterHost(SfPopupHost host)
        {
            _hosts.Add(host);
            HostRegistered?.Invoke();
        }

        /// <summary>Removes a host from the registry.</summary>
        internal void UnregisterHost(SfPopupHost host)
        {
            _ = _hosts.Remove(host);
        }

        /// <summary>
        /// Finds the unique body host, or the unique host with <paramref name="hostId"/>. A destination never falls back
        /// to another host: no match is <see cref="HostLookup.Missing"/>, more than one is <see cref="HostLookup.Duplicate"/>.
        /// </summary>
        internal HostLookup FindHost(bool body, string? hostId, out SfPopupHost? host)
        {
            host = null;
            if (!body && string.IsNullOrWhiteSpace(hostId))
            {
                return HostLookup.IdRequired;
            }

            int matches = 0;
            foreach (SfPopupHost candidate in _hosts)
            {
                if (body ? candidate.RenderToBody : string.Equals(candidate.Id, hostId, StringComparison.Ordinal))
                {
                    matches++;
                    host = candidate;
                }
            }

            if (matches == 1)
            {
                return HostLookup.Found;
            }

            host = null;
            return matches == 0 ? HostLookup.Missing : HostLookup.Duplicate;
        }

        /// <summary>The outcome of <see cref="FindHost"/>.</summary>
        internal enum HostLookup
        {
            /// <summary>Exactly one host matches.</summary>
            Found,

            /// <summary>No host matches (7102).</summary>
            Missing,

            /// <summary>More than one host matches (7103).</summary>
            Duplicate,

            /// <summary><see cref="PopupRenderMode.Host"/> without a <see cref="SfPopup.HostId"/> (7107).</summary>
            IdRequired,
        }
    }
}
