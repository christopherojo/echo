using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The counter of moves, played with both devices through two scenes one after the other.</summary>
    public class MoveLedgerPlayTests : HandsOnTests
    {
        public override void Setup()
        {
            base.Setup();
            Time.captureFramerate = 60;
        }

        public override void TearDown()
        {
            Time.captureFramerate = 0;
            MoveLedger.Clear();
            base.TearDown();
        }

        static int Times(int player, GuardMove move) => MoveLedger.Current.Times(player, move);

        /// <param name="fights">Otherwise it only stands there and takes what comes.</param>
        Enemy Spawn(Vector3 at, bool fights = false)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Prefabs/Lunger.prefab").GetComponent<Enemy>();
            Enemy foe = Object.Instantiate(prefab, at, Quaternion.LookRotation(Vector3.back));
            foe.Initialize(Party.Players, alert: fights);
            foe.enabled = fights;
            return foe;
        }

        /// <summary>A clear bit of floor with one foe, player 1 before it and player 2 well away.</summary>
        IEnumerator Meet(string scene, System.Action<Enemy> met)
        {
            foreach (InputDevice old in InputSystem.devices.Where(device => device is Keyboard || device is Gamepad).ToArray())
            {
                InputSystem.RemoveDevice(old);
            }

            yield return Load(scene);
            SendGuardsAway();
            yield return For(0.3f);
            met(Spawn(One.transform.position + Vector3.forward * 1.5f));
            yield return For(0.1f);
        }

        IEnumerator StrikeOnce(TestControls hands, PlayerController player, Enemy foe, Act act)
        {
            foe.Health.Restore();
            Put(player, foe.transform.position + Vector3.back * 1.5f);
            float before = foe.Health.Current;
            yield return Do(hands, act, () => player.IsAttacking, act.ToString());
            yield return Until(() => foe.Health.Current < before, 2f, "The blow lands");
            yield return Until(() => !player.IsAttacking, 2f, "The swing ends");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator CountsThroughTwoScenes_AndTheTitleScreenForgets()
        {
            MoveLedger.Clear();
            Enemy foe = null;
            yield return Meet(SceneNames.Training, one => foe = one);

            // A blow into the air is nothing. One that lands is one, however long the blade is in it.
            Put(One, foe.transform.position + Vector3.back * 6f);
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "A cut into the air");
            yield return Until(() => !One.IsAttacking, 2f, "It ends");
            Assert.That(MoveLedger.Current.Total(0), Is.Zero);
            yield return StrikeOnce(Keys, One, foe, Act.Light);
            Assert.That(Times(0, GuardMove.LightCombo), Is.EqualTo(1));
            yield return StrikeOnce(Keys, One, foe, Act.Heavy);
            Assert.That(Times(0, GuardMove.Heavy), Is.EqualTo(1));

            // Rolling about is nothing either; out of the way of a blow it counts.
            Object.Destroy(foe.gameObject);
            yield return For(0.1f);
            yield return Do(Keys, Act.Roll, () => One.IsRolling, "A roll with nobody near");
            yield return Until(() => !One.IsRolling, 2f, "It ends");
            Assert.That(Times(0, GuardMove.Roll), Is.Zero);
            foe = Spawn(One.transform.position + Vector3.forward * 2.2f, fights: true);
            yield return Until(() => foe.IsWindingUp, 8f, "It winds up");
            yield return Do(Keys, Act.Roll, () => One.IsRolling, "A roll out of its way");
            Assert.That(Times(0, GuardMove.Roll), Is.EqualTo(1));

            // A boss tells of its blow where its glint is shown, long before it glints.
            Object.Destroy(foe.gameObject);
            yield return Until(() => !One.IsRolling && !One.IsStunned, 2f, "It ends");
            yield return For(0.5f);
            StarFlash glint = StarFlash.Create(null, null, StarHue.Gold);
            ParryCue.Show(glint, One.transform.position + Vector3.forward * 9f, 1f, 0.3f);
            yield return Do(Keys, Act.Roll, () => One.IsRolling, "Too far away to matter");
            Assert.That(Times(0, GuardMove.Roll), Is.EqualTo(1));
            yield return Until(() => !One.IsRolling, 2f, "It ends");
            yield return For(0.5f);
            Keys.Held = Act.Roll;
            yield return Until(() =>
            {
                ParryCue.Show(glint, One.transform.position + Vector3.forward * 4f, 1f, 0.3f);
                return One.IsRolling;
            }, 1f, "A roll out of a boss's way");
            Keys.Held = Act.None;
            Assert.That(Times(0, GuardMove.Roll), Is.EqualTo(2));

            // The next stage: the count goes on, and it is another stage's.
            yield return Meet(SceneNames.Arena, one => foe = one);
            Assert.That(Times(0, GuardMove.LightCombo), Is.EqualTo(1), "The way so far is remembered.");
            yield return StrikeOnce(Keys, One, foe, Act.Light);
            Assert.That(Times(0, GuardMove.LightCombo), Is.EqualTo(2));
            Assert.That(MoveLedger.Current.Total(1), Is.Zero);
            yield return Join();
            yield return StrikeOnce(Pad, Two, foe, Act.Heavy);
            Assert.That(Times(1, GuardMove.Heavy), Is.EqualTo(1), "The other player has a list of their own.");
            Assert.That(Times(0, GuardMove.Heavy), Is.EqualTo(1));
            Object.Destroy(foe.gameObject);

            // An echo, when it plays.
            Echoes(One).Charges.Earn(100);
            yield return Do(Keys, Act.Echo, () => Echoes(One).Phase == EchoPhase.Recording, "An echo is wanted");
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "Something to repeat");
            Assert.That(Times(0, GuardMove.Echo), Is.Zero);
            yield return Until(() => Times(0, GuardMove.Echo) == 1, 5f, "It plays");

            // A blow caught on the blade.
            One.ReceiveHit(new IncomingHit(1f, Vector3.back, 0f, parryable: true));
            Assert.That(Times(0, GuardMove.Parry), Is.Zero);
            yield return Until(() => !One.IsStunned && One.IsGrounded, 2f, "On both feet");
            Keys.Held = Act.Parry;
            yield return Until(() => One.Parry.IsBusy, 1f, "Blade up");
            One.ReceiveHit(new IncomingHit(1f, Vector3.back, 0f, parryable: true));
            Keys.Held = Act.None;
            Assert.That(Times(0, GuardMove.Parry), Is.EqualTo(1));

            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu, LoadSceneMode.Single);
            yield return null;
            Assert.That(MoveLedger.Current.Total(0), Is.Zero, "The title screen starts afresh.");
        }
    }
}
