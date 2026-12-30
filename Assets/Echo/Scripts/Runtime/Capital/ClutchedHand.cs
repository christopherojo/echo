using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The hand of the third root and the five pillars it clutches, one after the other: in the water the pillar is struck until it
    /// falls, above the finger curls up and bares a ring, the ring is struck, and the next gate in the water opens. Where hands are wanted
    /// to keep the finger up, it presses down again without them.
    /// </summary>
    public sealed class ClutchedHand
    {
        public const int Fingers = 5;

        readonly CapitalConfig _config;
        int _pillar;
        int _ring;
        float _curl;

        public ClutchedHand(CapitalConfig config)
        {
            _config = config;
            _pillar = config.PillarBlows;
            _ring = config.RingBlows;
        }

        /// <summary>The finger whose turn it is; as many as there are, once the hand lies open.</summary>
        public int Turn { get; private set; }

        public bool IsOpen => Turn == Fingers;

        /// <summary>0 while the finger holds on, 1 once it has let go.</summary>
        public float Curl(int finger) => finger < Turn ? 1f : finger > Turn ? 0f : _curl;

        public bool Stands(int pillar) => pillar > Turn || (pillar == Turn && _pillar > 0);

        /// <summary>The ring under that finger lies bare and holds the next gate shut.</summary>
        public bool IsBare(int finger) => finger == Turn && _curl >= 1f;

        /// <summary>Whether whoever is in the water gets to that pillar.</summary>
        public bool GateIsOpen(int pillar) => pillar <= Turn;

        /// <summary>Blows that the pillar (in the water) and the ring (above) whose turn it is still take.</summary>
        public int PillarLeft => IsOpen ? 0 : _pillar;

        public int RingLeft => IsOpen ? 0 : _ring;

        /// <summary>It has lain open for long.</summary>
        public void Finish() => Turn = Fingers;

        /// <param name="isHeld">As many as it takes keep it up; one and two are never asked to.</param>
        public void Tick(float dt, bool isHeld = true)
        {
            if (!IsOpen && _pillar == 0)
            {
                float wanted = isHeld ? 1f : 0f;
                _curl = _config.FingerTime <= 0f ? wanted : Mathf.MoveTowards(_curl, wanted, dt / _config.FingerTime);
            }
        }

        /// <summary>From the water.</summary>
        public bool StrikePillar(int pillar)
        {
            if (IsOpen || pillar != Turn || _pillar == 0)
            {
                return false;
            }

            _pillar--;
            return true;
        }

        /// <summary>From above.</summary>
        public bool StrikeRing(int finger)
        {
            if (!IsBare(finger))
            {
                return false;
            }

            _ring--;
            if (_ring == 0)
            {
                Turn++;
                _pillar = _config.PillarBlows;
                _ring = _config.RingBlows;
                _curl = 0f;
            }

            return true;
        }
    }
}
