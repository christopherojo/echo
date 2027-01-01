using Echo.Audio;
using Echo.Session;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// Plays the beat of a race: four loops of one length (Art/Audio/Claude/make_mile.py) that start on the same sample and run together, so a
    /// voice can come in at any time. They lie over the stage's own piece beat on beat, and count as music for the player's settings. When each
    /// is heard: <see cref="CourseBeat"/>.
    /// </summary>
    public sealed class CourseMusic : MonoBehaviour
    {
        /// <summary>All four are told so long before that they start: then they do it together (s).</summary>
        const float Ahead = 0.05f;

        /// <summary>How long it takes to step back for a pause (s).</summary>
        const float StepsBack = 0.12f;

        readonly CourseBeat _beat = new CourseBeat();
        readonly AudioSource[] _sources = new AudioSource[CourseBeat.Voices];
        MusicRig _stage;
        float _volume;
        float _open;
        int _voices = 1;
        bool _plays;

        void Awake()
        {
            for (int i = 0; i < _sources.Length; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.priority = 0;
                source.volume = 0f;
                _sources[i] = source;
            }
        }

        /// <param name="volume">Before the player's own music volume (share).</param>
        public void Begin(float volume)
        {
            _volume = volume;
            _voices = 1;
            _open = 1f;
            _beat.Begin();
        }

        /// <param name="voices">How many it should have from the next bar on, 1 to 4.</param>
        public void Keep(int voices) => _voices = voices;

        public void End() => _beat.End();

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _open = Mathf.MoveTowards(_open, GamePause.IsPaused ? 0f : 1f, dt / StepsBack);
            if (_beat.IsSilent || _open <= 0f)
            {
                Stop();
                return;
            }

            if (!_plays)
            {
                Play();
            }

            AudioSource first = _sources[0];
            _beat.Tick(dt, first.clip != null ? first.timeSamples / (float)first.clip.samples : 0f, _voices);
            float loud = _volume * _open * SoundPlayer.MusicVolume * SoundPlayer.MusicLeft;
            for (int i = 0; i < _sources.Length; i++)
            {
                _sources[i].volume = _beat.Of(i) * loud;
            }
        }

        void Play()
        {
            _plays = true;
            if (_stage == null)
            {
                _stage = FindAnyObjectByType<MusicRig>();
            }

            AudioLibrary library = AudioLibrary.Load();
            int at = _stage != null ? _stage.PieceAt : -1;
            double when = AudioSettings.dspTime + Ahead;
            for (int i = 0; i < _sources.Length; i++)
            {
                AudioSource source = _sources[i];
                source.clip = library != null ? library.MileVoice(i) : null;
                if (source.clip != null)
                {
                    // The stage's piece is twice as slow, and a whole number of rounds long: the same sample is the same beat.
                    source.timeSamples = at < 0 ? 0 : (at + (int)(Ahead * source.clip.frequency)) % source.clip.samples;
                    source.PlayScheduled(when);
                }
            }
        }

        void Stop()
        {
            if (!_plays)
            {
                return;
            }

            _plays = false;
            foreach (AudioSource source in _sources)
            {
                source.volume = 0f;
                source.Stop();
            }
        }
    }
}
