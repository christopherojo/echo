using Echo.Combat;
using Echo.Menus;
using Echo.Player;
using Echo.Story;
using Echo.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Session
{
    /// <summary>
    /// What one player feels in their pad: being hit, turning a blow aside, a heavy blow that lands, a press the sword couldn't take yet. Only in the pad they play
    /// with, only if the settings want it, and never while the game stands still.
    /// </summary>
    public sealed class Rumble : MonoBehaviour
    {
        readonly RumblePulse _pulse = new RumblePulse();
        PlayerController _player;
        Gamepad _shaking;
        int _hits;
        int _parries;
        int _dealt;
        int _soon;

        /// <summary>How strongly it shakes now, 0 to 1.</summary>
        public float Strength => _shaking != null ? Mathf.Max(_pulse.Low, _pulse.High) : 0f;

        public static Rumble Attach(PlayerController player)
        {
            Rumble rumble = player.gameObject.AddComponent<Rumble>();
            rumble._player = player;
            rumble._hits = player.HitsTaken;
            rumble._parries = player.ParriesLanded;
            rumble._dealt = Dealt(player);
            rumble._soon = player.TooSoon;
            return rumble;
        }

        static int Dealt(PlayerController player) => StageStats.Current != null ? StageStats.Current.For(player.PlayerIndex).DamageDone : 0;

        void LateUpdate()
        {
            int dealt = Dealt(_player);
            if (_player.HitsTaken > _hits)
            {
                _pulse.Play(0.75f, 0.45f, 0.28f);
            }

            if (_player.ParriesLanded > _parries)
            {
                _pulse.Play(0.25f, 0.9f, 0.16f);
            }

            if (dealt > _dealt && IsHeavy(_player.CurrentAttack))
            {
                _pulse.Play(0.55f, 0.25f, 0.2f);
            }

            if (_player.TooSoon > _soon)
            {
                _pulse.Play(0.08f, 0.45f, 0.08f);
            }

            _soon = _player.TooSoon;
            _hits = _player.HitsTaken;
            _parries = _player.ParriesLanded;
            _dealt = dealt;

            _pulse.Tick(Time.unscaledDeltaTime);
            var pad = LastInput.Latest(_player.InputSource?.Devices) as Gamepad;
            bool still = GamePause.IsPaused || StageTravel.IsTravelling || StoryInterlude.IsShown || !SettingsService.Current.Vibration;
            if (still)
            {
                _pulse.Stop();
            }

            Shake(_pulse.Low + _pulse.High > 0f ? pad : null);
        }

        static bool IsHeavy(AttackKind kind) => kind == AttackKind.Heavy || kind == AttackKind.AerialHeavy || kind == AttackKind.DashHeavy;

        void Shake(Gamepad pad)
        {
            if (_shaking != null && _shaking != pad && _shaking.added)
            {
                _shaking.SetMotorSpeeds(0f, 0f);
            }

            _shaking = pad;
            pad?.SetMotorSpeeds(_pulse.Low, _pulse.High);
        }

        void OnDisable()
        {
            _pulse.Stop();
            Shake(null);
        }
    }
}
