using System.Collections.Generic;
using Echo.Audio;
using Echo.Awakening;
using Echo.Level;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// The last lesson (N323). The journey begins at level 0; each thing learned gives memory, and before the first real fight a gate
    /// of mist waits until everybody has used their first upgrade (<see cref="FirstUpgradeState"/>). Over whoever hasn't, the button
    /// that opens the three; what is in their corner of the screen is <see cref="ProgressionHud"/>'s.
    /// </summary>
    public sealed class FirstUpgrade : MonoBehaviour, IStageWork
    {
        static readonly Lesson[] Courts = { Lesson.Combo, Lesson.Dodge, Lesson.Parry };

        [SerializeField] TutorialConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TutorialDirector _director;
        [SerializeField] ExpandedMechanicsTrials _trials;

        [Tooltip("The mist across the way into the orchard: shut while it is switched on.")]
        [SerializeField] GameObject _gate;

        /// <summary>How much room a sign takes beside another, where the players stand (m).</summary>
        const float SignWidth = 3.4f;

        readonly FirstUpgradeState _state = new FirstUpgradeState();
        readonly PlaceSign[] _signs = new PlaceSign[PlayerDeviceRoster.MaxPlayers];
        PlaceSign _gateSign;
        ProgressionHud _hud;

        public FirstUpgradeState State => _state;
        public GameObject Gate => _gate;

        /// <summary>The sign over this player's head.</summary>
        public PlaceSign SignOf(int player) => _signs[player];

        public int Done => _state.Done;

        public void SetDone(int done)
        {
            _state.SetDone(done);
            _gate.SetActive(!_state.IsOpen);
        }

        void Awake()
        {
            _gateSign = PlaceSign.Create(transform, "Gate Sign");
            for (int i = 0; i < _signs.Length; i++)
            {
                _signs[i] = PlaceSign.Create(transform, $"Upgrade Sign {i + 1}");
                _signs[i].PadOf = i;
            }
        }

        void Update()
        {
            if (Time.deltaTime <= 0f || _joinManager == null)
            {
                return;
            }

            SharedProgression progress = JourneyProgression.Current;
            Learn(progress);
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            bool near = false;
            int due = 0;
            foreach (PlayerController player in players)
            {
                near |= !player.IsDead && IsBefore(player);
                due += progress.IsFirstChoiceDue(player.PlayerIndex) ? 1 : 0;
            }

            if (_state.Sends(Time.deltaTime, near, progress.Level))
            {
                MemoryOrb.SpawnAmount(_gate.transform.position, progress.MemoryForNextLevel - progress.Memory, players, 6);
            }

            if (_state.Opens(players.Count, progress.Level, due))
            {
                if (near)
                {
                    SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.8f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _gate.transform.position);
                }

                _gate.SetActive(false);
            }

            ShowSigns(progress, players, near, due);
        }

        // ---- What gives memory --------------------------------------------------------------------------------------

        void Learn(SharedProgression progress)
        {
            int lesson = 0;
            foreach (Lesson court in Courts)
            {
                LessonSettings settings = _config.Settings(court);
                Learned(lesson++, _director.Progress.IsDone(court), new Vector3(settings.SeamX, 0f, settings.SeamZ), progress);
            }

            foreach (WayBarrier barrier in _trials.Barriers)
            {
                if (barrier.IsForEach)
                {
                    Learned(lesson++, barrier.IsBroken, barrier.transform.position, progress);
                }
            }

            Learned(lesson, _trials.Gate.IsOpen, _trials.Gate.transform.position, progress);
        }

        void Learned(int lesson, bool done, Vector3 at, SharedProgression progress)
        {
            if (done && _state.Learn(lesson, progress.Level))
            {
                MemoryOrb.SpawnAmount(at, _config.LessonMemory, _joinManager.Players, 3);
            }
        }

        // ---- Signs --------------------------------------------------------------------------------------------------

        bool IsBefore(PlayerController player)
        {
            Vector3 off = _gate.transform.position - player.transform.position;
            off.y = 0f;
            return off.magnitude <= _config.FirstUpgradeRange;
        }

        void ShowSigns(SharedProgression progress, IReadOnlyList<PlayerController> players, bool near, int due)
        {
            if (!_state.IsOpen && near && progress.Level > 0)
            {
                // No button here: each has theirs over their own head. With two one sees who has chosen.
                _gateSign.Show(SignAct.Upgrade, _gate.transform.position + Vector3.up * 3f, false, false, players.Count - due, players.Count > 1 ? players.Count : 0);
            }
            else if (_state.IsOpen && _gateSign.Shown.HasValue)
            {
                _gateSign.Done();
            }
            else
            {
                _gateSign.Hide();
            }

            if (_hud == null)
            {
                _hud = FindAnyObjectByType<ProgressionHud>();
            }

            for (int i = 0; i < _signs.Length; i++)
            {
                PlayerController player = i < players.Count ? players[i] : null;
                bool isDue = player != null && progress.IsFirstChoiceDue(player.PlayerIndex);
                if (player != null && !isDue && _signs[i].Shown.HasValue)
                {
                    _signs[i].Done();
                }
                else if (!isDue || player.IsDead || _hud == null || _hud.IsDrawerOpenFor(player.PlayerIndex) || IsTaught(player))
                {
                    _signs[i].Hide();
                }
                else
                {
                    bool pad = AwakeningDirector.UsesGamepad(player);
                    _signs[i].PadOf = player.PlayerIndex;
                    _signs[i].Show(SignAct.Upgrade, player.transform.position + Vector3.up * 2.2f + Aside(player, players), !pad, pad);
                }
            }
        }

        /// <summary>Two who stand close together: their signs hang beside each other, not one over the other.</summary>
        static Vector3 Aside(PlayerController player, IReadOnlyList<PlayerController> players)
        {
            Camera view = Camera.main;
            foreach (PlayerController other in players)
            {
                if (other == player || view == null)
                {
                    continue;
                }

                Vector3 right = view.transform.right;
                Vector3 off = player.transform.position - other.transform.position;
                float beside = Vector3.Dot(off, right);
                if (off.magnitude < SignWidth && Mathf.Abs(beside) < SignWidth)
                {
                    bool isRight = Mathf.Abs(beside) > 0.05f ? beside > 0f : player.PlayerIndex > other.PlayerIndex;
                    return right * ((SignWidth - Mathf.Abs(beside)) * (isRight ? 0.5f : -0.5f));
                }
            }

            return Vector3.zero;
        }

        /// <summary>Another lesson has its sign over their head: one thing after the other.</summary>
        bool IsTaught(PlayerController player) =>
            _director.SignOf(player).Shown.HasValue || _trials.DrinkSign(player.PlayerIndex).Shown.HasValue || _director.IsDrilling(player);
    }
}
