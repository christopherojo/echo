using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Audio;
using Echo.Bosses;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.Training;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Mile
{
    /// <summary>
    /// The court of the post house: two fights against foes of the stages before, whom the road remembers in violet. In the second two of them
    /// carry a light that only an echo puts out (<see cref="EchoLamp"/>). The way on is barred until both are won, and the way back while
    /// they fight: as on every boss's ground, whoever is still outside then stands beside the others.
    /// </summary>
    public sealed class PostCourt : MonoBehaviour, IStageWork
    {
        /// <summary>So far from what bars a way is somebody clear of it (m); so far past its ends are they still in that way; so far past the edge of the floor still in the court.</summary>
        const float ClearOf = 0.45f, Beside = 0.5f, Edge = 1.5f;

        /// <summary>Nobody begins the fight by standing where the party came back to: only once they are so far from there (m).</summary>
        const float OnTheWay = 4f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TangledMileConfig _config;

        [Tooltip("The fight begins when somebody is so near to its middle (m).")]
        [SerializeField] Vector3 _middle;
        [SerializeField] float _begins = 7.5f;
        [SerializeField] GuardPost _first;
        [SerializeField] GuardPost _second;
        [SerializeField] EchoLamp[] _lamps = Array.Empty<EchoLamp>();

        [Tooltip("Gives whoever has none an echo as long as it is fought here.")]
        [SerializeField] EchoSpring _spring;

        [Tooltip("What bars the way on; its z looks out of the court.")]
        [SerializeField] GameObject _barrier;

        [Tooltip("What bars the way back while they fight; its z looks into the court.")]
        [SerializeField] GameObject _wayBack;

        [Tooltip("How wide the two ways are, the one on and the one back (m).")]
        [SerializeField] float _onWide = 5.4f;
        [SerializeField] float _backWide = 4.6f;

        [Tooltip("The whole court: its middle, and how far it reaches (m).")]
        [SerializeField] Vector3 _courtAt;
        [SerializeField] float _courtReach = 11.5f;

        [Tooltip("Whoever begins at this checkpoint or beyond has won here.")]
        [SerializeField] int _checkpointBeyond = 3;

        [Tooltip("What the remembered ones are made of.")]
        [SerializeField] Material _memory;

        readonly HashSet<Enemy> _seen = new HashSet<Enemy>();
        CourtState _state;
        GuardPost _called;
        int _bearers;

        public bool IsOpen => _state.IsOpen;
        public Vector3 Middle => _middle;

        /// <summary>The way back is barred.</summary>
        public bool IsShut => _wayBack.activeSelf;
        public int Standing => _first.Alive.Count(Stands) + _second.Alive.Count(Stands);
        public IReadOnlyList<EchoLamp> Lamps => _lamps;
        public GuardPost First => _first;
        public GuardPost Second => _second;

        void Awake()
        {
            _state = new CourtState(_config.CourtBreath);
            _wayBack.SetActive(false);
        }

        void Start() => _spring.Needed = player => !_state.IsOpen && PracticeNear.Is(player, _middle, _begins * 2f);

        /// <summary>Everyone is down: the way back is free again, and the court waits until somebody begins anew.</summary>
        void GoBack()
        {
            _state.GoBack();
            _wayBack.SetActive(false);
            _called = null;
            _bearers = 0;
            foreach (EchoLamp lamp in _lamps)
            {
                lamp.PutAway();
            }
        }

        static bool Stands(Enemy guard) => guard != null && !guard.IsDead;

        void Update()
        {
            if (GamePause.IsPaused || _state.IsOpen)
            {
                return;
            }

            if (_joinManager.CheckpointOrder >= _checkpointBeyond)
            {
                SetDone(1);
                return;
            }

            if (_state.IsFighting && PartyFight.EveryoneDown(_joinManager.Players))
            {
                GoBack();
                return;
            }

            Remember(_first);
            Remember(_second);
            int burning = _lamps.Count(lamp => lamp.Burns) + (_called == _second ? WillLight() : 0);
            bool beaten = _called != null && _called.Cleared;
            switch (_state.Tick(Time.deltaTime, PartyFight.Anyone(_joinManager.Players, at => Begins(at, _middle, _begins, _joinManager.SpawnPosition)), beaten, burning))
            {
                case CourtStep.CallFirst:
                    Shut();
                    Call(_first);
                    break;
                case CourtStep.CallSecond:
                    Call(_second);
                    break;
                case CourtStep.Opens:
                    Open();
                    break;
            }

            if (_state.IsFighting)
            {
                PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, _courtAt);
            }
        }

        /// <summary>Whoever lies down outside is brought along, too, or nobody could help them up.</summary>
        void Shut()
        {
            _wayBack.SetActive(true);
            PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, _courtAt);
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player.IsDead && !IsInside(player.transform.position))
                {
                    player.LieBesidePartner();
                }
            }
        }

        bool IsInside(Vector3 at)
        {
            Vector3 away = at - _courtAt;
            return new Vector2(away.x, away.z).magnitude <= _courtReach + Edge
                && !IsInWay(at, _barrier.transform.position, _barrier.transform.forward, _onWide) && !IsInWay(at, _wayBack.transform.position, -_wayBack.transform.forward, _backWide);
        }

        /// <summary>Whoever stands here begins the fight.</summary>
        /// <param name="cameBack">Where the party comes back to after a lost try: the court's own checkpoint is at its edge.</param>
        public static bool Begins(Vector3 at, Vector3 middle, float reach, Vector3 cameBack) =>
            (at - middle).sqrMagnitude <= reach * reach && (at - cameBack).sqrMagnitude > OnTheWay * OnTheWay;

        /// <summary>In the way that is barred there, or behind it.</summary>
        /// <param name="way">Out of the court, level.</param>
        public static bool IsInWay(Vector3 at, Vector3 bar, Vector3 way, float wide)
        {
            Vector3 away = at - bar;
            return Vector3.Dot(away, way) > -ClearOf && Mathf.Abs(Vector3.Dot(away, Vector3.Cross(Vector3.up, way))) < wide * 0.5f + Beside;
        }

        /// <summary>Lights that have yet to come, as long as anybody is still to rise who could carry them.</summary>
        int WillLight() => _second.Cleared ? 0 : _lamps.Length - _bearers;

        void Call(GuardPost post)
        {
            _called = post;
            post.CallAgain();
        }

        void Open()
        {
            _barrier.SetActive(false);
            _wayBack.SetActive(false);
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.8f, pitchJitter: 0f);
            SoundPlayer.PlayCue(lib => lib.StoneGrind, volume: 0.5f, worldPos: _barrier.transform.position);
            MechanismCameraFocus.Play(this, _barrier.transform.position + Vector3.up, 1.4f);
            PartyReturn.Here?.WriteDownSoon();
        }

        /// <summary>Whoever has just risen becomes violet, and the first of the second fight get their light.</summary>
        void Remember(GuardPost post)
        {
            foreach (Enemy guard in post.Alive)
            {
                if (!Stands(guard) || !_seen.Add(guard))
                {
                    continue;
                }

                foreach (Renderer part in guard.GetComponentsInChildren<Renderer>(true))
                {
                    if (part is SkinnedMeshRenderer || part is MeshRenderer && part.sharedMaterial != null && part.sharedMaterial.shader.name.Contains("Toon"))
                    {
                        part.sharedMaterials = Enumerable.Repeat(_memory, part.sharedMaterials.Length).ToArray();
                        part.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }

                if (post == _second && _bearers < _lamps.Length)
                {
                    _lamps[_bearers++].Light(guard, _config.LightMends);
                }
            }
        }

        public int Done => _state.IsOpen ? 1 : 0;

        public void SetDone(int done)
        {
            if (done != 0)
            {
                _state.Open();
                _barrier.SetActive(false);
                _wayBack.SetActive(false);
            }
        }
    }
}
