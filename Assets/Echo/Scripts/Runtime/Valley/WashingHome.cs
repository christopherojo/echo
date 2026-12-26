using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// The washing line has lost its pole, and the wind has gone out of it. The pole is five metres long: two carry it up over the
    /// terraces between them (<see cref="PoleWork"/>), one alone can only drag it. Once it stands, the wind is back.
    /// </summary>
    public sealed class WashingHome : MonoBehaviour, ILoad, IStageWork
    {
        const float HandHeight = 0.98f, Lying = 0.02f;
        static readonly Color Chip = new Color(0.93f, 0.88f, 0.98f), ChipShade = new Color(0.66f, 0.58f, 0.78f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] ValleyConfig _config;
        [SerializeField] ValleyMorning _morning;
        [SerializeField] int _home;
        [SerializeField] ValleyPerson _washer;

        [Tooltip("The pole, lying along its x with its middle at its origin, and where it is to stand.")]
        [SerializeField] Transform _pole;
        [SerializeField] Vector3 _place;

        [Tooltip("The line with the washing, hanging where it does once the pole stands; it turns round its x in the wind.")]
        [SerializeField] Transform _line;

        [Tooltip("Without the pole the line hangs this much lower (m).")]
        [Min(0f)] [SerializeField] float _sag = 1.7f;

        [Tooltip("Shines on it while it waits to be found (optional).")]
        [SerializeField] GameObject _glint;

        [Tooltip("Come as soon as the pole is taken up.")]
        [SerializeField] GuardPost[] _called = Array.Empty<GuardPost>();
        [SerializeField] Material _debrisMaterial;

        static readonly RaycastHit[] Under = new RaycastHit[12];

        readonly PlayerController[] _at = new PlayerController[2];
        readonly float[] _ground = new float[2];
        readonly FreeHands _hands = new FreeHands();
        Vector3 _lineStands;
        Quaternion _lineTurn;
        Vector3 _from;
        Quaternion _fromTurn;
        float _raised = -1f;
        float _wind;
        bool _found;

        public PoleWork Pole { get; private set; }
        public int Bearers => (_at[0] != null ? 1 : 0) + (_at[1] != null ? 1 : 0);
        public bool Stands => _raised >= 1f;
        public Vector3 Place => _place;
        public Vector3 HandAt(int end) => OnGround(end);

        public float SpeedShare => Bearers == 2 ? _config.TogetherSpeed : _joinManager.Players.Count < 2 ? _config.AloneSpeed : _config.DragSpeed;

        void Awake()
        {
            Vector3 along = _pole.right;
            Pole = new PoleWork(new Vector2(_pole.position.x, _pole.position.z), new Vector2(along.x, along.z), _config.Grip);
            _ground[0] = _ground[1] = _pole.position.y;
            _lineStands = _line.position;
            _lineTurn = _line.rotation;
        }

        public int Done => Stands ? 1 : 0;

        public void SetDone(int done)
        {
            _found = true;
            _raised = _wind = 1f;
            _pole.SetPositionAndRotation(_place + Vector3.up * 2.5f, Quaternion.Euler(0f, 0f, 90f));
            if (_washer != null)
            {
                _washer.BeGone();
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_raised >= 0f)
            {
                Raise(dt);
            }
            else
            {
                LetGoes();
                Move();
                Take();
                if (Bearers > 0 && (Pole.Middle - new Vector2(_place.x, _place.z)).magnitude < _config.RaiseReach)
                {
                    Release(0);
                    Release(1);
                    _from = _pole.position;
                    _fromTurn = _pole.rotation;
                    _raised = 0f;
                }
            }

            Blow(dt);
            if (_glint != null && _glint.activeSelf != (Bearers == 0 && _raised < 0f))
            {
                _glint.SetActive(!_glint.activeSelf);
            }

            if (_washer != null)
            {
                _washer.Watches = Bearers > 0 && _raised < 0f ? _pole : null;
            }
        }

        void LetGoes()
        {
            for (int end = 0; end < 2; end++)
            {
                if (_at[end] != null && (_at[end].IsDead || !ReferenceEquals(_at[end].Load, this)))
                {
                    Release(end);
                }
            }
        }

        void Release(int end)
        {
            if (_at[end] != null)
            {
                _hands.PutDown(_at[end]);
                _at[end].LetGo(this);
                _at[end] = null;
            }
        }

        /// <summary>Attack: they let go of their end.</summary>
        public void Use(PlayerController player, Vector2 way)
        {
            for (int end = 0; end < 2; end++)
            {
                if (_at[end] == player)
                {
                    Release(end);
                }
            }
        }

        static Vector2 Flat(Vector3 at) => new Vector2(at.x, at.z);

        void Move()
        {
            if (Bearers == 2)
            {
                if (!Pole.Carry(Flat(_at[0].transform.position), Flat(_at[1].transform.position), _config.Slack))
                {
                    // Too far apart: it slips out of both their hands.
                    ShardBurst.Spawn(_debrisMaterial, _pole.position, Vector3.up, Chip, ChipShade, 10, 3f, 0.12f);
                    SoundPlayer.PlayCue(lib => lib.Deck1, volume: 0.9f, worldPos: _pole.position);
                    Release(0);
                    Release(1);
                }
            }
            else if (Bearers == 1)
            {
                int end = _at[0] != null ? 0 : 1;
                Pole.Drag(end, Flat(_at[end].transform.position));
            }

            Vector3 a = OnGround(0) + Vector3.up * (_at[0] != null ? HandHeight : Lying), b = OnGround(1) + Vector3.up * (_at[1] != null ? HandHeight : Lying);
            _pole.SetPositionAndRotation((a + b) / 2f, Quaternion.FromToRotation(Vector3.right, b - a));
        }

        void Take()
        {
            for (int end = 0; end < 2; end++)
            {
                if (_at[end] != null)
                {
                    continue;
                }

                PlayerController near = _hands.Nearest(_joinManager.Players, OnGround(end), _config.TakeReach);
                if (near == null)
                {
                    continue;
                }

                _at[end] = near;
                near.Take(this);
                SoundPlayer.PlayCue(lib => lib.Deck2, volume: 0.6f, worldPos: near.transform.position);
                if (!_found)
                {
                    _found = true;
                    foreach (GuardPost post in _called)
                    {
                        post.Call();
                    }
                }
            }
        }

        /// <summary>The ground under this end, and not whoever stands on it. Where there is none it stays as high as it was.</summary>
        Vector3 OnGround(int end)
        {
            Vector2 at = Pole.Hand(end);
            var from = new Vector3(at.x, _ground[end] + 2.4f, at.y);
            float best = float.NegativeInfinity;
            int count = Physics.RaycastNonAlloc(from, Vector3.down, Under, 6f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!(Under[i].collider is CharacterController) && Under[i].point.y > best)
                {
                    best = Under[i].point.y;
                }
            }

            if (best > float.NegativeInfinity)
            {
                _ground[end] = best;
            }

            return new Vector3(at.x, _ground[end], at.y);
        }

        void Raise(float dt)
        {
            float before = _raised;
            _raised = Mathf.Min(1f, _raised + dt / _config.RaiseTime);
            float t = _raised * _raised * (3f - 2f * _raised);
            _pole.SetPositionAndRotation(Vector3.Lerp(_from, _place + Vector3.up * 2.5f, t), Quaternion.Slerp(_fromTurn, Quaternion.Euler(0f, 0f, 90f), t));
            if (before < 1f && _raised >= 1f)
            {
                CameraShake.Add(0.3f);
                ShardBurst.Spawn(_debrisMaterial, _place + Vector3.up * 0.2f, Vector3.up, Chip, ChipShade, 16, 4f, 0.16f);
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, worldPos: _place);
                _morning.Rest(_home, _washer);
            }
        }

        /// <summary>Limp and low without its pole; full of wind with it.</summary>
        void Blow(float dt)
        {
            _wind = Mathf.MoveTowards(_wind, Stands ? 1f : 0f, dt / 1.6f);
            float now = Time.time, gust = 0.65f + 0.35f * Mathf.Sin(now * 0.8f) * Mathf.Sin(now * 0.37f + 1f);
            float lift = _raised < 0f ? 0f : 1f - Mathf.Pow(1f - _raised, 3f);
            float swing = Mathf.Lerp(1.5f * Mathf.Sin(now * 0.6f), 34f * gust + 7f * Mathf.Sin(now * 5.3f) + 3f * Mathf.Sin(now * 9.1f), _wind);
            _line.SetPositionAndRotation(_lineStands + Vector3.down * (_sag * (1f - lift)), _lineTurn * Quaternion.Euler(-swing, 0f, 0f));
        }
    }
}
