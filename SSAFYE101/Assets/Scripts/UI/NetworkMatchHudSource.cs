using System;
using GetOut.Network;

namespace GetOut.UI
{
    public sealed class NetworkMatchHudSource : IMatchHudSource
    {
        private readonly NetworkServices _services;
        public NetworkMatchHudSource(NetworkServices services) => _services = services;
        public MatchPhaseSnapshot CurrentSnapshot => _services == null
            ? MatchPhaseSnapshot.NotReady : _services.CurrentMatchSnapshot;
        public event Action<MatchPhase> PhaseChanged
        {
            add { if (!ReferenceEquals(_services, null)) _services.MatchPhaseChanged += value; }
            remove { if (!ReferenceEquals(_services, null)) _services.MatchPhaseChanged -= value; }
        }
    }
}
