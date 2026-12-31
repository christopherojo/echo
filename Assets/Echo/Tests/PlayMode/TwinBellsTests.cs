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
    /// alone, two players need both their echoes in time with each other, one player without an echo can't, the gate shakes
    /// harder the nearer they are, and a miss can always be tried again. Nothing says so in words.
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
            GiveEcho(One);
            yield return For(0.2f);
            yield return Do(hands, Act.Echo, () => Echoes(One).Phase == EchoPhase.Recording, "Ready to record");
            yield return Strike(hands, One, West);
            float first = _struckAt[West];
            yield return Frame();
            Assert.That(Blade(West).IsLit && !Blade(West).IsEchos, Is.True, "Their blow lights the sword (N403).");
            Assert.That(Echoes(One).Phase, Is.EqualTo(EchoPhase.Recording));
            yield return Until(() => !One.IsAttacking, 1f, "The cut ends");
            yield return WalkTo(hands, One, Beside[East]);
            Assert.That(_lock.Bells.IsOpen, Is.False);
            Assert.That(!Blade(West).IsLit && Blade(West).IsEchos, Is.True, "This one waits for the echo now,");
            Assert.That(Blade(East).IsShown && !Blade(East).IsEchos, Is.True, "and the other for them.");

            // Like a person: hears the echo ring the first bell, and only then swings.
            yield return Until(() => _bells[West].Strikes == 2, 4f, "The echo rings it again");
            float echoed = _struckAt[West];
            yield return Frame();
            Assert.That(Blade(West).IsLit && Blade(West).IsEchos, Is.True, "The echo's blow lights the diamond.");
            yield return For(0.25f);
            yield return Strike(hands, One, East);
            Debug.Log($"[Echo] {(pad ? "Pad" : "Keyboard")}: echo rang {echoed - first:0.00} s after the player, second bell {_struckAt[East] - echoed:0.00} s after that.");
            Assert.That(_lock.Bells.IsOpen, Is.True, "Both sounding.");
            yield return Until(() => _lock.WayClear, 3f, "The gate sinks");
            yield return For(0.5f);
            yield return WalkTo(hands, One, new Vector3(12f, 0f, 353.5f));
            yield return WalkTo(hands, One, new Vector3(12f, 0f, 358f));
            Assert.That(Echoes(One).Charges.Parts, Is.Zero, "Paid for the echo; bells pay nothing back.");
        }

        /// <summary>Both cut at the bells beside them, at the same moment.</summary>
        IEnumerator StrikeBoth()
        {
            int west = _bells[West].Strikes;
            int east = _bells[East].Strikes;
            Keys.Stick = Vector2.left;
            Pad.Stick = Vector2.right;
            Keys.Held = Pad.Held = Act.Light;
            yield return Until(() => One.IsAttacking && Two.IsAttacking, 1f, "Both cut");
            Keys.Held = Pad.Held = Act.None;
            Keys.Stick = Pad.Stick = Vector2.zero;
            yield return Until(() => _bells[West].Strikes > west && _bells[East].Strikes > east, 0.6f, "Both bells ring");
        }

        IEnumerator BothToTheirBells()
        {
            yield return WalkTo(Keys, One, new Vector3(9.3f, 0f, 345f));
            yield return WalkTo(Keys, One, Beside[West]);
            yield return WalkTo(Pad, Two, new Vector3(14.7f, 0f, 345f));
            yield return WalkTo(Pad, Two, Beside[East]);
            yield return For(0.2f);
        }

        [UnityTest]
        public IEnumerator Together_TwoBladesAreNotEnough_BothNeedTheirEchoesInTime_ThenBothWalkThrough()
        {
            yield return Load();
            Assert.That(Lit("TL_Receiver"), Is.EqualTo(2), "Alone: a dial for each bell.");
            yield return Join();
            yield return For(0.6f);
            Assert.That(_lock.Bells.Needed, Is.EqualTo(4));
            Assert.That(Lit("TL_Receiver"), Is.EqualTo(4), "And one for each echo while two play.");
            yield return BothToTheirBells();
            foreach (PlayerController player in Party.Players)
            {
                Assert.That(Camera.main.WorldToViewportPoint(player.transform.position).x, Is.InRange(0.05f, 0.95f));
            }

            // Two blades: half of what it takes.
            yield return StrikeBoth();
            Assert.That(_lock.Bells.IsOpen, Is.False, "Not without the echoes.");
            Assert.That(_lock.Bells.Lit, Is.EqualTo(2));
            yield return Frame();
            for (int i = 0; i < 2; i++)
            {
                Assert.That(_lock.BellOf(Party.Players[i]), Is.EqualTo(_bells[i]), "Each has their own (N403).");
                Assert.That(Blade(i).IsLit && !Blade(i).IsEchos, Is.True, "The sword is lit,");
                BlowMark echo = _lock.ShownAt(_bells[i]).EchoMark;
                Assert.That(echo.IsShown && echo.IsEchos && !echo.IsLit, Is.True, "and one sees that the echo is still missing.");
            }

            yield return Until(() => !One.IsAttacking && !Two.IsAttacking, 1f, "The cuts end");
            yield return For(0.8f);

            GiveEcho(One);
            GiveEcho(Two);

            // Both record a blow at the same moment, and strike again as the echoes do.
            Keys.Held = Pad.Held = Act.Echo;
            yield return Until(() => Echoes(One).Phase == EchoPhase.Recording && Echoes(Two).Phase == EchoPhase.Recording, 1f, "Both ready to record");
            Keys.Held = Pad.Held = Act.None;
            yield return Frame();
            yield return StrikeBoth();
            int west = _bells[West].Strikes;
            int east = _bells[East].Strikes;
            yield return Until(() => _bells[West].Strikes > west || _bells[East].Strikes > east, 4f, "The first echo rings");
            yield return StrikeBoth();
            yield return Until(() => _lock.Bells.IsOpen, 0.4f, "All four sound");
            yield return Until(() => _lock.WayClear, 3f, "The gate sinks");
            yield return For(0.5f);
            yield return WalkTo(Keys, One, new Vector3(11f, 0f, 353.5f));
            yield return WalkTo(Keys, One, new Vector3(11f, 0f, 358f));
            yield return WalkTo(Pad, Two, new Vector3(13f, 0f, 353.5f));
            yield return WalkTo(Pad, Two, new Vector3(13f, 0f, 358f));
            Assert.That(_lock.Bells.IsOpen, Is.True, "Open for good.");
        }

        BlowMark Blade(int bell) => _lock.ShownAt(_bells[bell]).BladeMark;

        static int Lit(string dial) => Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Count(part => part.enabled && (part.name.StartsWith(dial) || part.transform.parent != null && part.transform.parent.name.StartsWith(dial)));

        [UnityTest]
        public IEnumerator TheGate_ShakesWithEachBell_AndSettlesAgain_AndNoLineOfTextSaysWhy()
        {
            yield return Load();
            Assert.That(Object.FindObjectsByType<Echo.UI.Caption>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(line => line.name == "Bell Message"), Is.False);
            Transform gate = GameObject.Find("TL_LiftGate").transform;
            Vector3 shut = gate.position;
            Put(One, Beside[West]);
            yield return For(0.2f);
            yield return Strike(Keys, One, West);
            Assert.That(_lock.Shaking, Is.GreaterThan(0.3f));
            float moved = 0f;
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                yield return Frame();
                moved = Mathf.Max(moved, Vector3.Distance(gate.position, shut));
            }

            Assert.That(moved, Is.InRange(0.03f, 0.4f), "It shakes and gives a little.");
            yield return For(1.2f);
            Assert.That(Vector3.Distance(gate.position, shut), Is.LessThan(0.01f), "And settles where it was.");
            Assert.That(_lock.WayClear, Is.False);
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
            yield return For(1f);
            Assert.That(_lock.Bells.Misses, Is.EqualTo(2));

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

        [UnityTest]
        public IEnumerator SomebodyWithoutAnEcho_IsCalledByTheSpring_AndItFillsAgain()
        {
            yield return Load();
            var spring = Object.FindAnyObjectByType<EchoSpring>();
            Put(One, Beside[East]);
            Assert.That(Echoes(One).Charges.Ready, Is.Zero, "Everybody begins without one (N223).");
            yield return For(1f);
            Assert.That(spring.IsCalling(One), Is.False, "Not at once.");
            yield return Until(() => spring.IsCalling(One), 6f, "It calls whoever goes without for a while.");
            yield return Until(() => Object.FindObjectsByType<EchoMotes>(FindObjectsSortMode.None).Any(motes => motes.Flying > 3), 2f, "Its light comes to them.");

            Put(One, spring.transform.position + Vector3.back * 1.6f);
            yield return Until(() => spring.Full < 0.5f, 0.5f, "Its light runs out into them.");
            Assert.That(Echoes(One).Charges.Ready, Is.Zero, "They have it once it has reached them.");
            yield return Until(() => Echoes(One).Charges.Ready == 1, 1f, "It has.");
            Assert.That(spring.IsCalling(One), Is.False);
            yield return Until(() => spring.Full <= 0f, 2f, "Nobody needs one now: the crystal is gone (N275).");
            Assert.That(Echoes(One).Charges.Parts, Is.EqualTo(3), "One, and no more while they have it.");
            Put(One, Beside[East]);
            yield return For(0.2f);
            Assert.That(Echoes(One).Charges.TrySpend(), Is.True);
            yield return Until(() => spring.Full >= 1f, 4f, "It grows for whoever has none left.");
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
            GiveEcho(One);
            yield return For(0.2f);
            yield return Do(Keys, Act.Echo, () => echoes.Phase == EchoPhase.Recording, "Ready to record");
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
            yield return For(0.2f);
            yield return Do(Keys, Act.Echo, () => echoes.Phase == EchoPhase.Recording, "Ready again");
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
            GiveEcho(One);
            yield return For(0.2f);
            yield return Do(Keys, Act.Echo, () => echoes.Phase == EchoPhase.Recording, "Ready to record");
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
