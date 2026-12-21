using UnityEngine;

namespace Echo.Player
{
    /// <summary>
    /// Drives the character model's Animator from the player's state. Read-only: gameplay never waits on animation.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int GroundedId = Animator.StringToHash("Grounded");
        static readonly int RollingId = Animator.StringToHash("Rolling");
        static readonly int DeadId = Animator.StringToHash("Dead");
        static readonly int AttackId = Animator.StringToHash("Attack");
        static readonly int AttackClipId = Animator.StringToHash("AttackClip");
        static readonly int AttackingId = Animator.StringToHash("Attacking");
        static readonly int HitId = Animator.StringToHash("Hit");
        static readonly int RollSpeedId = Animator.StringToHash("RollSpeed");
        static readonly int AttackSpeedId = Animator.StringToHash("AttackSpeed");

        public const string RollClipName = "Roll";

        [SerializeField] Animator _animator;

        readonly AnimationCues _cues = new AnimationCues();
        readonly float[] _swingLengths = new float[AnimationCues.SwingClips.Length];
        PlayerController _player;
        float _rollClipLength;

        void Awake()
        {
            _player = GetComponent<PlayerController>();
            if (_animator == null || _animator.runtimeAnimatorController == null)
            {
                return;
            }

            foreach (AnimationClip clip in _animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == RollClipName)
                {
                    _rollClipLength = clip.length;
                }

                int swing = System.Array.IndexOf(AnimationCues.SwingClips, clip.name);
                if (swing >= 0)
                {
                    _swingLengths[swing] = clip.length;
                }
            }
        }

        void LateUpdate()
        {
            if (_animator == null)
            {
                return;
            }

            Vector3 velocity = _player.Velocity;
            velocity.y = 0f;
            _animator.SetFloat(SpeedId, velocity.magnitude);
            _animator.SetBool(GroundedId, _player.IsGrounded);
            _animator.SetBool(RollingId, _player.IsRolling);
            _animator.SetBool(DeadId, _player.IsDead);
            _animator.SetBool(AttackingId, _player.IsAttacking);
            _animator.SetFloat(RollSpeedId, AnimationCues.SpeedToFit(_rollClipLength, _player.RollDuration));

            _cues.Tick(_player.SwingId, _player.IsStunned, _player.IsAttacking, _player.IsCharging, _player.IsPlunging);
            if (_cues.AttackStarted)
            {
                Play(AnimationCues.ClipFor(_player.CurrentAttack, _player.ComboStepIndex, _player.IsCharging));
            }
            else if (_cues.ChargeReleased)
            {
                Play(AnimationCues.HeavyRelease);
            }
            else if (_cues.PlungeLanded)
            {
                Play(AnimationCues.PlungeLand);
            }

            _cues.TickParry(_player.Parry.IsBusy, _player.Parry.Succeeded);
            if (_cues.ParryLanded)
            {
                PlayFor(AnimationCues.ParryDeflect, 0f);
            }
            else if (_cues.ParryStarted)
            {
                PlayFor(AnimationCues.Parry, _player.ParryDuration);
            }

            if (_cues.HitTaken)
            {
                _animator.SetTrigger(HitId);
            }
        }

        void Play(int clip)
        {
            // Swings are authored at their default timings, so the speed stays near 1 unless the config is retuned.
            PlayFor(clip, AnimationCues.DurationFor(clip, _player.CurrentAttackStep));
        }

        /// <summary>Plays a clip over <paramref name="duration"/> seconds, or at its own speed for 0.</summary>
        void PlayFor(int clip, float duration)
        {
            _animator.SetInteger(AttackClipId, clip);
            _animator.SetFloat(AttackSpeedId, AnimationCues.SpeedToFit(_swingLengths[clip], duration));
            _animator.SetTrigger(AttackId);
        }
    }
}
