namespace Echo.World
{
    /// <summary>
    /// The friend's greeting, the same wherever he is met: his lamp goes up and shines, four notes, he nods, the lamp comes down.
    /// The times are frames of the clip "Hail" (Art/Blender/Claude/LanternKeeper/onway.py), 30 a second.
    /// </summary>
    public sealed class LampGreeting
    {
        const float Rate = 30f;

        /// <summary>The lamp is up, he has nodded, the lamp starts down, and all of it is over (s).</summary>
        public const float Up = 13 / Rate, Nod = 27 / Rate, Down = 51 / Rate, Length = 68 / Rate;

        /// <summary>When each of the four notes sounds (s), and how high: low, up, higher, and one step back.</summary>
        public static readonly float[] NoteTimes = { 8 / Rate, 15 / Rate, 22 / Rate, 31 / Rate };
        public static readonly float[] NotePitches = { 0.75f, 1f, 1.26f, 1.122f };

        float _time = -1f;
        int _sounded;

        public bool IsOn => _time >= 0f && _time < Length;

        /// <summary>He has greeted, once or more, and is done with it.</summary>
        public bool IsDone => _time >= Length;
        public float Time => _time < 0f ? 0f : _time;

        public void Begin()
        {
            _time = 0f;
            _sounded = 0;
        }

        /// <summary>Goes on. True once for each note, with its number: ask again until it is false.</summary>
        public bool Sounds(out int note)
        {
            note = _sounded;
            if (_time < 0f || _sounded >= NoteTimes.Length || _time < NoteTimes[_sounded])
            {
                return false;
            }

            _sounded++;
            return true;
        }

        public void Tick(float dt)
        {
            if (_time >= 0f)
            {
                _time += dt;
            }
        }

        /// <summary>How much more than usual the lamp shines: 0 at rest, 1 while it is held up.</summary>
        public static float Shine(float time)
        {
            if (time <= 0f || time >= Length)
            {
                return 0f;
            }

            float share = time < Up ? time / Up : time > Down ? (Length - time) / (Length - Down) : 1f;
            return share * share * (3f - 2f * share);
        }
    }
}
