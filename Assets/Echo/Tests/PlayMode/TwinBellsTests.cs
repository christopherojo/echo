using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Echoes;
using Echo.Menus;
using Echo.Player;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The twin-bell test stage (docs/production/tasks/005-lock.md), played with the players' own devices: an echo solves it
    /// alone, two players solve it together, one player without an echo can't, and a miss can always be tried again.
    /// </summary>
    public class TwinBellsTests : HandsOnTests
    {
        const int West = 0;
        const int East = 1;

        /// <summary>Where a player stands to strike each bell, on its inner side.</summary>
        static readonly Vector3[] Beside = { new Vector3(9.3f, 0f, 350f), new Vector3(14.7f, 0f, 350f) };

        // What the lock allows between two strokes, and a little more (s).
        const float TooLate = 0.52f;

        TideLock _lock;
        StrikeBell[] _bells;
        readonly float[] _struckAt = new float[2];

        IEnumerator Load()
        {
            yield return Load(SceneNames.TideLock);
            _lock = Object.FindAnyObjectByType<TideLock>();
            _bells = Object.FindObjectsByType<StrikeBell>(FindObjectsSortMode.None).OrderBy(bell => bell.transform.position.x).ToArray();
            for (int i = 0; i < _bells.Length; i++)
            {
                int bell = i;
                _bells[i].Struck += _ => _struckAt[bell] = Time.time;
            }

            yield return For(0.3f);
        }

        /// <summary>A cut toward a bell from beside it.</summary>
        IEnumerator Strike(TestControls hands, PlayerController player, int bell)
        {
            int before = _bells[bell].Strikes;
            hands.Stick = bell == West ? Vector2.left : Vector2.right;
            yield return Do(hands, Act.Light, () => player.IsAttacking, "A cut");
            hands.Stick = Vector2.zero;
            yield return Until(() => _bells[bell].Strikes == before + 1, 0.6f, $"Strikes bell {bell}");
        }

        [UnityTest]
        public IEnumerator Alone_TheEchoStrikesTheFirstBell_WhileThePlayerStrikesTheSecond([Values(false, true)] bool pad)
        {
            yield return Load();
            TestControls hands = pad ? Pad : Keys;
            Put(One, Beside[West]);
            yield return For(0.2f);
            yield return Do(hands, Act.Echo, () => Echoes(One).Phase == EchoPhase.Armed, "Ready to record");
            yield return Strike(hands, One, West);
            float first = _struckAt[West];
            Assert.That(Echoes(One).Phase, Is.EqualTo(EchoPhase.Recording));
            yield return Until(() => !One.IsAttacking, 1f, "The cut ends");
            yield return WalkTo(hands, One, Beside[East]);
            Assert.That(_lock.Bells.IsOpen, Is.False);

            // Like a person: hears the echo ring the first bell, and only then swings.
            yield return Until(() => _bells[West].Strikes == 2, 4f, "The echo rings it again");
            float echoed = _struckAt[West];
            yield return For(0.25f);
            yield return Strike(hands, One, East);
            Debug.Log($"[Echo] {(pad ? "Pad" : "Keyboard")}: echo rang {echoed - first:0.00} s after the player, second bell {_struckAt[East] - echoed:0.00} s after that.");
            Assert.That(_lock.Bells.IsOpen, Is.True, "Both sounding.");
            yield return Frame();
            Assert.That(_lock.Message, Is.Empty);
            yield return Until(() => _lock.WayClear, 3f, "The gate sinks");
            yield return For(0.5f);
            yield return WalkTo(hands, One, new Vector3(12f, 0f, 353.5f));
            yield return WalkTo(hands, One, new Vector3(12f, 0f, 358f));
            Assert.That(Echoes(One).Charges.Parts, Is.Zero, "Paid for the echo; bells pay nothing back.");
        }

        [UnityTest]
        public IEnumerator Together_EachTakesABell_AndBothWalkThrough()
        {
            yield return Load();
            yield return Join();
            yield return WalkTo(Keys, One, new Vector3(9.3f, 0f, 345f));
            yield return WalkTo(Keys, One, Beside[West]);
            yield return WalkTo(Pad, Two, new Vector3(14.7f, 0f, 345f));
            yield return WalkTo(Pad, Two, Beside[East]);

            Vector3 eye = Camera.main.WorldToViewportPoint(One.transform.position);
            Vector3 other = Camera.main.WorldToViewportPoint(Two.transform.position);
            Assert.That(eye.x, Is.InRange(0.05f, 0.95f));
            Assert.That(other.x, Is.InRange(0.05f, 0.95f));

            // Half a second apart is together enough.
            yield return Strike(Keys, One, West);
            yield return For(0.25f);
            yield return Strike(Pad, Two, East);
            Assert.That(_struckAt[East] - _struckAt[West], Is.InRange(0.3f, 0.65f));
            Assert.That(_lock.Bells.IsOpen, Is.True);
            Assert.That(Echoes(One).Charges.Ready + Echoes(Two).Charges.Ready, Is.EqualTo(2), "No echo needed.");
            yield return Until(() => _lock.WayClear, 3f, "The gate sinks");
            yield return For(0.5f);
            yield return WalkTo(Keys, One, new Vector3(11f, 0f, 353.5f));
            yield return WalkTo(Keys, One, new Vector3(11f, 0f, 358f));
            yield return WalkTo(Pad, Two, new Vector3(13f, 0f, 353.5f));
            yield return WalkTo(Pad, Two, new Vector3(13f, 0f, 358f));
            Assert.That(_lock.Bells.IsOpen, Is.True, "Open for good.");
        }

        [UnityTest]
        public IEnumerator OnePlayerWithoutAnEcho_IsTooSlow_HoweverTheyRoll()
        {
            yield return Load();
            // Cut, then the longest reach there is: a roll into a lunge.
            Put(One, Beside[West]);
            yield return For(0.2f);
            yield return Strike(Keys, One, West);
            yield return RollLungeEast();
            Assert.That(_struckAt[East] - _struckAt[West], Is.InRange(TooLate, 1.2f), "Reached, but late.");
            Assert.That(_lock.Bells.IsOpen, Is.False);
            Assert.That(_lock.Message, Does.Not.Contain("echo"));
            yield return For(1f);
            Assert.That(_lock.Bells.Misses, Is.EqualTo(2));
            Assert.That(_lock.Message, Does.Contain("echo"), "Now it explains.");

            // Rolling into the first cut as well.
            Put(One, new Vector3(11.3f, 0f, 350f));
            yield return For(0.2f);
            Keys.Stick = Vector2.left;
            yield return Do(Keys, Act.Roll, () => One.IsRolling, "Rolls");
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "Rolling cut");
            yield return Until(() => _bells[West].Strikes == 2, 0.5f, "West");
            yield return RollLungeEast();
            Assert.That(_struckAt[East] - _struckAt[West], Is.InRange(TooLate, 1.2f), "Still late.");
            Assert.That(_lock.Bells.IsOpen, Is.False);
            Assert.That(_lock.WayClear, Is.False);
        }

        IEnumerator RollLungeEast()
        {
            int before = _bells[East].Strikes;
            Keys.Stick = Vector2.right;
            // The roll breaks off the rest of the cut.
            yield return Do(Keys, Act.Roll, () => One.IsRolling, "Rolls");
            yield return Do(Keys, Act.Heavy, () => One.IsAttacking, "Lunges");
            yield return Until(() => _bells[East].Strikes > before, 0.6f, "East");
            Keys.Stick = Vector2.zero;
            yield return Until(() => !One.IsAttacking, 1f, "Ends");
        }

        [UnityTest]
        public IEnumerator AMiss_CostsOnlyTheTry_AndTheSpringGivesAnotherEcho()
        {
            yield return Load();
            EchoCaster echoes = Echoes(One);
            Put(One, Beside[West]);
            yield return For(0.2f);
            yield return Do(Keys, Act.Echo, () => echoes.Phase == EchoPhase.Armed, "Ready to record");
            yield return Strike(Keys, One, West);
            yield return Until(() => _bells[West].Strikes == 2, 4f, "The echo rings it again");
            yield return Until(() => _lock.Bells.Misses == 2, 2f, "Nobody at the other bell: a miss");
            Assert.That(echoes.Charges.Ready, Is.Zero);
            Assert.That(_lock.WayClear, Is.False);

            // Nothing without a charge...
            Keys.Held = Act.Echo;
            yield return For(0.2f);
            Keys.Held = Act.None;
            yield return For(0.1f);
            Assert.That(echoes.Phase, Is.EqualTo(EchoPhase.Idle));

            // ...one more from the spring, and only one.
            yield return WalkTo(Keys, One, new Vector3(10.7f, 0f, 346.8f));
            yield return Until(() => echoes.Charges.Ready == 1, 1f, "The spring gives one");
            yield return For(0.6f);
            Assert.That(echoes.Charges.Parts, Is.EqualTo(3), "Not a second.");

            yield return WalkTo(Keys, One, Beside[West]);
            yield return For(0.2f); // standing still, or the walk itself would start the recording
            yield return Do(Keys, Act.Echo, () => echoes.Phase == EchoPhase.Armed, "Ready again");
            yield return Strike(Keys, One, West);
            yield return Until(() => !One.IsAttacking, 1f, "The cut ends");
            yield return WalkTo(Keys, One, Beside[East]);
            yield return Until(() => _bells[West].Strikes == 4, 4f, "The echo rings it");
            yield return Strike(Keys, One, East);
            Assert.That(_lock.Bells.IsOpen, Is.True, "The second try works.");
        }

        [UnityTest]
        public IEnumerator Bells_PayNoCharge_AndTheEchoRepeatsTheExactPath()
        {
            yield return Load();
            EchoCaster echoes = Echoes(One);
            Put(One, Beside[West]);
            yield return For(0.2f);
            yield return Do(Keys, Act.Echo, () => echoes.Phase == EchoPhase.Armed, "Ready to record");
            Keys.Stick = Vector2.left;
            var combat = One.GetComponent<PlayerCombat>();
            for (int step = 0; step < 3; step++)
            {
                int swing = step;
                yield return Do(Keys, Act.Light, () => combat.Combo.IsAttacking && combat.Combo.StepIndex == swing, $"Swing {swing + 1}");
                yield return Until(() => !combat.Combo.IsAttacking || combat.Combo.Elapsed > 0.44f, 1f, "The next may start");
            }

            Keys.Stick = Vector2.zero;
            yield return Until(() => !One.IsAttacking, 2f, "The finisher ends");
            Assert.That(_bells[West].Strikes, Is.EqualTo(3), "Once for each swing.");
            Assert.That(echoes.Charges.Parts, Is.Zero, "A finisher on a bell is not a finisher on a foe.");

            yield return Until(() => echoes.Ghost.IsReplaying, 3f, "Replays");
            Vector3 start = echoes.Ghost.transform.position;
            float strayed = 0f;
            Assert.That(start.x, Is.EqualTo(Beside[West].x).Within(0.3f));
            while (echoes.Ghost.IsReplaying)
            {
                strayed = Mathf.Max(strayed, Mathf.Abs(echoes.Ghost.transform.position.z - start.z));
                yield return Frame();
            }

            Assert.That(strayed, Is.LessThan(0.05f), "No aim help toward a bell.");
            Assert.That(_bells[West].Strikes, Is.EqualTo(6), "The same three again.");
            Assert.That(echoes.Charges.Parts, Is.Zero, "Nor do the echo's own strikes pay.");
        }
    }
}
