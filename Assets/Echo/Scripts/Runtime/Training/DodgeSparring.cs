using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.Tutorial;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The partner for the dodge: whoever steps onto the mat has one of their own, who draws back, shows by the red splinters that no
    /// parry holds this, and lunges to where they stood. Rolling out of the way counts.
    /// </summary>
    public sealed class DodgeSparring : MonoBehaviour
    {
        /// <summary>Of the attacker's take (Art/Blender/OpeningCast/Tutorial).</summary>
        const float TellFrame = 9f;
        const int ThrustFrame = 29;
        const string Take = "DodgeAssassin";

        sealed class Pupil
        {
            public DodgeDrill Drill;
            public StarFlash Heavy;
            public bool Lunged;
        }

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;
        [SerializeField] TutorialConfig _lessons;

        [Tooltip("One for each player.")]
        [SerializeField] PracticeAttacker[] _attackers = new PracticeAttacker[0];
        [SerializeField] StreakRack _rack;
        [SerializeField] Material _glint;

        readonly Pupil[] _pupils = new Pupil[PlayerDeviceRoster.MaxPlayers];

        public Streak Streak => _rack.Streak;

        /// <summary>Until this player's next thrust lands (s); 0 if none is on its way.</summary>
        public float TimeToThrust(int player) => _pupils[player].Drill != null ? _pupils[player].Drill.TimeToHit : 0f;

        void Awake()
        {
            for (int i = 0; i < _pupils.Length; i++)
            {
                _pupils[i] = new Pupil { Heavy = StarFlash.Create(transform, _glint, StarHue.Ember) };
            }
        }

        void Update()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && player.PlayerIndex < _pupils.Length)
                {
                    Practise(player, _pupils[player.PlayerIndex]);
                }
            }
        }

        void Practise(PlayerController player, Pupil pupil)
        {
            int index = player.PlayerIndex;
            PracticeAttacker who = index < _attackers.Length ? _attackers[index] : null;
            // One that is on its way is judged even if they roll off the mat.
            bool locked = pupil.Drill != null && pupil.Drill.Phase == DrillPhase.Locked && !player.IsDead;
            if ((!PracticeNear.Is(player, transform.position, _config.MatReach) && !locked) || player.InputSource.Scripted != null)
            {
                pupil.Drill = null;
                pupil.Heavy.Hide();
                if (who != null)
                {
                    who.Hide();
                }

                return;
            }

            // Each one's partner has its own place, so two never strike out of one body.
            pupil.Drill ??= new DodgeDrill(_lessons, transform.position + Quaternion.Euler(0f, 90f * index, 0f) * Vector3.forward * 1.6f);
            _rack.See(index);
            DodgeDrill drill = pupil.Drill;
            Vector3 at = player.transform.position;
            switch (drill.Tick(Time.deltaTime, at, player.IsRolling))
            {
                case DrillResult.PassedWell:
                    _rack.Right(index, at + Vector3.up * 1.2f);
                    break;
                case DrillResult.Missed:
                    _rack.Wrong(index);
                    PracticeHarm.Hurt(player, _config.PracticeDamage, drill.Direction, _config.PracticeKnockback);
                    break;
            }

            if (who == null)
            {
                return;
            }

            float frame = drill.Phase == DrillPhase.Aiming ? Mathf.Lerp(0f, TellFrame, drill.PhaseProgress)
                : drill.Phase == DrillPhase.Locked ? Mathf.Lerp(TellFrame, ThrustFrame, drill.PhaseProgress) : ThrustFrame;
            if (drill.Phase != DrillPhase.Cooldown || drill.PhaseProgress < 0.5f)
            {
                who.Show(who.Clip(Take), frame, ThrustFrame, drill.AttackerPosition, drill.Direction);
            }
            else
            {
                who.Hide();
            }

            ParryCue.ShowHeavy(pupil.Heavy, who.BladeTip, drill.TimeToHit);
            bool lunges = drill.Phase == DrillPhase.Locked;
            if (lunges && !pupil.Lunged)
            {
                SoundPlayer.PlayCue(lib => lib.Lunge, volume: 0.7f, worldPos: who.BladeTip);
            }

            pupil.Lunged = lunges;
        }
    }
}
