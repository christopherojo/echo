using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The time in which nobody decides. Nothing says that it runs, but whoever looks up sees it: it grows dark behind the hall and light again,
    /// slowly at first and then faster and faster, the crown loses its shine, and whoever stands still has moss round their feet. It is told
    /// when it goes on: from when they can choose, and never while the game stands still or something is being told.
    /// </summary>
    public sealed class LongWait
    {
        /// <summary>The days run faster and faster: so many times as fast at the end as they would evenly.</summary>
        const float Faster = 2.4f;

        /// <summary>Whoever goes no further than this hasn't gone anywhere (m).</summary>
        const float Still = 0.5f;

        readonly CapitalConfig _config;
        readonly Vector2[] _place = new Vector2[PlayerDeviceRoster.MaxPlayers];
        readonly float[] _moss = new float[PlayerDeviceRoster.MaxPlayers];
        readonly bool[] _known = new bool[PlayerDeviceRoster.MaxPlayers];

        public LongWait(CapitalConfig config) => _config = config;

        /// <summary>For so long nobody has decided (s).</summary>
        public float Time { get; private set; }

        /// <summary>Of the whole time, 0 to 1.</summary>
        public float Share => Mathf.Clamp01(Time / _config.Undecided);

        /// <summary>It has been too long.</summary>
        public bool IsOver => Time >= _config.Undecided;

        /// <summary>Goes on by a frame. After its end it goes on as fast as it was then.</summary>
        /// <param name="holdsOn">Somebody is just about to decide: it doesn't end before that is done, or they let go.</param>
        public void Tick(float dt, bool holdsOn = false)
        {
            float next = Time + Mathf.Max(0f, dt);
            Time = holdsOn && !IsOver ? Mathf.Min(next, Mathf.Max(Time, _config.Undecided - 0.001f)) : next;
        }

        /// <summary>So many days have gone by.</summary>
        public float Days
        {
            get
            {
                float quiet = _config.UndecidedQuiet * _config.Undecided, all = _config.Undecided - quiet, t = Mathf.Max(0f, Time - quiet) / all;
                return _config.UndecidedDays * (t <= 1f ? Mathf.Pow(t, Faster) : 1f + Faster * (t - 1f));
            }
        }

        /// <summary>How dark it is, 0 by day and 1 in the middle of the night.</summary>
        public float Night => 0.5f - 0.5f * Mathf.Cos(Days * 2f * Mathf.PI);

        /// <summary>How far the sun has gone from where it stood: 0 at first, 1 when it goes down, and -1 when it comes up on the other side.</summary>
        public float Sun
        {
            get
            {
                float day = Mathf.Repeat(Days, 1f);
                return 2f * (day < 0.5f ? day : day - 1f);
            }
        }

        /// <summary>How much of its shine the crown has lost, 0 to 1.</summary>
        public float Dull => Mathf.SmoothStep(0f, 1f, (Share - _config.UndecidedQuiet) / (1f - _config.UndecidedQuiet));

        /// <summary>How much moss there is round somebody's feet, 0 to 1.</summary>
        public float Moss(int who) => Mathf.SmoothStep(0f, 1f, _moss[who]);

        /// <summary>Where it grows, from above. It stays there while they walk away from it.</summary>
        public Vector2 MossAt(int who) => _place[who];

        /// <summary>One player goes on by a frame.</summary>
        /// <param name="at">Where they are, from above.</param>
        /// <param name="runs">The time runs. Otherwise nothing grows, but it still goes when they walk.</param>
        public void Stand(int who, Vector2 at, bool runs, float dt)
        {
            bool left = _known[who] && (at - _place[who]).sqrMagnitude > Still * Still;
            if (!_known[who] || left && _moss[who] <= 0f)
            {
                _known[who] = true;
                _place[who] = at;
                left = false;
            }

            if (left)
            {
                _moss[who] = Mathf.MoveTowards(_moss[who], 0f, dt / _config.MossGoes);
            }
            else if (runs && Share > _config.UndecidedQuiet)
            {
                // Once it is over it takes hold of all of them at once.
                _moss[who] = Mathf.MoveTowards(_moss[who], 1f, dt / (IsOver ? _config.MossGoes : _config.MossGrows));
            }
        }
    }
}
