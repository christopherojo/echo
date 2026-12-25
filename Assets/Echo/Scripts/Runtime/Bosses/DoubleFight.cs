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

        [Tooltip("The flat floor round this object (m).")]
        [SerializeField] float _radius = 18f;

        [Tooltip("Off: only Begin starts it.")]
        [SerializeField] bool _startsWhenEntered = true;
        [SerializeField] DoubleBody _body;

        [Tooltip("The pale picture and the one for the other side, its echo and that one's picture, two behind its blade, and three that repeat.")]
        [SerializeField] DoubleGhost[] _ghosts = new DoubleGhost[0];
        [SerializeField] DoubleStory _story;
        [SerializeField] DoubleBar _bar;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        const int Picture = 0, OtherSide = 1, Twin = 2, TwinPicture = 3, Behind = 4, Repeats = 6;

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
        readonly StarFlash[] _glints = new StarFlash[4];
        DoubleBrain _brain;
        DustCloud _dust;
        float[][] _shares;
        float _floor;
        float _puff;
        bool _again;
        bool _wiped;

        public DoubleStage Stage { get; private set; }
        public DoubleBrain Brain => _brain;
        public DoubleConfig Config => _config;
        public DoubleBody Body => _body;
        public DoubleStory Story => _story;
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
            _dust = new DustCloud(transform, _debrisMaterial, Dust, DustShade, 300);
            for (int i = 0; i < _glints.Length; i++)
            {
                _glints[i] = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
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
                _shares = Pretend ?? new[] { MoveLedger.Current.Shares(0), MoveLedger.Current.Shares(1) };
            }

            _brain = new DoubleBrain(_config, new DoubleGround(Middle, _radius - Rim), _shares, Seed != 0 ? Seed : Environment.TickCount);
            _body.Wake(_brain, _config, ColorOf, WhereIs, _floor);
            _body.Show(false);
            foreach (DoubleGhost ghost in _ghosts)
            {
                ghost.Hide();
            }

            foreach (StarFlash glint in _glints)
            {
                glint.Hide();
            }

            _past.Clear();
            _story.Hide();
            Stage = DoubleStage.Waiting;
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
            PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, transform.position);
            Started?.Invoke();
            if (_again)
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
            _brain.Together = _joinManager.Players.Count > 1;
            _brain.Stand(at, heading);
            _brain.Begin();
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
                    if (_story.Enter(_body, transform.position, Party(players), ColorOf(players.Count > 1 ? 1 : 0), dt, out Vector2 at, out float heading))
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
                    if (_story.Leave(_body, Lamp, dt))
                    {
                        Stage = DoubleStage.Over;
                        Beaten?.Invoke();
                    }

                    break;
            }

            if (Stage == DoubleStage.Entrance || Stage == DoubleStage.Fighting)
            {
                Watch(players);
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
                    _foes.Add(new DoubleFoe(i, new Vector2(at.x, at.z), !player.IsDead, at.y - _floor, Strikes(i, player)));
                }
            }

            IReadOnlyList<DoubleHit> hits = _brain.Tick(dt, _foes);
            foreach (DoubleEvent one in _brain.Events)
            {
                Show(one);
                Happened?.Invoke(one);
            }

            foreach (DoubleHit hit in hits)
            {
                Strike(players[hit.Id], hit);
            }

            _body.Present(dt);
            _body.Cue(Soonest(_brain.Body));
            DrawEchoes(dt);
            KeepClear(players);
            Stir(dt);
            _bar.Show(_brain.Health / _brain.MaxHealth, _body.Color);
            if (_brain.IsDown)
            {
                Stage = DoubleStage.Ending;
                _bar.Hide();
                foreach (DoubleGhost ghost in _ghosts)
                {
                    ghost.Hide();
                }

                foreach (StarFlash glint in _glints)
                {
                    glint.Hide();
                }

                _body.Cue(0f);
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
            bool heavy = hit.Damage >= 18f;
            float knockback = _config.Knockback * (heavy ? 1.3f : 0.8f) * (hit.By.IsBody ? 1f : 0.7f);
            // Its dash slash rolls right through them and cuts from behind, sooner than anybody can turn round: a parry holds whichever way they face.
            Vector3? from = hit.Stroke != null && hit.Stroke.Move == GuardMove.DashSlash ? player.transform.position : (Vector3?)null;
            player.ReceiveHit(new IncomingHit(hit.Damage, new Vector3(hit.Push.x, 0f, hit.Push.y), knockback, hit.Parryable, hit.Parryable ? () => _brain.Parried(hit) : (Action)null, throws: heavy && hit.By.IsBody, from: from));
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
            Ahead(body, _ghosts[Picture], 0.42f, dt);
            Other(body, _ghosts[OtherSide], dt);
            After(body, dt);

            if (twin.Act == DoubleAct.Away)
            {
                _ghosts[Twin].Hide();
                _ghosts[TwinPicture].Hide();
                _glints[0].Hide();
            }
            else
            {
                DrawEcho(twin, _ghosts[Twin], _glints[0], 0.95f, dt);
                Ahead(twin, _ghosts[TwinPicture], 0.26f, dt);
            }

            int slot = 0;
            foreach (DoubleFighter one in _brain.Playing)
            {
                if (Repeats + slot < _ghosts.Length)
                {
                    DrawEcho(one, _ghosts[Repeats + slot], _glints[1 + slot], 0.9f, dt);
                    slot++;
                }
            }

            foreach (DoublePlanted one in _brain.Planted)
            {
                if (Repeats + slot < _ghosts.Length)
                {
                    // It only waits there; shortly before its turn it draws itself up.
                    float near = Mathf.Clamp01(1f - (one.In - 0.1f) / 0.5f);
                    DoubleGhost ghost = _ghosts[Repeats + slot];
                    ghost.Show(Stands(one.At, 0f), one.Heading, ColorOf(one.Style), Mathf.Lerp(0.2f, 0.6f, near) + 0.05f * Mathf.Sin(Time.time * 9f), 0.15f);
                    ghost.Figure.Pose(DoublePoses.Of(one.Of, 0.02f, _config), dt, fades: false);
                    ghost.Figure.Trail.Forget();
                    _glints[1 + slot].Hide();
                    slot++;
                }
            }

            for (; Repeats + slot < _ghosts.Length; slot++)
            {
                _ghosts[Repeats + slot].Hide();
                _glints[1 + slot].Hide();
            }
        }

        /// <summary>The pale picture: where it will be in a moment, already doing it.</summary>
        void Ahead(DoubleFighter who, DoubleGhost ghost, float alpha, float dt)
        {
            float ahead = _config.PictureAhead;
            if (who.Act != DoubleAct.Attack || who.Stroke.Time + ahead > who.Stroke.Length + 0.1f)
            {
                ghost.Hide();
                return;
            }

            DoubleStroke stroke = who.Stroke;
            float then = stroke.Time + ahead;
            ghost.Show(Stands(stroke.Ahead(who.At, ahead), stroke.Height(then)), who.Heading, ColorOf(who.Style), alpha * Mathf.Clamp01(stroke.Time / 0.05f), 0.6f);
            ghost.Figure.Pose(DoublePoses.Of(stroke, then, _config), dt, fades: false);
            ghost.Figure.Trail.Forget();
        }

        /// <summary>If it means to strike from two sides, a second picture says so from the other side.</summary>
        void Other(DoubleFighter who, DoubleGhost ghost, float dt)
        {
            if (who.Act != DoubleAct.Attack || who.Stroke.Rhythm != DoubleRhythm.Twice)
            {
                ghost.Hide();
                return;
            }

            Vector3 target = WhereIs(who.Target);
            var foe = new Vector2(target.x, target.z);
            Vector2 off = foe - who.At, there = foe + (off.sqrMagnitude > 0.01f ? off.normalized : who.Forward) * 2.2f;
            ghost.Show(Stands(there, 0f), DoubleStroke.Heading(-off), ColorOf(who.Style), 0.3f, 0.6f);
            ghost.Figure.Pose(DoublePoses.Of(who.Stroke, Mathf.Min(who.Stroke.Time, who.Stroke.Windup - 0.12f), _config), dt, fades: false);
            ghost.Figure.Trail.Forget();
        }

        /// <summary>Two pictures of where it just was follow its blade.</summary>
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

        /// <summary>An echo of it that moves and strikes by itself.</summary>
        void DrawEcho(DoubleFighter who, DoubleGhost ghost, StarFlash glint, float alpha, float dt)
        {
            ghost.Show(Stands(who.At, who.Height), who.Heading, ColorOf(who.Style), alpha);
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
            ParryCue.Show(glint, ghost.Figure.Tip, Soonest(who), _config.ParryCueTime);
        }

        /// <summary>Until the next blow that somebody could parry (s), or 0.</summary>
        float Soonest(DoubleFighter who)
        {
            float soonest = 0f;
            foreach (DoubleFoe foe in _foes)
            {
                float time = foe.Alive ? _brain.TimeToBlow(who, foe.At) : 0f;
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }
            }

            return soonest;
        }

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
                    SoundPlayer.PlayCue(lib => lib.Windup, volume: 0.6f * loud, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    break;
                case DoubleEventKind.Flashed:
                    bool last = one.Who.Stroke != null && one.Who.Stroke.Time > one.Who.Stroke.Flash(1) - 0.05f;
                    SoundPlayer.PlayCue(lib => lib.RepeatWarning, volume: last ? 0.9f : 0.6f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at);
                    if (one.Who.IsBody)
                    {
                        _body.Flash(last);
                    }

                    break;
                case DoubleEventKind.Swung:
                    SoundPlayer.PlayCue(lib => heavy ? lib.Heavy : lib.Light2, volume: 0.85f * loud, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: at);
                    if (heavy)
                    {
                        CameraShake.Add(0.12f * loud);
                    }

                    break;
                case DoubleEventKind.Landed:
                    SoundPlayer.PlayCue(lib => lib.HareLand, volume: 0.9f * loud, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: at);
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
                case DoubleEventKind.TookStance:
                    SoundPlayer.PlayCue(lib => lib.WardRise, volume: 0.6f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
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
