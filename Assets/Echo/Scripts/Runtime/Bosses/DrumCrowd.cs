using System.Collections.Generic;
using Echo.Audio;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The people on the stands of the Muster Ground, as the Drum Captain remembers them. One mesh for all of them; what they do is decided by
    /// <see cref="DrumCrowdMood"/> and done by its shader (Echo/Crowd), which only gets a few numbers from here. Also their voices, and the
    /// fires on the stands, which jump with the drum.
    /// </summary>
    [DefaultExecutionOrder(10)] // after her: what she has just done they see at once
    public sealed class DrumCrowd : MonoBehaviour
    {
        static readonly int HersId = Shader.PropertyToID("_Hers"), TheirsId = Shader.PropertyToID("_Theirs"), AllId = Shader.PropertyToID("_All"), WaveId = Shader.PropertyToID("_Wave"),
            ThrowId = Shader.PropertyToID("_Throw"), ThereId = Shader.PropertyToID("_There"), LookId = Shader.PropertyToID("_Look");

        /// <summary>Their clapping comes back to the same pose after so many beats.</summary>
        const double BeatsAround = 4d;

        [SerializeField] DrumCaptain _captain;
        [SerializeField] Renderer _people;
        [SerializeField] BeatCloth _fires;
        [SerializeField] DrumSounds _sounds;

        [Tooltip("Many people talking, far away: a loop.")]
        [SerializeField] AudioClip _murmur;

        [Tooltip("How loud their talking gets, and everything else they do (share).")]
        [Range(0f, 1f)] [SerializeField] float _murmurVolume = 0.5f;
        [Range(0f, 1f)] [SerializeField] float _volume = 0.85f;

        [Tooltip("Where their voices come from: how far from the middle of the court, and how high (m).")]
        [Min(0f)] [SerializeField] float _standsRadius = 19f;
        [Min(0f)] [SerializeField] float _standsHeight = 3.5f;

        readonly DrumCrowdMood _mood = new DrumCrowdMood();
        readonly List<SoundHandle> _cries = new List<SoundHandle>();
        MaterialPropertyBlock _numbers;
        AudioSource _talk;

        public DrumCrowdMood Mood => _mood;

        void Awake()
        {
            _numbers = new MaterialPropertyBlock();
            _talk = gameObject.AddComponent<AudioSource>();
            _talk.clip = _murmur;
            _talk.loop = true;
            _talk.playOnAwake = false;
            _talk.spatialBlend = 0f;
            _talk.volume = 0f;
        }

        void OnEnable() => _captain.Happened += Hear;

        void OnDisable() => _captain.Happened -= Hear;

        void Hear(DrumEvent one)
        {
            _mood.Hear(one);
            if (one == DrumEvent.Stroke)
            {
                _fires.Kick(_captain.Brain.Fighting ? 1f : 0.4f);
            }
            else if (one == DrumEvent.CrowdThrows)
            {
                Throw();
            }
        }

        /// <summary>The arms go up where the newest snowball comes from.</summary>
        void Throw()
        {
            IReadOnlyList<DrumSnowball> balls = _captain.Brain.Snowballs;
            for (int i = balls.Count - 1; i >= 0; i--)
            {
                if (!balls[i].GoesBack)
                {
                    Vector3 off = balls[i].Place - _captain.Middle;
                    _mood.Throw(Mathf.Atan2(off.x, off.z) / (2f * Mathf.PI));
                    return;
                }
            }
        }

        void Update()
        {
            float rate = Time.deltaTime > 0f ? 1f : 0f;
            if (rate > 0f)
            {
                _mood.Tick(Time.deltaTime, DrumCrowdView.Of(_captain.Brain, _captain.Config));
                Speak();
                Show();
            }

            Talk(rate);
        }

        void Speak()
        {
            foreach (DrumCrowdCall call in _mood.Calls)
            {
                if (call.Sound == DrumSound.CrowdGasp && _captain.Brain.IsOpen)
                {
                    // It catches in their throats.
                    foreach (SoundHandle cry in _cries)
                    {
                        cry.Stop();
                    }

                    _cries.Clear();
                }

                bool together = call.Sound == DrumSound.CrowdClap || call.Sound == DrumSound.CrowdHands || call.Sound == DrumSound.CrowdStamp;
                float angle = call.Ring * 2f * Mathf.PI;
                Vector3 at = _captain.Middle + Vector3.up * _standsHeight + (call.Ring < 0f ? Vector3.zero : new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * _standsRadius);
                SoundHandle voice = _sounds.Play(call.Sound, at, call.Volume * _volume, rank: together ? SoundRank.Small : SoundRank.Usual);
                if (!together)
                {
                    _cries.RemoveAll(cry => !cry.IsPlaying);
                    _cries.Add(voice);
                }
            }
        }

        void Show()
        {
            _people.enabled = _mood.Shown > 0f;
            Vector3 her = _captain.transform.position;
            double beat = _mood.Beat % BeatsAround;
            _numbers.SetVector(HersId, _mood.Hers);
            _numbers.SetVector(TheirsId, _mood.Theirs);
            _numbers.SetVector(AllId, _mood.All);
            _numbers.SetVector(WaveId, _mood.Wave);
            _numbers.SetVector(ThrowId, _mood.Throwing);
            _numbers.SetVector(ThereId, new Vector4(_mood.Shown, _mood.InAnyOrder ? 1f : 0f, _mood.Support, (float)beat));
            _numbers.SetVector(LookId, new Vector4(her.x, her.z, _mood.Watches, _mood.Glow));
            _people.SetPropertyBlock(_numbers);
        }

        void Talk(float rate)
        {
            float volume = _mood.Murmur * _murmurVolume * SoundPlayer.SfxVolume * rate;
            _talk.volume = volume;
            if (volume > 0.001f && !_talk.isPlaying)
            {
                _talk.Play();
            }
            else if (volume <= 0.001f && _talk.isPlaying)
            {
                _talk.Pause();
            }
        }
    }
}
