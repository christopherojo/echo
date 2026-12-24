using System.Collections;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.Training;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Issue 7: Verifies real per-player combat/survival counting and end-of-stage side-by-side summary display.</summary>
    public class StageStatsPlayTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;

        public override void Setup()
        {
            base.Setup();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        public override void TearDown()
        {
            StageTravel.Abandon();
            PartyHandoff.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator TwoPlayers_TrackDamageDoneTakenKillsAndDownsSeparately()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Training, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();

            Press(_gamepad.startButton);
            yield return new WaitForSecondsRealtime(1f);
            Release(_gamepad.startButton);
            yield return null;
            Assume.That(_manager.Players.Count, Is.EqualTo(2));

            PlayerController p1 = _manager.Players[0];
            PlayerController p2 = _manager.Players[1];
            TrainingSpawner spawner = Object.FindAnyObjectByType<TrainingSpawner>();

            Enemy target1 = spawner.Spawn(TrainingEnemy.Lunger, p1.transform.position + p1.transform.forward * 1.4f);
            yield return null;

            // Player 1 strikes with a real sword swing via PlayerCombat; Player 2 finishes the foe and takes a fatal hit.
            Press(_keyboard.jKey, queueEventOnly: true);
            yield return null;
            Release(_keyboard.jKey, queueEventOnly: true);
            yield return new WaitForSeconds(0.4f);

            int p1Damage = _manager.Stats.For(0).DamageDone;
            Assert.That(p1Damage, Is.GreaterThan(0), "Player 1 sword hit should credit DamageDone.");

            // Player 2 finishes target1 and gets downed.
            target1.ReceiveHit(new HitInfo(500f, AttackKind.Heavy, -1, Vector3.forward, 0f, attackerIndex: 1));
            p1.ReceiveHit(new IncomingHit(15f, Vector3.back, 0f));
            p2.ReceiveHit(new IncomingHit(500f, Vector3.back, 0f));
            yield return null;

            StageStatsSnapshot snap = _manager.Stats.Snapshot(_manager.PartyConfig);
            Assert.That(snap.TwoPlayers, Is.True);
            Assert.That(snap.Players[0].DamageDone, Is.EqualTo(p1Damage));
            Assert.That(snap.Players[0].DamageTaken, Is.EqualTo(15));
            Assert.That(snap.Players[0].TimesDown, Is.EqualTo(0));
            Assert.That(snap.Players[1].EnemiesBeaten, Is.EqualTo(1));
            Assert.That(snap.Players[1].DamageDone, Is.GreaterThan(0));
            Assert.That(snap.Players[1].DamageTaken, Is.EqualTo(100));
            Assert.That(snap.Players[1].TimesDown, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TheWayOut_ComparesTheStage_AndNothingHappensToThemMeanwhile()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(SceneNames.SaltPans, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            StageExit exit = Object.FindAnyObjectByType<StageExit>();
            Assert.That(exit, Is.Not.Null);

            PlayerController p1 = _manager.Players[0];
            p1.ReceiveHit(new IncomingHit(15f, Vector3.back, 0f));
            p1.PlaceAt(exit.transform.position + Vector3.up * 6f);
            StageSummaryPanel panel = null;
            for (float end = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < end && (panel == null || !panel.Settled);)
            {
                panel = Object.FindAnyObjectByType<StageSummaryPanel>();
                yield return null;
            }

            Assert.That(panel, Is.Not.Null, "What they did is shown on the way.");
            Assert.That(panel.Sides, Is.EqualTo(1));
            Assert.That(panel.Counted(1, 0), Is.EqualTo(15), "Damage taken.");
            Assert.That(GamePause.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(0f), "The stage behind stands still.");
            yield return OnTheWay.GoOn(() => !StageTravel.IsTravelling, 40f, "On", _keyboard);
        }
    }
}
