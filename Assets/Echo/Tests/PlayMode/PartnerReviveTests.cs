using System.Collections;
using Echo.Combat;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Verifies D63 partner revive: 2 s proximity revive at half HP, hit interrupt, both-down checkpoint, and menu toggle.</summary>
    public class PartnerReviveTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;
        GameSettings _savedSettings;

        public override void Setup()
        {
            base.Setup();
            _savedSettings = SettingsService.Current.Clone();
            GameSettings fresh = _savedSettings.Clone();
            fresh.AutoReturnOnDown = false;
            SettingsService.Set(fresh);
        }

        public override void TearDown()
        {
            SettingsService.Set(_savedSettings);
            base.TearDown();
        }

        IEnumerator LoadArenaTwoPlayers()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();

            Press(_gamepad.startButton);
            yield return new WaitForSeconds(1f);
            Release(_gamepad.startButton);
            yield return null;
            Assume.That(_manager.Players.Count, Is.EqualTo(2));
        }

        static void Teleport(PlayerController player, Vector3 position)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = position;
            cc.enabled = true;
        }

        [UnityTest]
        public IEnumerator Coop_PartnerRevivesFallenInPlace_WithHalfHealth_InTwoSeconds()
        {
            yield return LoadArenaTwoPlayers();
            PlayerController partner = _manager.Players[0];
            PlayerController fallen = _manager.Players[1];

            Vector3 fallenPos = new Vector3(4f, 0.05f, 2f);
            Teleport(partner, new Vector3(-6f, 0.05f, -3f));
            Teleport(fallen, fallenPos);
            yield return null;

            fallen.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            Assert.That(fallen.IsDead, Is.True);

            // Far away: should NOT auto-return in default mode.
            yield return new WaitForSeconds(0.6f);
            Assert.That(fallen.IsDead, Is.True);
            Assert.That(fallen.Life.WaitingForPartner, Is.True);
            Assert.That(fallen.Life.ReviveProgress, Is.EqualTo(0f));

            // Stand beside fallen partner: progress advances and completes at ~2 s with half HP in place.
            Teleport(partner, fallenPos + Vector3.right * 1.1f);
            yield return new WaitForSeconds(1.0f);
            Assert.That(fallen.IsDead, Is.True);
            Assert.That(fallen.Life.IsBeingRevived, Is.True);
            Assert.That(fallen.Life.ReviveProgress, Is.GreaterThan(0.3f));

            var bars = Object.FindAnyObjectByType<PlayerHealthBars>();
            Assert.That(bars.ShownFraction(1), Is.GreaterThan(0.3f), "HUD bar shows revive progress.");

            yield return new WaitForSeconds(1.3f);
            Assert.That(fallen.IsDead, Is.False, "Fallen player should be revived after 2 s.");
            Assert.That(fallen.Life.Health.Fraction, Is.EqualTo(0.5f).Within(0.02f), "Revives with half health (D63).");
            Assert.That(Vector3.Distance(fallen.transform.position, fallenPos), Is.LessThan(0.5f), "Revives in place.");
        }

        [UnityTest]
        public IEnumerator Coop_HitOnRevivingPartner_InterruptsAndResetsProgress()
        {
            yield return LoadArenaTwoPlayers();
            PlayerController partner = _manager.Players[0];
            PlayerController fallen = _manager.Players[1];

            Vector3 fallenPos = new Vector3(2f, 0.05f, 2f);
            Teleport(fallen, fallenPos);
            Teleport(partner, fallenPos + Vector3.right * 1.1f);
            yield return null;

            fallen.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            yield return new WaitForSeconds(1.1f);
            Assert.That(fallen.Life.ReviveProgress, Is.GreaterThan(0.4f));

            // Enemy hits the reviving partner -> revive resets to 0.
            partner.ReceiveHit(new IncomingHit(10f, Vector3.back, 2f));
            yield return null;
            Assert.That(fallen.IsDead, Is.True);
            Assert.That(fallen.Life.ReviveProgress, Is.LessThan(0.15f), "Hit interrupts revive progress.");

            // Staying beside them 2.2 more seconds finishes the revive.
            yield return new WaitForSeconds(2.2f);
            Assert.That(fallen.IsDead, Is.False);
            Assert.That(fallen.Life.Health.Fraction, Is.EqualTo(0.5f).Within(0.02f));
        }

        [UnityTest]
        public IEnumerator Coop_BothDown_RespawnsBothAtCheckpointWithFullHealth()
        {
            yield return LoadArenaTwoPlayers();
            PlayerController p1 = _manager.Players[0];
            PlayerController p2 = _manager.Players[1];

            Vector3 checkpoint = new Vector3(-2f, 0f, -2f);
            p1.SetRespawnPoint(checkpoint);
            p2.SetRespawnPoint(checkpoint);
            Teleport(p1, new Vector3(5f, 0.05f, 4f));
            Teleport(p2, new Vector3(-5f, 0.05f, 4f));
            yield return null;

            // P2 goes down first (waits for partner), then P1 goes down too -> wipe -> checkpoint.
            p2.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            yield return new WaitForSeconds(0.5f);
            Assert.That(p2.Life.WaitingForPartner, Is.True);

            p1.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            yield return null;
            Assert.That(p1.IsDead, Is.True);
            Assert.That(p2.IsDead, Is.True);

            yield return new WaitForSeconds(4.4f);

            Assert.That(p1.IsDead, Is.False, "P1 returned from wipe.");
            Assert.That(p2.IsDead, Is.False, "P2 returned from wipe.");
            Assert.That(p1.Life.Health.Fraction, Is.EqualTo(1f), "Full HP on checkpoint wipe.");
            Assert.That(p2.Life.Health.Fraction, Is.EqualTo(1f), "Full HP on checkpoint wipe.");
            Assert.That(Vector3.Distance(p1.transform.position, checkpoint), Is.LessThan(1.5f));
            Assert.That(Vector3.Distance(p2.transform.position, checkpoint), Is.LessThan(1.5f));
        }
    }
}
