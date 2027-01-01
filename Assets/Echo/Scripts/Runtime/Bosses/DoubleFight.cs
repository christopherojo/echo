using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    public enum DoubleStage
    {
        /// <summary>Until somebody comes in.</summary>
        Waiting,
        Entrance,
        Fighting,
        Ending,
        Over,
    }

    /// <summary>
    /// The whole fight against the players' own double, under one object that can stand anywhere: its middle is the middle of a flat
    /// round floor. It begins when somebody comes in or when it is told to, plays the entrance the first time, and starts over when
    /// both players are down. Where they come back is the stage's business.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class DoubleFight : MonoBehaviour
    {
        [SerializeField] DoubleConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Called away from its own ground: no entrance, nobody is brought in from the edge, and nobody lifts a lantern over it at its end.")]
        [SerializeField] bool _isGuest;

        [Tooltip("The flat floor round this object (m).")]
        [SerializeField] float _radius = 18f;

        [Tooltip("Off: only Begin starts it.")]
        [SerializeField] bool _startsWhenEntered = true;
        [SerializeField] DoubleBody _body;

        [Tooltip("Its echo, two behind its blade that also show what is torn out of it, and three that repeat, the last of them also for the one that hunts.")]
        [SerializeField] DoubleGhost[] _ghosts = new DoubleGhost[0];
        [SerializeField] DoubleStory _story;
        [SerializeField] DoubleBar _bar;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        const int Twin = 0, Behind = 1, Repeats = 3;

        /// <summary>Its middle keeps this far from the edge of the floor, and somebody is in from here on (m).</summary>
        const float Rim = 0.7f, Threshold = 1.4f;

        /// <summary>Alone it shines in no one's colour but its own.</summary>
        static readonly Color Violet = new Color(0.62f, 0.4f, 1f);
        static readonly Color Dust = new Color(0.8f, 0.74f, 0.88f), DustShade = new Color(0.46f, 0.38f, 0.6f);

        readonly struct Moment
        {
            public readonly float Time, Heading, Height;
            public readonly Vector2 At;

            public Moment(float time, DoubleFighter who)
            {
                Time = time;
                Heading = who.Heading;
                Height = who.Height;
                At = who.At;
            }
        }

        readonly List<DoubleFoe> _foes = new List<DoubleFoe>();
        readonly List<Moment> _past = new List<Moment>();
        readonly int[] _swings = new int[MoveLedger.Players];
        readonly bool[] _strikes = new bool[MoveLedger.Players];
        // Of its echoes: gold for a blow to parry, red for one to dodge.
        readonly StarFlash[] _glints = new StarFlash[4], _embers = new StarFlash[4];
        DoubleBrain _brain;
        BossStrain _strain;
        BossProgress _progress;
        DustCloud _dust;
        float[][] _shares;
        float _floor;
        float _puff;
        readonly List<DoubleSelf> _selves = new List<DoubleSelf>();
        bool _again;
        bool _wiped;

        public DoubleStage Stage { get; private set; }
        public DoubleBrain Brain => _brain;
        public DoubleConfig Config => _config;
        public DoubleBody Body => _body;
        public DoubleStory Story => _story;

        /// <summary>At its end what it took from them goes back to them, and nobody lifts a lantern over it: the stage goes on from there itself.</summary>
        public bool GivesBack { get; set; }
        public DoubleBar Bar => _bar;
        public IReadOnlyList<DoubleGhost> Ghosts => _ghosts;
        public float Radius => _radius;

        /// <summary>For tests and tuning: how the players fought up to here, instead of what was counted; and which dice it throws.</summary>
        public float[][] Pretend { get; set; }
        public int Seed { get; set; }

        /// <summary>For tests and tuning.</summary>
        public int HitsDealt { get; private set; }
        public int Wipes { get; private set; }

        /// <summary>It has begun: close the way in, turn to its music. Raised once for each try.</summary>
        public event Action Started;

        /// <summary>It is beaten and the lantern has gone out: the way is open.</summary>
        public event Action Beaten;

        /// <summary>What happened in this frame.</summary>
        public event Action<DoubleEvent> Happened;

        /// <summary>A player was struck.</summary>
        public event Action<DoubleHit> Struck;

        void Awake()
        {
            _floor = transform.position.y;
            _progress = new BossProgress(new[] { _config.SecondPart, _config.ThirdPart });
            _dust = new DustCloud(transform, _debrisMaterial, Dust, DustShade, 300);
            for (int i = 0; i < _glints.Length; i++)
            {
                _glints[i] = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
                _embers[i] = StarFlash.Create(transform, _glintMaterial, StarHue.Ember);
            }

            foreach (DoubleGhost ghost in _ghosts)
            {
                ghost.Struck = StrikeEcho;
            }
        }

        void Start()
        {
            Prepare();
            _bar.Hide();
        }

        Vector2 Middle => new Vector2(transform.position.x, transform.position.z);

        Color ColorOf(int player)
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            return players.Count > 1 && player >= 0 && player < players.Count && players[player] != null ? players[player].Color : Violet;
        }

        Vector3 WhereIs(int player) => player < _joinManager.Players.Count && _joinManager.Players[player] != null ? _joinManager.Players[player].transform.position : transform.position;

        bool IsInside(Vector3 at) => (new Vector2(at.x, at.z) - Middle).magnitude < _radius - Threshold && Mathf.Abs(at.y - _floor) < 3f;

        /// <summary>A whole double that nobody has met yet.</summary>
        void Prepare()
        {
            if (_shares == null || !_again)
            {
                _shares = Pretend ?? new float[MoveLedger.Players][];
                for (int i = 0; Pretend == null && i < _shares.Length; i++)
                {
                    _shares[i] = MoveLedger.Current.Shares(i);
                }
            }

            if (_strain == null)
            {
                _strain = _body.Strain = BossStrain.On(_body.Breast, 0.8f, () => _joinManager.Players.Count);
            }

            _strain.Clear();
            _brain = new DoubleBrain(_config, new DoubleGround(Middle, _radius - Rim), _shares, Seed != 0 ? Seed : Environment.TickCount);
            _body.Wake(_brain, _config, ColorOf, WhereIs, _joinManager.Players, _floor);
            _body.Show(false);
            foreach (DoubleGhost ghost in _ghosts)
            {
                ghost.Hide();
            }

            for (int i = 0; i < _glints.Length; i++)
            {
                HideSigns(i);
            }

            _past.Clear();
            _story.Hide();
            Stage = DoubleStage.Waiting;
        }

        /// <summary>It was beaten before the party left the game: nobody is there any more, and nobody hears of it.</summary>
        public void StayBeaten()
        {
            Prepare();
            _bar.Hide();
            _again = true;
            Stage = DoubleStage.Over;
        }

        /// <summary>Starts it now, wherever the players are. The entrance only plays the first time.</summary>
        public void Begin()
        {
            if (Stage != DoubleStage.Waiting)
            {
                return;
            }

            Prepare();
            _wiped = false;
            if (!_isGuest)
            {
                PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, transform.position);
            }

            Started?.Invoke();
            if (_again || _isGuest)
            {
                // It has been waiting for them.
                Fight(Middle + Vector2.up * 2.5f, 180f);
                _body.Show(true);
            }
            else
            {
                Stage = DoubleStage.Entrance;
            }
        }

        void Fight(Vector2 at, float heading)
        {
            Stage = DoubleStage.Fighting;
            _again = true;
            int players = _joinManager.Players.Count;
            _brain.Together = Difficulty.Together(players);
            _brain.Pair = players > 1;
            _brain.Whole = BossNumbers.Health(_config.HealthAlone, _config.HealthTogether - _config.HealthAlone, players);
            _brain.Chain.Set();
            if (!BossChain.Singly)
            {
                _brain.Tricks = Difficulty.BossTricks;
                _brain.Relentless = Difficulty.Level == DifficultyLevel.Impossible;
            }

            _brain.Stand(at, heading);
            _brain.Begin(_progress.Start);
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            switch (Stage)
            {
                case DoubleStage.Waiting when _startsWhenEntered && PartyFight.Anyone(players, IsInside):
                    Begin();
                    break;
                case DoubleStage.Entrance:
                    Selves(players);
                    if (_story.Enter(_body, _config, transform.position, Party(players), ColorOf(players.Count > 1 ? 1 : 0), _selves, _ghosts, dt, out Vector2 at, out float heading))
                    {
                        _story.Hide();
                        Fight(at, heading);
                    }

                    break;
                case DoubleStage.Fighting:
                    Tick(players, dt);
                    break;
                case DoubleStage.Ending:
                    _brain.Tick(dt, _foes);
                    _body.Present(dt);
                    if (_isGuest)
                    {
                        break;
                    }

                    Selves(players);
                    if (GivesBack ? _story.GiveBack(_body, _selves, _ghosts, dt) : _story.Leave(_body, Lamp, dt))
                    {
                        Stage = DoubleStage.Over;
                        if (GivesBack)
                        {
                            StandUp(players);
                        }

                        Beaten?.Invoke();
                    }

                    break;
            }

            if (Stage == DoubleStage.Entrance || Stage == DoubleStage.Fighting)
            {
                Watch(players);
            }
        }

        /// <summary>Where they stand and in which cloak, and what each of them strikes with most.</summary>
        void Selves(IReadOnlyList<PlayerController> players)
        {
            _selves.Clear();
            for (int i = 0; i < players.Count && i < MoveLedger.Players; i++)
            {
                int most = 0;
                float[] shares = _shares[i % _shares.Length];
                for (int move = 1; move < MoveLedger.Attacks; move++)
                {
                    most = shares[move] > shares[most] ? move : most;
                }

                _selves.Add(new DoubleSelf(players[i].transform.position, players[i].transform.eulerAngles.y, players[i].Color, (GuardMove)most));
            }
        }

        /// <summary>That was the lie about them: whoever still lies there stands up.</summary>
        static void StandUp(IReadOnlyList<PlayerController> players)
        {
            foreach (PlayerController player in players)
            {
                if (player.IsDead)
                {
                    player.GetUp();
                }
            }
        }

        /// <summary>North of where it fell, and inside.</summary>
        Vector3 Lamp
        {
            get
            {
                Vector2 at = new DoubleGround(Middle, _radius - 1.5f).Inside(_brain.Body.At + new Vector2(0.5f, 1.7f));
                return new Vector3(at.x, _floor, at.y);
            }
        }

        Vector3 Party(IReadOnlyList<PlayerController> players)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (PlayerController player in players)
            {
                if (player != null && !player.IsDead)
                {
                    sum += player.transform.position;
                    count++;
                }
            }

            return count > 0 ? sum / count : transform.position + Vector3.back * _radius;
        }

        /// <summary>Both down: it waits until somebody lives again, and then everything is as it was.</summary>
        void Watch(IReadOnlyList<PlayerController> players)
        {
            if (!_wiped)
            {
                if (PartyFight.EveryoneDown(players))
                {
                    _wiped = true;
                    Wipes++;
                    _progress.Lost(_brain.Health / _brain.MaxHealth);
                }

                return;
            }

            if (PartyFight.Anyone(players, _ => true))
            {
                _wiped = false;
                _bar.Hide();
                Prepare();
            }
        }

        void Tick(IReadOnlyList<PlayerController> players, float dt)
        {
            _foes.Clear();
            for (int i = 0; i < Mathf.Min(players.Count, MoveLedger.Players); i++)
            {
                PlayerController player = players[i];
                if (player != null)
                {
                    Vector3 at = player.transform.position;
                    _foes.Add(new DoubleFoe(i, new Vector2(at.x, at.z), !player.IsDead, at.y - _floor, Strikes(i, player), player.IsDrinkingFlask));
                }
            }

            if (_strain.IsDue && _brain.GiveWay())
            {
                _strain.Spend();
            }

            float clock = BossNumbers.Clock(dt, _brain.WindUp);
            IReadOnlyList<DoubleHit> hits = _brain.Tick(clock, _foes);
            foreach (DoubleEvent one in _brain.Events)
            {
                Show(one);
                Happened?.Invoke(one);
            }

            foreach (DoubleHit hit in hits)
            {
                Strike(players[hit.Id], hit);
            }

            _body.Present(clock);
            _body.Cue(Soonest(_brain.Body), Soonest(_brain.Body, heavy: true));
            DrawEchoes(clock);
            KeepClear(players);
            Stir(dt);
            _bar.Show(_brain.Health / _brain.MaxHealth, _body.Color, _brain.IsOpen, dt);
            if (_brain.IsDown)
            {
                Stage = DoubleStage.Ending;
                _strain.Clear();
                _bar.Hide();
                foreach (DoubleGhost ghost in _ghosts)
                {
                    ghost.Hide();
                }

                for (int i = 0; i < _glints.Length; i++)
                {
                    HideSigns(i);
                }

                _body.Cue(0f, 0f);
            }
        }

        /// <summary>The attack whose blade sets off in this frame.</summary>
        GuardMove? Strikes(int index, PlayerController player)
        {
            bool cuts = player.IsAttacking && !player.IsCharging;
            bool begins = cuts && (!_strikes[index] || player.SwingId != _swings[index]) && player.ComboStepIndex <= 0;
            _strikes[index] = cuts;
            _swings[index] = player.SwingId;
            var blow = new HitInfo(0f, player.CurrentAttack, player.ComboStepIndex, Vector3.forward, 0f, chargeLevel: player.ChargeLevel);
            return begins && MoveLedger.TryName(blow, out GuardMove move) ? move : (GuardMove?)null;
        }

        void Strike(PlayerController player, DoubleHit hit)
        {
            HitsDealt++;
            Struck?.Invoke(hit);
            bool heavy = hit.Damage >= 20f;
            float damage = BossNumbers.Dealt(hit.Damage * (_brain.Together ? 1f : _config.DamageAlone));
            float knockback = _config.Knockback * (heavy ? 1.3f : 0.8f) * (hit.By.IsBody ? 1f : 0.7f);
            player.ReceiveHit(new IncomingHit(damage, new Vector3(hit.Push.x, 0f, hit.Push.y), knockback, hit.Parryable, hit.Parryable ? () => _brain.Parried(hit) : (Action)null, throws: heavy && hit.By.IsBody));
        }

        /// <summary>A player's blade met one of its echoes.</summary>
        bool StrikeEcho(DoubleGhost ghost, in HitInfo hit)
        {
            if (Stage != DoubleStage.Fighting || hit.AttackerIndex < 0 || hit.AttackerIndex >= MoveLedger.Players || !MoveLedger.TryName(hit, out GuardMove move))
            {
                return false;
            }

            float before = _brain.Health;
            bool twin = ghost.Is == _brain.Twin;
            DoubleWound wound = _brain.StrikeEcho(ghost.Is, hit.AttackerIndex, move, Mathf.Max(0, hit.StepIndex), hit.Damage, Time.time, hit.IsEcho);
            if (wound.Taken == DoubleTaken.Missed)
            {
                return false;
            }

            if (twin)
            {
                _strain.Strike(hit);
            }
            else if (hit.IsEcho)
            {
                // Theirs has met its own: what follows is told by the brain.
                _strain.StrikeMemory();
                return false;
            }

            Vector3 at = ghost.transform.position + Vector3.up * 1.15f;
            float damage = before - _brain.Health;
            if (damage > 0f)
            {
                StageStats.Current?.RecordDamageDone(hit.AttackerIndex, damage, _brain.IsDown);
                FloatingText.Spawn(at + Vector3.up * 1.1f, Mathf.Max(1, Mathf.RoundToInt(damage)).ToString(), hit.DisplayColor);
            }

            bool pushed = wound.Taken == DoubleTaken.Guarded;
            SwordSounds.Hit(hit, at, pushed ? 0.4f : 0.8f);
            if (pushed)
            {
                // The one that hunts takes no harm: one hears it.
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: at, pitch: 1.3f);
            }

            ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up * 0.6f, Violet, Color.white, pushed ? 4 : 10, 5.5f, 0.13f);
            return false;
        }

        /// <summary>Nobody stands inside it while it is on its feet.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            DoubleFighter who = _brain.Body;
            if (who.Height > 0.3f || who.Act == DoubleAct.Slip || who.Act == DoubleAct.Attack && who.Velocity.sqrMagnitude > 9f || !_brain.IsFighting)
            {
                return;
            }

            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead || player.IsRolling || player.transform.position.y > _floor + 1.4f)
                {
                    continue;
                }

                Vector2 off = new Vector2(player.transform.position.x, player.transform.position.z) - who.At;
                float inside = _config.BodyRadius + player.BodyRadius - off.magnitude;
                if (inside > 0f)
                {
                    Vector2 way = off.sqrMagnitude > 0.0004f ? off.normalized : who.Right;
                    player.Shove(new Vector3(way.x, 0f, way.y) * Mathf.Min(inside, 8f * Time.deltaTime));
                }
            }
        }

        // ---- Figures of light -----------------------------------------------------------------------------------------------

        Vector3 Stands(Vector2 at, float height) => new Vector3(at.x, _floor + height, at.y);

        void DrawEchoes(float dt)
        {
            DoubleFighter body = _brain.Body, twin = _brain.Twin;
            After(body, dt);

            if (twin.Act == DoubleAct.Away)
            {
                _ghosts[Twin].Hide();
                HideSigns(0);
            }
            else
            {
                // The more blows it has taken, the more it flickers.
                DrawEcho(twin, _ghosts[Twin], 0, 0.95f - 0.45f * _brain.TwinStrain * (0.5f + 0.5f * Mathf.Sin(Time.time * 29f)), dt);
            }

            // The one that hunts always has the last figure.
            DoubleFighter hunter = _brain.Hunter;
            int slot = 0, end = _ghosts.Length - (_brain.IsHunting ? 1 : 0);
            foreach (DoubleFighter one in _brain.Playing)
            {
                if (Repeats + slot < end)
                {
                    DrawEcho(one, _ghosts[Repeats + slot], 1 + slot, 0.9f, dt);
                    slot++;
                }
            }

            foreach (DoublePlanted one in _brain.Planted)
            {
                if (Repeats + slot < end)
                {
                    // It only waits there; shortly before its turn it draws itself up.
                    float near = Mathf.Clamp01(1f - (one.In - 0.1f) / 0.5f);
                    DoubleGhost ghost = _ghosts[Repeats + slot];
                    // One that strikes together with it is there for all to see from the first moment.
                    ghost.Is = one.Stands;
                    ghost.Show(Stands(one.Stands.At, 0f), one.Heading, ColorOf(one.Style), Mathf.Lerp(one.Paired ? 0.6f : 0.2f, one.Paired ? 0.8f : 0.6f, near) + 0.05f * Mathf.Sin(Time.time * 9f), 0.15f);
                    if (one.Out.HasValue && one.Whole - one.In < DoubleBrain.StepOut)
                    {
                        ghost.Figure.Go(_config.RunSpeed, dt);
                    }
                    else
                    {
                        ghost.Figure.Pose(DoublePoses.Of(one.Of, 0.02f, _config), dt, fades: false);
                    }

                    ghost.Figure.Trail.Forget();
                    HideSigns(1 + slot);
                    slot++;
                }
            }

            for (; Repeats + slot < end; slot++)
            {
                _ghosts[Repeats + slot].Hide();
                HideSigns(1 + slot);
            }

            if (_brain.IsHunting)
            {
                // It thins out before its time is over.
                float left = hunter.Act == DoubleAct.Home ? 0f : Mathf.Clamp01(_brain.HuntLeft / 1.6f);
                DrawEcho(hunter, _ghosts[end], _glints.Length - 1, 0.95f - 0.45f * (1f - left) * (0.5f + 0.5f * Mathf.Sin(Time.time * 31f)), dt);
            }
        }

        /// <summary>Two pictures of where it just was follow its blade. While its own picture tears, they are the slices that stand beside it.</summary>
        void After(DoubleFighter who, float dt)
        {
            _past.Add(new Moment(Time.time, who));
            while (_past.Count > 0 && _past[0].Time < Time.time - 0.3f)
            {
                _past.RemoveAt(0);
            }

            bool cuts = DoublePoses.Cuts(who, _config) && who.Act == DoubleAct.Attack;
            for (int i = 0; i < 2; i++)
            {
                DoubleGhost ghost = _ghosts[Behind + i];
                float late = 0.05f * (i + 1);
                if (_body.Glitch.Torn > 0f && _body.Posed is DoublePose torn)
                {
                    Aside(ghost, i, who, torn, dt);
                    continue;
                }

                if (who.Act == DoubleAct.Quote)
                {
                    GatherIn(ghost, i, who, dt);
                    continue;
                }

                if (!cuts)
                {
                    ghost.Hide();
                    continue;
                }

                Moment then = _past.Find(one => one.Time >= Time.time - late);
                ghost.Show(Stands(then.At, then.Height), then.Heading, _body.Color, 0.34f - 0.14f * i, 0.1f);
                ghost.Figure.Pose(DoublePoses.Of(who.Stroke, who.Stroke.Time - late, _config), dt, fades: false);
                ghost.Figure.Trail.Forget();
            }
        }

        /// <summary>It gives something back: two pictures of itself run into it from both sides, while its sword stands before its face.</summary>
        void GatherIn(DoubleGhost ghost, int which, DoubleFighter who, float dt)
        {
            float left = 1f - Mathf.Clamp01((who.Time - 0.12f * which) / (who.Lasts * 0.6f));
            Vector2 at = who.At + who.Right * ((which == 0 ? 1.9f : -1.9f) * left * left);
            ghost.Show(Stands(at, 0f), who.Heading, _body.Color, left > 0.02f ? 0.55f : 0f, 0.35f);
            if (ghost.IsShown && DoublePoses.Of(who, _config) is DoublePose pose)
            {
                ghost.Figure.Pose(pose, dt, fades: false);
                ghost.Figure.Trail.Forget();
            }
        }

        /// <summary>What is missing from it, a little to one side; and paler, further to the other.</summary>
        void Aside(DoubleGhost ghost, int which, DoubleFighter who, in DoublePose pose, float dt)
        {
            Camera view = Camera.main;
            Vector3 right = view != null ? view.transform.right : Vector3.right;
            right.y = 0f;
            float far = _body.Glitch.Aside * (which == 0 ? 1f : -1.7f);
            ghost.Torn = _body.Missing;
            ghost.Show(_body.Figure.Model.transform.position + right.normalized * far, who.Heading, _body.Color, which == 0 ? 0.85f : 0.4f, which == 0 ? 0.25f : 0.7f);
            ghost.Figure.Pose(pose, dt, fades: false);
            ghost.Figure.Trail.Forget();
        }

        /// <summary>An echo of it that moves and strikes by itself.</summary>
        void DrawEcho(DoubleFighter who, DoubleGhost ghost, int sign, float alpha, float dt)
        {
            ghost.Is = who;
            bool met = who.Act == DoubleAct.Met;
            // Blade against blade: it trembles, whitens, and sparks fly, until it breaks.
            Vector2 trembles = met ? who.Right * (0.035f * Mathf.Sin(Time.time * 95f)) : Vector2.zero;
            ghost.Show(Stands(who.At + trembles, who.Height), who.Heading, ColorOf(who.Style), alpha, met ? 0.75f * Mathf.Clamp01(who.Time / Mathf.Max(0.01f, who.Lasts)) : 0f);
            if (met && UnityEngine.Random.value < dt / 0.05f)
            {
                ShardBurst.Spawn(_debrisMaterial, ghost.Figure.Tip, Vector3.up, Color.white, ColorOf(who.Style), 4, 4.5f, 0.09f);
            }

            if (DoublePoses.Of(who, _config) is DoublePose pose)
            {
                ghost.Figure.Pose(pose, dt, fades: false);
            }
            else
            {
                ghost.Figure.Go(who.Velocity.magnitude, dt);
            }

            ghost.Figure.Trail.Dye(ColorOf(who.Style), 0.8f);
            ghost.Figure.Trail.Follow(ghost.Figure.Grip, ghost.Figure.Tip, DoublePoses.Cuts(who, _config));
            ParryCue.Show(_glints[sign], ghost.Figure.Tip, Soonest(who), _config.ParryCueTime, ghost.Figure.Grip);
            ParryCue.ShowHeavy(_embers[sign], ghost.Figure.Tip, Soonest(who, heavy: true));
        }

        void HideSigns(int sign)
        {
            _glints[sign].Hide();
            _embers[sign].Hide();
        }

        /// <summary>Until the next blow that somebody could parry, or has to dodge, on the players' clock (s), or 0.</summary>
        float Soonest(DoubleFighter who, bool heavy = false)
        {
            float soonest = 0f;
            foreach (DoubleFoe foe in _foes)
            {
                float time = !foe.Alive ? 0f : heavy ? _brain.TimeToHeavy(who, foe.At) : _brain.TimeToBlow(who, foe.At);
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }
            }

            return BossNumbers.RealTime(soonest, _brain.WindUp);
        }

        /// <summary>He fights with the players' own strokes: a little deeper, so nobody takes one for his partner's.</summary>
        const float DoublePitch = 0.84f;

        // ---- What is heard, and what flies up -------------------------------------------------------------------------------

        void Show(in DoubleEvent one)
        {
            Vector3 at = Stands(one.At, 0f);
            float loud = one.Who.IsBody ? 1f : 0.6f;
            bool heavy = one.Who.Stroke != null && one.Who.Stroke.Move != GuardMove.LightCombo && one.Who.Stroke.Move != GuardMove.Aerial;
            switch (one.Kind)
            {
                case DoubleEventKind.TurnedOver:
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.7f, pitchJitter: 0.03f, cooldown: 0.1f, worldPos: at);
                    break;
                case DoubleEventKind.Began when heavy:
                    SoundPlayer.PlayCue(lib => lib.DoubleTell, volume: loud, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at, rank: one.Who.IsBody ? SoundRank.BossWarning : SoundRank.Warning);
                    break;
                case DoubleEventKind.Flashed:
                    bool last = one.Who.Stroke != null && one.Who.Stroke.Time > one.Who.Stroke.Flash(1) - 0.05f;
                    SoundPlayer.PlayCue(lib => lib.RepeatWarning, volume: last ? 0.95f : 0.65f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, rank: SoundRank.Warning, pitch: last ? 1f : 0.8f);
                    if (one.Who.IsBody)
                    {
                        _body.Flash(last);
                    }

                    break;
                case DoubleEventKind.Swung:
                    SoundPlayer.PlayCue(lib => heavy ? lib.Heavy : lib.Light2, volume: 0.9f * loud, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: at, pitch: DoublePitch);
                    if (heavy)
                    {
                        CameraShake.Add(0.12f * loud);
                    }

                    break;
                case DoubleEventKind.Landed:
                    BossSounds.Do(lib => lib.LordLand, at, 0.85f * loud, 1.25f);
                    CameraShake.Add(0.32f * loud);
                    _dust.Ring(at, _config.JumpingHeavy.Reach, one.Who.IsBody ? 24 : 12, 0.42f);
                    break;
                case DoubleEventKind.Rolled:
                    SoundPlayer.PlayCue(lib => lib.Roll, volume: 0.7f * loud, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    break;
                case DoubleEventKind.ChargeBroken:
                    SoundPlayer.PlayCue(lib => lib.GuardDisarm, volume: 0.95f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, _body.Figure.Tip, Vector3.up, Color.white, _body.Color, 22, 6f, 0.13f);
                    CameraShake.Add(0.25f);
                    break;
                case DoubleEventKind.GuardBroken:
                    SoundPlayer.PlayCue(lib => lib.GuardDisarm, volume: 1f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, pitch: 0.9f);
                    ShardBurst.Spawn(_debrisMaterial, _body.Figure.Tip, Vector3.up, Color.white, _body.Color, 28, 6.5f, 0.14f);
                    CameraShake.Add(0.32f);
                    break;
                case DoubleEventKind.EchoBurst when one.Who.Act == DoubleAct.Met:
                    // What it was made of flies back into the double.
                    SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.95f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at, pitch: 1.1f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.1f, (_body.Heart - at).normalized * 2f + Vector3.up * 0.4f, ColorOf(one.Who.Style), Color.white, 34, 9f, 0.17f);
                    CameraShake.Add(0.3f);
                    break;
                case DoubleEventKind.EchoesMet:
                    // Two memories, blade on blade.
                    SoundPlayer.PlayCue(lib => lib.DoubleEchoClash, volume: 1f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.3f, Vector3.up, Color.white, Violet, 20, 7f, 0.13f);
                    _dust.Ring(at, 1.5f, 14, 0.3f);
                    CameraShake.Add(0.28f);
                    break;
                case DoubleEventKind.StanceBroken:
                    _body.Fence.Fly();
                    SoundPlayer.PlayCue(lib => lib.GuardDisarm, volume: 1f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, pitch: 1.1f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.3f, Vector3.up, Color.white, _body.Color, 30, 7f, 0.14f);
                    CameraShake.Add(0.35f);
                    break;
                case DoubleEventKind.GaveWay:
                    _dust.Ring(at, 2.2f, 22, 0.4f);
                    break;
                case DoubleEventKind.Quotes:
                    SoundPlayer.PlayCue(lib => lib.DoubleSwordUp, volume: 1f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, rank: SoundRank.BossWarning);
                    break;
                case DoubleEventKind.Calls:
                    SoundPlayer.PlayCue(lib => lib.DoubleTell, volume: 1f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, rank: SoundRank.BossWarning, pitch: 0.9f);
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at, pitch: 1.1f);
                    break;
                case DoubleEventKind.Helped when one.Who.Helps == DoubleHelp.Struck:
                    SoundPlayer.PlayCue(lib => lib.HeavyFull, volume: 1f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, rank: SoundRank.BossWarning, pitch: DoublePitch);
                    ShardBurst.Spawn(_debrisMaterial, _body.Figure.Tip, Vector3.up, Color.white, _body.Color, 20, 6f, 0.13f);
                    CameraShake.Add(0.2f);
                    break;
                case DoubleEventKind.Helped:
                    SoundPlayer.PlayCue(lib => lib.LungeHeavy, volume: 1f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, pitch: DoublePitch);
                    _dust.Ring(at, 1.3f, 14, 0.35f);
                    break;
                case DoubleEventKind.Leaves:
                    SoundPlayer.PlayCue(lib => lib.Record, volume: 0.9f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, rank: SoundRank.BossWarning);
                    break;
                case DoubleEventKind.Changed:
                    // Told of both places.
                    SoundPlayer.PlayCue(lib => lib.DoubleSwap, volume: 1f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up, Vector3.up, _body.Color, Color.white, 26, 6.5f, 0.15f);
                    CameraShake.Add(0.12f);
                    break;
                case DoubleEventKind.DrawsBack:
                    SoundPlayer.PlayCue(lib => lib.DoubleTell, volume: loud, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, rank: one.Who.IsBody ? SoundRank.BossWarning : SoundRank.Warning, pitch: 0.9f);
                    break;
                case DoubleEventKind.EchoBurst:
                    bool twin = one.Who == _brain.Twin;
                    SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: twin ? 0.9f : 0.6f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up, Vector3.up, ColorOf(one.Who.Style), Color.white, twin ? 34 : 18, twin ? 7f : 5f, 0.16f);
                    CameraShake.Add(twin ? 0.3f : 0.1f);
                    break;
                case DoubleEventKind.TookStance:
                    // Your own raised blade, a little deeper: it is ready to parry.
                    SoundPlayer.PlayCue(lib => lib.ParryRaise, volume: 1f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, rank: SoundRank.BossWarning, pitch: DoublePitch);
                    SoundPlayer.PlayCue(lib => lib.WardRise, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    break;
                case DoubleEventKind.Answered:
                    CameraShake.Add(0.22f);
                    break;
                case DoubleEventKind.Opened:
                    SoundPlayer.PlayCue(lib => lib.Dissolve, volume: 0.5f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at, pitch: 1.4f);
                    break;
                case DoubleEventKind.Sends:
                    SoundPlayer.PlayCue(lib => lib.DoubleTell, volume: 1f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, rank: SoundRank.BossWarning, pitch: 0.8f);
                    SoundPlayer.PlayCue(lib => lib.Record, volume: 0.8f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at);
                    break;
                case DoubleEventKind.Hunts:
                    SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at, pitch: 1.15f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up, Vector3.up, ColorOf(one.Who.Style), Color.white, 24, 6f, 0.14f);
                    CameraShake.Add(0.15f);
                    break;
                case DoubleEventKind.GoesHome:
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    break;
                case DoubleEventKind.StruckByItsEcho:
                    SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.9f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, _body.Heart, Vector3.up, ColorOf(one.Who.Style), Color.white, 32, 6.5f, 0.16f);
                    CameraShake.Add(0.35f);
                    break;
                case DoubleEventKind.Baited:
                    SoundPlayer.PlayCue(lib => lib.Lunge, volume: 0.7f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    break;
                case DoubleEventKind.PartBegan:
                    CameraShake.Add(0.4f);
                    _dust.Ring(at, 1.6f, 18, 0.4f);
                    break;
                case DoubleEventKind.EchoPlanted:
                    SoundPlayer.PlayCue(lib => lib.Record, volume: 0.5f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    break;
                case DoubleEventKind.EchoPlays:
                    SoundPlayer.PlayCue(lib => lib.Replay, volume: 0.65f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    break;
                case DoubleEventKind.Split:
                    SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.7f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up, Vector3.up, ColorOf(one.Who.Style), Color.white, 20, 5f, 0.13f);
                    break;
                case DoubleEventKind.Joined:
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up, Vector3.up, ColorOf(one.Who.Style), Color.white, 14, 4f, 0.12f);
                    break;
                case DoubleEventKind.Fell:
                    SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 1f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, duckAmbience: true);
                    CameraShake.Add(0.5f);
                    ShardBurst.Spawn(_debrisMaterial, _body.Heart, Vector3.up, Violet, Color.white, 40, 7f, 0.2f);
                    break;
            }
        }

        /// <summary>Dust at its heels.</summary>
        void Stir(float dt)
        {
            DoubleFighter who = _brain.Body;
            _puff += dt;
            float speed = who.Velocity.magnitude;
            if (_puff < 0.07f || speed < 5f || who.Height > 0.05f || !_brain.IsFighting)
            {
                return;
            }

            _puff = 0f;
            Vector3 way = new Vector3(who.Velocity.x, 0f, who.Velocity.y) / speed, from = Stands(who.At, 0.03f) - way * 0.3f;
            _dust.Throw(from, from - way * UnityEngine.Random.Range(0.3f, 0.8f) + Vector3.up * UnityEngine.Random.Range(0.15f, 0.4f), 0.24f, 0.45f);
        }
    }
}
