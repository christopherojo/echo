using Echo.Audio;
using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Combat;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// The deep forest's own: the Stumplash that goes under the ground and whose root sweeps once round, the Leafwing that falls
    /// onto its own shade, and the Tollbell whose bell dazes whoever its ring meets and sets all the others on the party at once.
    /// </summary>
    public sealed partial class Enemy
    {
        /// <summary>A blow that goes round starts here, right of its front, and takes in this much behind it (degrees).</summary>
        const float RoundFrom = 108f, RoundWidth = 16f;

        /// <summary>A body's width that a round blow still reaches (m).</summary>
        const float Body = 0.3f;

        /// <summary>A shade shows no deeper than this under a flyer (m), and hangs about this wide while it only hovers.</summary>
        const float ShadeReach = 9f, RestingShade = 0.5f;

        /// <summary>So far under a falling one its blow still reaches (m).</summary>
        const float HeadRoom = 0.5f;

        /// <summary>A bell hears itself alone when none of the others is this near (times its reach).</summary>
        const float EarShot = 1.3f;

        static readonly Color RiledTint = new Color(1f, 0.72f, 0.2f);

        /// <summary>Every enemy in the scene.</summary>
        static readonly List<Enemy> Everyone = new List<Enemy>();

        [Tooltip("Forest flyers only: the see-through dark their shade is drawn with.")]
        [SerializeField] Material _shade;

        DustCloud _earth;
        FallShade _under;
        float _earthDue;
        float _riledUntil = float.NegativeInfinity;
        MeleeState _lastForest;

        bool Drops => _melee != null && ((MeleeEnemyConfig)_config).Drops;
        bool Tolls => _melee != null && ((MeleeEnemyConfig)_config).Tolls;

        /// <summary>A bell has set it off: it waits for nobody's turn.</summary>
        public bool IsRiled => Time.time < _riledUntil && !IsDead;

        /// <summary>It fell out of the air, or was knocked out of it, and lies there.</summary>
        bool IsDown => Drops && (_melee.State == MeleeState.Strike || _melee.State == MeleeState.Recover || _melee.State == MeleeState.Stagger);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetEveryone() => Everyone.Clear();

        void CreateForest()
        {
            if (!(_config is MeleeEnemyConfig config) || !config.Digs && !config.Drops && !config.Tolls)
            {
                return;
            }

            if (_debrisMaterial != null)
            {
                _earth = new DustCloud(transform, _debrisMaterial, config.DustLight, config.DustShade, 260);
            }

            if (config.Drops && _shade != null)
            {
                _under = new FallShade(_shade, "Leafwing Shade");
            }
        }

        /// <summary>A bell rang near it.</summary>
        public void Rile(float time, float haste)
        {
            if (_melee == null || IsDead)
            {
                return;
            }

            _riledUntil = Time.time + time;
            _melee.Haste = haste;
        }

        /// <summary>The stroke of the bell: a ring of air goes out from it, and all the others in reach go for the party at once.</summary>
        void Toll()
        {
            var config = (MeleeEnemyConfig)_config;
            if (!FirstThisAttack())
            {
                return;
            }

            SoundPlayer.PlayCue(lib => lib.BellToll, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: transform.position, rank: SoundRank.Warning);
            _earth?.Ring(transform.position, 2f, 26, 0.45f);
            TollWave.Send(transform.position, config, _players, _debrisMaterial, OnParried);
            CameraShake.Add(0.2f);
            foreach (Enemy other in Everyone)
            {
                if (other != this && !other.IsDead && !other.Tolls && (other.transform.position - transform.position).sqrMagnitude <= config.TollRadius * config.TollRadius)
                {
                    other.Rile(config.TollTime, config.TollHaste);
                    if (_debrisMaterial != null)
                    {
                        ShardBurst.Spawn(_debrisMaterial, other.transform.position + Vector3.up * (other._characterController.height + 0.3f), Vector3.up, RiledTint, Color.white, 8, 3f, 0.09f);
                    }
                }
            }
        }

        int _tolled = -1;

        bool FirstThisAttack()
        {
            bool first = _tolled != _melee.AttackId;
            _tolled = _melee.AttackId;
            return first;
        }

        /// <summary>Nobody else who fights is within earshot.</summary>
        bool RingsForNobody()
        {
            float reach = ((MeleeEnemyConfig)_config).TollRadius * EarShot;
            foreach (Enemy other in Everyone)
            {
                if (other != this && !other.IsDead && other._melee != null && !other.Tolls && (other.transform.position - transform.position).sqrMagnitude <= reach * reach)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Whether a blow that goes round is just passing that place.</summary>
        bool ComesBy(in MeleeAttack attack, Vector3 place)
        {
            Vector3 at = transform.InverseTransformPoint(place);
            at.y = 0f;
            float bearing = Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg;
            float gone = _melee.State == MeleeState.Strike ? _melee.StrikeProgress : 1f;
            float now = RoundFrom - 360f * attack.Round * gone;
            float swept = 360f * attack.Round * Time.deltaTime / Mathf.Max(0.05f, attack.StrikeTime);
            return at.magnitude <= attack.HitboxSize.x * 0.5f + Body && Mathf.Repeat(bearing - now, 360f) <= swept + RoundWidth;
        }

        /// <summary>Straight away from its middle.</summary>
        Vector3 AwayFrom(Vector3 place)
        {
            Vector3 away = place - transform.position;
            away.y = 0f;
            return away.sqrMagnitude > 0.01f ? away.normalized : transform.forward;
        }

        /// <summary>The speed down of a flyer that has let itself fall. Over a gorge it stays up.</summary>
        float Fall(float dt)
        {
            var config = (MeleeEnemyConfig)_config;
            if (!FallShade.Ground(transform.position + Vector3.up * 0.3f, config.HoverHeight + 2.5f, out RaycastHit ground))
            {
                return 0f;
            }

            float above = transform.position.y - ground.point.y;
            float speed = _melee.State == MeleeState.Strike ? config.HoverHeight / Mathf.Max(0.05f, config.Lunge.StrikeTime) : Mathf.Max(-_verticalSpeed, 0f) + Gravity * dt;
            return -Mathf.Min(speed, Mathf.Max(0f, above) / Mathf.Max(dt, 1e-4f) + 1f);
        }

        /// <summary>Killed in the air, it drops where it was.</summary>
        void SinkDead(float dt)
        {
            if (Drops && FallShade.Ground(transform.position + Vector3.up * 0.3f, ShadeReach, out RaycastHit ground))
            {
                _verticalSpeed = Mathf.Min(_verticalSpeed, 0f) - Gravity * dt;
                Vector3 at = transform.position;
                at.y = Mathf.Max(ground.point.y, at.y + _verticalSpeed * dt);
                transform.position = at;
            }
        }

        /// <summary>What it does to the ground, and to the light on it.</summary>
        void StirForest(float dt)
        {
            if (!(_config is MeleeEnemyConfig config) || _melee == null)
            {
                return;
            }

            if (_melee.Haste > 1f && !IsRiled)
            {
                _melee.Haste = 1f;
            }

            if (!config.Digs && !config.Drops && !config.Tolls)
            {
                return;
            }

            bool entered = _lastForest != _melee.State;
            _lastForest = _melee.State;
            if (config.Tolls)
            {
                _melee.IsAlone = RingsForNobody();
                if (_melee.IsTelegraphing && _melee.Attack == MeleeAttackKind.Lunge)
                {
                    // It fills itself: the air round it streams into its mouth.
                    _earth?.DrawIn(transform.position, 2.4f, _melee.WindupProgress, dt);
                }
            }

            if (config.Digs)
            {
                Dig(config, dt, entered);
            }

            if (config.Drops)
            {
                float growth = _melee.State == MeleeState.Windup ? _melee.WindupProgress : _melee.State == MeleeState.Strike ? 1f : 0f;
                float full = config.HitboxSize.x * 0.5f;
                if (IsDown && _melee.State != MeleeState.Strike)
                {
                    _under?.Hide();
                }
                else
                {
                    _under?.Lay(transform.position + Vector3.up * 0.3f, ShadeReach, Mathf.Lerp(RestingShade, full, growth));
                }

                if (entered && _melee.State == MeleeState.Recover)
                {
                    _earth?.Ring(transform.position, full, 26, 0.4f);
                    CameraShake.Add(0.12f);
                }
            }
        }

        void Dig(MeleeEnemyConfig config, float dt, bool entered)
        {
            // Under the ground it is in nobody's way.
            _characterController.detectCollisions = !_melee.IsUnder;
            if (entered && _melee.State == MeleeState.Under)
            {
                _earth?.Ring(transform.position, 1.2f, 22, 0.5f);
            }
            else if (entered && _melee.State == MeleeState.Strike && _melee.Attack == MeleeAttackKind.Lunge)
            {
                _earth?.Ring(transform.position, config.HitboxSize.x * 0.5f, 34, 0.6f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 0.2f, Vector3.up, config.DustLight, config.DustShade, 16, 6f, 0.16f);
                CameraShake.Add(0.2f);
            }

            if (!_melee.IsUnder)
            {
                _earthDue = 0f;
                return;
            }

            for (_earthDue += dt * (_melee.IsHeaving ? 70f : 45f); _earthDue >= 1f; _earthDue -= 1f)
            {
                Vector3 aside = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward;
                float wide = _melee.IsHeaving ? config.HitboxSize.x * 0.5f * Random.Range(0.4f, 1f) : Random.Range(0.1f, 0.55f);
                Vector3 from = transform.position + aside * (wide * 0.5f);
                _earth?.Throw(from, transform.position + aside * wide + Vector3.up * Random.Range(0.1f, _melee.IsHeaving ? 0.7f : 0.35f), _melee.IsHeaving ? 0.42f : 0.32f, 0.5f);
            }
        }

        void HideForest() => _under?.Hide();

        void OnDestroy()
        {
            _under?.Remove();
        }
    }
}
