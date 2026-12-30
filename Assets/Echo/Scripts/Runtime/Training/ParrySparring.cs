using System;
using System.Collections.Generic;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.Tutorial;
using Echo.World;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The partner for the parry: whoever steps onto the mat has one of their own, who strikes from another side each time. Three posts
    /// stand beside it with one, two and three rings; whoever strikes one has their partner strike slowly, faster or fast.
    /// </summary>
    public sealed class ParrySparring : MonoBehaviour
    {
        /// <summary>Of the attacker's take (Art/Blender/OpeningCast/Tutorial): the blade meets them at this frame.</summary>
        const int ContactFrame = 18;
        const string Take = "ParryAssassin";
        const float LightOver = 0.45f, LightApart = 0.3f, LightSize = 0.2f;

        sealed class Pupil
        {
            public ParryDrill Drill;
            public StarFlash Glint;
            public HandLight Choice;
            public int Speed;
            public int Side = -1;
            public bool Landed = true;
        }

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;

        [Tooltip("The lesson's own numbers; the three speeds replace two of them.")]
        [SerializeField] TutorialConfig _lessons;

        [Tooltip("One for each player.")]
        [SerializeField] PracticeAttacker[] _attackers = new PracticeAttacker[0];

        [Tooltip("Slow, faster, fast.")]
        [SerializeField] StrikePlate[] _posts = new StrikePlate[0];

        [Tooltip("How high the posts are (m).")]
        [SerializeField] float _postHeight = 1.2f;
        [SerializeField] StreakRack _rack;
        [SerializeField] Material _glint;

        readonly Pupil[] _pupils = new Pupil[PlayerDeviceRoster.MaxPlayers];
        readonly List<Vector3> _others = new List<Vector3>();
        TutorialConfig[] _speeds;

        public Streak Streak => _rack.Streak;

        public int SpeedOf(int player) => _pupils[player].Speed;

        /// <summary>Until this player's next blow lands (s); 0 if none is on its way.</summary>
        public float TimeToBlow(int player) => _pupils[player].Drill != null ? _pupils[player].Drill.TimeToContact : 0f;

        /// <summary>From this player to the one who strikes next.</summary>
        public Vector3 BlowFrom(int player) => ParrySides.Toward(Mathf.Max(0, _pupils[player].Side));

        void Awake()
        {
            _speeds = new TutorialConfig[_config.ParryWindups.Length];
            for (int i = 0; i < _speeds.Length; i++)
            {
                _speeds[i] = Instantiate(_lessons);
                _speeds[i].hideFlags = HideFlags.DontSave;
                _speeds[i].ParryWindup = Mathf.Max(ParryCue.Lead, _config.ParryWindups[i]);
                _speeds[i].ParryCooldown = _config.ParryPauses[Mathf.Min(i, _config.ParryPauses.Length - 1)];
            }

            for (int i = 0; i < _pupils.Length; i++)
            {
                _pupils[i] = new Pupil { Glint = StarFlash.Create(transform, _glint, StarHue.Gold), Choice = new HandLight(transform, LightSize) };
            }

            foreach (StrikePlate post in _posts)
            {
                post.Struck += OnPost;
            }
        }

        void OnDestroy()
        {
            foreach (StrikePlate post in _posts)
            {
                if (post != null)
                {
                    post.Struck -= OnPost;
                }
            }

            foreach (TutorialConfig speed in _speeds)
            {
                Destroy(speed);
            }
        }

        void OnPost(StrikePlate post, HitInfo hit)
        {
            int player = hit.AttackerIndex;
            if (player < 0 || player >= _pupils.Length)
            {
                return;
            }

            // Another speed is another streak.
            _pupils[player].Speed = Array.IndexOf(_posts, post);
            _pupils[player].Drill = null;
            _rack.Wrong(player);
            PracticeCheer.Show(post.transform.position + Vector3.up * _postHeight, player, 1.2f, 1f + 0.15f * _pupils[player].Speed);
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
            bool near = PracticeNear.Is(player, transform.position, _config.MatReach + 3.5f);
            Vector3 over = _posts[pupil.Speed].transform.position + Vector3.up * (_postHeight + LightOver);
            pupil.Choice.Tick(Time.deltaTime, near, HandLight.InRow(over, index, _joinManager.Players.Count, LightApart), PracticeCheer.ColourOf(index));

            PracticeAttacker who = index < _attackers.Length ? _attackers[index] : null;
            if (!PracticeNear.Is(player, transform.position, _config.MatReach) || player.InputSource.Scripted != null)
            {
                pupil.Drill = null;
                pupil.Landed = true;
                pupil.Glint.Hide();
                if (who != null)
                {
                    who.Hide();
                }

                return;
            }

            if (pupil.Drill == null)
            {
                pupil.Drill = new ParryDrill(_speeds[Mathf.Min(pupil.Speed, _speeds.Length - 1)], rehearse: false);
                TurnSide(player, pupil);
            }

            _rack.See(index);
            Vector3 at = player.transform.position, blow = -ParrySides.Toward(pupil.Side);
            ParryDrill drill = pupil.Drill;
            DrillResult result = drill.Tick(Time.deltaTime, player.Parry.Phase == ParryPhase.Active, ParryState.IsFacingIncomingHit(player.transform.forward, blow));
            if (drill.Struck)
            {
                PracticeHarm.Hurt(player, _config.PracticeDamage, blow, _config.PracticeKnockback * 0.5f);
            }

            if (result == DrillResult.Passed)
            {
                // A real parry, with all that belongs to one.
                player.ReceiveHit(new IncomingHit(0f, blow, 0f, parryable: true));
                _rack.Right(index, at + Vector3.up * 1.3f - blow * 0.6f);
            }
            else if (result != DrillResult.None && result != DrillResult.Rehearsed)
            {
                _rack.Wrong(index);
            }

            Pose(player, pupil, who, at);
        }

        void Pose(PlayerController player, Pupil pupil, PracticeAttacker who, Vector3 at)
        {
            if (who == null)
            {
                return;
            }

            ParryDrill drill = pupil.Drill;
            bool coming = drill.Phase != DrillPhase.Cooldown;
            if (coming && pupil.Landed)
            {
                TurnSide(player, pupil);
            }

            pupil.Landed = !coming;
            if (coming || drill.SinceContact < _lessons.ParryLinger)
            {
                Vector3 toward = ParrySides.Toward(pupil.Side);
                float frame = coming ? Mathf.Lerp(0f, ContactFrame, drill.PhaseProgress) : ContactFrame + 6f;
                Vector3 place = at + toward * _lessons.ParryDistance;
                place.y = transform.position.y;
                who.Show(who.Clip(Take), frame, ContactFrame, place, -toward);
            }
            else
            {
                who.Hide();
            }

            ParryCue.Show(pupil.Glint, who.BladeTip, coming ? drill.TimeToContact : 0f);
        }

        /// <summary>The next blow comes from another side, but not from where one of the others stands.</summary>
        void TurnSide(PlayerController player, Pupil pupil)
        {
            _others.Clear();
            foreach (PlayerController other in _joinManager.Players)
            {
                if (other != player && PracticeNear.Is(other, transform.position, _config.MatReach + 2f))
                {
                    _others.Add(other.transform.position);
                }
            }

            pupil.Side = ParrySides.Next(pupil.Side, player.transform.position, _others, _lessons.ParryDistance);
        }
    }
}
