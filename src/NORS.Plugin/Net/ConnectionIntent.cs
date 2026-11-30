namespace NORS.Plugin.Net
{
    // A manual disconnect applies to this visit, including any Auto transport fallback.
    // A relay rejection lasts until explicit reconnect, even across a mission change.
    internal sealed class ConnectionIntent
    {
        private bool? _requested;
        private bool _inMission;
        private float _retryAt;
        private float _retryDelay = 2f;
        public bool Rejected { get; private set; }
        public bool Paused => Rejected || _requested == false;
        public bool RetryPending => _retryAt > 0f;

        public void ObserveMission(bool inGame)
        {
            if (inGame && !_inMission)
            {
                if (_requested == false) _requested = null;
                ResetRetry();
            }
            _inMission = inGame;
        }

        public void Request(bool connect)
        {
            _requested = connect;
            if (connect) Rejected = false;
            ResetRetry();
        }

        public void Reject() => Rejected = true;

        public bool WantsRelay(bool autoConnect) => !Paused && (_requested ?? autoConnect);
        public bool MayTry(float now) => now >= _retryAt;
        public void Failed(float now)
        {
            _retryAt = now + _retryDelay;
            _retryDelay = System.Math.Min(_retryDelay * 2f, 30f);
        }
        public void ResetRetry() { _retryAt = 0f; _retryDelay = 2f; }
    }
}
