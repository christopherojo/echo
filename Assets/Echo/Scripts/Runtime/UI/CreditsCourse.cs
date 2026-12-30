namespace Echo.UI
{
    /// <summary>
    /// How the credits pass: where the page is, how fast it goes, and when their music begins. After an ending that seems a bad one the first half
    /// passes in silence and comes to rest where the shoot breaks through the names; the music sets in with it, something is told, and the
    /// second half goes just so fast that the thanks meet the end of the music. Otherwise page and music are one from the first note on.
    /// </summary>
    public sealed class CreditsCourse
    {
        /// <summary>Silence before the page begins (s).</summary>
        public const float Before = 1f;

        /// <summary>A press makes the page go this much faster, for so long (s).</summary>
        const float Faster = 4f, FasterFor = 2.5f;

        /// <summary>Whoever holds their button is brought to the shoot at this pace, and before it the page slows down (per s) to almost nothing.</summary>
        const float Rush = 16f, Brake = 1.6f, Crawl = 0.12f;

        /// <summary>However fast they went: so long the thanks stand (s).</summary>
        const float ThanksAtLeast = 5f;

        /// <summary>Once the shoot stands it is looked at for a moment (s).</summary>
        const float Look = 1.4f;

        /// <summary>The second half goes at a pace between these, and gathers way (per s).</summary>
        const float Slowest = 0.75f, Quickest = 1.5f, Gathers = 1.2f;

        /// <summary>If they stayed so long at what was told that the music would be over too soon, it begins again after this (s).</summary>
        const float Breath = 0.8f;

        readonly float _shootAt;
        readonly float _thanksAt;
        readonly float _length;
        float _pace = 1f;
        float _own = 1f;
        float _faster;
        float _thanked;
        bool _rushes;
        bool _told;

        /// <param name="shootAt">Where the page is when the shoot comes (s of the page), or null if none does.</param>
        /// <param name="thanksAt">When the thanks have come up.</param>
        /// <param name="length">The end.</param>
        public CreditsCourse(float? shootAt, float thanksAt, float length)
        {
            HasShoot = shootAt.HasValue;
            _shootAt = shootAt ?? 0f;
            _thanksAt = thanksAt;
            _length = length;
            Music = HasShoot ? float.NegativeInfinity : -Before;
        }

        public bool HasShoot { get; }

        /// <summary>Where the page is (s): runs faster while somebody presses, and rests at the shoot.</summary>
        public float Clock { get; private set; } = -Before;

        /// <summary>Seconds since the first note of the music; less than 0 while it is still to come.</summary>
        public float Music { get; private set; }

        /// <summary>The music begins in this moment.</summary>
        public bool MusicBegins { get; private set; }

        /// <summary>Seconds since the shoot began to come up; 0 before.</summary>
        public float Shoot { get; private set; }

        /// <summary>The first half: whatever they press, it leads to the shoot.</summary>
        public bool IsBeforeShoot => HasShoot && !_told && Clock < _shootAt;

        /// <summary>The shoot stands. What is told now is told, and then the page is asked to <see cref="GoOn"/>.</summary>
        public bool Waits => HasShoot && !_told && Shoot >= ShootDrawing.Grown + Look;

        /// <summary>The second half has begun, or there are no halves.</summary>
        public bool IsPastShoot => !HasShoot || _told;

        /// <summary>The thanks have stood until the music is over.</summary>
        public bool AtEnd => IsPastShoot && Clock >= _length && _thanked >= ThanksAtLeast;

        /// <summary>Somebody wants it to go faster for a while. The shoot takes its time.</summary>
        public void Hurry() => _faster = FasterFor;

        /// <summary>Somebody has seen enough of the first half.</summary>
        public void ToShoot() => _rushes |= IsBeforeShoot;

        /// <summary>It has been told: the second half begins.</summary>
        public void GoOn()
        {
            if (IsPastShoot)
            {
                return;
            }

            _told = true;
            _rushes = false;
            _faster = 0f;
            _pace = 0f;
            float way = _thanksAt - _shootAt;
            if (_thanksAt - Music < way / Quickest)
            {
                Music = -Breath;
            }

            _own = System.Math.Min(Quickest, System.Math.Max(Slowest, way / (_thanksAt - Music)));
        }

        public void Tick(float deltaTime)
        {
            _faster -= deltaTime;
            bool silent = Music < 0f;
            Music += deltaTime;
            MusicBegins = silent && Music >= 0f;
            if (Clock < 0f)
            {
                Clock += deltaTime;
                return;
            }

            if (IsPastShoot)
            {
                Shoot += HasShoot ? deltaTime : 0f;
                bool thanks = Clock >= _thanksAt;
                Drive((thanks ? 1f : _own) * (_faster > 0f ? Faster : 1f), _pace < _own && !(_faster > 0f) ? Gathers : 8f, deltaTime);
                Clock += deltaTime * _pace;
                _thanked += thanks ? deltaTime : 0f;
                return;
            }

            if (Clock >= _shootAt)
            {
                Shoot += deltaTime;
                return;
            }

            Drive(_rushes ? Rush : _faster > 0f ? Faster : 1f, _rushes ? 24f : 8f, deltaTime);
            _pace = System.Math.Min(_pace, (_shootAt - Clock) * Brake + Crawl);
            Clock = System.Math.Min(_shootAt, Clock + deltaTime * _pace);
            if (Clock >= _shootAt)
            {
                Music = 0f;
                MusicBegins = true;
            }
        }

        void Drive(float to, float by, float deltaTime)
        {
            float most = by * deltaTime;
            _pace += System.Math.Max(-most, System.Math.Min(most, to - _pace));
        }
    }
}
