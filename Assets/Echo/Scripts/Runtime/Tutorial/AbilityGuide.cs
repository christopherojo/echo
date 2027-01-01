using System.Collections.Generic;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Tutorial
{
    /// <summary>
    /// Thin scene-level onboarding controller (Issue 15). Observes players executing advanced sword moves and Planted
    /// Echo, shows each move once as a picture with the buttons for it (<see cref="MoveSign"/>) when it first becomes
    /// useful, and lets the picture light up when it is done. Never alters TutorialDirector, TideLock, or boss captions.
    /// </summary>
    public sealed class AbilityGuide : MonoBehaviour
    {
        PlayerJoinManager _joinManager;
        AbilityGuideState _state;
        MoveSign _sign;
        StageExit _exit;
        string _sceneName;
        bool _bossFight;

        public AbilityGuideState State => _state;

        /// <summary>The move whose picture is up, if any.</summary>
        public PlayerAbility? Shown => _sign != null ? _sign.Shown : null;

        public static AbilityGuide Attach(PlayerJoinManager joinManager)
        {
            var host = new GameObject("Ability Guide Host");
            host.transform.SetParent(joinManager.transform, false);
            var guide = host.AddComponent<AbilityGuide>();
            guide._joinManager = joinManager;
            guide._state = new AbilityGuideState(shareSession: true);
            guide._sceneName = SceneManager.GetActiveScene().name;
            guide._sign = MoveSign.Create(host.transform);
            guide._exit = FindAnyObjectByType<StageExit>();
            return guide;
        }

        void OnEnable()
        {
            BossGround.FightStarted += FightStarted;
            BossGround.FightEnded += FightEnded;
        }

        void OnDisable()
        {
            BossGround.FightStarted -= FightStarted;
            BossGround.FightEnded -= FightEnded;
        }

        void FightStarted() => _bossFight = true;
        void FightEnded() => _bossFight = false;

        void LateUpdate()
        {
            // One sign at a time: what the way out asks for goes first.
            bool asked = _exit != null && _exit.Sign != null;
            BossVictoryOverlay victory = BossVictoryOverlay.Current;
            if (_joinManager == null || _sign == null || asked
                || AbilityGuideState.ShouldSuppress(GamePause.IsPaused, StageTravel.IsTravelling, _bossFight, victory != null && victory.IsPlaying))
            {
                _sign?.Hide();
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            if (players.Count == 0)
            {
                return;
            }

            float leadZ = float.NegativeInfinity;
            bool hasEchoCharge = false;
            bool anyKeyboard = false;
            PadInHand anyGamepad = default;

            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null)
                {
                    continue;
                }

                if (player.transform.position.z > leadZ)
                {
                    leadZ = player.transform.position.z;
                }

                PadInHand pad = HudCorner.InHand(player.InputSource);
                if (pad && !anyGamepad)
                {
                    anyGamepad = pad;
                    if (_sign != null)
                    {
                        _sign.PadOf = player.PlayerIndex;
                    }
                }

                anyKeyboard |= !pad;

                ObservePlayer(player, ref hasEchoCharge);
            }

            PlayerAbility? active = _state.Tick(Time.deltaTime, _sceneName, leadZ, hasEchoCharge);
            if (active.HasValue)
            {
                _sign.Show(active.Value, anyKeyboard, anyGamepad);
            }
            else
            {
                _sign.Hide();
            }
        }

        void ObservePlayer(PlayerController player, ref bool hasEchoCharge)
        {
            if (player.CurrentAttack == AttackKind.Heavy && !player.IsCharging && player.ChargeLevel >= 1)
            {
                ReportLearned(PlayerAbility.ChargedHeavy);
            }

            switch (player.CurrentAttack)
            {
                case AttackKind.Dash:
                    ReportLearned(PlayerAbility.DashSlash);
                    break;
                case AttackKind.DashHeavy:
                    ReportLearned(PlayerAbility.RollingLunge);
                    break;
                case AttackKind.Aerial:
                    ReportLearned(PlayerAbility.AerialSlash);
                    break;
                case AttackKind.AerialHeavy when !player.IsPlunging && player.IsGrounded:
                    ReportLearned(PlayerAbility.PlungingSmash);
                    break;
            }

            if (player.TryGetComponent(out EchoCaster caster))
            {
                if (caster.Charges != null && caster.Charges.Ready > 0)
                {
                    hasEchoCharge = true;
                }

                if (caster.Phase == EchoPhase.Recording)
                {
                    ReportLearned(PlayerAbility.PlantedEcho);
                }

                switch (caster.LastHelp)
                {
                    case EchoHelpKind.Push:
                        ReportLearned(PlayerAbility.EchoPush);
                        break;
                    case EchoHelpKind.Dodge:
                        ReportLearned(PlayerAbility.EchoDodge);
                        break;
                    case EchoHelpKind.Strike:
                        ReportLearned(PlayerAbility.EchoStrike);
                        break;
                    case EchoHelpKind.Guard:
                        ReportLearned(PlayerAbility.EchoGuard);
                        break;
                }
            }
        }

        void ReportLearned(PlayerAbility ability)
        {
            bool wasPrompted = _state.Active == ability;
            if (_state.MarkLearned(ability) && wasPrompted)
            {
                _sign.Done();
            }
        }
    }
}
