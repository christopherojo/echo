using System;
using Echo.Audio;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// The person with the kite. At the beginning they tie its tail and wait for two people; when somebody comes they hold it out,
    /// look past them, and let it fly: to the bell, where it stays until the homes are at rest. At the end of the valley they
    /// have it back, and look past the two at a light behind them. Nobody has to stay and watch.
    /// </summary>
    public sealed class KiteMaker : MonoBehaviour, IStageWork
    {
        [Serializable]
        public struct Gesture
        {
            public AnimationClip Clip;

            [Tooltip("How long until the next one (s).")]
            [Min(0f)] public float Lasts;
        }

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] ValleyConfig _config;
        [SerializeField] ValleyPerson _person;

        [Tooltip("One after the other, once somebody is near.")]
        [SerializeField] Gesture[] _gestures = Array.Empty<Gesture>();

        [Tooltip("The kite in their hand, small as it is there.")]
        [SerializeField] Transform _kite;

        [Tooltip("Where the kite flies to; nowhere if there is no morning here.")]
        [SerializeField] ValleyMorning _morning;

        [Tooltip("Which gesture lets the kite go, and how far into it (s).")]
        [SerializeField] int _letsGo;
        [SerializeField, Min(0f)] float _after = 0.87f;

        [Tooltip("The light behind the two, at the very end (optional).")]
        [SerializeField] SmallLight _lantern;

        int _now = -1;
        float _time;
        float _flown = -1f;
        Vector3 _from, _size;
        Quaternion _turn;
        bool _gone;

        /// <summary>They have begun to show what they have to show.</summary>
        public bool HasBegun => _now >= 0;
        public bool KiteFlies => _flown >= 0f;

        void Start()
        {
            if (_morning != null)
            {
                _morning.KiteHangs = false;
            }

            if (_lantern != null)
            {
                _lantern.Glow = 0f;
            }
        }

        /// <summary>Whoever has seen them once doesn't see them again.</summary>
        public int Done => HasBegun ? 1 : 0;

        public void SetDone(int done)
        {
            _now = _gestures.Length;
            _gone = true;
            _person.BeGone();
            if (_lantern != null)
            {
                _lantern.Glow = 1f;
            }

            if (_morning != null)
            {
                _morning.KiteHangs = true;
                _morning = null;
                Destroy(_kite.gameObject);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_flown >= 0f)
            {
                Fly(dt);
            }

            if (_gone)
            {
                return;
            }

            if (_now < 0)
            {
                if (IsSomebodyNear())
                {
                    Next();
                }

                return;
            }

            _time += dt;
            if (_morning != null && _now == _letsGo && _flown < 0f && _time >= _after)
            {
                LetFly();
            }

            if (_lantern != null)
            {
                // It comes up with their last look and stays.
                _lantern.Glow = Mathf.MoveTowards(_lantern.Glow, _now >= _letsGo ? 1f : 0f, dt * 0.6f);
            }

            if (_time >= _gestures[_now].Lasts)
            {
                Next();
            }
        }

        bool IsSomebodyNear()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 off = player.transform.position - transform.position;
                if (!player.IsDead && new Vector2(off.x, off.z).magnitude < _config.MeetReach)
                {
                    return true;
                }
            }

            return false;
        }

        void Next()
        {
            _now++;
            _time = 0f;
            if (_now < _gestures.Length)
            {
                _person.Play(_gestures[_now].Clip, once: true);
                return;
            }

            _gone = true;
            _person.LetGo(_config.FarewellTime);
        }

        void LetFly()
        {
            _flown = 0f;
            _person.HandOver(_kite);
            _kite.SetParent(transform, true);
            _from = _kite.position;
            _turn = _kite.rotation;
            _size = _kite.localScale;
            SoundPlayer.PlayCue(lib => lib.Roll, volume: 0.6f, worldPos: _from);
        }

        /// <summary>Up over the road and across to the bell, growing on the way to the size it has there.</summary>
        void Fly(float dt)
        {
            _flown += dt / _config.KiteFlight;
            float t = Mathf.Clamp01(_flown), way = t * t * (3f - 2f * t), now = Time.time;
            Vector3 swing = new Vector3(Mathf.Sin(now * 2.1f) * 1.6f, Mathf.Sin(now * 3.3f) * 0.5f, 0f) * Mathf.Sin(t * Mathf.PI);
            _kite.position = Vector3.Lerp(_from, _morning.KitePlace, way) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * _config.KiteArc) + swing;
            _kite.localScale = Vector3.Lerp(_size, Vector3.one, t);
            _kite.rotation = Quaternion.Slerp(_turn, Quaternion.Euler(14f * Mathf.Sin(now * 2.6f), 0f, 26f * Mathf.Sin(now * 1.9f)), Mathf.Min(1f, t * 5f));
            if (_flown >= 1f)
            {
                _flown = -1f;
                _morning.KiteHangs = true;
                _morning = null;
                Destroy(_kite.gameObject);
            }
        }
    }
}
