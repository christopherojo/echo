using System.Collections;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Issue 15: Progressive ability onboarding prompts and first-execution dismissal in play.</summary>
    public class AbilityGuidePlayTests : InputTestFixture
    {
        Keyboard _keyboard;
        PlayerJoinManager _manager;

        public override void Setup()
        {
            base.Setup();
            AbilityGuideState.ResetSession();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Awakening_SilentOnDuelStreet_PromptsChargedHeavyInOrchard_AndDismissesOnHoldRelease()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            AbilityGuide guide = Object.FindAnyObjectByType<AbilityGuide>();
            Assert.That(guide, Is.Not.Null, "PlayerJoinManager should attach AbilityGuide.");

            // On Awakening Plaza / Duel Street, AbilityGuide stays silent so TutorialDirector owns the space.
            yield return new WaitForSeconds(0.2f);
            Assert.That(guide.Shown, Is.Empty);

            // Step into Orchard Crossing -> prompts Charged Heavy with keyboard binding.
            PlayerController player = _manager.Players[0];
            player.PlaceAt(new Vector3(13f, 0.05f, 154f));
            yield return new WaitForSeconds(0.25f);
            Assert.That(guide.Shown, Does.Contain("Charged Heavy"));
            Assert.That(guide.Shown, Does.Contain("K or right click"));

            // Hold K until Charge Level 1 is reached, then release -> marks ChargedHeavy learned and clears prompt.
            Press(_keyboard.kKey, queueEventOnly: true);
            float chargeEnd = Time.time + 1.5f;
            while (player.ChargeLevel < 1 && Time.time < chargeEnd)
            {
                yield return null;
            }

            bool charged = player.ChargeLevel >= 1;
            string diag = $"grounded={player.IsGrounded} atk={player.CurrentAttack} charging={player.IsCharging} lvl={player.ChargeLevel} held={player.InputSource.HeavyAttackHeld} pos={player.transform.position}";
            Release(_keyboard.kKey, queueEventOnly: true);
            yield return new WaitForSeconds(0.2f);

            Assert.That(charged, Is.True, "Should reach Charge Level 1 while holding K. " + diag);
            Assert.That(guide.State.IsLearned(PlayerAbility.ChargedHeavy), Is.True, "Holding and releasing heavy should teach Charged Heavy. " + diag);
            Assert.That(guide.Shown, Is.Empty, "Prompt should dismiss once the player executes the ability.");
        }
    }
}
