using Echo.Audio;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The march the Drum Captain's crowd came to hear: brass, voices and marching drums on her own beat, with her drum as the great drum in it.
    /// When she loses the beat it breaks off; when she is beaten there is one last chord. It counts as music for the player's settings, and it
    /// steps back while she lifts for a great blow, so that the hole in her beat is heard. When and where: <see cref="DrumMusicFollow"/>.
    /// </summary>
    [DefaultExecutionOrder(10)] // after her, so that it knows this frame's beat
    public sealed class DrumMusic : MonoBehaviour
    {
        // How long it takes to come in, to be taken up in another place, to break off, to go away, and to step back (s).
        const float ComesIn = 0.2f, TakesUp = 0.06f, BreaksOff = 0.05f, GoesAway = 1.4f, StepsBack = 0.08f;

        [SerializeField] DrumCaptain _captain;

        [Tooltip("The march for each part of the fight: a circle of 64 beats.")]
        [SerializeField] AudioClip[] _marches;
        [SerializeField] AudioClip _lastChord;

        [Tooltip("How loud it is, before the player's own music volume (share).")]
        [Range(0f, 1f)] [SerializeField] float _volume = 0.6f;

        [Tooltip("What is left of it while she lifts for a great blow, and while she gets her breath (share).")]
        [Range(0f, 1f)] [SerializeField] float _whileSheLifts = 0.3f, _whileSheRests = 0.6f;

        // One plays; the other one is what it was before, on its way out.
        readonly AudioSource[] _sources = new AudioSource[2];
        readonly float[] _gains = new float[2], _wants = new float[2], _takes = { 1f, 1f };
        DrumMusicFollow _follow;
        AudioSource _end;
        int _now;
        float _back = 1f;
        bool _held;

        /// <summary>The march that plays now (0 to 2), -1 for none, for tests.</summary>
        public int Part => _follow.Part;

        /// <summary>How far it is from her beat just now (s), for tests.</summary>
        public float Off { get; private set; }

        void Awake()
        {
            _follow = new DrumMusicFollow(_marches.Length);
            _sources[0] = Source(loop: true);
            _sources[1] = Source(loop: true);
            _end = Source(loop: false);
            _end.clip = _lastChord;
        }

        AudioSource Source(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.priority = 0;
            source.volume = 0f;
            return source;
        }

        void Update()
        {
            if (Hold(Time.timeScale <= 0f))
            {
                return;
            }

            DrumCaptainBrain brain = _captain.Brain;
            BeatClock clock = brain.Clock;
            switch (_follow.Tick(brain.Phase, brain.Stage, clock.Runs, clock.Beats))
            {
                case DrumMusicTurn.Begins:
                    TakeUp(clock, clock.Beats < -0.2d ? ComesIn : TakesUp);
                    break;
                case DrumMusicTurn.Breaks:
                    Leave(BreaksOff);
                    break;
                case DrumMusicTurn.Fades:
                    Leave(GoesAway);
                    break;
                case DrumMusicTurn.LastChord:
                    Leave(BreaksOff);
                    _end.Play();
                    break;
                case DrumMusicTurn.GoesOn when _follow.Part >= 0:
                    Keep(clock);
                    break;
            }

            float back = _follow.Part < 0 || Sounds(brain) ? 1f : brain.IsBreathless ? _whileSheRests : _whileSheLifts;
            _back = Mathf.MoveTowards(_back, back, Time.deltaTime / (back < _back ? StepsBack : StepsBack * 4f));
            Blend(Time.deltaTime);
        }

        static bool Sounds(DrumCaptainBrain brain) => brain.Sounds(brain.Clock.StrokeAfter(brain.Clock.Beats));

        /// <summary>The whole game stands still, and so does the music; true while it does.</summary>
        bool Hold(bool held)
        {
            if (held != _held)
            {
                _held = held;
                foreach (AudioSource source in new[] { _sources[0], _sources[1], _end })
                {
                    if (held)
                    {
                        source.Pause();
                    }
                    else
                    {
                        source.UnPause();
                    }
                }
            }

            return held;
        }

        /// <summary>From now on this march, in the place where her clock is.</summary>
        void TakeUp(BeatClock clock, float within)
        {
            Leave(TakesUp);
            _now = 1 - _now;
            AudioClip march = _marches[_follow.Part];
            AudioSource source = _sources[_now];
            source.clip = march;
            source.pitch = Rate(march, clock);
            source.volume = 0f;
            source.Play();
            source.timeSamples = Mathf.Clamp((int)(_follow.At(clock.Beats) / DrumMusicFollow.Beats * march.samples), 0, march.samples - 1);
            _gains[_now] = 0f;
            _wants[_now] = 1f;
            _takes[_now] = within;
            Off = 0f;
        }

        void Leave(float within)
        {
            _wants[_now] = 0f;
            _takes[_now] = within;
        }

        void Keep(BeatClock clock)
        {
            AudioSource source = _sources[_now];
            AudioClip march = source.clip;
            double length = march.samples / (double)march.frequency;
            double wanted = _follow.At(clock.Beats) / DrumMusicFollow.Beats * length, heard = source.timeSamples / (double)march.frequency;
            float nudge = _follow.Steer(wanted, heard, length, Time.deltaTime, out bool tooFar);
            Off = Mathf.DeltaAngle((float)(heard / length * 360d), (float)(wanted / length * 360d)) / 360f * (float)length;
            if (tooFar)
            {
                TakeUp(clock, TakesUp);
                return;
            }

            source.pitch = Rate(march, clock) * nudge;
        }

        /// <summary>As fast as her drum: 1 as long as the march was made for this beat.</summary>
        static float Rate(AudioClip march, BeatClock clock) => BossNumbers.Clock(1f) * march.length / DrumMusicFollow.Beats / clock.BeatLength;

        void Blend(float deltaTime)
        {
            float loud = _volume * SoundPlayer.MusicVolume;
            for (int i = 0; i < _sources.Length; i++)
            {
                _gains[i] = Mathf.MoveTowards(_gains[i], _wants[i], deltaTime / _takes[i]);
                _sources[i].volume = _gains[i] * _back * loud * SoundPlayer.MusicLeft;
                if (_gains[i] <= 0f && _wants[i] <= 0f && _sources[i].isPlaying)
                {
                    _sources[i].Stop();
                }
            }

            // Not with what is left of the music: the toll for a fallen boss makes that step back, and the two belong together.
            _end.volume = loud;
        }
    }
}
