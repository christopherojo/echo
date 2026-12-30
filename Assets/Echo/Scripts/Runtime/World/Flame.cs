using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The one lantern the party has (<see cref="FlameWork"/>). It is lit at any fire that burns, and whoever carries it can't strike:
    /// Attack throws it, to a partner if one stands that way, and anything else they do with their hands sets it down. Where three or
    /// four carry it, it has to go round: over it hangs a light for each of them, large for whoever has had it (<see cref="HandLight"/>).
    /// </summary>
    public sealed class Flame : MonoBehaviour, ILure, ILoad
    {
        static readonly Color Spark = new Color(1f, 0.72f, 0.28f), Smoke = new Color(0.72f, 0.72f, 0.86f), SmokeShade = new Color(0.45f, 0.44f, 0.62f);

        // Held out in front, by the left hand; and hanging over the ground where it lies (m).
        static readonly Vector3 InHand = new Vector3(-0.34f, 1.42f, 0.42f);
        const float LanternTall = 0.78f;

        /// <summary>Whoever runs past doesn't want it (m/s).</summary>
        const float StillSpeed = 2.5f;

        /// <summary>Under water and out again counts as one dip if it takes no longer than this (s).</summary>
        const float DipTime = 0.5f;

        /// <summary>The ring round it, how near they come before the firefly does, and how much nearer another fire has to be to get it (m).</summary>
        const float RingRadius = 0.85f, ShowReach = 13f, Keeps = 1.5f;

        /// <summary>The lights over it: so high over its fire, and so far apart (m). The last part of its time in the same hands, in which it flickers.</summary>
        const float LightsHigh = 1.35f, LightsApart = 0.42f, Low = 0.35f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] FenlightConfig _config;

        [Tooltip("The lantern, hanging from its origin, with its fire in it.")]
        [SerializeField] Transform _model;
        [SerializeField] Transform _fire;
        [SerializeField] Material _debrisMaterial;

        [Tooltip("How far its light reaches (m).")]
        [SerializeField, Min(0f)] float _reach = 8.5f;

        [Tooltip("The water it must not touch (optional).")]
        [SerializeField] Lagoon _lagoon;

        [Tooltip("The ring that closes round it, and the firefly that shows how it is taken.")]
        [SerializeField] Material _ringMaterial;

        DustCloud _smoke;
        PlayerController _bearer;
        Vector3 _from, _to;
        float _flight;
        Vector3 _size;
        int _drownings;
        float _dipped = float.MinValue;
        Transform _cage;
        StandRing _ring;
        FireflyShow _show;
        Transform _firefly;
        FireSpot _by;
        float _there;
        bool _wasTaken;
        readonly List<int> _standing = new List<int>();
        HandLight[] _hands;

        public FlameWork Work { get; private set; }
        public float Reach => _reach;

        /// <summary>What <see cref="StandRing"/>s are drawn with.</summary>
        public Material RingMaterial => _ringMaterial;

        /// <summary>How long somebody has to stand under a second lantern (s).</summary>
        public float SpareTime => _config.SpareTime;

        /// <summary>Before anybody carries it, it stands on the ground beside a fire that burns: this one, or null.</summary>
        public FireSpot By => Work.Phase == FlamePhase.Home ? _by : null;

        /// <summary>The middle of its fire.</summary>
        public Vector3 Position => _model.position + Vector3.down * (LanternTall * 0.6f);
        public bool Shines => Work.Phase == FlamePhase.Carried || Work.Phase == FlamePhase.Flying || Work.Phase == FlamePhase.Lying;
        public PlayerController Bearer => _bearer;

        // What a moth sees in it.
        public bool Tempts => Shines;

        // What it is to whoever carries it.
        public float SpeedShare => InFight ? _config.CarrySpeedFight : _bearer != null && !_bearer.IsGrounded ? _config.CarryJump : _config.CarrySpeed;

        /// <summary>Set by the boss's court while it is fought on: whoever carries it there is almost as fast as the others.</summary>
        public bool InFight
        {
            get => Work.Quick;
            set => Work.Quick = value;
        }

        void Awake()
        {
            Work = new FlameWork(_config);
            _size = _fire.localScale;
            _smoke = new DustCloud(transform, _debrisMaterial, Smoke, SmokeShade, 200);
            _ring = new StandRing(transform, _ringMaterial, RingRadius);
            _show = new FireflyShow();
            _firefly = Firefly();
            _hands = new HandLight[PlayerDeviceRoster.MaxPlayers];
            for (int i = 0; i < _hands.Length; i++)
            {
                _hands[i] = new HandLight(transform, 0.24f);
            }

            _model.gameObject.SetActive(false);
        }

        void OnEnable() => Enemy.Lure = this;

        void OnDisable()
        {
            if (ReferenceEquals(Enemy.Lure, this))
            {
                Enemy.Lure = null;
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Work.Alone = players.Count < 2;
            _standing.Clear();
            foreach (PlayerController player in players)
            {
                if (!player.IsDead)
                {
                    _standing.Add(player.PlayerIndex);
                }
            }

            Work.Among(_standing);
            if (_lagoon != null && Shines && _lagoon.IsWet(_model.position + Vector3.down * LanternTall))
            {
                Dip();
            }

            if (_bearer != null && _lagoon != null && _lagoon.Falls(_bearer) != _drownings)
            {
                _drownings = _lagoon.Falls(_bearer);
                Dip();
            }
            else if (_bearer != null && (_bearer.IsDead || !ReferenceEquals(_bearer.Load, this)))
            {
                Drop();
            }

            FlamePhase before = Work.Phase;
            Work.Tick(dt);
            if (before != FlamePhase.Out && Work.Phase == FlamePhase.Out)
            {
                if (_bearer != null)
                {
                    PlayerController tired = _bearer;
                    _bearer = null;
                    tired.LetGo(this);
                }

                Gone();
            }
            else if (before == FlamePhase.Out && Work.Phase == FlamePhase.Home)
            {
                Beckon(players);
            }

            switch (Work.Phase)
            {
                case FlamePhase.Flying:
                    Fly(dt, players);
                    break;
                case FlamePhase.Carried:
                    Light();
                    break;
                case FlamePhase.Home:
                case FlamePhase.Lying:
                    Stand(players, dt);
                    PlayerController near = Nearest(players);
                    if (Work.Offer(near != null ? near.PlayerIndex : -1, dt))
                    {
                        _ring.Burst(_model.position + Vector3.down * LanternTall);
                        SoundPlayer.PlayCue(lib => lib.HealthMote, volume: 0.55f, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: Position);
                        Give(near);
                    }

                    break;
            }
        }

        void LateUpdate()
        {
            bool waits = Work.Phase == FlamePhase.Home && _by != null;
            _model.gameObject.SetActive(Shines || waits);
            if (_bearer != null)
            {
                _model.position = _bearer.transform.TransformPoint(InHand);
                _model.rotation = Quaternion.Euler(8f * Mathf.Sin(Time.time * 6f) * Mathf.Clamp01(_bearer.Velocity.magnitude * 0.2f), _bearer.transform.eulerAngles.y, 0f);
            }

            // It burns low while it waits, and grows as somebody stands there.
            float taking = Mathf.Max(Work.Taking, _show.Share), grown = Shines && Work.Phase != FlamePhase.Lying ? 1f : 0.5f + 0.6f * taking;
            float gutters = Work.Phase == FlamePhase.Carried && Work.GoesRound && Work.InHands < Low ? 0.75f + 0.25f * Mathf.Sin(Time.time * 27f) : 1f;
            FireSpot.Dance(_fire, _size * (grown * gutters * (0.45f + 0.55f * Work.Life) * (Work.Strength < Work.Full ? 0.75f : 1f)), 3f);
            ShowHands(Time.deltaTime);
            _model.localScale = Vector3.one * (waits ? Mathf.SmoothStep(0f, 1f, _there) : 1f);

            Vector3 foot = _model.position + Vector3.down * LanternTall;
            _ring.Tick(Time.deltaTime, waits || Work.Phase == FlamePhase.Lying, foot, taking);
            _firefly.gameObject.SetActive(_show.Size > 0.01f);
            if (_show.Size > 0.01f)
            {
                _firefly.position = Position + _show.Off;
                _firefly.localScale = Vector3.one * (0.2f * _show.Size * (1f + 0.25f * Mathf.Sin(Time.time * 17f)));
            }
        }

        /// <summary>One light for each of them over it: large for whoever has had it this round, small and breathing for whoever it still waits for.</summary>
        void ShowHands(float dt)
        {
            bool shows = Shines && Work.GoesRound;
            int shown = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (shown < _hands.Length && !player.IsDead)
                {
                    Vector3 at = HandLight.InRow(Position + Vector3.up * LightsHigh, shown, Mathf.Max(1, _standing.Count), LightsApart);
                    _hands[shown++].Tick(dt, shows, at, Work.HasHadIt(player.PlayerIndex) ? player.Color : (Color?)null, player.Color);
                }
            }

            for (; shown < _hands.Length; shown++)
            {
                _hands[shown].Tick(dt, false, Position, null);
            }
        }

        /// <summary>
        /// Nobody carries it: it stands on the ground beside the burning fire they are nearest to. Until one of them has taken it once, a
        /// firefly shows how, whenever they come near.
        /// </summary>
        void Stand(IReadOnlyList<PlayerController> players, float dt)
        {
            if (Work.Phase == FlamePhase.Home)
            {
                FireSpot by = Fire(players);
                if (by != _by)
                {
                    _by = by;
                    _there = 0f;
                }

                _there = Mathf.MoveTowards(_there, 1f, dt / 0.35f);
                if (by != null)
                {
                    _model.SetPositionAndRotation(by.LanternAt + Vector3.up * (LanternTall + 0.02f), Quaternion.identity);
                }
            }

            bool near = false;
            foreach (PlayerController player in players)
            {
                near |= !player.IsDead && Gap(player, Position) < ShowReach;
            }

            _show.Tick(dt, near && !_wasTaken && !InFight && Work.Taking <= 0f && Work.Phase == FlamePhase.Home && _by != null);
            if (_show.Took)
            {
                ShardBurst.Spawn(_debrisMaterial, Position, Vector3.up, Spark, Color.white, 10, 2.5f, 0.09f);
            }
        }

        Transform Firefly()
        {
            GameObject fly = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fly.name = "Firefly";
            Destroy(fly.GetComponent<Collider>());
            var body = fly.GetComponent<Renderer>();
            body.sharedMaterial = _ringMaterial;
            body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fly.transform.SetParent(transform, false);
            fly.SetActive(false);
            return fly.transform;
        }

        /// <summary>Whoever stands nearest to it, or to a fire that burns, with nothing in their hands.</summary>
        PlayerController Nearest(IReadOnlyList<PlayerController> players)
        {
            PlayerController best = null;
            float least = _config.TakeReach;
            foreach (PlayerController player in players)
            {
                if (player.IsDead || player.IsStunned || player.IsAttacking || player.IsRolling || player.Load != null || player.Velocity.sqrMagnitude > StillSpeed * StillSpeed)
                {
                    continue;
                }

                float far = Work.Phase == FlamePhase.Lying ? Gap(player, Position) : _by != null ? Mathf.Min(Gap(player, Position), ToFire(player)) : ToFire(player);
                if (far < least)
                {
                    least = far;
                    best = player;
                }
            }

            return best;
        }

        static float Gap(PlayerController player, Vector3 at)
        {
            Vector3 off = player.transform.position - at;
            return Mathf.Abs(off.y) > 2.6f ? float.MaxValue : new Vector2(off.x, off.z).magnitude;
        }

        /// <summary>Fires stand on something: its foot counts as part of the way to them.</summary>
        static float ToFire(PlayerController player)
        {
            float least = float.MaxValue;
            foreach (FireSpot spot in FireSpot.Everywhere)
            {
                if (spot.Burns && spot.Gives)
                {
                    least = Mathf.Min(least, Gap(player, spot.Heart) - spot.Foot);
                }
            }

            return least;
        }

        void Give(PlayerController player)
        {
            _wasTaken = true;
            _show.Tick(1f, false);
            _bearer = player;
            _drownings = _lagoon != null ? _lagoon.Falls(player) : 0;
            player.Take(this);
            ShardBurst.Spawn(_debrisMaterial, player.transform.TransformPoint(InHand), Vector3.up, Spark, Color.white, 8, 2.5f, 0.09f);
        }

        /// <summary>It lights what it comes near, and burns well again at a fire.</summary>
        void Light()
        {
            Vector3 at = Position;
            foreach (FireSpot spot in FireSpot.Everywhere)
            {
                Vector3 off = spot.Heart - at;
                if (new Vector2(off.x, off.z).magnitude < _config.LightReach && Mathf.Abs(off.y) < 3f)
                {
                    Work.Kindle();
                    spot.Kindle();
                }
            }
        }

        /// <summary>Attack: away with it.</summary>
        public void Use(PlayerController player, Vector2 way)
        {
            if (player != _bearer)
            {
                return;
            }

            _from = _model.position;
            _to = Aim(player, way.sqrMagnitude > 0.01f ? way.normalized : new Vector2(player.transform.forward.x, player.transform.forward.z));
            _flight = 0f;
            _bearer = null;
            player.LetGo(this);
            Work.Throw();
        }

        /// <summary>To a partner who stands about that way, or as far as it goes.</summary>
        Vector3 Aim(PlayerController from, Vector2 way)
        {
            Vector3 here = from.transform.position;
            PlayerController to = null;
            float best = _config.AimAngle;
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 off = player.transform.position - here;
                var flat = new Vector2(off.x, off.z);
                if (player == from || player.IsDead || flat.magnitude > _config.AimReach || flat.magnitude < 1f)
                {
                    continue;
                }

                float angle = Vector2.Angle(way, flat);
                if (angle < best)
                {
                    best = angle;
                    to = player;
                }
            }

            if (to != null)
            {
                Vector3 off = to.transform.position - here;
                float time = new Vector2(off.x, off.z).magnitude / _config.ThrowSpeed;
                return to.transform.position + new Vector3(to.Velocity.x, 0f, to.Velocity.z) * time + Vector3.up * LanternTall;
            }

            return here + new Vector3(way.x, 0f, way.y) * _config.ThrowReach + Vector3.up * LanternTall;
        }

        void Fly(float dt, IReadOnlyList<PlayerController> players)
        {
            float far = Mathf.Max(0.5f, new Vector2(_to.x - _from.x, _to.z - _from.z).magnitude);
            _flight += dt * _config.ThrowSpeed / far;
            Vector3 before = _model.position;
            float u = _flight;
            Vector3 at = Vector3.LerpUnclamped(_from, _to, u) + Vector3.up * (4f * _config.ThrowHeight * u * (1f - u));
            foreach (PlayerController player in players)
            {
                if (!player.IsDead && player.Load == null && player.PlayerIndex != Work.Last && Mathf.Abs(player.transform.position.y + 1f - at.y) < 2.4f
                    && Gap(player, at) < _config.CatchReach && Work.Catch(player.PlayerIndex))
                {
                    player.CutShort();
                    Give(player);
                    return;
                }
            }

            // A wall sends it back a little and down.
            Vector3 step = at - before;
            if (Physics.SphereCast(before, 0.2f, step.normalized, out RaycastHit wall, step.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                && wall.collider.GetComponentInParent<PlayerController>() == null && wall.collider.GetComponentInParent<Enemy>() == null)
            {
                if (wall.normal.y > 0.5f)
                {
                    Land(wall.point);
                    return;
                }

                _from = before + wall.normal * 0.2f;
                _to = _from + new Vector3(wall.normal.x, 0f, wall.normal.z) * 0.8f + Vector3.down * 1.2f;
                _flight = 0.5f;
                return;
            }

            _model.position = at;
            Light();
            if (_lagoon != null && _lagoon.IsWet(at + Vector3.down * LanternTall) || at.y < -12f)
            {
                Douse();
            }
        }

        void Land(Vector3 ground)
        {
            _model.position = ground + Vector3.up * (LanternTall + 0.02f);
            _model.rotation = Quaternion.identity;
            Work.Lie();
            if (_lagoon != null && _lagoon.IsWet(ground))
            {
                Douse();
            }
        }

        /// <summary>Set down at their feet, or knocked out of their hand.</summary>
        void Drop()
        {
            PlayerController player = _bearer;
            _bearer = null;
            player.LetGo(this);
            Vector3 at = player.transform.position + player.transform.forward * 0.5f + Vector3.up;
            if (Physics.Raycast(at, Vector3.down, out RaycastHit hit, 6f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                Land(hit.point);
            }
            else
            {
                Work.Lie();
                Douse();
            }
        }

        /// <summary>It is under water, or whoever carries it fell in. Light doesn't burn there.</summary>
        void Dip()
        {
            bool still = Time.time - _dipped < DipTime;
            _dipped = Time.time;
            if (still)
            {
                return;
            }

            PlayerController player = _bearer;
            if (player == null)
            {
                Douse();
                return;
            }

            if (player.IsDead)
            {
                BreakCage();
            }

            if (!Work.Drench())
            {
                BreakCage();
                return;
            }

            _bearer = null;
            player.LetGo(this);
            Gone();
        }

        /// <summary>The second lantern kept it dry, and won't again.</summary>
        void BreakCage()
        {
            Work.Spare = false;
            if (_cage != null)
            {
                ShardBurst.Spawn(_debrisMaterial, Position, Vector3.up, Spark, Color.white, 24, 5f, 0.14f);
                SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.7f, pitchJitter: 0.05f, cooldown: 0.1f, worldPos: Position);
                Destroy(_cage.gameObject);
                _cage = null;
            }
        }

        void Douse()
        {
            if (Work.Drench())
            {
                Gone();
            }
        }

        public void Touch(Enemy by)
        {
            PlayerController player = _bearer;
            int before = Work.Strength;
            if (Work.Touch())
            {
                if (player != null)
                {
                    _bearer = null;
                    player.LetGo(this);
                }

                Gone();
            }
            else if (Work.Strength < before)
            {
                CameraShake.Add(0.15f);
                ShardBurst.Spawn(_debrisMaterial, Position, Vector3.up, Spark, Smoke, 14, 3f, 0.12f);
            }
        }

        void Gone()
        {
            _smoke.Scuff(Position, 0.4f, 12, 0.5f);
            CameraShake.Add(0.2f);
            SoundPlayer.PlayCue(lib => lib.FoamFall, volume: 0.7f, pitchJitter: 0.05f, cooldown: 0.1f, worldPos: Position);
        }

        /// <summary>The fire where the next light is to be had: the nearest one that burns.</summary>
        void Beckon(IReadOnlyList<PlayerController> players)
        {
            FireSpot nearest = Fire(players);
            if (nearest != null)
            {
                nearest.Beckon();
            }
        }

        FireSpot Fire(IReadOnlyList<PlayerController> players)
        {
            FireSpot nearest = null;
            float least = float.MaxValue;
            foreach (FireSpot spot in FireSpot.Everywhere)
            {
                if (!spot.Burns || !spot.Gives)
                {
                    continue;
                }

                foreach (PlayerController player in players)
                {
                    // The one it stands at keeps it unless another is clearly nearer.
                    float far = (spot.Heart - player.transform.position).magnitude - (spot == _by ? Keeps : 0f);
                    if (!player.IsDead && far < least)
                    {
                        least = far;
                        nearest = spot;
                    }
                }
            }

            return nearest;
        }

        /// <summary>This second lantern hangs round it still.</summary>
        public bool Wears(Transform cage) => Work.Spare && _cage != null && _cage == cage;

        /// <summary>A second lantern round it, from the boat house: it hangs there until water has broken it.</summary>
        public void Shield(Transform cage)
        {
            Work.Spare = true;
            _cage = cage;
            cage.SetParent(_model, false);
            cage.localPosition = Vector3.zero;
            cage.localRotation = Quaternion.identity;
            cage.localScale = Vector3.one;
        }
    }
}
