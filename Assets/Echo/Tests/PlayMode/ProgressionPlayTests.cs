using System.Collections;
using Echo.Arena;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Verifies D63 memory orbs flying to players, shared level bar, and independent non-blocking 1-of-3 picks.</summary>
    public class ProgressionPlayTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;

        public override void TearDown()
        {
            JourneyProgression.Clear();
            base.TearDown();
        }

        IEnumerator LoadArena()
        {
            JourneyProgression.Reset();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
        }

        [UnityTest]
        public IEnumerator BeatenEnemies_DropFlyingMemoryOrbs_ThatFillSharedBarAndLevelUp()
        {
            yield return LoadArena();
            var arena = Object.FindAnyObjectByType<WaveArena>();
            PlayerController p1 = _manager.Players[0];

            // Lower threshold slightly via fresh config so beating 2 lungers levels up fast in the test.
            var cfg = ScriptableObject.CreateInstance<ProgressionConfig>();
            cfg.BaseMemoryPerLevel = 20;
            JourneyProgression.Reset(cfg, seed: 7);

            Enemy lungerPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Prefabs/Lunger.prefab").GetComponent<Enemy>();
            for (int i = 0; i < 2; i++)
            {
                Enemy foe = Object.Instantiate(lungerPrefab, p1.transform.position + Vector3.forward * (3f + i), Quaternion.identity);
                foe.Initialize(_manager.Players);
                foe.ReceiveHit(new HitInfo(9999f, AttackKind.Heavy, -1, Vector3.forward, 0f));
            }

            // Orbs should spawn and fly in to fill the shared bar and reach Level 2!
            yield return null;
            Assert.That(Object.FindObjectsByType<MemoryOrb>(FindObjectsSortMode.None).Length, Is.GreaterThan(0), "Memory orbs spawned on kill.");

            float end = Time.realtimeSinceStartup + 4f;
            while (JourneyProgression.Current.Level < 2 && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.That(JourneyProgression.Current.Level, Is.GreaterThanOrEqualTo(2), "Flying orbs reached player and triggered level up.");
            var hud = Object.FindAnyObjectByType<ProgressionHud>();
            Assert.That(hud, Is.Not.Null);
            yield return null;
            Assert.That(hud.IsShowingOfferFor(0), Is.True, "Level-up 1-of-3 strip shown for P1.");

            Object.DestroyImmediate(cfg);
        }

        [UnityTest]
        public IEnumerator TwoPlayers_PickUpgradesIndependently_WithOwnController_WithoutBlockingOther()
        {
            yield return LoadArena();
            Press(_gamepad.startButton);
            yield return new WaitForSeconds(1f);
            Release(_gamepad.startButton);
            yield return null;
            Assume.That(_manager.Players.Count, Is.EqualTo(2));

            PlayerController p1 = _manager.Players[0];
            PlayerController p2 = _manager.Players[1];
            var hud = Object.FindAnyObjectByType<ProgressionHud>();
            Assume.That(hud, Is.Not.Null);

            // Trigger a shared level-up for both players: compact badges appear, drawers stay collapsed until toggled!
            JourneyProgression.Current.AddMemory(JourneyProgression.Current.MemoryForNextLevel);
            yield return null;
            Assert.That(hud.IsShowingOfferFor(0), Is.True);
            Assert.That(hud.IsShowingOfferFor(1), Is.True);
            Assert.That(hud.IsDrawerOpenFor(0), Is.False, "Drawer starts collapsed so combat stays uncluttered.");
            Assert.That(hud.IsDrawerOpenFor(1), Is.False);

            // P1 toggles their side drawer open with Tab and picks via keyboard '1' without opening or blocking P2.
            Press(_keyboard.tabKey);
            yield return null;
            Release(_keyboard.tabKey);
            yield return null;
            Assert.That(hud.IsDrawerOpenFor(0), Is.True, "P1 opened their side drawer with Tab.");
            Assert.That(hud.IsDrawerOpenFor(1), Is.False, "P2's side remains untouched.");

            Press(_keyboard.digit1Key);
            yield return null;
            Release(_keyboard.digit1Key);
            yield return null;

            Assert.That(JourneyProgression.Current.UpgradesFor(0).TotalPicked, Is.EqualTo(1), "P1 picked via keyboard 1.");
            Assert.That(hud.IsShowingOfferFor(0), Is.False, "P1 badge & drawer closed after picking.");
            Assert.That(hud.IsShowingOfferFor(1), Is.True, "P2 badge stays available until P2 decides.");

            // P2 can walk freely even while opening their own drawer!
            Press(_gamepad.dpad.down);
            yield return null;
            Release(_gamepad.dpad.down);
            yield return null;
            Assert.That(hud.IsDrawerOpenFor(1), Is.True, "P2 opened their side drawer with D-pad Down.");

            Vector3 p2Start = p2.transform.position;
            Set(_gamepad.leftStick, Vector2.up);
            yield return new WaitForSeconds(0.25f);
            Set(_gamepad.leftStick, Vector2.zero);
            Assert.That(Vector3.Distance(p2.transform.position, p2Start), Is.GreaterThan(0.3f), "Upgrade drawer never pauses or blocks movement.");

            // P2 picks via gamepad D-pad Up (option 1).
            Press(_gamepad.dpad.up);
            yield return null;
            Release(_gamepad.dpad.up);
            yield return null;

            Assert.That(JourneyProgression.Current.UpgradesFor(1).TotalPicked, Is.EqualTo(1), "P2 picked independently via D-pad.");
            Assert.That(hud.IsShowingOfferFor(1), Is.False);
        }

        /// <summary>N302.</summary>
        [UnityTest]
        public IEnumerator TheSameButton_PutsTheThreeAway_WithChoicesLeft_AndTheyStay()
        {
            yield return LoadArena();
            for (int i = 0; i < 3; i++)
            {
                JourneyProgression.Current.AddMemory(JourneyProgression.Current.MemoryForNextLevel);
            }

            yield return null;
            var hud = Object.FindAnyObjectByType<ProgressionHud>();
            yield return Tab();
            Assert.That(hud.IsDrawerOpenFor(0), Is.True);
            Press(_keyboard.digit1Key);
            yield return null;
            Release(_keyboard.digit1Key);
            yield return null;
            Assert.That(hud.IsDrawerOpenFor(0), Is.True, "Two are left.");
            yield return Tab();
            Assert.That(hud.IsDrawerOpenFor(0), Is.False, "Put away.");
            Assert.That(hud.IsShowingOfferFor(0), Is.True, "The sign that something waits stays.");
            Assert.That(JourneyProgression.Current.PendingCountFor(0), Is.EqualTo(2));
            yield return Tab();
            Assert.That(hud.IsDrawerOpenFor(0), Is.True);

            // The page in the pause menu goes away with it as well.
            var pause = Object.FindAnyObjectByType<Echo.Menus.PauseMenu>();
            pause.Open();
            ((UnityEngine.UI.Button)pause.Stack.Current.Find(Echo.Menus.UpgradesPanel.Name)).onClick.Invoke();
            yield return null;
            yield return Tab();
            Assert.That(pause.Stack.Current.Name, Is.EqualTo("Paused"));
            Assert.That(JourneyProgression.Current.PendingCountFor(0), Is.EqualTo(2));
            pause.Close();

            IEnumerator Tab()
            {
                Press(_keyboard.tabKey);
                yield return null;
                Release(_keyboard.tabKey);
                yield return null;
            }
        }
    }
}
