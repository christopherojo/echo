using System.Collections.Generic;
using Echo.Awakening;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Tutorial
{
    /// <summary>
    /// Thin scene-level onboarding controller (Issue 15). Observes players executing advanced sword moves and Planted
    /// Echo, shows concise device-aware prompts on its own top-center Caption when each ability first becomes useful,
    /// and celebrates the first execution with floating text. Never alters TutorialDirector, TideLock, or boss captions.
    /// </summary>
    public sealed class AbilityGuide : MonoBehaviour
    {
        static readonly Color LearnedColor = new Color(1f, 0.92f, 0.55f);

        PlayerJoinManager _joinManager;
        AbilityGuideState _state;
        Caption _caption;
        string _sceneName;

        public AbilityGuideState State => _state;
        public string Shown => _caption != null ? _caption.Shown : "";

        public static AbilityGuide Attach(PlayerJoinManager joinManager)
        {
            var host = new GameObject("Ability Guide Host");
            host.transform.SetParent(joinManager.transform, false);
            var guide = host.AddComponent<AbilityGuide>();
            guide._joinManager = joinManager;
            guide._state = new AbilityGuideState(shareSession: true);
            guide._sceneName = SceneManager.GetActiveScene().name;
            guide.BuildCanvas();
            return guide;
        }

        void BuildCanvas()
        {
            var canvasGo = new GameObject("Ability Guide Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            _caption = Caption.CreateRuntime(canvasGo.transform, "Ability Guide", new Vector2(0.5f, 1f), new Vector2(0f, -96f), fontSize: 24);
        }

        void LateUpdate()
        {
            if (_joinManager == null || _caption == null || GamePause.IsPaused || StageTravel.IsTravelling)
            {
                if (_caption != null && _caption.Shown.Length > 0)
                {
                    _caption.Show("");
                }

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
            bool anyGamepad = false;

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

                bool pad = AwakeningDirector.UsesGamepad(player);
                anyGamepad |= pad;
                anyKeyboard |= !pad;

                ObservePlayer(player, ref hasEchoCharge);
            }

            PlayerAbility? active = _state.Tick(Time.deltaTime, _sceneName, leadZ, hasEchoCharge);
            string text = active.HasValue ? AbilityGuideState.FormatPrompt(active.Value, anyKeyboard, anyGamepad) : "";
            if (_caption.Shown != text)
            {
                _caption.Show(text);
            }
        }

        void ObservePlayer(PlayerController player, ref bool hasEchoCharge)
        {
            if (player.CurrentAttack == AttackKind.Heavy && !player.IsCharging && player.ChargeLevel >= 1)
            {
                ReportLearned(PlayerAbility.ChargedHeavy, player);
            }

            switch (player.CurrentAttack)
            {
                case AttackKind.Dash:
                    ReportLearned(PlayerAbility.DashSlash, player);
                    break;
                case AttackKind.DashHeavy:
                    ReportLearned(PlayerAbility.RollingLunge, player);
                    break;
                case AttackKind.Aerial:
                    ReportLearned(PlayerAbility.AerialSlash, player);
                    break;
                case AttackKind.AerialHeavy when !player.IsPlunging && player.IsGrounded:
                    ReportLearned(PlayerAbility.PlungingSmash, player);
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
                    ReportLearned(PlayerAbility.PlantedEcho, player);
                }
            }
        }

        void ReportLearned(PlayerAbility ability, PlayerController player)
        {
            bool wasPrompted = _state.Active == ability;
            if (_state.MarkLearned(ability) && wasPrompted)
            {
                FloatingText.Spawn(player.transform.position + Vector3.up * 2.6f, AbilityGuideState.DisplayName(ability), LearnedColor);
            }
        }
    }
}
