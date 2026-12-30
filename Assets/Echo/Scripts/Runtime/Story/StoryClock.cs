namespace Echo.Story
{
    /// <summary>
    /// When the panels of a story come: one after the other, each once the one before it has played, or at once with a press.
    /// A full page stands for a moment and is turned; the last one stays. A panel that asks waits for a press, however fast the pages are read.
    /// </summary>
    public sealed class StoryClock
    {
        /// <summary>A panel that asks has been there for so long before a press counts (s): that press may still have been for the one before.</summary>
        const float Settles = 0.7f;

        readonly float[][] _seconds;
        readonly bool[][] _asks;
        readonly float _patience;
        readonly float _stand;
        readonly float _turn;
        float _turned;
        float _since;
        float _pageTime;
        float[] _cameAt;

        /// <param name="seconds">How long each panel of each page plays.</param>
        /// <param name="stand">A full page stands so long before it is turned (s).</param>
        /// <param name="turn">Turning takes so long (s).</param>
        /// <param name="asks">Which panels of each page ask (optional: none).</param>
        /// <param name="patience">A panel that asks waits so long for somebody to press before it goes on by itself (s).</param>
        public StoryClock(float[][] seconds, float stand, float turn, bool[][] asks = null, float patience = 15f)
        {
            _seconds = seconds;
            _asks = asks;
            _patience = patience;
            _stand = stand;
            _turn = turn;
            Open(0);
        }

        /// <summary>How fast it goes on by itself, from the settings: 1 as it was made. 0: never, only a press brings the next panel.</summary>
        public float Speed { get; set; } = 1f;

        /// <summary>How long a panel plays, as a multiple of how it was made.</summary>
        public float Longer => Speed > 0f ? 1f / Speed : 1f;

        /// <summary>It doesn't go on by itself, and what is there has played: somebody has to press.</summary>
        public bool Waits => (Speed <= 0f || Asks) && _turned <= 0f && !AtEnd && HasPlayed;

        /// <summary>The newest panel asks: what comes after it comes with a press, whatever the reading speed.</summary>
        public bool Asks => _asks != null && !AtEnd && _asks[Page][Shown - 1];

        /// <summary>How long the newest panel plays (s).</summary>
        float Plays => _seconds[Page][Shown - 1] * Longer;

        public int Page { get; private set; }

        /// <summary>Panels of this page that have come.</summary>
        public int Shown { get; private set; }

        /// <summary>0 while the page is read, up to 1 while it is being turned.</summary>
        public float Turn => _turn > 0f ? _turned / _turn : 0f;

        /// <summary>Seconds the newest panel has been there.</summary>
        public float SinceLast => _since;

        /// <summary>The newest panel has played.</summary>
        public bool HasPlayed => _since >= Plays;

        /// <summary>The last panel of the last page has come.</summary>
        public bool AtEnd => Page == _seconds.Length - 1 && Shown == _seconds[Page].Length;

        /// <summary>Seconds since a panel of this page came.</summary>
        public float Since(int panel) => _pageTime - _cameAt[panel];

        public void Tick(float deltaTime)
        {
            _pageTime += deltaTime;
            _since += deltaTime;
            if (_turned > 0f)
            {
                _turned += deltaTime;
                if (_turned >= _turn)
                {
                    Open(Page + 1);
                }

                return;
            }

            if (Asks)
            {
                // Nobody is stuck here: whoever should press may be gone.
                if (_since >= Plays + _patience)
                {
                    Next();
                }

                return;
            }

            bool full = Shown == _seconds[Page].Length;
            if (Speed > 0f && _since >= Plays + (full ? _stand * Longer : 0f))
            {
                Next();
            }
        }

        /// <summary>The next panel, or the next page. False at the end, where there is none, and as long as a panel that asks has only just come.</summary>
        public bool Next()
        {
            if (_turned > 0f || AtEnd || Asks && _since < Settles)
            {
                return false;
            }

            if (Shown < _seconds[Page].Length)
            {
                _cameAt[Shown++] = _pageTime;
                _since = 0f;
            }
            else
            {
                _turned = 1e-4f;
            }

            return true;
        }

        void Open(int page)
        {
            Page = page;
            _turned = 0f;
            _pageTime = 0f;
            _since = 0f;
            _cameAt = new float[_seconds[page].Length];
            Shown = 1;
        }
    }
}
