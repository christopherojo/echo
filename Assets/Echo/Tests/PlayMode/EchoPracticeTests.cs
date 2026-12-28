using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Player;
using Echo.Training;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The planted echo as it is used in the training ground, on a keyboard and on a pad: it strikes what the player struck
    /// after they have moved on, pays on both devices, belongs to one player, and gets behind a shield.
    /// </summary>
    public class EchoPracticeTests : HandsOnTests
    {
        TrainingDummy _west;
        TrainingDummy _middle;
        ShieldedDummy _shielded;

        IEnumerator LoadTraining()
        {
            yield return Load("Training");
            TrainingDummy Named(string name) => Object.FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None).Single(d => d.name == name);
            _west = Named("Training Dummy A");
            _middle = Named("Training Dummy B");
            _shielded = Object.FindAnyObjectByType<ShieldedDummy>();
            yield return For(0.3f);
        }

        /// <summary>North of a dummy, in reach of a cut south.</summary>
        static Vector3 Before(Component target) => target.transform.position + Vector3.forward * 1.5f;

        IEnumerator Cut(TestControls hands, PlayerController player, Vector2 toward)
        {
            hands.Stick = toward;
            yield return Do(hands, Act.Light, () => player.IsAttacking, "A cut starts");
            hands.Stick = Vector2.zero;
        }

        IEnumerator Combo(TestControls hands, PlayerController player, Vector2 toward)
        {
            ComboState combo = player.GetComponent<PlayerCombat>().Combo;
            for (int step = 0; step < 3; step++)
            {
                int swing = step;
                hands.Stick = toward;
                yield return Do(hands, Act.Light, () => combo.IsAttacking && combo.StepIndex == swing, $"Swing {swing + 1}");
                yield return Until(() => combo.Elapsed > 0.39f, 1f, "The next may start");
            }

            hands.Stick = Vector2.zero;
            yield return Until(() => !player.IsAttacking, 2f, "The finisher ends");
        }

        [UnityTest]
        public IEnumerator TheEchoStrikesTheFirstTarget_WhileThePlayerStrikesAnother([Values(false, true)] bool pad)
        {
            yield return LoadTraining();
            TestControls hands = pad ? Pad : Keys;
            Put(One, Before(_west));
            GiveEcho(One);
            yield return For(0.2f);
            yield return Do(hands, Act.Echo, () => Echoes(One).Phase == EchoPhase.Recording, "Ready to record");
            yield return Cut(hands, One, Vector2.down);
            float pressed = Time.time;
            yield return Until(() => _west.HitCount == 1, 0.6f, "Hits the first");
            float hit = Time.time;
            yield return Until(() => !One.IsAttacking, 1f, "The cut ends");
            yield return WalkTo(hands, One, Before(_middle));
            float arrived = Time.time;

            yield return Until(() => _west.HitCount == 2, 4f, "The echo hits it again");
            float echoed = Time.time;
            Assert.That(Vector3.Distance(One.transform.position, _west.transform.position), Is.GreaterThan(3f), "The player is elsewhere.");
            yield return Cut(hands, One, Vector2.down);
            yield return Until(() => _middle.HitCount == 1, 0.6f, "The player hits the other");
            Debug.Log($"[Echo] {(pad ? "Pad" : "Keyboard")}: hit {hit - pressed:0.00} s after the press, at the next target {arrived - pressed:0.00} s, echo hit {echoed - hit:0.00} s after the first.");
            Assert.That(echoed - hit, Is.LessThan(1.9f), "The recording doesn't run on once there is only walking (N222).");
            yield return For(1.5f);
            Assert.That(_west.HitCount, Is.EqualTo(2), "One strike, one echo.");
        }

        [UnityTest]
        public IEnumerator AFinisherPaysAThird_AParryAWholeCharge_AndTheEchoNothing([Values(false, true)] bool pad)
        {
            yield return LoadTraining();
            TestControls hands = pad ? Pad : Keys;
            EchoCharges charges = Echoes(One).Charges;
            Put(One, Before(_west));
            GiveEcho(One);
            yield return For(0.2f);
            yield return Do(hands, Act.Echo, () => Echoes(One).Phase == EchoPhase.Recording, "Ready to record");
            yield return Combo(hands, One, Vector2.down);
            Assert.That(_west.HitCount, Is.EqualTo(3));
            Assert.That(charges.Parts, Is.EqualTo(1), "Spent the one they had, and a third for the finisher.");
            yield return Until(() => _west.HitCount == 6, 5f, "The echo repeats all three");
            yield return For(0.3f);
            Assert.That(charges.Parts, Is.EqualTo(1), "Its finisher pays nothing.");

            // A real Lunger's blow, parried with the button.
            Put(One, new Vector3(0f, 0f, 0f));
            Enemy lunger = Object.FindAnyObjectByType<TrainingSpawner>().Spawn(TrainingEnemy.Lunger, new Vector3(0f, 0f, 3f));
            yield return Until(() => lunger.Melee.State == MeleeState.Windup && lunger.Melee.WindupProgress > 0.85f, 6f, "It winds up");
            yield return Do(hands, Act.Parry, () => One.Parry.IsBusy, "Parries");
            yield return Until(() => One.ParriesLanded == 1, 0.6f, "In time");
            yield return For(0.1f);
            Assert.That(charges.Parts, Is.EqualTo(4), "A whole charge more.");
        }

        [UnityTest]
        public IEnumerator TwoPlayers_RecordAtTheSameTime_EachTheirOwn()
        {
            yield return LoadTraining();
            yield return Join();
            Put(One, Before(_west));
            Put(Two, Before(_middle));
            GiveEcho(One);
            GiveEcho(Two);
            yield return For(0.3f);
            Keys.Held = Act.Echo;
            Pad.Held = Act.Echo;
            yield return Until(() => Echoes(One).Phase == EchoPhase.Recording && Echoes(Two).Phase == EchoPhase.Recording, 1f, "Both record");
            Keys.Held = Pad.Held = Act.None;
            yield return Frame();

            // Player 2 strikes first, player 1 half a second later.
            yield return Cut(Pad, Two, Vector2.down);
            Assert.That(Echoes(Two).Phase, Is.EqualTo(EchoPhase.Recording));
            Assert.That(Echoes(One).Phase, Is.EqualTo(EchoPhase.Recording));
            Assert.That(Echoes(One).Charges.Ready, Is.Zero, "Paid for with the press.");
            yield return For(0.5f);
            yield return Cut(Keys, One, Vector2.down);
            yield return Until(() => _west.HitCount == 1 && _middle.HitCount == 1, 1f, "Each hits their own");

            float first = 0f;
            float second = 0f;
            for (float t = 0f; t < 5f && (first == 0f || second == 0f); t += Time.deltaTime)
            {
                first = first == 0f && _west.HitCount == 2 ? Time.time : first;
                second = second == 0f && _middle.HitCount == 2 ? Time.time : second;
                yield return Frame();
            }

            Assert.That(first - second, Is.InRange(0.3f, 1.2f), "Player 2's echo strikes first, by about as much.");
            Assert.That(Echoes(One).Charges.Parts + Echoes(Two).Charges.Parts, Is.Zero, "One charge each.");
            yield return For(1f);
            Assert.That(_west.HitCount + _middle.HitCount, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator ATurningShield_StopsThePlayer_ButNotTheEchoBehindIt([Values(false, true)] bool pad)
        {
            yield return LoadTraining();
            TestControls hands = pad ? Pad : Keys;
            Vector3 dummy = _shielded.transform.position;
            Put(One, dummy + Vector3.left * 1.7f);
            GiveEcho(One);
            yield return For(1.5f);
            yield return Do(hands, Act.Echo, () => Echoes(One).Phase == EchoPhase.Recording, "Ready to record");
            yield return Cut(hands, One, Vector2.right);
            yield return Until(() => _shielded.Blocked == 1, 0.6f, "The shield stops a cut from the front");
            Assert.That(_shielded.Landed, Is.Zero);
            yield return Until(() => !One.IsAttacking, 1f, "The cut ends");

            // Around it; the shield follows the player and turns its back on the echo.
            yield return WalkTo(hands, One, dummy + new Vector3(0f, 0f, 2.2f));
            yield return WalkTo(hands, One, dummy + new Vector3(2f, 0f, 0.4f));
            yield return Until(() => _shielded.Landed + _shielded.Blocked == 2, 4f, "The echo strikes");
            Assert.That(_shielded.Landed, Is.EqualTo(1), "From behind.");
        }

        [UnityTest]
        public IEnumerator ThreeHeavyBlows_BreakTheShield_AndItComesBack([Values(false, true)] bool pad)
        {
            yield return LoadTraining();
            TestControls hands = pad ? Pad : Keys;
            Put(One, _shielded.transform.position + Vector3.left * 1.7f);
            yield return For(1.5f);
            for (int blow = 1; blow <= 3; blow++)
            {
                Assert.That(_shielded.Guard.IsBroken, Is.False, $"Whole before blow {blow}");
                int before = _shielded.Blocked;
                hands.Stick = Vector2.right;
                yield return Do(hands, Act.Heavy, () => One.IsAttacking, $"Heavy {blow}");
                hands.Stick = Vector2.zero;
                yield return Until(() => _shielded.Blocked == before + 1, 1f, $"The shield takes blow {blow}");
                yield return Until(() => !One.IsAttacking, 2f, "The swing ends");
            }

            Assert.That(_shielded.Guard.IsBroken, Is.True, "The third breaks it.");
            Assert.That(_shielded.Landed, Is.Zero, "The shield took all three.");
            yield return Cut(hands, One, Vector2.right);
            yield return Until(() => _shielded.Landed == 1, 0.6f, "Now even a light cut from the front lands");
            yield return Until(() => !_shielded.Guard.IsBroken, 5f, "Whole again");
            yield return For(1f);
            yield return Cut(hands, One, Vector2.right);
            yield return Until(() => _shielded.Blocked == 4, 0.6f, "And it stops cuts again");
        }

        [UnityTest]
        public IEnumerator ATurningShield_CannotFaceTwoPlayers()
        {
            yield return LoadTraining();
            yield return Join();
            Vector3 dummy = _shielded.transform.position;
            Put(One, dummy + Vector3.left * 1.6f);
            Put(Two, dummy + Vector3.right * 1.9f);
            yield return For(1.5f);
            yield return Cut(Pad, Two, Vector2.left);
            yield return Until(() => _shielded.Landed == 1, 0.6f, "It faces the nearer player, so the other gets through");
            Assert.That(_shielded.Blocked, Is.Zero);
        }
    }
}
