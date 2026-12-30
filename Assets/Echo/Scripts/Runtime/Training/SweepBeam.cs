using Echo.Audio;
using Echo.CameraRig;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// A low beam on a post that goes round and round at shin height: one jumps over it. It hurts a little and pushes along. Where it has
    /// lamps it counts the jumps, and turns faster the longer the streak is; on the course it only goes its way.
    /// </summary>
    public sealed class SweepBeam : MonoBehaviour
    {
        const float HeardFrom = 0.32f, SpeedsUp = 40f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;

        [Tooltip("Turns about its own origin; one arm points along its Z, the other against it.")]
        [SerializeField] Transform _arm;

        [Tooltip("From the middle to its tip (m).")]
        [SerializeField] float _reach = 3f;

        [Tooltip("Nobody is hit nearer to the middle than this (m).")]
        [SerializeField] float _inner = 0.5f;

        [Tooltip("Where its first arm points at the beginning (degrees).")]
        [SerializeField] float _from;

        [Tooltip("Which of the course's beams it is; -1 for the one to practise with.")]
        [SerializeField] int _onCourse = -1;

        [Tooltip("Only where it counts.")]
        [SerializeField] StreakRack _rack;

        float _speed;

        public SweepState State { get; private set; }

        /// <summary>Degrees in a second; a minus sign is against the clock.</summary>
        public float Speed => _speed;
        public int HitsDealt { get; private set; }
        public StreakRack Rack => _rack;

        void Awake()
        {
            State = new SweepState(_reach, _inner, _config.BeamHalfWidth, arms: 2, _from);
            _speed = Wanted();
            Present();
        }

        float Wanted()
        {
            if (_onCourse >= 0)
            {
                return _config.CourseBeams[_onCourse % _config.CourseBeams.Length];
            }

            int streak = _rack != null && _rack.Streak != null ? _rack.Streak.Longest : 0;
            return Mathf.Min(_config.BeamFastest, _config.BeamTurns + _config.BeamQuickens * streak);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _speed = Mathf.MoveTowards(_speed, Wanted(), SpeedsUp * dt);
            State.Tick(dt, _speed);
            Present();
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null)
                {
                    Meet(player);
                }
            }
        }

        void Meet(PlayerController player)
        {
            int index = player.PlayerIndex;
            if (!PracticeNear.Is(player, transform.position, _reach + 0.4f))
            {
                State.Forget(index);
                // The streak is of one visit.
                if (_rack != null && !PracticeNear.Is(player, transform.position, _reach + 3f))
                {
                    _rack.Streak.Wrong(index);
                }

                return;
            }

            if (_rack != null)
            {
                _rack.See(index);
            }

            Vector3 offset = player.transform.position - transform.position;
            var flat = new Vector2(offset.x, offset.z);
            float comes = State.TimeTo(flat, _speed);
            if (comes < HeardFrom)
            {
                SoundPlayer.PlayCue(lib => lib.WingSweep, volume: 0.28f, cooldown: 0.5f, worldPos: player.transform.position);
            }

            switch (State.Meet(index, flat, offset.y > _config.BeamHeight))
            {
                case SweepMeeting.Hit:
                    HitsDealt++;
                    if (_rack != null)
                    {
                        _rack.Wrong(index);
                    }

                    Vector3 along = Vector3.Cross(Vector3.up, new Vector3(offset.x, 0f, offset.z).normalized) * Mathf.Sign(_speed);
                    PracticeHarm.Hurt(player, _config.PracticeDamage, along, _config.PracticeKnockback * 1.6f);
                    SoundPlayer.PlayCue(lib => lib.WoodLash, volume: 0.7f, worldPos: player.transform.position);
                    CameraShake.Add(0.15f);
                    break;
                case SweepMeeting.Over when _rack != null:
                    _rack.Right(index, player.transform.position + Vector3.up * 0.3f);
                    break;
            }
        }

        void Present() => _arm.localRotation = Quaternion.Euler(0f, State.Angle, 0f);
    }
}
