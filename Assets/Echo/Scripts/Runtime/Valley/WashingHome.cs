using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// The washing line has lost its pole and lies in the grass; she holds on to it, waves toward the pole and calls. The wind has blown
    /// the pole down to the steps: there it leans with a sheet caught on its end, an empty hold at each end and a ring of light under it.
    /// It is five metres long: two carry it up over the terraces between them (<see cref="PoleWork"/>), one alone can only drag it.
    /// Left on the way it goes back (<see cref="WayBack"/>). Once it stands, the wind is back. With three or four players the others
    /// keep the enemies off on the way and then hold the line up, or the pole can't be put under it (<see cref="HandSpots"/>).
    /// </summary>
    public sealed class WashingHome : MonoBehaviour, ILoad, IStageWork, IRiddle
    {
        const float HandHeight = 0.98f, Lying = 0.02f, RingRadius = 1f;

        /// <summary>This end leans on something until it is taken up.</summary>
        const int Leans = 1;
        static readonly Color Chip = new Color(0.93f, 0.88f, 0.98f), ChipShade = new Color(0.66f, 0.58f, 0.78f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] ValleyConfig _config;
        [SerializeField] ValleyMorning _morning;
        [SerializeField] int _home;
        [SerializeField] ValleyPerson _washer;

        [Tooltip("The pole, lying along its x with its middle at its origin, and where it is to stand.")]
        [SerializeField] Transform _pole;
        [SerializeField] Vector3 _place;

        [Tooltip("Where it was blown to, one end of it leans this high (m).")]
        [Min(0f)] [SerializeField] float _lean = 1.5f;

        [Tooltip("The empty holds at its two ends: they shine while nobody has them.")]
        [SerializeField] Transform[] _holds = Array.Empty<Transform>();

        [Tooltip("The line with the washing, hanging where it does once the pole stands; it turns round its x in the wind.")]
        [SerializeField] WashingLine _line;

        [Tooltip("Shines on it while it waits to be found (optional).")]
        [SerializeField] GameObject _glint;

        [Tooltip("Come as soon as the pole is taken up.")]
        [SerializeField] GuardPost[] _called = Array.Empty<GuardPost>();
        [SerializeField] Material _debrisMaterial;

        [Tooltip("The rings where somebody has to stand, and the light the pole goes back as.")]
        [SerializeField] Material _ringMaterial;
        [SerializeField] Material _moteMaterial;

        [Tooltip("What nobody comes back from: the pole doesn't either (optional).")]
        [SerializeField] ValleyDeep _deep;

        static readonly RaycastHit[] Under = new RaycastHit[12];

        readonly PlayerController[] _at = new PlayerController[2];
        readonly float[] _ground = new float[2];
        readonly float[] _lift = new float[2];
        readonly StandRing[] _rings = new StandRing[2];
        readonly StandWork[] _takes = { new StandWork(), new StandWork() };
        LightStream _calling;
        float _sinceMote;
        WayBack _back;
        Vector3 _first;
        Vector2 _firstAlong;
        Vector3 _creaked;
        bool _moved;
        readonly FreeHands _hands = new FreeHands();
        Vector3 _lineStands;
        Quaternion _lineTurn;
        Vector3 _from;
        Quaternion _fromTurn;
        float _raised = -1f;
        float _wind;
        bool _found;
        HandSpots _lifting;
        Vector3[] _liftAt;
        float _lifted;

        public PoleWork Pole { get; private set; }
        public int Bearers => (_at[0] != null ? 1 : 0) + (_at[1] != null ? 1 : 0);
        public bool Stands => _raised >= 1f;
        public Vector3 Place => _place;
        public Vector3 HandAt(int end) => OnGround(end);

        /// <summary>1: the line lies in the grass. 0: it hangs as it should.</summary>
        public float Broken => (1f - _lifted * _config.LineLift) * (_raised < 0f ? 1f : Mathf.Pow(1f - _raised, 3f));

        /// <summary>Who holds the line up, with three or four players, and where.</summary>
        public HandSpots Lifting => _lifting;
        public Vector3 LiftAt(int hand) => _liftAt[hand];

        /// <summary>It was left on the way and is going back to where it was found.</summary>
        public bool GoesBack => _back.IsUnderWay;

        /// <summary>Where it was found (its middle).</summary>
        public Vector3 First => _first;

        public float SpeedShare => Bearers == 2 ? _config.TogetherSpeed : _joinManager.Players.Count < 2 ? _config.AloneSpeed : _config.DragSpeed;

        void Awake()
        {
            Vector3 along = _pole.right;
            Pole = new PoleWork(new Vector2(_pole.position.x, _pole.position.z), new Vector2(along.x, along.z), _config.Grip);
            _ground[0] = _ground[1] = _pole.position.y;
            _lift[Leans] = _lean;
            _lift[1 - Leans] = Lying;
            _first = _pole.position;
            _firstAlong = Pole.Along;
            _back = new WayBack(_config, transform, _pole, _glint, _moteMaterial);
            for (int end = 0; end < 2; end++)
            {
                _rings[end] = new StandRing(transform, _ringMaterial, RingRadius);
            }

            _calling = new LightStream(transform, _moteMaterial, 30);
            _lineStands = _line.transform.position;
            _lineTurn = _line.transform.rotation;
            _lifting = new HandSpots(transform, _config.LineReach, 2.7f);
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

        public bool IsSolved => _raised >= 0f;

        /// <summary>The pole goes up by itself from wherever it lies, out of whosever hands it was in.</summary>
        public void Solve()
        {
            if (_raised < 0f)
            {
                _found = true;
                GoUp();
            }
        }

        void GoUp()
        {
            Release(0);
            Release(1);
            _from = _pole.position;
            _fromTurn = _pole.rotation;
            _raised = 0f;
            _back.Rest();
            SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.6f, worldPos: _place, pitch: 0.8f);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            _back.Tick(dt);
            if (_raised >= 0f)
            {
                Lift(dt);
                Raise(dt);
            }
            else
            {
                LetGoes();
                Move(dt);
                Return(dt);
                Take(dt);
                // Only now: picked up again beside its place, it mustn't go up before the others are asked for.
                Lift(dt);
                if (Bearers > 0 && _lifting.AreAllHeld && (Pole.Middle - new Vector2(_place.x, _place.z)).magnitude < _config.RaiseReach)
                {
                    GoUp();
                }
            }

            Call(dt);
            Blow(dt);
            if (_glint != null && _glint.activeSelf != (Bearers == 0 && _raised < 0f))
            {
                _glint.SetActive(!_glint.activeSelf);
            }

            if (_washer != null)
            {
                _washer.Watches = _raised < 0f ? _pole : null;
            }
        }

        /// <summary>As soon as somebody has the pole the others are wanted at the line, all but two. It comes up for each of them who is there.</summary>
        void Lift(float dt)
        {
            _liftAt ??= UnderTheLine();
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            bool waits = _raised < 0f;
            _lifting.Tick(dt, waits && Bearers > 0 ? HandPlaces.LeftOver(HandPlaces.Standing(players), 2) : 0, _liftAt, players);
            if (waits)
            {
                _lifted = Mathf.MoveTowards(_lifted, _lifting.Wanted > 0 ? (float)_lifting.Held / _lifting.Wanted : 0f, dt * 2f);
            }
        }

        /// <summary>To the right of its middle, where it lies, on the ground a little in front of it.</summary>
        Vector3[] UnderTheLine()
        {
            var at = new Vector3[PlayerDeviceRoster.MaxPlayers - 2];
            for (int i = 0; i < at.Length; i++)
            {
                Vector3 over = _lineStands + _lineTurn * new Vector3(_config.LineFrom + _config.LineApart * i, 0f, -0.9f);
                at[i] = new Vector3(over.x, Ground(new Vector3(over.x, _place.y + 2.4f, over.z), _place.y), over.z);
            }

            return at;
        }

        /// <summary>Whoever is needed sees where: an empty hold and a ring at each free end, and light that rises where the pole's foot goes.</summary>
        void Call(float dt)
        {
            float breath = 1f + 0.12f * Mathf.Sin(Time.time * 3.4f);
            for (int end = 0; end < 2; end++)
            {
                bool free = _raised < 0f && _at[end] == null && !_back.IsUnderWay;
                _rings[end].Tick(dt, free, _raised < 1f ? OnGround(end) : _place, _raised < 0f ? _takes[end].Share : 0f);
                if (end < _holds.Length)
                {
                    _holds[end].localScale = Vector3.one * (free ? breath : 0f);
                }
            }

            _sinceMote += dt;
            if (_raised < 0f && Bearers > 0 && _sinceMote > 0.09f)
            {
                _sinceMote = 0f;
                _calling.Flow(_place + Vector3.up * 0.5f, 0.15f, _place + Vector3.up * 4.4f, 0.12f, 1.6f, 1, new Color(1f, 0.82f, 0.45f), new Color(1f, 0.95f, 0.8f));
            }

            _calling.Tick(dt);
        }

        /// <summary>Left on the way, it goes back to where it was found.</summary>
        void Return(float dt)
        {
            if (Bearers > 0)
            {
                _moved = true;
                _back.Rest();
                return;
            }

            Vector3 middle = _pole.position, a = OnGround(0), b = OnGround(1);
            float nearest = Mathf.Min(Stray.Nearest(_joinManager.Players, middle), Mathf.Min(Stray.Nearest(_joinManager.Players, a), Stray.Nearest(_joinManager.Players, b)));
            bool lost = _deep != null && (_deep.IsDeep(a) || _deep.IsDeep(b));
            if (_moved && _back.IsDue(dt, middle, _first, nearest, lost))
            {
                _moved = false;
                Pole.Put(Flat(_first), _firstAlong);
                _ground[0] = _ground[1] = _first.y;
                _lift[Leans] = _lean;
                _lift[1 - Leans] = Lying;
                Move(0f);
                _back.Go(middle, _pole.position);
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

        void Move(float dt)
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

            for (int end = 0; end < 2; end++)
            {
                float wanted = _at[end] != null ? HandHeight : end == Leans && !_moved ? _lean : Lying;
                _lift[end] = Mathf.MoveTowards(_lift[end], wanted, _config.LiftSpeed * dt);
            }

            if (Bearers > 0 && (_pole.position - _creaked).magnitude > _config.CreakEvery)
            {
                Creak(0.35f);
            }

            Vector3 a = OnGround(0) + Vector3.up * _lift[0], b = OnGround(1) + Vector3.up * _lift[1];
            _pole.SetPositionAndRotation((a + b) / 2f, Quaternion.FromToRotation(Vector3.right, b - a));
        }

        void Creak(float volume)
        {
            _creaked = _pole.position;
            SoundPlayer.PlayCue(lib => lib.Winch, volume: volume, pitchJitter: 0.12f, worldPos: _creaked, pitch: 1.3f);
        }

        void Take(float dt)
        {
            for (int end = 0; end < 2; end++)
            {
                if (_at[end] != null)
                {
                    continue;
                }

                PlayerController near = _back.IsUnderWay ? null : _hands.Nearest(_joinManager.Players, OnGround(end), _config.TakeReach);
                if (!_takes[end].Tick(dt, near != null, _config.TakeTime))
                {
                    continue;
                }

                _at[end] = near;
                near.Take(this);
                _rings[end].Burst(OnGround(end));
                Creak(0.6f);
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
            _ground[end] = Ground(new Vector3(at.x, _ground[end] + 2.4f, at.y), _ground[end]);
            return new Vector3(at.x, _ground[end], at.y);
        }

        static float Ground(Vector3 from, float otherwise)
        {
            float best = float.NegativeInfinity;
            int count = Physics.RaycastNonAlloc(from, Vector3.down, Under, 6f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!(Under[i].collider is CharacterController) && Under[i].point.y > best)
                {
                    best = Under[i].point.y;
                }
            }

            return best > float.NegativeInfinity ? best : otherwise;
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

        /// <summary>In the grass without its pole; full of wind with it.</summary>
        void Blow(float dt)
        {
            _wind = Mathf.MoveTowards(_wind, Stands ? 1f : 0f, dt / 1.6f);
            float now = Time.time, gust = 0.65f + 0.35f * Mathf.Sin(now * 0.8f) * Mathf.Sin(now * 0.37f + 1f);
            float swing = _wind * (34f * gust + 7f * Mathf.Sin(now * 5.3f) + 3f * Mathf.Sin(now * 9.1f));
            _line.transform.SetPositionAndRotation(_lineStands, _lineTurn * Quaternion.Euler(-swing, 0f, 0f));
            _line.Show(Broken);
        }
    }
}
