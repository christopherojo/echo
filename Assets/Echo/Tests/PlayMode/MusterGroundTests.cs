using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Drum Captain on her Muster Ground, played with the players' devices, alone and in twos: begun, won and lost.</summary>
    public class MusterGroundTests : MusterGroundHands
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator SheDrumsIntoThePass_UntilSomebodyComes()
        {
            yield return Begin(two: true);
            Assert.That(Arena.State, Is.EqualTo(CourtState.Waiting));
            Assert.That(Brain.Phase, Is.EqualTo(DrumPhase.Waiting));
            Assert.That(Brain.Facing.y, Is.GreaterThan(0.9f), "Her back is turned.");
            Assert.That(Captain.DrumIsDown, Is.False);
            var cloth = Object.FindAnyObjectByType<BeatCloth>();
            float moved = 0f;
            yield return Until(() =>
            {
                moved = Mathf.Max(moved, Mathf.Abs(cloth.Thrown));
                return moved > 0.1f;
            }, 4f, "The banners jump with the beat");

            for (float t = 0f; t < 9f && Arena.State != CourtState.Fighting; t += Time.deltaTime)
            {
                Keys.Stick = Pad.Stick = Vector2.up;
                yield return Frame();
            }

            LetGo();
            Assert.That(Arena.State, Is.EqualTo(CourtState.Fighting));
            Assert.That(Arena.Closed, Is.True, "The way back is shut.");
            Assert.That(Brain.Clock.Runs, Is.False, "The beat breaks off.");
            Assert.That(Captain.Health.Max, Is.EqualTo(Captain.Config.MaxHealth + Captain.Config.PartnerHealth).Within(0.1f));
            yield return Until(() => Brain.Fighting && Brain.Clock.Beats > 0d, 6f, "She takes it up again");
            Assert.That(Brain.Facing.y, Is.LessThan(0f), "She looks at them.");
        }

        IEnumerator WinByHand(bool two)
        {
            yield return BeginFight(two);
            yield return Until(() => Brain.Fighting, 6f, "She takes up the beat");
            float began = Time.time;
            bool shortened = false;
            for (float t = 0f; t < 220f && !Captain.IsBeaten; t += Time.deltaTime)
            {
                Heal();
                Fight();
                if (!shortened && Lost > 0 && Captain.Health.Fraction > 0.45f)
                {
                    // Whole, it takes them two to three minutes (MusterGroundCapture plays that). Two stages of it are enough here.
                    shortened = true;
                    Captain.Health.Damage(Captain.Health.Current - Captain.Health.Max * 0.45f);
                    Brain.HealthLeft = Captain.Health.Fraction;
                }

                Vector2 off = Flat(Captain.transform.position - Captain.Middle);
                Assert.That(off.magnitude, Is.LessThan(Captain.Radius), "She stays on her ground.");
                yield return Frame();
            }

            LetGo();
            Debug.Log($"[Muster] {(two ? "two" : "one")}: {Time.time - began:F0} s, lost the beat {Lost} times, on her knee {Knees}, {Captain.HitsDealt} hits dealt, {string.Join(" ", Moves.Select(one => $"{one.Key}:{one.Value}"))}, left {Captain.Health.Fraction:P0}");
            Assert.That(Captain.IsBeaten, Is.True, $"Beaten ({Captain.Health.Fraction:P0} left, out of step {Lost} times)");
            Assert.That(Lost, Is.GreaterThan(0), "They took the beat from her.");
            Assert.That(Moves.Keys, Does.Contain(DrumMove.Gather));
            yield return Until(() => Captain.DrumIsDown, 7f, "She sets her drum down");
            Assert.That(Captain.IsGone, Is.False);
            yield return Until(() => Captain.IsGone, 7f, "She is gone");
            yield return TakeClasp(Arena, 10);
            Assert.That(Captain.DrumIsDown, Is.True, "Her drum stays.");
            Assert.That(Arena.Closed, Is.False);
            for (int i = 0; i < Party.Players.Count; i++)
            {
                Put(Party.Players[i], new Vector3(i * 1.4f - 0.7f, 0.1f, 12.5f));
            }

            for (float t = 0f; t < 6f && One.transform.position.z < 21f; t += Time.deltaTime)
            {
                Keys.Stick = Pad.Stick = Vector2.up;
                yield return Frame();
            }

            LetGo();
            Assert.That(One.transform.position.z, Is.GreaterThan(20f), () => $"Up into the pass: {State(One)}");
        }

        [UnityTest, Timeout(500000)]
        public IEnumerator One_BeatsHer_ByTakingTheBeatAway() => WinByHand(two: false);

        [UnityTest, Timeout(500000)]
        public IEnumerator Two_BeatHer_ByTakingTheBeatAway() => WinByHand(two: true);

        [UnityTest, Timeout(240000)]
        public IEnumerator WhoeverOnlyStandsThere_IsBeaten_AndItStartsOver([Values(false, true)] bool two)
        {
            yield return BeginFight(two);
            yield return Until(() => Brain.Fighting, 6f, "She takes up the beat");
            Captain.ReceiveHit(new HitInfo(80f, AttackKind.Light, 0, Vector3.forward, 0f));
            Assert.That(Captain.Health.Fraction, Is.LessThan(1f));
            float began = Time.time;
            yield return Until(() => Party.Players.All(player => player.IsDead), 120f, "She beats whoever does nothing");
            Debug.Log($"[Muster] {(two ? "two" : "one")} who only stood there lasted {Time.time - began:F0} s, {Captain.HitsDealt} hits");
            yield return Until(() => Arena.State == CourtState.Waiting && Party.Players.All(player => !player.IsDead), 12f, "Everything as before");
            Assert.That(Arena.Wipes, Is.EqualTo(1));
            Assert.That(Captain.Health.Fraction, Is.EqualTo(1f));
            Assert.That(Brain.Phase, Is.EqualTo(DrumPhase.Waiting));
            Assert.That(Arena.Closed, Is.False);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ATightSkin_ThrowsTheBladeBack_AndALooseOneTripsHer()
        {
            yield return BeginFight(two: false);
            yield return Until(() => Brain.Phase == DrumPhase.Marching && Brain.IsLoose(false), 12f, "She marches");
            One.Life.Health.Set(One.Life.Health.Max);
            void Beside() => Put(One, Captain.transform.position + Captain.transform.right * 2.1f);
            HitInfo Blow() => new HitInfo(10f, AttackKind.Light, 0, -Captain.transform.right, 0f, attackerIndex: 0);

            yield return Until(() => Brain.IsTight && Brain.Phase == DrumPhase.Marching, 6f, "On the stroke");
            Beside();
            float whole = One.Life.Health.Current;
            Captain.ReceiveHit(Blow());
            Assert.That(Brain.Notes, Is.Zero);
            Assert.That(One.Life.Health.Current, Is.LessThan(whole), "It throws them back.");

            yield return Until(() => !Brain.IsTight && Brain.IsLoose(false) && Brain.Phase == DrumPhase.Marching, 6f, "Between two strokes");
            Beside();
            Captain.ReceiveHit(Blow());
            Assert.That(Brain.Notes, Is.EqualTo(1));
            Assert.That(Brain.IsLoose(false), Is.False, "It hangs slack.");
        }
    }
}
