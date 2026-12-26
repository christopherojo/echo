using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A few remembered soldiers of both armies who fight each other right in the way (<see cref="MeleeRound"/>), side on to
    /// whoever comes. They hold the ground they stand on; when they crash together the shock throws back whoever is too close.
    /// After some clashes they shatter each other and leave a gap for a moment; a player's or an echo's blows break them
    /// sooner, and a parried clash at once.
    /// </summary>
    public sealed class MeleeKnot : MonoBehaviour, IHittable
    {
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly Color GoldTint = new Color(1f, 0.82f, 0.38f);
        static readonly Color TideTint = new Color(0.45f, 0.72f, 1f);

        /// <summary>A player this much further off than the clash reaches is warned of it too (m).</summary>
        const float Heeds = 1.5f;
        const float Gone = 0.22f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] WarFrontConfig _config;
        [SerializeField] WarFront _front;

        [Tooltip("The ground they hold.")]
        [SerializeField] BoxCollider _ground;

        [Tooltip("Facing +X.")]
        [SerializeField] Animator[] _gold = new Animator[0];

        [Tooltip("Facing -X.")]
        [SerializeField] Animator[] _tide = new Animator[0];

        [Tooltip("How far into its first round it starts (s).")]
        [Min(0f)] [SerializeField] float _ahead;

        [SerializeField] float _playerRadius = 0.4f;

        [Header("Look")]
        [SerializeField] AnimationClip _idle;
        [SerializeField] AnimationClip _windup;
        [SerializeField] AnimationClip _strike;
        [SerializeField] AnimationClip _fall;

        MeleeRound _round;
        ClipPoser[] _posers;
        Animator[] _all;
        Vector3[] _stand;
        Renderer[][] _bodies;
        MaterialPropertyBlock _block;
        StarFlash _gleam;
        Material _glow;
        DustCloud _dust;
        float _jolt;

        public MeleeRound Round => _round;
        public int HitsDealt { get; private set; }

        /// <summary>A memory, not a foe: it earns no echo charge.</summary>
        public bool IsFoe => false;

        void Awake()
        {
            _round = new MeleeRound(_config, _ahead);
            _block = new MaterialPropertyBlock();
            _all = new Animator[_gold.Length + _tide.Length];
            _gold.CopyTo(_all, 0);
            _tide.CopyTo(_all, _gold.Length);
            _posers = new ClipPoser[_all.Length];
            _stand = new Vector3[_all.Length];
            _bodies = new Renderer[_all.Length][];
            for (int k = 0; k < _all.Length; k++)
            {
                _posers[k] = new ClipPoser(_all[k], $"{name} {k}");
                _stand[k] = _all[k].transform.position;
                _bodies[k] = _all[k].GetComponentsInChildren<Renderer>(true);
            }

            Shader glow = Shader.Find("Echo/Glow");
            if (glow != null)
            {
                _glow = new Material(glow) { name = "Clash Gleam", hideFlags = HideFlags.DontSave };
                StarFlash.SeeThrough(_glow);
                _gleam = StarFlash.Create(transform, _glow, StarHue.Gold);
            }

            if (ShardBurst.DefaultMaterial != null)
            {
                _dust = new DustCloud(transform, ShardBurst.DefaultMaterial, new Color(0.9f, 0.84f, 0.78f), new Color(0.65f, 0.58f, 0.7f), 120);
            }

            _ground.enabled = _round.Solid;
            Present();
        }

        void OnDestroy()
        {
            foreach (ClipPoser poser in _posers)
            {
                poser.Destroy();
            }

            Destroy(_glow);
        }

        public bool IsHitBy(in HitInfo hit) => _round.Solid && !_front.Ended;

        public bool ReceiveHit(in HitInfo hit)
        {
            _jolt = 1f;
            SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.75f, pitchJitter: 0.06f, cooldown: 0.05f, worldPos: transform.position);
            Burst(Middle(1.1f), 8, 4.2f, 0.11f);
            if (_round.Strike())
            {
                Shatter();
            }

            return false;
        }

        void Update()
        {
            if (WarFront.Waits)
            {
                return;
            }

            if (_front.Ended)
            {
                _ground.enabled = false;
                _gleam?.Hide();
                Present();
                if (_front.Left <= 0f)
                {
                    gameObject.SetActive(false);
                }

                return;
            }

            _jolt = Mathf.MoveTowards(_jolt, 0f, Time.deltaTime * 6f);
            if (_round.Tick(Time.deltaTime, IsClear()))
            {
                Begin(_round.Phase);
            }

            Present();
        }

        void Begin(MeleePhase phase)
        {
            switch (phase)
            {
                case MeleePhase.Drawing:
                    SoundPlayer.PlayCue(lib => lib.SpearBrace, volume: 0.45f * _front.Loudness, pitchJitter: 0.05f, cooldown: 0.08f, worldPos: transform.position);
                    break;
                case MeleePhase.Clash:
                    SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.9f * _front.Loudness, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: transform.position);
                    Burst(Middle(1.1f), 12, 5.5f, 0.12f);
                    _dust?.Ring(Middle(0.08f), _ground.size.z * 0.5f + _config.ClashReach, 22, 0.5f);
                    Shock();
                    break;
                case MeleePhase.Broken:
                    Shatter();
                    break;
                case MeleePhase.Forming:
                    SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.5f * _front.Loudness, pitchJitter: 0.05f, cooldown: 0.08f, worldPos: transform.position);
                    break;
                case MeleePhase.Locked:
                    _ground.enabled = true;
                    break;
            }
        }

        /// <summary>The clash throws back whoever stands too close. A parry breaks the knot.</summary>
        void Shock()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead || !Within(player.transform.position, _config.ClashReach, 0f))
                {
                    continue;
                }

                HitsDealt++;
                float side = Mathf.Sign(player.transform.position.z - transform.TransformPoint(_ground.center).z);
                CameraShake.Add(0.28f);
                var from = new Vector3(player.transform.position.x, player.transform.position.y, transform.TransformPoint(_ground.center).z);
                player.ReceiveHit(new IncomingHit(_config.ClashDamage, new Vector3(0f, 0f, side), _config.ClashKnockback, parryable: true, drags: true, from: from, parried: () =>
                {
                    if (_round.Break())
                    {
                        Shatter();
                    }
                }));
            }
        }

        void Shatter()
        {
            _ground.enabled = false;
            _gleam?.Hide();
            SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.7f * _front.Loudness, pitchJitter: 0.05f, cooldown: 0.08f, worldPos: transform.position);
            Material debris = ShardBurst.DefaultMaterial;
            for (int k = 0; k < _all.Length && debris != null; k++)
            {
                ShardBurst.Spawn(debris, _stand[k] + Vector3.up * 1.1f, Vector3.up, Army(k), Color.white, 12, 4.8f, 0.15f);
            }
        }

        bool IsClear()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && Within(player.transform.position, 0.1f, 0.1f))
                {
                    return false;
                }
            }

            return true;
        }

        /// <param name="reach">Past the ground they hold, along the way through.</param>
        /// <param name="beside">The same to either side.</param>
        bool Within(Vector3 at, float reach, float beside)
        {
            Vector3 centre = transform.TransformPoint(_ground.center);
            Vector3 half = _ground.size * 0.5f;
            return Mathf.Abs(at.x - centre.x) < half.x + beside + _playerRadius && Mathf.Abs(at.z - centre.z) < half.z + reach + _playerRadius;
        }

        Vector3 Middle(float height) => new Vector3(transform.position.x, transform.position.y + height, transform.position.z);

        bool IsGold(int k) => k < _gold.Length;

        Color Army(int k) => IsGold(k) ? GoldTint : TideTint;

        void Burst(Vector3 at, int count, float speed, float size)
        {
            Material debris = ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, at, Vector3.up, GoldTint, TideTint, count, speed, size);
            }
        }

        void Present()
        {
            MeleePhase phase = _round.Phase;
            float age = _round.Age;
            float left = _front.Left;
            float fade = phase == MeleePhase.Broken ? 1f - Mathf.Clamp01(age / Gone) : phase == MeleePhase.Forming ? Mathf.Clamp01(age / _config.FormTime) : 1f;
            // The dead sink to their knees, the living come out of thin air a step apart; between them they lean in and give way.
            float drawn = phase == MeleePhase.Drawing ? Mathf.SmoothStep(0f, 1f, age / (_config.SwingTime * 0.6f)) : phase == MeleePhase.Forming ? 1f : 0f;
            float crash = phase == MeleePhase.Clash ? 1f - Mathf.Clamp01(age / _config.ClashTime) : 0f;
            for (int k = 0; k < _all.Length; k++)
            {
                float way = IsGold(k) ? 1f : -1f;
                Clip(k, phase, age);
                float lean = phase == MeleePhase.Locked ? 0.06f * Mathf.Sin(Time.time * 6f + k * 0.8f) * way : 0f;
                float shake = _jolt * 0.07f * Mathf.Sin(Time.time * 70f + k);
                _all[k].transform.position = _stand[k] + new Vector3(way * (0.16f * crash - 0.24f * drawn) + lean + shake, 0f, 0f);
                bool shown = fade * left > 0.01f;
                _block.Clear();
                _block.SetFloat(FadeId, fade * left);
                foreach (Renderer part in _bodies[k])
                {
                    part.enabled = shown;
                    part.SetPropertyBlock(_block);
                }
            }

            if (_gleam == null || _front.Ended)
            {
                return;
            }

            // Only for somebody whom it will catch: they clash all day.
            float comes = phase == MeleePhase.Drawing && Threatens() ? _config.SwingTime - age : 0f;
            ParryCue.Show(_gleam, Middle(1.45f), comes);
        }

        bool Threatens()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead && Within(player.transform.position, _config.ClashReach + Heeds, Heeds))
                {
                    return true;
                }
            }

            return false;
        }

        void Clip(int k, MeleePhase phase, float age)
        {
            float late = 0.04f * (k % Mathf.Max(1, _gold.Length));
            switch (phase)
            {
                case MeleePhase.Drawing:
                    _posers[k].Pose(_windup, _windup.length * Mathf.Clamp01((age - late) / (_config.SwingTime - late)), 0.12f, Time.deltaTime);
                    break;
                case MeleePhase.Clash:
                    _posers[k].Pose(_strike, Mathf.Min(_strike.length, 0.06f + age));
                    break;
                case MeleePhase.Broken:
                    _posers[k].Pose(_fall, age, 0.08f, Time.deltaTime);
                    break;
                default:
                    _posers[k].Pose(_idle, Mathf.Repeat(Time.time + 0.63f * k, _idle.length), 0.15f, Time.deltaTime);
                    break;
            }
        }
    }
}
