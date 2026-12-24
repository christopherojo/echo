namespace Echo.Story
{
    /// <summary>
    /// When the panels of a story come: one after the other, each once the one before it has played, or at once with a press.
    /// A full page stands for a moment and is turned; the last one stays.
    /// </summary>
    public sealed class StoryClock
    {
        readonly float[][] _seconds;
        readonly float _stand;
        readonly float _turn;
        float _turned;
        float _since;
        float _pageTime;
        float[] _cameAt;

        /// <param name="seconds">How long each panel of each page plays.</param>
        /// <param name="stand">A full page stands so long before it is turned (s).</param>
        /// <param name="turn">Turning takes so long (s).</param>
        public StoryClock(float[][] seconds, float stand, float turn)
        {
            _seconds = seconds;
            _stand = stand;
            _turn = turn;
            Open(0);
        }

        public int Page { get; private set; }

        /// <summary>Panels of this page that have come.</summary>
        public int Shown { get; private set; }

        /// <summary>0 while the page is read, up to 1 while it is being turned.</summary>
        public float Turn => _turn > 0f ? _turned / _turn : 0f;

        /// <summary>Seconds the newest panel has been there.</summary>
        public float SinceLast => _since;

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

            bool full = Shown == _seconds[Page].Length;
            if (_since >= _seconds[Page][Shown - 1] + (full ? _stand : 0f))
            {
                Next();
            }
        }

        /// <summary>The next panel, or the next page. False at the end, where there is none.</summary>
        public bool Next()
        {
            if (_turned > 0f || AtEnd)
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
