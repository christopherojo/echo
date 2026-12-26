using System.Collections.Generic;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// Plays the enemy's <see cref="Enemy.Motion"/> on its model: cross-fades to each new clip and stretches it to the
    /// phase's length, matches stepping loops to the ground speed, and freezes during hit stop.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class EnemyAnimator : MonoBehaviour
    {
        static readonly int SpeedId = Animator.StringToHash("ClipSpeed");

        [SerializeField] Animator _animator;

        readonly Dictionary<string, float> _lengths = new Dictionary<string, float>();
        Enemy _enemy;
        EnemyMotion _current;
        string _clip;
        bool _started;
        float _elapsed;

        void Awake()
        {
            _enemy = GetComponent<Enemy>();
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                foreach (AnimationClip clip in _animator.runtimeAnimatorController.animationClips)
                {
                    _lengths[clip.name] = clip.length;
                }
            }
        }

        void Update()
        {
            if (_enemy == null || _animator == null)
            {
                return;
            }

            EnemyMotion motion = _enemy.Motion;
            if (motion.Clip == null)
            {
                return;
            }

            string clip = TakeFor(motion);
            if (!_started || !motion.Equals(_current) || clip != _clip)
            {
                _started = true;
                _elapsed = 0f;
                if (!_animator.HasState(0, Animator.StringToHash(clip)))
                {
                    Debug.LogWarning($"{name} has no clip '{clip}'", this);
                }

                _animator.CrossFadeInFixedTime(clip, BlendInto(clip), 0, 0f);
                _clip = clip;
            }

            _current = motion;
            _lengths.TryGetValue(clip, out float length);
            float speed = motion.SpeedFor(length, _enemy.GroundSpeed, _elapsed);
            if (!_enemy.InHitStop)
            {
                _elapsed += Time.deltaTime;
            }

            _animator.SetFloat(SpeedId, _enemy.InHitStop ? 0f : speed);
        }

        /// <summary>The walk has takes of its own for stepping aside, where the model has them.</summary>
        string TakeFor(EnemyMotion motion)
        {
            // Rooted ones never walk and have no take for it.
            if (motion.Clip == EnemyMotions.Move && !_lengths.ContainsKey(EnemyMotions.Move))
            {
                return EnemyMotions.Idle;
            }

            string aside = motion.Way == StepWay.Left ? EnemyMotions.MoveLeft : motion.Way == StepWay.Right ? EnemyMotions.MoveRight : null;
            return aside != null && motion.Clip == EnemyMotions.Move && _lengths.ContainsKey(aside) ? aside : motion.Clip;
        }

        /// <summary>Strikes snap in; reactions nearly so; everything else blends.</summary>
        static float BlendInto(string clip)
        {
            switch (clip)
            {
                case EnemyMotions.Strike:
                case EnemyMotions.Cut:
                case EnemyMotions.Sweep:
                case EnemyMotions.Fire:
                case ValleyMotions.Back:
                case ValleyMotions.Snap:
                    return 0.03f;
                case EnemyMotions.Appear:
                    return 0f;
                case EnemyMotions.Death:
                case EnemyMotions.Stagger:
                case EnemyMotions.StaggerHeavy:
                case EnemyMotions.Parried:
                case EnemyMotions.SlamLand:
                case EnemyMotions.Dazed:
                case EnemyMotions.Catch:
                case ValleyMotions.Spill:
                case ValleyMotions.Curl:
                case ValleyMotions.Release:
                case ValleyMotions.HitHolding:
                    return 0.05f;
                case EnemyMotions.Idle:
                case EnemyMotions.Move:
                case EnemyMotions.MoveLeft:
                case EnemyMotions.MoveRight:
                    return 0.2f;
                default:
                    return 0.1f;
            }
        }
    }
}
