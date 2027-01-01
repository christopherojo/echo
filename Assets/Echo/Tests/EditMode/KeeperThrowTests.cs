using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Tests.EditMode
{
    /// <summary>What the Lantern Keeper throws and drags home: his lantern, one hook far out, both of them, and the chain across the hall.</summary>
    public class KeeperThrowTests
    {
        const float Step = 1f / 60f, Radius = 18f, Runs = 7f;

        LanternKeeperConfig _config;
        KeeperBrain _brain;
        Vector2[] _at;
        float[] _high;
        readonly List<KeeperHit> _hits = new List<KeeperHit>();

        [SetUp]
        public void SetUp()
        {
            Difficulty.Level = DifficultyLevel.AsMany;
            _config = ScriptableObject.CreateInstance<LanternKeeperConfig>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Begin(KeeperPart part, params Vector2[] players)
        {
            _brain = new KeeperBrain(_config, Radius, 3);
            _brain.SkipTo(part);
            _at = players;
            _high = new float[players.Length];
            _hits.Clear();
        }

        void Tick()
        {
            _hits.AddRange(_brain.Tick(Step, _at.Select((at, i) => new BossTarget(i, new Vector3(at.x, _high[i], at.y), true)).ToList()));
            for (int i = 0; i < _at.Length; i++)
            {
                _at[i] += _brain.PullOn(i);
            }
        }

        void Until(Func<bool> so, float longest, string what, Action before = null)
        {
            for (float t = 0f; t < longest; t += Step)
            {
                if (so())
                {
                    return;
                }

                before?.Invoke();
                Tick();
            }

            Assert.Fail($"Never: {what}. {_brain.Part} {_brain.Act} {_brain.Time:F2} s at {_brain.Position}, party {string.Join(" ", _at)}");
        }

        /// <param name="before">What they do until he begins it.</param>
        void Only(KeeperAct act, KeeperPart part, Action before, params Vector2[] players)
        {
            Begin(part, players);
            _brain.Wanted = act;
            Until(() => _brain.Act == act, 25f, act.ToString(), before);
            _hits.Clear();
        }

        Vector2 Off(float ahead, float right = 0f) => _brain.Position + _brain.Forward * ahead + _brain.Right * right;
        int Count(KeeperBlow blow, int who) => _hits.Count(hit => hit.Blow == blow && hit.Id == who);

        // ---- The lantern ----------------------------------------------------------------------------------------------------

        [Test]
        public void TheLantern_LandsOnWhoeverStands_WhenTheSignSaysSo_AndIsDraggedHomeOverThem([Values] bool jumps)
        {
            Only(KeeperAct.Cast, KeeperPart.Pole, null, new Vector2(0f, -8f));
            float due = -1f, came = -1f, drags = -1f, dragged = -1f;
            Until(() => _brain.Act != KeeperAct.Cast, 5f, "over", () =>
            {
                _high[0] = jumps && _brain.Time > KeeperMoves.CastLands + 0.1f ? 0.6f : 0f;
                float gold = _brain.TimeToBlow(0, _at[0]), red = _brain.TimeToHeavy(0, _at[0]);
                Assert.That(gold > 0f && red > 0f, Is.False, "Never both signs");
                due = came < 0f && gold > 0f ? _brain.Time + gold : due;
                drags = dragged < 0f && red > 0f ? _brain.Time + red : drags;
                came = came < 0f && Count(KeeperBlow.Cast, 0) > 0 ? _brain.Time : came;
                dragged = dragged < 0f && Count(KeeperBlow.Haul, 0) > 0 ? _brain.Time : dragged;
            });
            Assert.That(came, Is.EqualTo(KeeperMoves.CastLands).Within(0.03f));
            Assert.That(due, Is.EqualTo(came).Within(0.05f));
            Assert.That(Count(KeeperBlow.Haul, 0), Is.EqualTo(jumps ? 0 : 1), "Whoever jumps is over it");
            if (!jumps)
            {
                Assert.That(drags, Is.EqualTo(dragged).Within(0.05f));
                Assert.That(dragged - came, Is.GreaterThan(0.4f), "Time enough to get up");
            }

            Assert.That(_brain.Arcs.Count, Is.EqualTo(1), "The way it came home stays in the air");
        }

        [Test]
        public void TheLantern_Parried_StandsHimOpen()
        {
            Only(KeeperAct.Cast, KeeperPart.Pole, null, new Vector2(0f, -8f));
            Until(() => Count(KeeperBlow.Cast, 0) > 0, 2f, "it lands");
            _brain.Parried(KeeperBlow.Cast, 0);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Open));
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Lantern));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheLantern_MeetsWhoeverOnlyRunsOn_ButNotWhoeverTurnsAsItFlies(bool onlyOn)
        {
            Only(KeeperAct.Cast, KeeperPart.Pole, null, new Vector2(0f, -8f));
            Until(() => _brain.Act != KeeperAct.Cast, 5f, "over", () =>
            {
                if (!onlyOn && _brain.Time < KeeperMoves.CastLeaves)
                {
                    return;
                }

                // Round him, always as far off.
                Vector2 off = _at[0] - _brain.Position;
                float turn = Mathf.Atan2(off.x, off.y) + Runs * Step / off.magnitude;
                _at[0] = _brain.Position + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * off.magnitude;
            });
            Assert.That(Count(KeeperBlow.Cast, 0), Is.EqualTo(onlyOn ? 1 : 0));
        }

        // ---- After whoever keeps away ---------------------------------------------------------------------------------------

        [TestCase(KeeperPart.Pole, KeeperAct.Cast, 6f)]
        [TestCase(KeeperPart.Hooks, KeeperAct.Fetch, 7f)]
        public void WhoeverOnlyRuns_HasItThrownAfterThem_AndWhoeverStaysNever(KeeperPart part, KeeperAct act, float far)
        {
            Begin(part, new Vector2(0f, -1f));
            _brain.Chain.Set(new[] { 1f }, 0.2f, 0.2f);
            Until(() => _brain.Act == act, 15f, "he throws", () => _at[0] = _brain.Position + Vector2.down * far);
            Begin(part, new Vector2(0f, 3f));
            _brain.Chain.Set(new[] { 1f }, 0.2f, 0.2f);
            for (float t = 0f; t < 40f; t += Step)
            {
                // They keep two steps off, whatever he does.
                Vector2 off = _at[0] - _brain.Position;
                _at[0] = Vector2.MoveTowards(_at[0], _brain.Position + (off.sqrMagnitude > 0.01f ? off.normalized : Vector2.down) * 2.2f, Runs * Step);
                Tick();
            }

            Assert.That(_brain.Times(act), Is.Zero);
        }

        /// <summary>They are a little faster than he is. Whoever ran on in a wide circle, and held every hook, would have nothing more to fear.</summary>
        [Test]
        public void WhoeverRunsOnInACircle_IsNeverSafe([Values(9f, 12f, 15f)] float wide)
        {
            Begin(KeeperPart.Hooks, new Vector2(0f, -3f));
            _brain.Chain.Set(new[] { 1f }, 0.2f, 0.2f);
            float idle = 0f, longest = 0f;
            for (float t = 0f; t < 60f; t += Step)
            {
                float turn = Mathf.Atan2(_at[0].x, _at[0].y) + 0.2f;
                _at[0] = Vector2.MoveTowards(_at[0], new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * wide, Runs * Step);
                Tick();
                if (Count(KeeperBlow.Fetch, 0) > 0)
                {
                    _brain.Parried(KeeperBlow.Fetch, 0);
                }

                _hits.Clear();
                idle = _brain.Act == KeeperAct.Stalk ? idle + Step : 0f;
                longest = Mathf.Max(longest, idle);
            }

            Assert.That(longest, Is.LessThan(6f), "So long he has only run after them");
            Assert.That(_brain.Times(KeeperAct.Fetch), Is.GreaterThanOrEqualTo(3));
        }

        // ---- The hooks ------------------------------------------------------------------------------------------------------

        [Test]
        public void OneHook_FarOut_HaulsThemToHisFeet_AndAParrySavesThemFromThat([Values] bool parries)
        {
            Only(KeeperAct.Fetch, KeeperPart.Hooks, () => _at[0] = _brain.Position + Vector2.down * 8f, new Vector2(0f, -3f));
            Vector2 stood = _at[0];
            float due = -1f;
            Until(() => Count(KeeperBlow.Fetch, 0) > 0, 2f, "it lands", () =>
            {
                float left = _brain.TimeToBlow(0, _at[0]);
                due = left > 0f ? _brain.Time + left : due;
            });
            Assert.That(_brain.Time, Is.EqualTo(KeeperMoves.FetchLands).Within(0.03f));
            Assert.That(due, Is.EqualTo(_brain.Time).Within(0.05f));
            if (parries)
            {
                _brain.Parried(KeeperBlow.Fetch, 0);
                Until(() => _brain.Act == KeeperAct.Open, 0.3f, "it jolts him");
                Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.One));
                Assert.That(_at[0], Is.EqualTo(stood));
                return;
            }

            Until(() => _brain.Act != KeeperAct.Fetch, 3f, "over");
            Assert.That((_at[0] - _brain.Position).magnitude, Is.EqualTo(_config.ReelsTo).Within(0.3f));
        }

        [Test]
        public void WhoeverIsHauledIn_MeetsTheDanceAtOnce()
        {
            Begin(KeeperPart.Hooks, new Vector2(0f, -3f));
            _brain.Chain.Set(new[] { 1f }, 0.2f, 0.2f);
            Until(() => _brain.Act == KeeperAct.Fetch, 15f, "he throws", () => _at[0] = _brain.Position + Vector2.down * 8f);
            Until(() => _brain.Act != KeeperAct.Fetch, 3f, "over");
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Dance));
            _hits.Clear();
            Until(() => _hits.Count > 0, 2f, "the first cut");
            Assert.That(_brain.Time, Is.GreaterThan(BossNumbers.ShortestTell), "With its whole warning");
        }

        [TestCase(0f, true)]
        [TestCase(1.3f, false)]
        public void WhoeverStandsInTheWayOfAChain_IsCaughtInsteadOfTheOther(float aside, bool inTheWay)
        {
            Only(KeeperAct.Both, KeeperPart.Hooks, null, new Vector2(-3f, 2f), new Vector2(3f, 2f));
            _at[0] = Off(3f, aside);
            _at[1] = Off(5.2f);
            Until(() => _brain.Act != KeeperAct.Both, 4f, "over", () =>
            {
                if (_brain.Time > 0.1f && _brain.Time < KeeperMoves.BothLands - Step)
                {
                    Assert.That(_brain.TimeToBlow(0, _at[0]), Is.GreaterThan(0f));
                    Assert.That(_brain.TimeToBlow(1, _at[1]) > 0f, Is.EqualTo(!inTheWay), "The sign is for whom it meets");
                }
            });
            Assert.That(Count(KeeperBlow.Hook, 0), Is.EqualTo(1), "Once, even if both come there");
            Assert.That(Count(KeeperBlow.Hook, 1), Is.EqualTo(inTheWay ? 0 : 1));
        }

        [Test]
        public void TheChainAcrossTheHall_ComesHomeOverWhoeverStandsBeforeHim_UnderWhoeverJumps([Values] bool jumps)
        {
            Only(KeeperAct.Rake, KeeperPart.Hooks, null, new Vector2(-4f, 0f), new Vector2(4f, 0f));
            float due = -1f, came = -1f;
            Until(() => _brain.Act != KeeperAct.Rake, 6f, "over", () =>
            {
                _at[0] = Off(3f);
                _at[1] = Off(-3f);
                _high[0] = jumps && _brain.Time > KeeperMoves.RakeFrom ? 0.6f : 0f;
                float left = _brain.TimeToHeavy(0, _at[0]);
                due = came < 0f && left > 0f ? _brain.Time + left : due;
                came = came < 0f && Count(KeeperBlow.Rake, 0) > 0 ? _brain.Time : came;
                Assert.That(_brain.TimeToBlow(0, _at[0]), Is.LessThan(0f), "No blade holds that");
                Assert.That(_hits.Count == 0 || _brain.Time >= KeeperMoves.RakeFrom, "Lying there it hurts nobody");
            });
            Assert.That(Count(KeeperBlow.Rake, 0), Is.EqualTo(jumps ? 0 : 1));
            Assert.That(Count(KeeperBlow.Rake, 1), Is.Zero, "Nobody behind him");
            if (!jumps)
            {
                Assert.That(due, Is.EqualTo(came).Within(0.05f));
                Assert.That(came - KeeperMoves.RakeLands, Is.GreaterThan(0.6f), "They see it lie there first");
            }
        }
    }
}
