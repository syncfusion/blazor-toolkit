namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Tracks contextual AppBar hosts and companions for the current circuit.
    /// </summary>
    /// <remarks>
    /// The registry is created with the scoped toolkit service. It is not static and is not shared across circuits.
    /// </remarks>
    internal sealed class AppBarContextualRegistry
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AppBarContextualRegistry"/> class.
        /// </summary>
        public AppBarContextualRegistry()
        {
        }

        private readonly List<SfAppBar> _hosts = [];
        private readonly List<SfAppBarContextual> _companions = [];
        private int _nextHostSequence;
        private long _nextShownSequence;

        /// <exclude />
        internal bool HasContextualHost => _hosts.Any(item => item.IsContextualHost);

        /// <exclude />
        internal int Register(SfAppBar host)
        {
            if (!_hosts.Contains(host))
            {
                _hosts.Add(host);
            }

            return ++_nextHostSequence;
        }

        /// <exclude />
        internal void Unregister(SfAppBar host)
        {
            _ = _hosts.Remove(host);
            NotifyHosts();
        }

        /// <exclude />
        internal void RegisterCompanion(SfAppBarContextual companion)
        {
            if (!_companions.Contains(companion))
            {
                _companions.Add(companion);
            }

            NotifyHosts();
        }

        /// <exclude />
        internal void UnregisterCompanion(SfAppBarContextual companion)
        {
            _ = _companions.Remove(companion);
            NotifyHosts();
        }

        /// <exclude />
        internal long NextShownSequence()
        {
            return ++_nextShownSequence;
        }

        /// <exclude />
        internal bool TryGetActive(SfAppBar host, out SfAppBarContextual? companion)
        {
            companion = null;
            SfAppBar? owner = ActiveHost();
            if (owner != host)
            {
                return false;
            }

            companion = _companions
                .Where(item => item.IsShown && item.Visible)
                .OrderByDescending(item => item.ShownSequence)
                .FirstOrDefault();
            return companion is not null;
        }

        /// <exclude />
        internal void NotifyHostRendered(SfAppBar host)
        {
            List<SfAppBar> contextualHosts = [.. _hosts.Where(item => item.IsContextualHost)];
            if (contextualHosts.Count > 1 && contextualHosts[0] != host)
            {
                host.WarnMultipleContextualHosts();
            }
        }

        /// <exclude />
        private SfAppBar? ActiveHost()
        {
            return _hosts.Where(item => item.IsContextualHost).OrderBy(item => item.RegistrationSequence).FirstOrDefault();
        }

        /// <exclude />
        private void NotifyHosts()
        {
            // Only the active host renders contextual content; other hosts render only when their own state changes.
            SfAppBar? active = ActiveHost();
            foreach (SfAppBar host in _hosts.ToArray())
            {
                if (host.RefreshContextual() || host == active)
                {
                    host.RequestRender();
                }
            }
        }
    }
}
