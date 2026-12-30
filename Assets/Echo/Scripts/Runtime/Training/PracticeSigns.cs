using Echo.Player;
using Echo.Session;
using Echo.Tutorial;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The drawn signs of the training ground. Whoever comes near a place sees how its move is done, with the buttons of whatever they
    /// hold; two at the same place see one sign with both. Of the large pictures at the top there is one at a time.
    /// </summary>
    public sealed class PracticeSigns : MonoBehaviour
    {
        /// <summary>It hangs so far over its place (m).</summary>
        const float Over = 0.4f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;

        PracticeSign[] _all;
        PlaceSign[] _places;
        PracticeSign[] _shown;
        MoveSign _move;
        AbilityGuide _guide;

        /// <summary>The large picture that is up now, or null.</summary>
        public PlayerAbility? MoveShown => _move.Shown;

        void Start()
        {
            _all = GetComponentsInChildren<PracticeSign>(true);
            _places = new PlaceSign[PlayerDeviceRoster.MaxPlayers];
            _shown = new PracticeSign[PlayerDeviceRoster.MaxPlayers];
            for (int i = 0; i < _places.Length; i++)
            {
                _places[i] = PlaceSign.Create(transform, $"Practice Sign {i + 1}");
            }

            _move = MoveSign.Create(transform);
            _guide = _joinManager.GetComponentInChildren<AbilityGuide>();
        }

        /// <summary>The place this player is nearest to, if it is within its reach.</summary>
        PracticeSign PlaceOf(PlayerController player)
        {
            PracticeSign nearest = null;
            float best = float.PositiveInfinity;
            foreach (PracticeSign sign in _all)
            {
                Vector3 offset = player.transform.position - sign.transform.position;
                offset.y = 0f;
                float far = offset.magnitude;
                if (far < best && PracticeNear.Is(player, sign.transform.position + Vector3.down, sign.Reach(_config.SignReach)))
                {
                    nearest = sign;
                    best = far;
                }
            }

            return nearest;
        }

        void Update()
        {
            bool quiet = AbilityGuideState.ShouldSuppress(GamePause.IsPaused, StageTravel.IsTravelling, false, false);
            bool guided = _guide != null && _guide.Shown.HasValue;
            for (int i = 0; i < _shown.Length; i++)
            {
                PlayerController player = !quiet && i < _joinManager.Players.Count ? _joinManager.Players[i] : null;
                bool reads = player != null && !player.IsDead && player.InputSource != null && player.InputSource.Scripted == null;
                _shown[i] = reads ? PlaceOf(player) : null;
            }

            PracticeSign move = null;
            for (int i = 0; i < _shown.Length; i++)
            {
                PracticeSign sign = _shown[i];
                bool first = sign != null && System.Array.IndexOf(_shown, sign) == i;
                if (first && !sign.IsMove)
                {
                    (bool keyboard, PadInHand pad, int padOf) = HandsAt(sign);
                    _places[i].PadOf = padOf;
                    _places[i].Show(sign.Act, sign.transform.position + Vector3.up * Over, keyboard, pad);
                }
                else
                {
                    _places[i].Hide();
                }

                move = first && sign.IsMove && move == null ? sign : move;
            }

            if (move != null && !guided)
            {
                (bool keyboard, PadInHand pad, int padOf) = HandsAt(move);
                _move.PadOf = padOf;
                _move.Show(move.Move, keyboard, pad);
            }
            else
            {
                _move.Hide();
            }
        }

        /// <summary>What those hold who read this sign.</summary>
        (bool Keyboard, PadInHand Pad, int PadOf) HandsAt(PracticeSign sign)
        {
            bool keyboard = false;
            PadInHand pad = default;
            int padOf = 0;
            for (int i = 0; i < _shown.Length; i++)
            {
                if (_shown[i] != sign)
                {
                    continue;
                }

                PlayerController player = _joinManager.Players[i];
                PadInHand held = HudCorner.InHand(player.InputSource);
                if (held && !pad)
                {
                    pad = held;
                    padOf = player.PlayerIndex;
                }

                keyboard |= !held;
            }

            return (keyboard, pad, padOf);
        }
    }
}
