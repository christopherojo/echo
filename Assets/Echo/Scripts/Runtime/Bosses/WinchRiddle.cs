using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum WinchState
    {
        /// <summary>The wind drives it, and it swings its lines round.</summary>
        Spins,

        /// <summary>A pin has caught a line, but not all are caught.</summary>
        Strains,

        /// <summary>Caught for good: now the wind winds the bridge up.</summary>
        Held,
    }

    /// <summary>
    /// The runaway winch before the Cablewright's bridge. Its lines go round at the height of a knee; a pin that is nailed fast
    /// catches one, and with all lines caught it hauls the bridge up. One line for one player, two opposite ones for two, so
    /// that both have a pin of their own. For three and four there are four lines in a cross and two more pins, and as many must be fast
    /// as there are players on their feet. Angles run from x toward z. Engine-free for tests.
    /// </summary>
    public sealed class WinchRiddle
    {
        public const int MostLines = 4;

        /// <summary>For one and two only the first two pins are there.</summary>
        const int Few = 2;

        // Where the lines leave the drum, seen from the first (degrees).
        static readonly float[] Offsets = { 0f, 180f, 90f, 270f };

        readonly LastSpanConfig _config;
        readonly Vector2[] _places;
        readonly WrightPin[] _pins;
        readonly float[] _grown = { 1f, 0f, 0f, 0f };
        readonly float[] _sparedFor = new float[4];
        readonly List<int> _wrenched = new List<int>(), _torn = new List<int>(), _caught = new List<int>();
        float _before;

        /// <param name="places">Where its pins stand, seen from the winch: two opposite each other, and two more a quarter turn from those, if it is to do for more than two.</param>
        public WinchRiddle(LastSpanConfig config, params Vector2[] places)
        {
            _config = config;
            _places = places;
            _pins = new WrightPin[places.Length];
            for (int i = 0; i < places.Length; i++)
            {
                _pins[i] = new WrightPin();
                _pins[i].Throw(places[i], Vector2.up, 0f, config.Notches);
                _pins[i].Fly(0f);
            }

            PinsUp = Mathf.Min(Few, places.Length);
            _before = Angle = AngleOf(places[0]) + 30f;
        }

        public WinchState State { get; private set; } = WinchState.Spins;
        public IReadOnlyList<WrightPin> Pins => _pins;

        /// <summary>So many of its pins are there: the others only for more than two.</summary>
        public int PinsUp { get; private set; }

        /// <summary>How many lines it swings.</summary>
        public int Lines { get; private set; } = 1;

        /// <summary>Where its first line leaves the drum (degrees).</summary>
        public float Angle { get; private set; }

        /// <summary>Degrees a second.</summary>
        public float Speed { get; private set; }

        /// <summary>How long it has strained at a single pin (s).</summary>
        public float Strained { get; private set; }

        /// <summary>How far the bridge has been wound up (0 to 1).</summary>
        public float Hauled { get; private set; }

        /// <summary>Pins that jarred, came up again or caught a line on this tick.</summary>
        public IReadOnlyList<int> Wrenched => _wrenched;
        public IReadOnlyList<int> Torn => _torn;
        public IReadOnlyList<int> Caught => _caught;

        /// <summary>How much of a line is out (0 to 1).</summary>
        public float Grown(int line) => _grown[line];

        public static float AngleOf(Vector2 place) => Mathf.Atan2(place.y, place.x) * Mathf.Rad2Deg;

        /// <summary>Where a line is, so far from the drum: its end trails behind.</summary>
        public float LineAngle(int line, float distance) => Angle + Offsets[line] - Behind(distance);

        float Full => Lines > Few ? _config.TurnSpeedCross : Lines > 1 ? _config.TurnSpeed.y : _config.TurnSpeed.x;

        float Behind(float distance)
        {
            float share = distance / _config.LineLength;
            return _config.Trail * Mathf.Clamp01(Speed / Full) * share * share;
        }

        /// <param name="players">How many are there and on their feet.</param>
        /// <param name="party">How many are there at all, if that is more.</param>
        public void Tick(float deltaTime, int players, int party = 0)
        {
            _wrenched.Clear();
            _torn.Clear();
            _caught.Clear();
            for (int i = 0; i < _sparedFor.Length; i++)
            {
                _sparedFor[i] = Mathf.Max(0f, _sparedFor[i] - deltaTime);
            }

            _before = Angle;
            switch (State)
            {
                case WinchState.Spins:
                    PinsUp = Mathf.Max(players, party) > Few && _places.Length >= MostLines ? MostLines : Mathf.Min(Few, _places.Length);
                    Lines = players > Few ? PinsUp : Mathf.Clamp(players, 1, PinsUp);
                    for (int line = 1; line < MostLines; line++)
                    {
                        _grown[line] = Mathf.MoveTowards(_grown[line], line < Lines ? 1f : 0f, deltaTime);
                    }

                    Speed = Mathf.MoveTowards(Speed, Full, Full / _config.SpinUp * deltaTime);
                    Spin(Speed * deltaTime, players);
                    break;
                case WinchState.Strains:
                    Strained += deltaTime;
                    if (Nailed >= Wanted(players))
                    {
                        State = WinchState.Held;
                    }
                    else if (Strained >= _config.HoldTime)
                    {
                        TearLoose();
                    }

                    break;
                default:
                    Hauled = Mathf.MoveTowards(Hauled, 1f, deltaTime / _config.HaulTime);
                    break;
            }
        }

        /// <summary>So many pins must be fast: one for each who is on their feet.</summary>
        int Wanted(int players) => Mathf.Clamp(players, 1, Lines);

        int Nailed
        {
            get
            {
                int count = 0;
                foreach (WrightPin pin in _pins)
                {
                    count += pin.State == PinState.Nailed ? 1 : 0;
                }

                return count;
            }
        }

        void Spin(float step, int players)
        {
            int first = 0;
            for (int line = 0; line < MostLines; line++)
            {
                if (_grown[line] < 1f)
                {
                    continue;
                }

                for (int i = 0; i < PinsUp; i++)
                {
                    float ahead = Mathf.Repeat(AngleOf(_places[i]) - LineAngle(line, _places[i].magnitude), 360f);
                    if (ahead <= 0f || ahead > step)
                    {
                        continue;
                    }

                    if (_pins[i].State == PinState.Nailed)
                    {
                        first = _caught.Count == 0 ? line : first;
                        _caught.Add(i);
                    }
                    else
                    {
                        _wrenched.Add(i);
                        _pins[i].Loosen(_config.Wrench);
                    }
                }
            }

            if (_caught.Count == 0)
            {
                Angle = Mathf.Repeat(Angle + step, 360f);
                return;
            }

            // The line snaps straight from the drum to the pin.
            Angle = Mathf.Repeat(AngleOf(_places[_caught[0]]) - Offsets[first], 360f);
            Speed = 0f;
            Strained = 0f;
            State = _caught.Count >= Wanted(players) ? WinchState.Held : WinchState.Strains;
        }

        void TearLoose()
        {
            for (int i = 0; i < _pins.Length; i++)
            {
                if (_pins[i].State == PinState.Nailed)
                {
                    _pins[i].Loosen(_config.Torn);
                    _torn.Add(i);
                }
            }

            State = WinchState.Spins;
            // Past the pin, or it would hang on it again at once.
            _before = Angle = Mathf.Repeat(Angle + 1f, 360f);
        }

        /// <summary>A line strikes somebody on this tick. Whoever was struck is spared for a moment.</summary>
        /// <param name="off">Where they stand, seen from the winch.</param>
        /// <param name="feet">How high above the floor (m).</param>
        public bool Strikes(int player, Vector2 off, float feet)
        {
            float away = off.magnitude, step = Mathf.Repeat(Angle - _before, 360f);
            if (State != WinchState.Spins || Speed < 0.3f * Full || feet >= _config.LineHeight || _sparedFor[player] > 0f || away < 0.5f)
            {
                return false;
            }

            float wide = Mathf.Atan2(_config.HalfWidth, away) * Mathf.Rad2Deg;
            for (int line = 0; line < MostLines; line++)
            {
                float ahead = Mathf.Repeat(AngleOf(off) - (LineAngle(line, away) - step - wide), 360f);
                if (away <= _config.LineLength * _grown[line] && ahead <= step + 2f * wide)
                {
                    _sparedFor[player] = _config.Mercy;
                    return true;
                }
            }

            return false;
        }

        /// <summary>Done at once: held, and the bridge up.</summary>
        public void Finish()
        {
            Hold();
            Hauled = 1f;
        }

        /// <summary>Its pins are fast and hold it, whoever hammered what. Now it winds the bridge up as always.</summary>
        public void Hold()
        {
            foreach (WrightPin pin in _pins)
            {
                pin.Hammer(pin.Needed);
            }

            Speed = 0f;
            _before = Angle = Mathf.Repeat(AngleOf(_places[0]), 360f);
            State = WinchState.Held;
        }
    }
}
