using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// The Wakeblade's trick: where it struck in water, the water keeps its shape, lifts the blade again and makes the same cut once
    /// more in the same place. A parried cut leaves nothing behind.
    /// </summary>
    public sealed class EnemyWake : MonoBehaviour
    {
        [Tooltip("A copy of its model made of water, off until it is needed.")]
        [SerializeField] Animator _double;
        [SerializeField] Material _debrisMaterial;

        Enemy _enemy;
        MeleeState _was;

        /// <summary>How many it has left behind.</summary>
        public int Left { get; private set; }

        void Awake()
        {
            _enemy = GetComponent<Enemy>();
            _double.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            MeleeState now = _enemy.Melee.State;
            var config = (MeleeEnemyConfig)_enemy.Config;
            if (_was == MeleeState.Strike && now == MeleeState.Recover && config.WakeDelay > 0f && Enemy.Water != null && Enemy.Water.IsDamp(transform.position))
            {
                Left++;
                Animator copy = Instantiate(_double, _double.transform.position, _double.transform.rotation);
                copy.transform.localScale = _double.transform.lossyScale;
                copy.gameObject.SetActive(true);
                copy.gameObject.AddComponent<WakeCut>().Begin(copy, transform.position, transform.rotation, config, _enemy.Melee.Attack, _debrisMaterial);
            }

            _was = now;
        }
    }

    /// <summary>One such cut: the water rises in the old shape, and strikes.</summary>
    public sealed class WakeCut : MonoBehaviour
    {
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly int SpeedId = Animator.StringToHash("ClipSpeed");
        static readonly Color Foam = new Color(0.87f, 0.93f, 1f), Water = new Color(0.35f, 0.44f, 0.82f);
        const float FadeTime = 0.35f;

        /// <summary>It takes up the wind-up from here: the blade is already on its way up.</summary>
        const float From = 0.35f;

        readonly Collider[] _overlaps = new Collider[24];
        readonly System.Collections.Generic.HashSet<PlayerController> _hit = new System.Collections.Generic.HashSet<PlayerController>();
        Animator _animator;
        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        Material _debris;
        MeleeAttack _attack;
        Vector3 _at;
        Quaternion _facing;
        float _delay, _damage, _time;
        string _windup, _strike;
        bool _struck;

        public void Begin(Animator animator, Vector3 at, Quaternion facing, MeleeEnemyConfig config, MeleeAttackKind kind, Material debris)
        {
            _animator = animator;
            _renderers = GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
            _debris = debris;
            _attack = config.Attack(kind);
            _damage = _attack.Damage * config.WakeStrength;
            _delay = config.WakeDelay;
            _at = at;
            _facing = facing;
            _windup = kind == MeleeAttackKind.Cut ? EnemyMotions.CutWindup : EnemyMotions.Windup;
            _strike = kind == MeleeAttackKind.Cut ? EnemyMotions.Cut : EnemyMotions.Strike;
            _animator.SetFloat(SpeedId, 0f);
            Show(0f);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _time += Time.deltaTime;
            float strike = _time - _delay;
            if (strike < 0f)
            {
                float t = _time / _delay;
                _animator.Play(_windup, 0, Mathf.Lerp(From, 1f, 1f - (1f - t) * (1f - t)));
                Show(0.25f + 0.6f * t);
                return;
            }

            if (!_struck)
            {
                _struck = true;
                CameraShake.Add(0.1f);
                Vector3 front = _at + _facing * new Vector3(0f, 0.15f, _attack.HitboxCenter.z);
                ShardBurst.Spawn(_debris, front, Vector3.up, Foam, Water, 18, 4.5f, 0.13f);
            }

            _animator.Play(_strike, 0, Mathf.Clamp01(strike / _attack.StrikeTime));
            if (strike < _attack.StrikeTime)
            {
                Strike();
            }

            Show(0.95f * Mathf.Clamp01(1f - (strike - _attack.StrikeTime) / FadeTime));
            if (strike > _attack.StrikeTime + FadeTime)
            {
                Destroy(gameObject);
            }
        }

        void Strike()
        {
            Vector3 center = _at + _facing * _attack.HitboxCenter;
            int count = Physics.OverlapBoxNonAlloc(center, _attack.HitboxSize * 0.5f, _overlaps, _facing, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var player = _overlaps[i].GetComponentInParent<PlayerController>();
                if (player != null && !player.IsDead && _hit.Add(player))
                {
                    player.ReceiveHit(new IncomingHit(_damage, _facing * Vector3.forward, _attack.PlayerKnockbackSpeed, parryable: true));
                }
            }
        }

        void Show(float alpha)
        {
            _block.SetFloat(AlphaId, alpha);
            foreach (Renderer part in _renderers)
            {
                part.SetPropertyBlock(_block);
            }
        }
    }
}
