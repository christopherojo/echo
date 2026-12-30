using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.World;
using Unity.Cinemachine;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>
    /// The endless fight: somebody stands on the stone in the middle and it begins. Foes step out of the mouths in the hills, wave after
    /// wave (<see cref="EndlessPlan"/>), every few waves a boss; between them the fallen stand up, some life comes back and the ground
    /// changes. All down at once ends it. The numbers are shown and kept, and it can begin anew.
    /// </summary>
    public sealed class EndlessArena : MonoBehaviour
    {
        sealed class Foe
        {
            public Enemy Body;
            public FoeList.Foe Kind;
            public float Lost;
        }

        /// <summary>A beaten boss is gone by itself after a while; at the latest after this (s).</summary>
        const float BossGoesWithin = 12f;

        /// <summary>Once the page lies over them, whoever won goes (s).</summary>
        const float WinnersGoAfter = 0.6f;

        /// <summary>With a boss the floor is shut, and small foes come up out of the ground this far from its middle (m).</summary>
        const float BesideBoss = 11.5f;

        /// <summary>Off the floor and nobody near (m): a foe that finds nobody.</summary>
        const float FloorRadius = 14.5f, Near = 9f;

        [SerializeField] EndlessConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] FoeList _foes;
        [SerializeField] BossGuests _guests;
        [SerializeField] ArenaStones _stones;
        [SerializeField] EndlessLight _light;
        [SerializeField] EndlessHud _hud;
        [SerializeField] EndlessPage _page;

        [Tooltip("Shuts the floor while a boss is on it.")]
        [SerializeField] EndlessRail _rail;

        [Tooltip("On the stone in the middle, where it begins.")]
        [SerializeField] EndlessCarving _carving;

        [Tooltip("Where foes step out, facing the floor.")]
        [SerializeField] Transform[] _mouths = new Transform[0];

        [Header("The view of a boss's fight")]
        [SerializeField] CameraOverlook _view;
        [SerializeField] CinemachineTargetGroup _group;
        [SerializeField] SharedCameraRig _rig;

        [Tooltip("The middle of the floor; it and the boss count this much as a player for the camera's aim.")]
        [SerializeField] Transform _middle;
        [SerializeField, Min(0f)] float _middleWeight = 1f;

        [Header("Looks")]
        [Tooltip("The ring of light round whoever stands on the stone.")]
        [SerializeField] Material _ringMaterial;
        [SerializeField] Material _debrisMaterial;

        readonly List<Foe> _here = new List<Foe>();
        readonly List<FoeList.Foe> _kinds = new List<FoeList.Foe>();
        readonly List<string> _beaten = new List<string>();
        readonly List<Vector3> _living = new List<Vector3>();
        readonly PlayerStageStats[] _before = new PlayerStageStats[PlayerDeviceRoster.MaxPlayers];
        readonly bool[] _took = new bool[PlayerDeviceRoster.MaxPlayers];
        Vector3[] _spots = Array.Empty<Vector3>();
        EndlessPlan _plan;
        EndlessWave _next;
        EndlessReserve _reserve;
        StandRing _ring;
        IBossGuest _boss;
        bool _bossFell;
        float _bossGone;
        float _stood;
        int _nextMouth;
        int _seed;
        bool _isBetter;
        ArenaRecord _best;
        bool _seesAll;

        public EndlessConfig Config => _config;
        public EndlessState State { get; private set; }
        public ArenaStones Stones => _stones;
        public EndlessHud Hud => _hud;
        public EndlessPage Page => _page;
        public EndlessLight Light => _light;
        public EndlessCarving Carving => _carving;
        public EndlessRail Rail => _rail;

        /// <summary>What comes now, or next.</summary>
        public EndlessWave Coming => _next;

        /// <summary>Who stands on the ground now, without a boss.</summary>
        public IEnumerable<Enemy> Foes => _here.Select(foe => foe.Body);
        public int Waiting => _reserve.Count;

        /// <summary>The boss of this wave until it has fallen and gone, else null.</summary>
        public IBossGuest Boss => _boss;

        void Awake()
        {
            State = new EndlessState(_config);
            _reserve = new EndlessReserve(_config.StepOutGap);
            _spots = Array.ConvertAll(_mouths, mouth => mouth.position);
            _ring = new StandRing(transform, _ringMaterial, _config.StandRadius);
        }

        void Start()
        {
            // The page after a lost stage would come over this one, and lead back to a checkpoint.
            if (_joinManager.TryGetComponent(out DeathPage page))
            {
                page.enabled = false;
            }

            _view.On = false;
        }

        void OnDestroy()
        {
            // Whoever goes to the title in the middle has still got as far as they got.
            if (State != null && State.IsRunning)
            {
                Keep();
            }
        }

        /// <summary>Starts it, at once with a later wave to look at something (that is no run that counts). Nothing happens while one runs.</summary>
        /// <param name="seed">The same one brings the same waves; 0: any.</param>
        public void Begin(int firstWave = 1, int seed = 0)
        {
            if (!State.Begin(_joinManager.Players.Count, firstWave))
            {
                return;
            }

            _seed = seed != 0 ? seed : Environment.TickCount;
            _plan = new EndlessPlan(_config, _foes.Foes.Where(foe => foe.Prefab != null), _guests != null ? _guests.All.Count : 0, _seed, State.Wave);
            _beaten.Clear();
            for (int i = 0; i < _before.Length; i++)
            {
                _before[i] = _joinManager.Stats.For(i);
                _took[i] = false;
            }

            Prepare();
        }

        void Update()
        {
            _ring.Tick(Time.deltaTime, State.Phase == EndlessPhase.Waiting, _middle.position, StandShare);
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            _here.RemoveAll(foe => foe.Body == null || foe.Body.IsDead);
            if (State.Phase == EndlessPhase.Waiting)
            {
                WaitForSomebody(dt);
            }
            else if (State.Phase == EndlessPhase.Fighting)
            {
                Fight(dt);
            }

            bool allDown = PartyFight.EveryoneDown(_joinManager.Players) && !TestingCheats.InstantRespawn;
            State.Tick(dt, _joinManager.Players.Count, _here.Count + _reserve.Count + (_boss != null ? 1 : 0), allDown, _stones.IsStill);
            if (State.WaveBegins)
            {
                Send();
            }

            if (State.WaveEnds)
            {
                Rest();
                Prepare();
            }

            if (State.RunEnds)
            {
                _reserve.Clear();
                Keep();
            }

            if (State.PageComes)
            {
                ShowPage();
            }

            if (State.IsRunning)
            {
                foreach (PlayerController player in _joinManager.Players)
                {
                    _took[player.PlayerIndex] = true;
                }
            }
            else if (State.Phase == EndlessPhase.Fallen || State.Phase == EndlessPhase.Page)
            {
                // Nobody comes back before all of them do.
                foreach (PlayerController player in _joinManager.Players)
                {
                    player.Life.HoldReturn();
                }
            }

            if (State.Phase == EndlessPhase.Page && State.PhaseTime > WinnersGoAfter)
            {
                ClearFloor();
            }

            if (_page.IsWavedOn())
            {
                BackToStart();
            }

            _stones.Tires = State.Phase == EndlessPhase.Fighting && _here.Count > 0;
            _hud.IsShown = State.IsRunning || State.Phase == EndlessPhase.Fallen;
            if (State.IsRunning)
            {
                _hud.Count(Math.Max(1, State.Reached), State.Foes, State.Bosses);
            }

            _carving.Show(ArenaRecords.For(_joinManager.Players.Count).Wave, State.Phase == EndlessPhase.Waiting ? 1f : 0f);
        }

        float StandShare => State.Phase != EndlessPhase.Waiting ? 0f : _config.StandTime <= 0f ? _stood : Mathf.Clamp01(_stood / _config.StandTime);

        void WaitForSomebody(float deltaTime)
        {
            bool stands = PartyFight.Anyone(_joinManager.Players, at => Flat(at - _middle.position).magnitude <= _config.StandRadius && Mathf.Abs(at.y - _middle.position.y) < 0.5f);
            _stood = Mathf.Max(0f, _stood + (stands ? deltaTime : -2f * deltaTime));
            if (stands && _stood >= _config.StandTime)
            {
                _ring.Burst(_middle.position);
                SoundPlayer.PlayCue(lib => lib.Alarm, volume: 0.6f, pitchJitter: 0f, worldPos: _middle.position);
                Begin();
            }
        }

        static Vector3 Flat(Vector3 offset) => new Vector3(offset.x, 0f, offset.z);

        // ---- The waves ---------------------------------------------------------------------------------------------------

        /// <summary>What comes next is settled now, for as many as play now, and the ground and the light change for it.</summary>
        void Prepare()
        {
            _stood = 0f;
            _next = _plan.Next(State.Wave, _joinManager.Players.Count);
            _stones.Arrange(EndlessStonePlan.For(_next.Number, _next.HasBoss, _seed));
            _light.Show(State.Wave);
        }

        void Send()
        {
            _reserve.Begin(_next);
            _bossFell = false;
            string title = null;
            if (_next.HasBoss)
            {
                _boss = _guests.All[_next.Boss];
                title = _boss.Title;
                _rail.Shut();
                _boss.Come();
                SeeAll(true);
                if (BringsItsOwn(_boss))
                {
                    _reserve.Clear();
                }
            }

            _hud.NewWave(State.Reached, title);
        }

        /// <summary>Some bosses call small foes of their own. With others beside them it would be a crowd.</summary>
        static bool BringsItsOwn(IBossGuest boss)
        {
            GameObject rig = boss is BossGuest guest ? guest.Rig : null;
            return rig != null && (rig.GetComponentInChildren<GuestHerd>() != null || rig.GetComponentInChildren<GuestBulwark>() != null);
        }

        void Fight(float deltaTime)
        {
            if (_boss != null && !_bossFell && _boss.IsBeaten)
            {
                BossFalls();
            }
            else if (_bossFell)
            {
                _bossGone += deltaTime;
                if (!_boss.IsHere || _bossGone >= BossGoesWithin)
                {
                    LetBossGo();
                }
            }

            LookForTheLost(deltaTime);
            LetTrapsWither();
            _kinds.Clear();
            foreach (Foe foe in _here)
            {
                _kinds.Add(foe.Kind);
            }

            // Not in the moment in which the last player falls.
            FoeList.Foe next = PartyFight.EveryoneDown(_joinManager.Players) ? null : _reserve.Tick(deltaTime, _kinds);
            if (next != null)
            {
                StepOut(next);
            }
        }

        void StepOut(FoeList.Foe kind)
        {
            _living.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                if (!player.IsDead)
                {
                    _living.Add(player.transform.position);
                }
            }

            int mouth = SpawnSpots.Choose(_spots, _living, _nextMouth, _config.SpawnClearance);
            _nextMouth = mouth + 1;
            Vector3 from = _boss == null ? _spots[mouth] : _middle.position + Flat(_spots[mouth] - _middle.position).normalized * BesideBoss;
            Enemy body = FoeList.Call(kind, from, _joinManager.Players);
            body.MemoryShare = _next.MemoryShare;
            body.ExtraPressure = Mathf.Max(0, _next.Pressure - Difficulty.Pressure(_joinManager.Players.Count));
            body.Died += CountFoe;
            _here.Add(new Foe { Body = body, Kind = kind });
        }

        void CountFoe(Enemy foe) => State.CountFoe();

        /// <summary>Foes walk straight at somebody and know no way round a hill. Whoever is stuck there would keep the wave from ending.</summary>
        void LookForTheLost(float deltaTime)
        {
            for (int i = _here.Count - 1; i >= 0; i--)
            {
                Foe foe = _here[i];
                Vector3 at = foe.Body.transform.position;
                bool lost = foe.Body.HasArrived && Flat(at - _middle.position).magnitude > FloorRadius
                    && !PartyFight.Anyone(_joinManager.Players, one => Flat(one - at).magnitude < Near);
                foe.Lost = lost ? foe.Lost + deltaTime : 0f;
                if (foe.Lost >= _config.LostAfter)
                {
                    foe.Body.Died -= CountFoe;
                    foe.Body.Dissolve(_debrisMaterial);
                    _here.RemoveAt(i);
                    _reserve.Again(foe.Kind);
                }
            }
        }

        static bool IsTrap(FoeList.Foe foe) => foe.Prefab.Config is SnarebloomConfig;

        /// <summary>A trap harms nobody who stands still, and hardly anything harms it. With nobody else left it withers, and the wave is over; nobody has beaten it.</summary>
        void LetTrapsWither()
        {
            if (_boss == null && _here.Count > 0 && _here.TrueForAll(foe => IsTrap(foe.Kind)) && _reserve.HasOnly(IsTrap))
            {
                _reserve.Clear();
                SendFoesAway();
            }
        }

        // ---- A boss ------------------------------------------------------------------------------------------------------

        void BossFalls()
        {
            _bossFell = true;
            _bossGone = 0f;
            _beaten.Add(_boss.Title);
            State.CountBoss();
            _reserve.Clear();
            SendFoesAway();
            _rail.Open();
        }

        void LetBossGo()
        {
            SeeAll(false);
            _boss.Leave();
            _boss = null;
            _bossFell = false;
        }

        /// <summary>The camera draws back over the whole floor and keeps its middle in view, as on a boss's own ground, and the boss too.</summary>
        void SeeAll(bool all)
        {
            if (_seesAll == all)
            {
                return;
            }

            _seesAll = all;
            _view.On = all;
            foreach (Transform one in new[] { _middle, _boss.Body })
            {
                if (one != null && all)
                {
                    _group.AddMember(one, _middleWeight, 2f);
                }
                else if (one != null)
                {
                    _group.RemoveMember(one);
                }
            }
        }

        void SendFoesAway()
        {
            foreach (Foe foe in _here)
            {
                if (foe.Body != null && !foe.Body.IsDead)
                {
                    foe.Body.Died -= CountFoe;
                    foe.Body.Dissolve(_debrisMaterial);
                }
            }

            _here.Clear();
        }

        // ---- Between two waves -------------------------------------------------------------------------------------------

        /// <summary>The fallen stand up, everybody may be helped as often as ever again, and motes of life fly up; after a boss a flask for each.</summary>
        void Rest()
        {
            bool boss = _next.HasBoss;
            foreach (PlayerController player in _joinManager.Players)
            {
                player.GetUp();
                player.Life.CountHelpsAnew();
                for (int i = 0; i < (boss ? _config.MotesAfterBoss : _config.Motes); i++)
                {
                    HealthOrb.SpawnSingle(player.transform.position, _config.MoteHeals, _joinManager.Players);
                }

                if (boss && _config.FlasksAfterBoss > 0 && player.AddFlaskCharge(_config.FlasksAfterBoss))
                {
                    ShardBurst.Spawn(_debrisMaterial, player.transform.position + Vector3.up * 1.2f, Vector3.up, PlayerController.HealColor, Color.white, 16, 4f, 0.12f);
                    SoundPlayer.PlayCue(lib => lib.FlaskRefill, volume: 0.7f, worldPos: player.transform.position);
                }
            }
        }

        // ---- The end -----------------------------------------------------------------------------------------------------

        /// <summary>Compares it with the best of a party as large, and keeps it if it is better.</summary>
        void Keep()
        {
            _best = ArenaRecords.For(State.Party);
            _isBetter = State.IsWhole && State.Reached > 0 && ArenaRecords.Report(State.Party, new ArenaRecord(State.Reached, State.Foes, State.Bosses), out _best);
        }

        void ShowPage()
        {
            var result = new EndlessResult
            {
                Run = new ArenaRecord(State.Reached, State.Foes, State.Bosses), Best = _best, BeatsBest = _isBetter && !_best.IsNone, Time = State.Time,
            };
            result.Bosses.AddRange(_beaten);
            for (int i = 0; i < _took.Length; i++)
            {
                if (_took[i])
                {
                    PlayerStageStats now = _joinManager.Stats.For(i), was = _before[i];
                    result.Shares.Add(new EndlessResult.Share(i, _joinManager.PartyConfig.ColorFor(i), now.DamageDone - was.DamageDone, now.DamageTaken - was.DamageTaken, now.EnemiesBeaten - was.EnemiesBeaten));
                }
            }

            _page.Open(result);
        }

        void ClearFloor()
        {
            SendFoesAway();
            _rail.Open();
            if (_boss != null)
            {
                LetBossGo();
            }
        }

        /// <summary>Behind the page's ink: nobody of them is left, and everybody stands at the start as when they came.</summary>
        void BackToStart()
        {
            ClearFloor();
            _view.Stop();
            _page.Close();
            PutEverybodyBack();
            _stones.SinkAtOnce();
            _light.Show(0, atOnce: true);
            State.Leave();
            _stood = 0f;
            _rig.Cut();
        }

        /// <summary>Two by two, as a party comes into a stage.</summary>
        void PutEverybodyBack()
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Quaternion ahead = Quaternion.Euler(0f, _joinManager.SpawnYaw, 0f);
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player.IsDead)
                {
                    player.ForceReviveFull();
                }

                player.BeginWith(new SavedRest { Health = 1f, Echo = 0, Flasks = EchoFlaskLink.Load().StartingCharges });
                int inRow = Mathf.Min(2, players.Count - i / 2 * 2);
                var beside = new Vector3(i % 2 - (inRow - 1) * 0.5f, 0f, -(i / 2)) * _joinManager.PartyConfig.JoinSpawnOffset;
                player.PlaceAt(_joinManager.SpawnPosition + ahead * beside);
            }

            Physics.SyncTransforms();
        }
    }
}
