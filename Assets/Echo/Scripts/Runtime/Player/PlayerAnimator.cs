using Echo.Echoes;
using Echo.Valley;
using Echo.World;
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
        static readonly int PaceId = Animator.StringToHash("Pace");
        static readonly int GroundedId = Animator.StringToHash("Grounded");
        static readonly int RiseId = Animator.StringToHash("Rise");
        static readonly int LandsId = Animator.StringToHash("Lands");
        static readonly int RollingId = Animator.StringToHash("Rolling");
        static readonly int DeadId = Animator.StringToHash("Dead");
        static readonly int RaisingId = Animator.StringToHash("Raising");
        static readonly int RaiseId = Animator.StringToHash("Raise");
        static readonly int HelpingId = Animator.StringToHash("Helping");
        static readonly int RestingId = Animator.StringToHash("Resting");
        static readonly int ThrowId = Animator.StringToHash("Throw");
        static readonly int LyingId = Animator.StringToHash("Lying");
        static readonly int DownId = Animator.StringToHash("Down");
        static readonly int AttackId = Animator.StringToHash("Attack");
        static readonly int AttackClipId = Animator.StringToHash("AttackClip");
        static readonly int AttackingId = Animator.StringToHash("Attacking");
        static readonly int HitId = Animator.StringToHash("Hit");
        static readonly int RollSpeedId = Animator.StringToHash("RollSpeed");
        static readonly int AttackSpeedId = Animator.StringToHash("AttackSpeed");

        public const string RollClipName = "Roll";

        /// <summary>The ground speeds (m/s) at which the walk, the run and the sprint keep pace at their own speed, measured on their feet.</summary>
        public const float WalkSpeed = 1f, JogSpeed = 5f, SprintSpeed = 8.2f;

        /// <summary>Thrown down, they are on their way up again for the last bit of it (s).</summary>
        public const float GetUpTime = 0.3f;

        /// <summary>The Animator's second layer: arms, chest and head. Its states are called like the <see cref="ArmGesture"/>s.</summary>
        public const int ArmsLayer = 1;

        // How fast a fallen player follows what their partner's help has come to, and sinks back without it (per s).
        const float RaiseSpeed = 1.5f, SinkSpeed = 3f;

        [SerializeField] Animator _animator;

        readonly AnimationCues _cues = new AnimationCues();
        readonly PlayerGestures _gestures = new PlayerGestures();
        readonly float[] _swingLengths = new float[AnimationCues.SwingClips.Length];
        PlayerController _player;
        EchoCaster _caster;
        float _rollClipLength;
        ArmGesture _arms;
        bool _raising;
        float _raise;

        void Awake()
        {
            _player = GetComponent<PlayerController>();
            _caster = GetComponent<EchoCaster>();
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

            // A blow that lands holds the whole figure still for as long as the body stands still.
            _animator.speed = _player.InHitStop ? 0f : 1f;

            Vector3 velocity = _player.Velocity;
            float rise = velocity.y;
            velocity.y = 0f;
            float speed = velocity.magnitude;
            _animator.SetFloat(SpeedId, speed);
            _animator.SetFloat(PaceId, PaceFor(speed));
            _animator.SetBool(GroundedId, _player.IsGrounded);
            _animator.SetFloat(RiseId, rise);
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
                PlayFor(AnimationCues.ParryDeflect, 0f, 1f);
            }
            else if (_cues.ParryStarted)
            {
                PlayFor(AnimationCues.Parry, _player.ParryDuration, 1f);
            }

            // Off their feet: flung on their back, lying there, and up again in time to be in control when the stun ends.
            _cues.TickThrown(_player.IsThrown, _player.HitsTaken);
            _animator.SetBool(DownId, _player.IsThrown);
            _animator.SetBool(LyingId, _player.IsThrown && _player.Life.StunLeft > GetUpTime);
            if (_cues.ThrownDown)
            {
                _animator.SetTrigger(ThrowId);
            }
            else if (_cues.HitTaken && !_player.IsThrown)
            {
                _animator.SetTrigger(HitId);
            }

            ShowHelp(Time.deltaTime);
            ShowGestures(Time.deltaTime, speed);
        }

        /// <summary>Playback of the sprint for somebody faster than it was made for; 1 up to there.</summary>
        public static float PaceFor(float speed) => Mathf.Clamp(speed / SprintSpeed, 1f, 1.6f);

        /// <summary>Helping a partner up, and being helped: the fallen one comes up as far as the help has come.</summary>
        void ShowHelp(float deltaTime)
        {
            _animator.SetBool(HelpingId, _player.KneelsToHelp);
            float help = _player.Life.ReviveProgress;
            if (!_player.IsDead)
            {
                // Whoever is up keeps the last bit of it while they straighten out of it.
                _raising = false;
            }
            else if (help > 0f && !_raising)
            {
                _raising = true;
                _raise = 0f;
            }

            if (_raising)
            {
                _raise = Mathf.MoveTowards(_raise, help, (help > _raise ? RaiseSpeed : SinkSpeed) * deltaTime);
                _animator.SetFloat(RaiseId, _raise);
            }

            _animator.SetBool(RaisingId, _raising);
        }

        void ShowGestures(float deltaTime, float speed)
        {
            var now = new GestureInput
            {
                Busy = _player.IsDead || _player.IsStunned || _player.IsAttacking || _player.IsRolling || _player.Parry.IsBusy || _player.Holder != null,
                Grounded = _player.IsGrounded,
                Speed = speed,
                EchoCalled = _caster != null && _caster.Phase != EchoPhase.Idle,
                Drinking = _player.IsDrinkingFlask,
                Load = _player.Load is Flame ? ArmGesture.Lantern : _player.Load is MissingThing || _player.Load is WashingHome ? ArmGesture.Carry : ArmGesture.None,
            };
            _gestures.Tick(deltaTime, now);
            _animator.SetBool(LandsId, _gestures.Lands);
            _animator.SetBool(RestingId, _gestures.Rests && !_player.KneelsToHelp);
            if (_animator.layerCount <= ArmsLayer)
            {
                return;
            }

            if (_gestures.Arms != _arms)
            {
                _arms = _gestures.Arms;
                if (_arms != ArmGesture.None)
                {
                    _animator.CrossFadeInFixedTime(_arms.ToString(), _animator.GetLayerWeight(ArmsLayer) > 0f ? 0.08f : 0f, ArmsLayer, 0f);
                }
            }

            float weight = _gestures.Weight;
            _animator.SetLayerWeight(ArmsLayer, weight * weight * (3f - 2f * weight));
        }

        void Play(int clip)
        {
            // Swings are authored at their default timings, so the speed stays near 1 unless the config is retuned or the
            // player has made their sword faster: then the blade has to be as fast as the damage.
            PlayFor(clip, AnimationCues.DurationFor(clip, _player.CurrentAttackStep), _player.AttackSpeed);
        }

        /// <summary>Plays a clip over <paramref name="duration"/> seconds, or at its own speed for 0, and that many times faster.</summary>
        void PlayFor(int clip, float duration, float haste)
        {
            _animator.SetInteger(AttackClipId, clip);
            _animator.SetFloat(AttackSpeedId, AnimationCues.SpeedToFit(_swingLengths[clip], duration) * haste);
            _animator.SetTrigger(AttackId);
        }
    }
}
