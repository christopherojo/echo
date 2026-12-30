using System;

namespace Echo.Valley
{
    /// <summary>
    /// With three or four players a whole queue never came: a guest for each of them, and nobody stands for two. How many have their
    /// bread, and who stood for whom, engine-free. The places are filled one after the other or all at once, as they like.
    /// </summary>
    public sealed class GuestQueue
    {
        public const int Nobody = -1;

        readonly ValleyConfig _config;
        readonly GuestWork[] _places;
        readonly int[] _by;

        public GuestQueue(ValleyConfig config, int places)
        {
            _config = config;
            _places = new GuestWork[places];
            _by = new int[places];
            for (int i = 0; i < places; i++)
            {
                _places[i] = new GuestWork(config);
                _by[i] = Nobody;
            }
        }

        public int Places => _places.Length;

        /// <summary>So many guests want their bread, and so many have it.</summary>
        public int Wanted { get; private set; }
        public int Served { get; private set; }
        public bool IsDone => Wanted > 0 && Served >= Wanted;

        public float Share(int place) => _places[place].Share;
        public bool IsServed(int place) => _places[place].Done;

        /// <summary>Who stood there until the bread was given, or <see cref="Nobody"/>.</summary>
        public int ServedBy(int place) => _by[place];

        /// <summary>They have had their turn.</summary>
        public bool HasStood(int who) => Array.IndexOf(_by, who) >= 0;

        /// <summary>Somebody is still wanted here: the first empty places, as many as guests are missing.</summary>
        public bool IsOpen(int place)
        {
            if (_places[place].Done)
            {
                return false;
            }

            int before = 0;
            for (int i = 0; i < place; i++)
            {
                before += _places[i].Done ? 0 : 1;
            }

            return before < Wanted - Served;
        }

        /// <summary>How far the whole queue is, 0 to 1.</summary>
        public float Whole
        {
            get
            {
                if (Wanted == 0)
                {
                    return 0f;
                }

                float sum = 0f;
                foreach (GuestWork place in _places)
                {
                    sum += place.Share;
                }

                return Math.Min(1f, sum / Wanted);
            }
        }

        /// <param name="wanted">How many play. Whoever lies on the ground is helped up first: their guest waits for them.</param>
        /// <param name="standsAt">Who stands still at a place, or <see cref="Nobody"/>.</param>
        /// <returns>The place that has just been served, or <see cref="Nobody"/>.</returns>
        public int Tick(float dt, int wanted, Func<int, int> standsAt)
        {
            Wanted = Math.Max(Served, Math.Min(wanted, _places.Length));
            int served = Nobody;
            for (int i = 0; i < _places.Length; i++)
            {
                if (_places[i].Done)
                {
                    continue;
                }

                int who = IsOpen(i) ? standsAt(i) : Nobody;
                bool stands = who != Nobody && !HasStood(who);
                _places[i].Tick(dt, stands, _config.GuestTimeEach);
                if (_places[i].Done)
                {
                    _by[i] = who;
                    Served++;
                    served = i;
                }
            }

            return served;
        }
    }
}
