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
    /// The snowballs of the gale road in the scene (<see cref="SnowballRun"/>), only while two or more play. One hears them and sees the
    /// snow trickle first. They bowl over players and guards, and a wagon that is hit rolls back. Cut them or jump them.
    /// </summary>
    public sealed class GaleSnowballs : MonoBehaviour
    {
        [SerializeField] GaleConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] GaleWagon _wagon;

        [Tooltip("One ball, 2 m wide round its origin. Hidden; it is copied.")]
        [SerializeField] GaleSnowball _ball;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _shade;

        static readonly Color Snow = new Color(0.97f, 0.98f, 1f);
        static readonly Color SnowShade = new Color(0.74f, 0.72f, 0.98f);
        static readonly Collider[] Near = new Collider[24];

        sealed class Shown
        {
            public SnowballRun.Ball Ball;
            public GaleSnowball Body;
            public FallShade Shade;
            public bool Rolled;
            public readonly HashSet<Component> Struck = new HashSet<Component>();
        }

        readonly List<Shown> _shown = new List<Shown>();
        SnowballRun _run;
        DustCloud _dust;
        float _puff;

        /// <summary>For tests and tuning.</summary>
        public SnowballRun Run => _run;

        void Awake()
        {
            _ball.gameObject.SetActive(false);
            _dust = new DustCloud(transform, _debrisMaterial, Snow, SnowShade, 500);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _run ??= new SnowballRun(_config, _wagon.Gale, Random.Range(0, 100000));
            float dt = Time.deltaTime;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            _run.Tick(dt, players.Count > 1 && !_wagon.IsThrough && _wagon.IsNear(players), players.Count);
            foreach (SnowballRun.Ball ball in _run.Balls)
            {
                if (!_shown.Exists(one => one.Ball == ball))
                {
                    Appear(ball);
                }
            }

            _puff += dt;
            bool puffs = _puff > 0.05f;
            _puff = puffs ? 0f : _puff;
            for (int i = _shown.Count - 1; i >= 0; i--)
            {
                Shown one = _shown[i];
                if (one.Ball.IsGone)
                {
                    Remove(one);
                    continue;
                }

                Move(one, dt, puffs);
                if (one.Ball.Rolls)
                {
                    Strike(one, players);
                }
            }
        }

        void OnDisable()
        {
            for (int i = _shown.Count - 1; i >= 0; i--)
            {
                Remove(_shown[i]);
            }
        }

        void Appear(SnowballRun.Ball ball)
        {
            GaleSnowball body = Instantiate(_ball, _run.At(ball), Random.rotation, transform);
            body.gameObject.SetActive(true);
            body.Cut += OnCut;
            _shown.Add(new Shown { Ball = ball, Body = body, Shade = new FallShade(_shade, "Snowball Shade") });
            SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.55f, pitchJitter: 0.1f, cooldown: 0.05f, worldPos: body.transform.position);
        }

        void Remove(Shown one)
        {
            _shown.Remove(one);
            one.Shade.Remove();
            if (one.Body != null)
            {
                one.Body.Cut -= OnCut;
                Destroy(one.Body.gameObject);
            }
        }

        void Move(Shown one, float dt, bool puffs)
        {
            Transform body = one.Body.transform;
            Vector3 at = _run.At(one.Ball);
            _wagon.Gale.At(one.Ball.Along, out Vector3 way);
            Vector3 across = Vector3.Cross(Vector3.up, way);
            if (!one.Ball.Rolls)
            {
                // It grows out of the slope and trembles; loose snow runs ahead of it.
                float loose = 1f - Mathf.Clamp01(one.Ball.Wait / Mathf.Max(0.01f, _config.SnowballWarn));
                body.position = at + Random.insideUnitSphere * (0.06f * loose);
                body.localScale = Vector3.one * (_config.SnowballRadius * Mathf.Lerp(0.35f, 1f, loose));
                if (puffs)
                {
                    _dust.Throw(at + Random.insideUnitSphere * 0.7f, at + across * Random.Range(2.5f, 5f) + Vector3.down * Random.Range(2.5f, 4.8f), Random.Range(0.2f, 0.4f), 0.8f);
                }

                return;
            }

            if (!one.Rolled)
            {
                one.Rolled = true;
                SoundPlayer.PlayCue(lib => lib.RootTear, volume: 0.6f, pitchJitter: 0.08f, cooldown: 0.05f, worldPos: at);
            }

            body.localScale = Vector3.one * _config.SnowballRadius;
            body.position = at;
            body.Rotate(way, -_config.SnowballSpeed / _config.SnowballRadius * Mathf.Rad2Deg * dt, Space.World);
            one.Shade.Lay(at, 9f, _config.SnowballRadius * 0.95f);
            if (puffs && one.Ball.Height > -0.5f)
            {
                Vector3 foot = at + Vector3.down * (_config.SnowballRadius * 0.8f);
                _dust.Throw(foot, foot - across * Random.Range(0.6f, 1.4f) + Vector3.up * Random.Range(0.3f, 0.9f), 0.35f, 0.6f);
            }
        }

        void Strike(Shown one, IReadOnlyList<PlayerController> players)
        {
            Vector3 at = one.Body.transform.position;
            if (!_wagon.IsThrough && _wagon.IsTouchedBy(at, _config.SnowballRadius))
            {
                _wagon.Knock(_config.SnowballSetback);
                CameraShake.Add(0.3f);
                Burst(one, at);
                return;
            }

            _wagon.Gale.At(one.Ball.Along, out Vector3 way);
            Vector3 across = Vector3.Cross(Vector3.up, way);
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead || one.Struck.Contains(player))
                {
                    continue;
                }

                Vector3 off = player.transform.position - at;
                float reach = _config.SnowballRadius * 0.9f + player.BodyRadius;
                // Over it, or under it while it still comes down the slope.
                if (off.x * off.x + off.z * off.z < reach * reach && off.y < _config.SnowballRadius * 0.45f && off.y > -_config.SnowballRadius - 1.5f)
                {
                    one.Struck.Add(player);
                    player.ReceiveHit(new IncomingHit(_config.SnowballDamage, across, _config.SnowballKnockback));
                }
            }

            int count = Physics.OverlapSphereNonAlloc(at, _config.SnowballRadius * 0.9f, Near, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Enemy enemy = Near[i].GetComponentInParent<Enemy>();
                if (enemy != null && one.Struck.Add(enemy))
                {
                    enemy.ReceiveHit(new HitInfo(_config.SnowballDamage, AttackKind.Heavy, -1, across, 0.04f));
                }
            }
        }

        void OnCut(GaleSnowball body)
        {
            Shown one = _shown.Find(shown => shown.Body == body);
            if (one != null)
            {
                Burst(one, body.transform.position);
            }
        }

        void Burst(Shown one, Vector3 at)
        {
            one.Ball.Break();
            SoundPlayer.PlayCue(lib => lib.FoamFall, volume: 0.7f, pitchJitter: 0.08f, cooldown: 0.05f, worldPos: at);
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up, Snow, SnowShade, 26, 6f, 0.3f);
            _dust.Ring(at, 2f, 18, 0.55f);
            Remove(one);
        }
    }
}
