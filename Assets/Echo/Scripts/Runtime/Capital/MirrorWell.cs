using Echo.Session;

namespace Echo.Capital
{
    /// <summary>
    /// The well in the middle of the hand: who steps in changes places with their reflection. There is room for one in the water, so
    /// when the second steps in, the first comes out. All ways in the water lead through the well too: one only comes up there by staying.
    /// Anywhere else a jumping strike down onto the water breaks through it (<see cref="BreakOut"/>).
    /// </summary>
    public sealed class MirrorWell
    {
        readonly bool[] _in = new bool[PlayerDeviceRoster.MaxPlayers];
        readonly float _stay;
        float _stood;
        bool _left;

        /// <param name="stay">Whoever is in the water comes up after standing in the well for so long (s).</param>
        public MirrorWell(float stay)
        {
            _stay = stay;
        }

        /// <summary>The player in the water, or -1.</summary>
        public int Below { get; private set; } = -1;

        /// <summary>Whether that player stands in the well now.</summary>
        /// <returns>Whether that just turned them.</returns>
        public bool Step(int player, bool inside, float dt)
        {
            bool enters = inside && !_in[player];
            _in[player] = inside;
            if (Below != player)
            {
                if (enters)
                {
                    Below = player;
                    _stood = 0f;
                    _left = false;
                }

                return enters;
            }

            // Not in the same breath in which they went down.
            _left |= !inside;
            _stood = inside && _left ? _stood + dt : 0f;
            if (_stood < _stay || !inside)
            {
                return false;
            }

            Below = -1;
            return true;
        }

        /// <summary>A jumping strike has come down on the water.</summary>
        /// <returns>Whether that brought them up.</returns>
        public bool BreakOut(int player)
        {
            if (Below != player)
            {
                return false;
            }

            Below = -1;
            return true;
        }

        /// <summary>Everybody is above again.</summary>
        public void Rise() => Below = -1;
    }
}
