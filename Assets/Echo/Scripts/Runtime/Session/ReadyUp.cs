namespace Echo.Session
{
    /// <summary>
    /// Whether everybody at a page has said they are ready. Only those with a device in their hands count, so a pad that dies
    /// holds nobody up; pressing again takes it back until the short beat after the last one is over. Nobody there: it waits.
    /// </summary>
    public sealed class ReadyUp
    {
        readonly bool[] _here;
        readonly bool[] _ready;
        readonly float _beat;
        float _since;

        public ReadyUp(int seats, float beat)
        {
            _here = new bool[seats];
            _ready = new bool[seats];
            _beat = beat;
        }

        public int Seats => _here.Length;

        /// <summary>All ready, and the beat is over. Stays so.</summary>
        public bool Done { get; private set; }

        public bool AllReady
        {
            get
            {
                bool any = false;
                for (int i = 0; i < _here.Length; i++)
                {
                    if (_here[i] && !_ready[i])
                    {
                        return false;
                    }

                    any |= _here[i];
                }

                return any;
            }
        }

        public bool IsHere(int seat) => _here[seat];

        public bool IsReady(int seat) => _ready[seat];

        /// <summary>Whoever loses their device is no longer asked; back again, they are asked anew.</summary>
        public void SetHere(int seat, bool here)
        {
            if (_here[seat] == here || Done)
            {
                return;
            }

            _here[seat] = here;
            _ready[seat] = false;
        }

        /// <summary>That player's own press: ready, or not yet after all. False if it changed nothing.</summary>
        public bool Toggle(int seat)
        {
            if (Done || !_here[seat])
            {
                return false;
            }

            _ready[seat] = !_ready[seat];
            return true;
        }

        public bool Tick(float deltaTime)
        {
            if (!Done)
            {
                _since = AllReady ? _since + deltaTime : 0f;
                Done = AllReady && _since >= _beat;
            }

            return Done;
        }
    }
}
