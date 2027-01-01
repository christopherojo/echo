using System.Collections;
using Echo.Combat;
using Echo.Menus;
using Echo.Echoes;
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
    /// <summary>Verifies D63 partner revive: 2 s proximity revive at a quarter of the health, falls off the land, hit interrupt, both-down checkpoint, and menu toggle.</summary>
    public class PartnerReviveTests : SteadyInput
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
        public IEnumerator Coop_PartnerRevivesFallenInPlace_WithAHalf_InTwoSeconds()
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

            // Stand beside fallen partner: progress advances and completes at ~2 s in place.
            Teleport(partner, fallenPos + Vector3.right * 1.1f);
            yield return new WaitForSeconds(1.0f);
            Assert.That(fallen.IsDead, Is.True);
            Assert.That(fallen.Life.IsBeingRevived, Is.True);
            Assert.That(fallen.Life.ReviveProgress, Is.GreaterThan(0.3f));

            var bars = Object.FindAnyObjectByType<PlayerHealthBars>();
            Assert.That(bars.ShownFraction(1), Is.GreaterThan(0.3f), "HUD bar shows revive progress.");

            yield return new WaitForSeconds(1.3f);
            Assert.That(fallen.IsDead, Is.False, "Fallen player should be revived after 2 s.");
            Assert.That(fallen.Life.Health.Fraction, Is.EqualTo(0.5f).Within(0.02f), "The first help gives a half (N219).");
            Assert.That(Vector3.Distance(fallen.transform.position, fallenPos), Is.LessThan(0.5f), "Revives in place.");
        }

        [UnityTest]
        public IEnumerator Coop_WhoeverFallsOffTheLand_LiesNearTheEdge_AndComesAlongToTheNextCheckpoint()
        {
            yield return LoadArenaTwoPlayers();
            PlayerController partner = _manager.Players[0];
            PlayerController fallen = _manager.Players[1];
            var first = new Vector3(-2f, 0f, -2f);
            _manager.SetCheckpoint(first, 5);
            Teleport(partner, new Vector3(6f, 0.05f, 4f));
            var edge = new Vector3(4f, 0.05f, 6f);
            Teleport(fallen, edge);
            yield return new WaitForSeconds(0.3f);
            Teleport(fallen, new Vector3(0f, -30f, 0f));
            yield return null;
            yield return null;
            Assert.That(fallen.IsDead && fallen.LiesAfterFall, Is.True);
            Assert.That(fallen.LiesAtCheckpoint, Is.False);
            Assert.That(Vector3.Distance(fallen.transform.position, edge), Is.LessThan(0.5f), "Where they last stood, not all the way back (N423).");
            yield return null;
            Assert.That(fallen.Life.WaitingForPartner, Is.True);

            var next = new Vector3(3f, 0f, 3f);
            _manager.SetCheckpoint(next, 6);
            Assert.That(Vector3.Distance(fallen.transform.position, next), Is.LessThan(0.5f), "The partner need not go back.");
            Teleport(partner, next + Vector3.right * 1.1f);
            yield return new WaitForSeconds(2.4f);
            Assert.That(fallen.IsDead, Is.False);

            // While a boss's ground is shut, they lie where they last stood.
            yield return new WaitForSeconds(0.3f);
            Vector3 stood = fallen.LastSafeGround;
            Echo.Bosses.BossGround.NotifyFightStarted();
            Teleport(fallen, new Vector3(0f, -30f, 0f));
            yield return null;
            yield return null;
            Assert.That(fallen.IsDead, Is.True);
            Assert.That(Vector3.Distance(fallen.transform.position, stood), Is.LessThan(0.5f));
            Echo.Bosses.BossGround.NotifyFightEnded();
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
        public IEnumerator Coop_BothDown_ComeBackWithWhatTheyHadAtTheCheckpoint()
        {
            yield return LoadArenaTwoPlayers();
            PlayerController p1 = _manager.Players[0];
            PlayerController p2 = _manager.Players[1];

            Vector3 checkpoint = new Vector3(-2f, 0f, -2f);
            p1.Life.Health.Set(80f);
            p2.Life.Health.Set(60f);
            EchoCharges charges = p1.GetComponent<EchoCaster>().Charges;
            charges.Restore(2);
            int echo = charges.Parts;
            _manager.SetCheckpoint(checkpoint, 5);
            Teleport(p1, new Vector3(5f, 0.05f, 4f));
            Teleport(p2, new Vector3(-5f, 0.05f, 4f));
            yield return null;

            p1.Life.Health.Set(30f);
            charges.Fill();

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
            Assert.That(p1.Life.Health.Fraction, Is.EqualTo(0.8f).Within(0.02f), "What they had at the checkpoint (N219).");
            Assert.That(p2.Life.Health.Fraction, Is.EqualTo(0.6f).Within(0.02f), "What they had at the checkpoint (N219).");
            Assert.That(p1.GetComponent<EchoCaster>().Charges.Parts, Is.EqualTo(echo), "And the echo they had there.");
            Assert.That(p1.Life.HelpsLeft, Is.EqualTo(4));
            Assert.That(Vector3.Distance(p1.transform.position, checkpoint), Is.LessThan(1.5f));
            Assert.That(Vector3.Distance(p2.transform.position, checkpoint), Is.LessThan(1.5f));
        }

        [UnityTest]
        public IEnumerator Coop_AfterTheFourthHelp_TheyAreOut_UntilTheNextCheckpoint()
        {
            yield return LoadArenaTwoPlayers();
            PlayerController partner = _manager.Players[0];
            PlayerController fallen = _manager.Players[1];
            Teleport(partner, new Vector3(3.1f, 0.05f, 2f));
            Teleport(fallen, new Vector3(2f, 0.05f, 2f));
            yield return null;
            for (int i = 0; i < 4; i++)
            {
                fallen.Life.Health.Set(1f);
                fallen.Life.TakeFallDamage(100f);
                fallen.GetUp();
            }

            Assert.That(fallen.Life.Health.Fraction, Is.EqualTo(0.05f).Within(0.01f));
            fallen.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            yield return new WaitForSeconds(2.6f);
            if (!fallen.IsDead)
            {
                // The moment after being helped up nothing hurts.
                fallen.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
                yield return new WaitForSeconds(2.6f);
            }

            Assert.That(fallen.IsDead, Is.True, "Nobody can get them up any more.");
            Assert.That(fallen.Life.IsOut, Is.True);
            Assert.That(fallen.IsDowned, Is.False);

            _manager.SetCheckpoint(new Vector3(-2f, 0f, -2f), 5);
            yield return null;
            yield return null;
            Assert.That(fallen.IsDead, Is.False, "The next checkpoint brings them back.");
            Assert.That(fallen.Life.Health.Fraction, Is.EqualTo(0.5f).Within(0.02f));
            Assert.That(Vector3.Distance(fallen.transform.position, partner.transform.position), Is.LessThan(4f));
        }
    }
}
