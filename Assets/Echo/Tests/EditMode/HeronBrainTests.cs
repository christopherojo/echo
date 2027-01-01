using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Lantern Heron in a round court round the origin, as large and with its lanterns where the scene has them.</summary>
    public class HeronBrainTests
    {
        const float Step = 1f / 60f;
        const float Radius = 16.8f;
        static readonly Vector2[] Lanterns = { new Vector2(8.9f, 7.5f), new Vector2(-8.9f, 7.5f), new Vector2(-8.9f, -7.5f), new Vector2(8.9f, -7.5f) };

        HeronConfig _config;
        HeronBrain _brain;
        readonly List<HeronHit> _hits = new List<HeronHit>();
        readonly List<HeronEvent> _events = new List<HeronEvent>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<HeronConfig>();
            _config.WakeBlows = 0; // every lantern burns, unless a test is about that
            _brain = new HeronBrain(_config, new RamCourt(Vector2.zero, Radius, new Vector2[0], new float[0], new float[0]), Lanterns);
            _hits.Clear();
            _events.Clear();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static List<BossTarget> Players(params Vector2[] positions) => positions.Select((at, i) => new BossTarget(i, new Vector3(at.x, 0f, at.y), true)).ToList();

        void Tick(List<BossTarget> players)
        {
            _hits.AddRange(_brain.Tick(Step, players));
            _events.AddRange(_brain.Events);
        }

        void Until(System.Func<bool> so, System.Func<List<BossTarget>> players, float longest = 40f)
        {
            for (float t = 0f; t < longest; t += Step)
            {
                if (so())
                {
                    return;
                }

                Tick(players());
            }

            Assert.Fail($"It didn't happen in {longest} s ({_brain.Phase}, {_brain.Attack}).");
        }

        void Until(System.Func<bool> so, List<BossTarget> players, float longest = 40f) => Until(so, () => players, longest);

        void Started(bool together = false, float health = 1f)
        {
            _brain.Together = together;
            _brain.HealthLeft = health;
            _brain.Begin();
        }

        int Count(HeronEventKind kind) => _events.Count(one => one.Kind == kind);
        void PutOutAll()
        {
            for (int i = 0; i < Lanterns.Length; i++)
            {
                _brain.Lit(i, false);
            }
        }

        /// <summary>Only the lantern in the far corner burns: South and West lie in the dark, and it still flies for the light.</summary>
        void PutOutAllButOne()
        {
            PutOutAll();
            _brain.Lit(0, true);
        }

        static readonly Vector2 South = new Vector2(0f, -10f), West = new Vector2(-10f, 2f);

        /// <summary>Whoever the next strike is meant for steps out of its way at the last moment.</summary>
        List<BossTarget> StepAside(params Vector2[] stand)
        {
            List<BossTarget> players = Players(stand);
            foreach (HeronMark mark in _brain.Marks)
            {
                if (mark.Left < 0.1f)
                {
                    players[mark.Target] = new BossTarget(mark.Target, new Vector3(stand[mark.Target].x + 2f, 0f, stand[mark.Target].y), true);
                }
            }

            return players;
        }

        // ---- the bill -------------------------------------------------------------------------------------------------------

        [Test]
        public void ItAims_WhereItsBillThenStrikes()
        {
            Started();
            List<BossTarget> players = Players(South);
            Until(() => _brain.Phase == HeronPhase.Spear, players);
            Assert.That(_brain.Marks[0].At, Is.EqualTo(South));
            Until(() => Count(HeronEventKind.Struck) == 1, players);

            Assert.That(_hits.Single().Blow, Is.EqualTo(HeronBlow.Spear));
            Vector2 bill = _brain.Position + _brain.Forward * _config.Reach;
            Assert.That((bill - South).magnitude, Is.LessThan(0.05f), "The bill meets the floor where it aimed.");
        }

        [Test]
        public void WhoeverRunsAway_IsLeftAlone_AndNothingSticks()
        {
            Started();
            float x = -10f, way = 1f;
            Until(() => _brain.Phase == HeronPhase.Withdraw || _brain.Phase == HeronPhase.Stuck, () =>
            {
                way = Mathf.Abs(x) > 12f ? -Mathf.Sign(x) : way;
                x += way * 7f * Step;
                return Players(new Vector2(x, -6f));
            });

            Assert.That(_hits, Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(HeronPhase.Withdraw));
        }

        [Test]
        public void SteppingAsideAtTheLastMoment_LeavesTheBillStuck()
        {
            Started();
            Until(() => _brain.Phase == HeronPhase.Stuck, () => StepAside(South));
            Assert.That(_hits, Is.Empty);
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.StuckFor, Is.EqualTo(_config.StuckTime));
            Assert.That(_brain.Share(fromAbove: false), Is.EqualTo(_config.StuckShare));
        }

        [Test]
        public void AParry_LeavesTheBillStuck()
        {
            Started();
            List<BossTarget> players = Players(South);
            Until(() => Count(HeronEventKind.Struck) == 1, players);
            _brain.Answer(parried: true);
            _brain.Answer(parried: true);
            Assert.That(_brain.Answers, Is.EqualTo(1), "One strike has one answer.");
            Until(() => _brain.Phase == HeronPhase.Stuck, players, 1f);
        }

        [Test]
        public void AgainstTwo_ItStrikesAtBoth_AndOnlyBothHoldTheBillForLong([Values(true, false)] bool both)
        {
            Started(together: true);
            Until(() => _brain.Phase == HeronPhase.Stuck, () =>
            {
                List<BossTarget> players = StepAside(South, West);
                if (!both && _brain.Marks.Count > 1)
                {
                    // Both of them are caught at first; only the last strike is answered.
                    return Players(South, West);
                }

                return players;
            });

            Assert.That(Count(HeronEventKind.Struck), Is.EqualTo(2 + _config.ExtraStrikes));
            Assert.That(_brain.AnswersNeeded, Is.EqualTo(2 + _config.ExtraStrikes - _config.Misses));
            Assert.That(_brain.StuckFor, Is.EqualTo(both ? _config.StuckTime : _config.StuckBriefly));
        }

        /// <summary>N305: answers early in a round only take the blow away. The last one has to be answered as well.</summary>
        [Test]
        public void EnoughAnswers_WithoutTheLastOne_HoldTheBillOnlyBriefly()
        {
            Started(together: true);
            Until(() => _brain.Phase == HeronPhase.Stuck, () => _brain.Marks.Count > 1 || _brain.SinceStrike >= 0f ? StepAside(South, West) : Players(South, West));
            Assert.That(_brain.Answers, Is.EqualTo(_brain.AnswersNeeded));
            Assert.That(_brain.StuckFor, Is.EqualTo(_config.StuckBriefly));
            Assert.That(_brain.Catches, Is.Zero);
        }

        [Test]
        public void LaterOn_InTheDark_ItsEchoRepeatsAStrike_InTheSamePlace()
        {
            Started(health: 0.5f);
            PutOutAllButOne();
            Until(() => Count(HeronEventKind.Struck) == 1, () => StepAside(South));
            Vector2 at = _events.Last(one => one.Kind == HeronEventKind.Struck).At;
            _hits.Clear();
            List<BossTarget> back = Players(at);
            float t = 0f;
            Until(() => Count(HeronEventKind.Repeated) == 1, () => { t += Step; return back; }, 3f);

            Assert.That(t, Is.EqualTo(_config.RepeatDelay).Within(0.05f));
            Assert.That(_events.Last(one => one.Kind == HeronEventKind.Repeated).At, Is.EqualTo(at));
            Assert.That(_hits.Any(hit => hit.Blow == HeronBlow.Repeat), Is.True);
        }

        [Test]
        public void LaterOn_InTheDark_ItsEchoStrikesAtEverybody_WhileItFlies()
        {
            Started(together: true, health: 0.5f);
            PutOutAllButOne();
            Until(() => _brain.Phase == HeronPhase.Skim, Players(South, West));
            _events.Clear();
            Until(() => _brain.Phase == HeronPhase.Land, Players(South, West));
            Assert.That(_events.Count(one => one.Kind == HeronEventKind.Repeated && (one.At - South).magnitude < 0.01f), Is.GreaterThan(1));
            Assert.That(_events.Count(one => one.Kind == HeronEventKind.Repeated && (one.At - West).magnitude < 0.01f), Is.GreaterThan(1));
        }

        [Test]
        public void WhileOneIsDown_InTheDark_TheWaterGoesAfterTheOther()
        {
            Started(together: true);
            PutOutAllButOne();
            List<BossTarget> players = Players(South, West);
            Until(() => _brain.Phase == HeronPhase.Stalk, players);
            _events.Clear();
            players[1] = new BossTarget(1, new Vector3(West.x, 0f, West.y), false);
            for (float t = 0f; t < 4f; t += Step)
            {
                Tick(players);
            }

            Assert.That(_events.Count(one => one.Kind == HeronEventKind.Repeated), Is.InRange(2, 4));
            Assert.That(_events.Where(one => one.Kind == HeronEventKind.Repeated).All(one => (one.At - South).magnitude < 0.01f), Is.True);
        }

        [Test]
        public void LaterOn_InTheDark_WhoeverStaysAtItsHeadTooLong_IsCaughtByItsEcho()
        {
            Started(health: 0.5f);
            PutOutAllButOne();
            Until(() => _brain.Phase == HeronPhase.Stuck, () => StepAside(South));
            Vector2 bill = _brain.Position + _brain.Forward * _config.Reach;
            _hits.Clear();
            Until(() => _brain.Phase == HeronPhase.Stuck && _brain.PhaseTime > _config.RepeatDelay + 0.1f, Players(South + new Vector2(4f, 0f)));
            _hits.Clear();
            Until(() => _brain.Phase != HeronPhase.Stuck, Players(bill));
            Tick(Players(bill));
            Assert.That(_hits.Count(hit => hit.Blow == HeronBlow.Repeat), Is.EqualTo(1));
        }

        /// <summary>Whoever looks at it can tell where it strikes: it has to stand there like the real one, and not outside among the trees.</summary>
        [Test]
        public void ItsEcho_StandsInsideTheCourt_ABillsLengthFromWhereItStrikes()
        {
            Started(together: true, health: 0.5f);
            PutOutAllButOne();
            var seen = new HashSet<HeronRepeat>();
            var rim = new Vector2(0f, -(Radius - 1f));
            Until(() => seen.Count > 5, () =>
            {
                seen.UnionWith(_brain.Repeats);
                return Players(rim, West);
            }, 90f);
            foreach (HeronRepeat repeat in seen)
            {
                float turn = repeat.Heading * Mathf.Deg2Rad;
                Vector2 bill = repeat.Stand + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * _config.Reach;
                Assert.That((bill - repeat.At).magnitude, Is.LessThan(0.01f));
                Assert.That(repeat.Stand.magnitude, Is.LessThan(Radius), $"It strikes at {repeat.At}");
            }
        }

        [Test]
        public void AtFirst_ItHasNoEcho()
        {
            Started();
            Until(() => Count(HeronEventKind.Struck) == 1, () => StepAside(South));
            Assert.That(_brain.Repeats, Is.Empty);
        }

        [Test]
        public void WhereLightLies_TheWaterNeverStrikes()
        {
            Started(together: true, health: 0.2f);
            List<BossTarget> players = Players(South, West);
            for (float t = 0f; t < 60f; t += Step)
            {
                for (int i = 0; i < Lanterns.Length; i++)
                {
                    _brain.Lit(i, true);
                }

                Tick(players);
            }

            Assert.That(_brain.IsLit(Vector2.zero), Is.True, "With all of them burning, the middle too.");
            Assert.That(Count(HeronEventKind.Struck), Is.GreaterThan(3));
            Assert.That(Count(HeronEventKind.Stirred) + Count(HeronEventKind.Repeated), Is.Zero);
        }

        [Test]
        public void ALightBroughtThere_DrivesItsEchoOff()
        {
            Started(health: 0.5f);
            PutOutAllButOne();
            List<BossTarget> players = Players(South);
            Until(() => _brain.Repeats.Count > 0, players);
            Assert.That(Count(HeronEventKind.Stirred), Is.EqualTo(1));
            _brain.Carried(South, _config.CarriedReach);
            Tick(players);
            Assert.That(_brain.Repeats, Is.Empty);
            Assert.That(Count(HeronEventKind.Repeated), Is.Zero);
        }

        // ---- its stilts -------------------------------------------------------------------------------------------------------

        [Test]
        public void ASmashFromTheAir_OnlyRingsOnItsStilts_AndCountsOnItsHead()
        {
            Started();
            Until(() => _brain.Phase == HeronPhase.Stalk, Players(South));
            Assert.That(_brain.Share(fromAbove: true), Is.Zero);
            Assert.That(_brain.Share(fromAbove: false), Is.EqualTo(_config.LegShare));
            Until(() => _brain.IsOpen, () => StepAside(South));
            Assert.That(_brain.Share(fromAbove: true), Is.EqualTo(_config.StuckShare));
        }

        [Test]
        public void WhoeverStaysUnderIt_MeetsItsWings()
        {
            Started();
            Until(() => _brain.Phase == HeronPhase.Buffet, () => Players(_brain.Position + new Vector2(1f, 0f)));
            Until(() => Count(HeronEventKind.Buffeted) == 1, () => Players(_brain.Position + new Vector2(1f, 0f)));
            Assert.That(_hits.Any(hit => hit.Blow == HeronBlow.Buffet), Is.True);
        }

        [Test]
        public void ItPutsUpWithOnlySoMuch_OnItsFeet()
        {
            _config.StalkTime = _config.StalkTimeLate = 5f;
            Started();
            List<BossTarget> players = Players(South);
            Until(() => _brain.Phase == HeronPhase.Stalk, players);
            _brain.Hurt(_config.Temper + 1f);
            Tick(players);
            Tick(players);
            Assert.That(_brain.Phase, Is.EqualTo(HeronPhase.Buffet));
        }

        /// <summary>What is seen is what hurts: the ring its wings beat out of the water, where that is now.</summary>
        [Test]
        public void TheRingOfItsWings_CatchesEachAsItComesBy([Values(1.5f, 3f, 4.8f)] float far)
        {
            _config.UnderRange = 6f;
            Started();
            List<BossTarget> There() => Players(_brain.Position + new Vector2(far, 0f));
            Until(() => _brain.Phase == HeronPhase.Buffet, There);
            _hits.Clear();
            Until(() => Count(HeronEventKind.Buffeted) == 1, There);
            float since = 0f;
            Until(() => _hits.Count > 0, () => { since += Step; return There(); }, 1f);
            Assert.That(_hits.Single().Blow, Is.EqualTo(HeronBlow.Buffet));
            Assert.That(far, Is.InRange(_brain.GustReach(since) - 0.4f, _brain.GustReach(since + Step) + 0.35f));
            Until(() => _brain.Phase != HeronPhase.Buffet, There);
            Assert.That(_hits.Count, Is.EqualTo(1), "Once.");
        }

        [Test]
        public void TheRingOfItsWings_PassesUnderAJump_AndEndsWhereItIsSeenTo([Values(true, false)] bool jumps)
        {
            _config.UnderRange = 6f;
            Started();
            List<BossTarget> There()
            {
                Vector2 at = _brain.Position + new Vector2(jumps ? 3f : _config.BuffetReach + 0.5f, 0f);
                return new List<BossTarget> { new BossTarget(0, new Vector3(at.x, jumps ? _config.BuffetHeight + 0.1f : 0f, at.y), true) };
            }

            Until(() => _brain.Phase == HeronPhase.Buffet, There);
            Until(() => _brain.Phase != HeronPhase.Buffet, There);
            Assert.That(Count(HeronEventKind.Buffeted), Is.EqualTo(1));
            Assert.That(_hits.Any(hit => hit.Blow == HeronBlow.Buffet), Is.False);
        }

        // ---- the players' echoes, one opening, and flasks (N427, N416) ----------------------------------------------------------

        /// <summary>Somebody who is never caught: out of the way of its bill, and over its wing.</summary>
        List<BossTarget> Evading() => _brain.Phase == HeronPhase.Skim ? new List<BossTarget> { new BossTarget(0, new Vector3(South.x, 1.2f, South.y), true) } : StepAside(South);

        [Test]
        public void EnoughEchoes_BringItDown_WhateverItDoesOnItsFeet([Values(HeronPhase.Stalk, HeronPhase.Spear, HeronPhase.Buffet)] HeronPhase phase)
        {
            Started();
            List<BossTarget> There() => Players(phase == HeronPhase.Buffet ? _brain.Position + new Vector2(1f, 0f) : South);
            Until(() => _brain.Phase == phase && _brain.PhaseTime > 0.3f, There);
            _hits.Clear();
            Assert.That(_brain.StrainOpens(), Is.True);
            Assert.That(_brain.StrainOpens(), Is.False, "Once is enough.");
            List<BossTarget> under = Players(_brain.Marks[0].At);
            Assert.That(_brain.TimeToBlow(under[0].Position), Is.EqualTo(-1f), "No sign: that one can't be parried.");
            Until(() => _brain.Phase == HeronPhase.Stuck, under, 0.7f);
            Assert.That(_hits, Is.Empty, "It only falls.");
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.StuckFor, Is.EqualTo(_config.StrainStuck));
            Assert.That((_brain.Position + _brain.Forward * _config.Reach).magnitude, Is.LessThan(Radius), "Its head lies where they can reach it.");
        }

        [Test]
        public void EnoughEchoes_HaveToWait_WhileItCannotFall(
            [Values(HeronPhase.Asleep, HeronPhase.Arrive, HeronPhase.Rise, HeronPhase.TakeOff, HeronPhase.Fly, HeronPhase.Skim, HeronPhase.Reel, HeronPhase.Land, HeronPhase.Withdraw, HeronPhase.Stuck, HeronPhase.Folded)]
            HeronPhase phase)
        {
            if (phase != HeronPhase.Asleep)
            {
                Started();
            }

            if (phase == HeronPhase.Folded)
            {
                _brain.Fold();
            }
            else if (phase == HeronPhase.Withdraw)
            {
                Until(() => _brain.Phase == phase, Players(South), 60f);
            }
            else
            {
                Until(() => _brain.Phase == phase, Evading, 60f);
            }

            Assert.That(_brain.StrainOpens(), Is.False);
            Assert.That(_brain.Phase, Is.EqualTo(phase));
        }

        [Test]
        public void JustUpAgain_ItStandsForAMoment_AndThenEchoesOpenItAnew()
        {
            _config.StalkTime = _config.StalkTimeLate = 4f;
            _config.UnderRange = 0f;
            Started();
            Until(() => _brain.Phase == HeronPhase.Stuck, () => StepAside(South));
            Until(() => _brain.Phase == HeronPhase.Stalk, Players(South));
            Assert.That(_brain.StrainOpens(), Is.False);
            Until(() => _brain.Phase == HeronPhase.Stalk && _brain.PhaseTime > 1.3f, Players(South));
            Assert.That(_brain.StrainOpens(), Is.True);
        }

        [Test]
        public void OneOpening_CostsItNoMoreThanAThird_AndSkipsNoPart([Values(true, false)] bool nearTheNext)
        {
            float before = nearTheNext ? _config.Stages[0] + 0.08f : 1f;
            Started(health: before);
            Until(() => _brain.Phase == HeronPhase.Stuck, () => StepAside(South));
            float cost = _brain.Bears(1f);
            Assert.That(cost, Is.EqualTo(nearTheNext ? 0.08f : _config.OpenMost).Within(0.005f));
            _brain.HealthLeft -= cost;
            Tick(Players(South));
            Assert.That(Count(HeronEventKind.Tears), Is.EqualTo(1));
            Assert.That(_brain.IsOpen, Is.False, "It tears itself loose.");
            Assert.That(_brain.Bears(1f), Is.LessThan(0.005f));
            Until(() => _brain.Phase != HeronPhase.Stuck, Players(South), _config.FreedWarning + 0.1f);
            Tick(Players(South));
            Assert.That(_brain.Stage, Is.EqualTo(nearTheNext ? 1 : 0));
            Assert.That(_brain.Bears(1f), Is.EqualTo(_brain.HealthLeft - _config.Stages[nearTheNext ? 1 : 0]).Within(0.005f), "And from here on it goes on.");
        }

        [Test]
        public void WhoeverDrinks_MayHaveItsBillComing_WithItsWholeWarning([Values(true, false)] bool minds)
        {
            _config.StalkTime = _config.StalkTimeLate = 5f;
            _config.DrinkAnswer = minds ? 1f : 0f;
            Started(together: true);
            List<BossTarget> players = Players(South, West);
            Until(() => _brain.Phase == HeronPhase.Stalk && _brain.PhaseTime > 0.5f, players);
            players[1] = new BossTarget(1, players[1].Position, true, drinking: true);
            Tick(players);
            Assert.That(_brain.Phase, Is.EqualTo(minds ? HeronPhase.Spear : HeronPhase.Stalk));
            if (minds)
            {
                Assert.That(_brain.Marks[0].Target, Is.EqualTo(1));
                Assert.That(_brain.Marks[0].Left, Is.EqualTo(_config.SpearWindup).Within(0.001f));
            }
        }

        [Test]
        public void WhoeverIsDoneBeforeItIsFree_HasDrunkInPeace()
        {
            _config.StalkTime = _config.StalkTimeLate = 5f;
            _config.UnderRange = 0f;
            _config.DrinkAnswer = 1f;
            Started();
            Until(() => _brain.Phase == HeronPhase.Spear, Players(South));
            Tick(new List<BossTarget> { new BossTarget(0, new Vector3(South.x, 0f, South.y), true, drinking: true) });
            Until(() => _brain.Phase == HeronPhase.Stalk && _brain.PhaseTime > 1f, Players(South), 6f);
            Assert.That(_brain.Attacks(HeronAttack.Spear), Is.EqualTo(1));
        }

        [Test]
        public void LaterOn_AStrikeMayHangBack([Values(true, false)] bool later)
        {
            _config.SpearHeld = 1f;
            Started(together: true, health: later ? 0.5f : 1f);
            Until(() => _brain.Phase == HeronPhase.Spear, () => InTheLight(South, West));
            float quicker = later ? _config.SpearQuicker : 1f;
            Assert.That(_brain.Marks[0].Left, Is.EqualTo(_config.SpearWindup * quicker + (later ? _config.SpearHeldFor : 0f)).Within(0.01f));
            Assert.That(_brain.Tell, Is.EqualTo(_brain.Marks[0].Left).Within(0.03f), "However quick it is, nobody gets less than that.");
            Assert.That(_brain.Marks[1].Left - _brain.Marks[0].Left, Is.EqualTo(_config.SpearHold + _config.SpearNext * quicker).Within(0.001f), "One of a round.");
        }

        [Test]
        public void AnEchoTheyBroke_StrikesNobody()
        {
            Started(health: 0.5f);
            PutOutAllButOne();
            Until(() => _brain.Repeats.Count > 0, Players(South));
            _brain.Broken(_brain.Repeats[0]);
            for (float t = 0f; t < _config.RepeatDelay + 0.05f; t += Step)
            {
                Tick(Players(South));
            }

            Assert.That(Count(HeronEventKind.Repeated), Is.Zero);
            Assert.That(_hits.Any(hit => hit.Blow == HeronBlow.Repeat), Is.False);
        }

        // ---- the wing and the lanterns -------------------------------------------------------------------------------------------

        [Test]
        public void ItsWing_PutsOutALantern_AndCatchesWhoeverStandsInItsWay()
        {
            Started();
            List<BossTarget> players = Players(South);
            Until(() => _brain.Attack == HeronAttack.Skim && _brain.Phase == HeronPhase.Land, players);
            Assert.That(Count(HeronEventKind.PutOut), Is.GreaterThanOrEqualTo(1));
            Assert.That(_brain.Burning, Is.EqualTo(4 - Count(HeronEventKind.PutOut)));
            Assert.That(_hits.Count(hit => hit.Blow == HeronBlow.Wing), Is.EqualTo(1), "Once a pass.");
        }

        [Test]
        public void AJump_ClearsTheWing()
        {
            Started();
            Until(() => _brain.Attack == HeronAttack.Skim && _brain.Phase == HeronPhase.Land,
                () => new List<BossTarget> { new BossTarget(0, new Vector3(South.x, _brain.Phase == HeronPhase.Skim ? 1.2f : 0f, South.y), true) });
            Assert.That(_hits.Any(hit => hit.Blow == HeronBlow.Wing), Is.False);
        }

        /// <summary>No parry holds its wing any more (N306): whoever stays clear of it for a whole flight gets their chance as it lands.</summary>
        [Test]
        public void AWingThatCaughtNobody_LetsItLandOffBalance([Values(true, false)] bool together)
        {
            Started(together);
            List<BossTarget> Jumping() => _brain.Phase == HeronPhase.Skim
                ? new List<BossTarget> { new BossTarget(0, new Vector3(South.x, 1.2f, South.y), true), new BossTarget(1, new Vector3(West.x, 1.2f, West.y), true) }
                : Players(South, West);
            Until(() => _brain.Phase == HeronPhase.Reel, Jumping);
            Assert.That(_hits.Any(hit => hit.Blow == HeronBlow.Wing), Is.False);
            Assert.That(Count(HeronEventKind.Stumbles), Is.EqualTo(1));
            Assert.That(_brain.Height, Is.Zero);
            Assert.That(_brain.IsOpen, Is.False, "It stumbles; its bill still has to be held.");
            Assert.That(_brain.Share(fromAbove: false), Is.EqualTo(_config.ReelShare));
            Assert.That(_brain.Share(fromAbove: true), Is.Zero);
            float time = 0f;
            Until(() => _brain.Phase != HeronPhase.Reel, () => { time += Step; return Jumping(); }, 5f);
            Assert.That(time, Is.EqualTo(_config.ReelTime).Within(0.05f));
            Assert.That(_brain.Phase, Is.EqualTo(HeronPhase.Stalk));
            Assert.That(_brain.Position.magnitude, Is.LessThan(Radius));
            Assert.That(Mathf.Min((_brain.Position - South).magnitude, (_brain.Position - West).magnitude), Is.LessThan(6f), "It slid to where somebody can reach it.");
        }

        [Test]
        public void AWingThatCaughtOneOfThem_LandsOnBothFeet()
        {
            Started(together: true);
            Until(() => _brain.Attack == HeronAttack.Skim && _brain.Phase == HeronPhase.Land, Players(South, West));
            Until(() => _brain.Phase == HeronPhase.Stalk, Players(South, West));
            Assert.That(Count(HeronEventKind.Stumbles), Is.Zero);
        }

        [Test]
        public void TheSignOfItsBuffet_CountsDownToIt()
        {
            Started();
            List<BossTarget> Under() => Players(_brain.Position + new Vector2(1f, 0f));
            Until(() => _brain.Phase == HeronPhase.Buffet, Under);
            _hits.Clear();
            float said = _brain.TimeToBuffet(Under()[0].Position), time = 0f;
            Assert.That(_brain.TimeToBuffet(new Vector3(40f, 0f, 0f)), Is.EqualTo(-1f));
            Until(() => _hits.Count > 0, () => { time += Step; return Under(); });
            Assert.That(time, Is.EqualTo(said).Within(0.04f));
        }

        [Test]
        public void TheWingsCue_CountsDownToItsBlow()
        {
            Started();
            List<BossTarget> players = Players(South);
            float said = -1f, since = 0f;
            Until(() => _hits.Any(hit => hit.Blow == HeronBlow.Wing), () =>
            {
                float time = _brain.TimeToWing(players[0].Position);
                said = said < 0f ? time : said;
                since += said >= 0f ? Step : 0f;
                return players;
            });

            Assert.That(said, Is.GreaterThan(_config.ParryCueTime), "Long enough before.");
            Assert.That(since, Is.EqualTo(said).Within(0.06f));
        }

        [Test]
        public void InTheAir_NothingHurtsIt()
        {
            Started();
            Until(() => _brain.Phase == HeronPhase.Fly, Players(South));
            Assert.That(_brain.Share(fromAbove: false), Is.Zero);
            Assert.That(_brain.Share(fromAbove: true), Is.Zero);
        }

        [Test]
        public void WithEveryLanternOut_ItStrikesFromTheDark_AndNothingIsLitForStandingThere([Values(true, false)] bool together)
        {
            Started(together);
            List<BossTarget> players = together ? Players(South, West) : Players(South);
            Until(() => _brain.Phase == HeronPhase.Stalk, players);
            PutOutAll();
            Assert.That(_brain.IsLit(South), Is.False);
            Until(() => _brain.Attack == HeronAttack.Dark && _brain.Phase == HeronPhase.Spear, players);
            int struck = Count(HeronEventKind.Struck);
            Until(() => _brain.Phase != HeronPhase.Spear, players);

            Assert.That(Count(HeronEventKind.Struck) - struck, Is.EqualTo(together ? _config.DarkStrikes : _config.DarkStrikesAlone));
            Tick(players);
            Assert.That(Count(HeronEventKind.Rekindled), Is.Zero);
            Assert.That(_brain.Returning, Is.InRange(0.2f, 0.95f), "But they will come back.");
        }

        [Test]
        public void InTheDark_HoldingItsBill_LightsALanternAtOnce()
        {
            Started();
            PutOutAll();
            Until(() => _brain.Phase == HeronPhase.Stuck, () => StepAside(South));
            Assert.That(_brain.Attack, Is.EqualTo(HeronAttack.Dark));
            Assert.That(Count(HeronEventKind.Rekindled), Is.EqualTo(1));
            Assert.That(_brain.Burning, Is.EqualTo(1));
            Assert.That(_brain.Returning, Is.Zero);
        }

        /// <summary>"As for two", with one there: as many strikes, but nothing that needs a second pair of hands.</summary>
        [Test]
        public void AFightForTwo_CanBeWonByOneAlone_AlsoInTheDark()
        {
            Started(together: true);
            Until(() => _brain.Phase == HeronPhase.Stalk, Players(South));
            PutOutAll();
            Until(() => _brain.Attack == HeronAttack.Dark && _brain.Phase == HeronPhase.Spear, Players(South));
            Assert.That(_brain.Marks.Count, Is.EqualTo(_config.DarkStrikes));
            Assert.That(_brain.AnswersNeeded, Is.EqualTo(_config.DarkAnswersAlone));
            Until(() => _brain.Phase == HeronPhase.Stuck, () => StepAside(South));
            Assert.That(_brain.Catches, Is.EqualTo(1));
            Assert.That(_brain.Burning, Is.EqualTo(1));
        }

        [Test]
        public void Alone_TheDarkIsNoLonger_AlsoInAFightForTwo()
        {
            Started(together: true);
            Until(() => _brain.Phase == HeronPhase.Stalk, Players(South));
            PutOutAll();
            float dark = 0f;
            Until(() => _brain.Burning > 0, () =>
            {
                dark += Step;
                return Players(South);
            }, 20f);
            Assert.That(dark, Is.EqualTo(_config.DarkLastsAlone).Within(0.1f));
        }

        /// <summary>A faster heron must not get faster than anybody can parry: it says how long each wind-up is.</summary>
        [Test]
        public void EveryWindup_SaysHowLongItIs()
        {
            Started(together: true);
            Until(() => _brain.Phase == HeronPhase.Spear, Players(South, West));
            Assert.That(_brain.Tell, Is.EqualTo(_config.SpearWindup).Within(0.01f));
            Until(() => _brain.Strike == 1, Players(South, West));
            Assert.That(_brain.Tell, Is.EqualTo(_config.SpearNext).Within(0.03f));
            Until(() => _brain.Phase == HeronPhase.Stalk, Players(South, West));
            Assert.That(_brain.Tell, Is.Zero);
        }

        [Test]
        public void TheDark_EndsByItself_OneLanternAfterTheOther([Values(true, false)] bool together)
        {
            Started(together);
            List<BossTarget> players = together ? Players(South, West) : Players(South);
            Until(() => _brain.Phase == HeronPhase.Stalk, players);
            PutOutAll();
            float dark = 0f, first = -1f;
            Until(() => _brain.Burning == Lanterns.Length, () =>
            {
                dark += Step;
                first = first < 0f && _brain.Burning > 0 ? dark : first;
                return players;
            }, 20f);

            Assert.That(first, Is.EqualTo(together ? _config.DarkLasts : _config.DarkLastsAlone).Within(0.1f));
            Assert.That(dark - first, Is.EqualTo(_config.ReturnEvery * (Lanterns.Length - 1)).Within(0.1f));
            Assert.That(Count(HeronEventKind.Rekindled), Is.EqualTo(Lanterns.Length));
        }

        [Test]
        public void AsItWakes_ItBlowsOutSomeOfTheLanterns()
        {
            _config.WakeBlows = 2;
            Started();
            Until(() => _brain.Burning < Lanterns.Length, Players(South));
            Assert.That(_brain.PhaseTime, Is.EqualTo(HeronBrain.WakesAt).Within(0.03f), "With its wings, and not before.");
            Until(() => _brain.Phase == HeronPhase.Stalk, Players(South));
            Assert.That(_brain.Burning, Is.EqualTo(Lanterns.Length - 2));
            Assert.That(Count(HeronEventKind.PutOut), Is.EqualTo(2));
        }

        // ---- how it comes ---------------------------------------------------------------------------------------------------

        [Test]
        public void ItComesOutOfTheSky_OnceRoundTheCourt_AndLandsInTheMiddle()
        {
            Started();
            float round = 0f;
            Vector2 last = _brain.Position;
            Until(() => _brain.Phase == HeronPhase.Land, () =>
            {
                Assert.That(_brain.IsThere, Is.False);
                Assert.That(_brain.Share(false), Is.Zero, "Nothing strikes it up there.");
                round += Vector2.Angle(last, _brain.Position);
                last = _brain.Position;
                return Players(South);
            }, 8f);
            Assert.That(round, Is.EqualTo(360f).Within(20f));
            Assert.That(_brain.Position.magnitude, Is.LessThan(0.01f));
            Until(() => _brain.Phase == HeronPhase.Stalk, Players(South), 6f);
            Assert.That(Count(HeronEventKind.Dives), Is.EqualTo(1));
            Assert.That(Count(HeronEventKind.Alighted), Is.EqualTo(1));
            Assert.That(Count(HeronEventKind.Called), Is.EqualTo(1));
            Assert.That(_brain.IsThere, Is.True);
            Assert.That(_hits, Is.Empty);
        }

        [Test]
        public void AfterALostTry_ItOnlyDives([Values(true, false)] bool lost)
        {
            _config.WakeBlows = 2;
            _brain.Begin(brief: lost);
            float took = 0f;
            Until(() => _brain.Phase == HeronPhase.Stalk, () =>
            {
                took += Step;
                return Players(South);
            }, 10f);
            Assert.That(took, lost ? Is.LessThan(2f) : Is.GreaterThan(4f));
            Assert.That(_brain.Burning, Is.EqualTo(Lanterns.Length - 2), "The lanterns go out either way.");
        }

        [Test]
        public void ItsEntrance_CanBeCutShort_AtAnyMoment([Values(0.1f, 1.5f, 3f, 4.2f)] float after)
        {
            _config.WakeBlows = 2;
            Started();
            for (float t = 0f; t < after; t += Step)
            {
                Tick(Players(South));
            }

            _brain.Hurry();
            _brain.Hurry();
            Until(() => _brain.Phase == HeronPhase.Stalk, Players(South), 1.8f);
            Assert.That(_brain.Position.magnitude, Is.LessThan(0.1f));
            Assert.That(_brain.Height, Is.Zero);
            Assert.That(Count(HeronEventKind.Dives), Is.EqualTo(1));
            Assert.That(Count(HeronEventKind.PutOut), Is.EqualTo(2));
        }

        [Test]
        public void TheFewerLanternsBurn_TheLessOfItIsSeen()
        {
            for (int burning = 1; burning <= Lanterns.Length; burning++)
            {
                Assert.That(_config.SeenWith(burning - 1), Is.LessThan(_config.SeenWith(burning)));
            }

            Assert.That(_config.SeenWith(0), Is.Zero, "Nothing with none: only its eyes are left.");
            Assert.That(_config.SeenWith(Lanterns.Length), Is.EqualTo(1f));
        }

        [Test]
        public void ALantern_ShowsItsLight_OnlyRoundItself()
        {
            PutOutAll();
            _brain.Lit(0, true);
            Assert.That(_brain.IsLit(Lanterns[0] + new Vector2(0f, -3f)), Is.True);
            Assert.That(_brain.IsLit(Lanterns[2]), Is.False);
        }

        // ---- the whole of it ---------------------------------------------------------------------------------------------------------

        [Test]
        public void OnItsFeet_ItNeverLeavesTheCourt_AtAnyFrameRate([Values(1f / 30f, 1f / 144f)] float dt)
        {
            Started(together: true, health: 0.2f);
            List<BossTarget> players = Players(new Vector2(11f, 11f), new Vector2(-15f, 3f));
            for (float t = 0f; t < 90f; t += dt)
            {
                _brain.Tick(dt, players);
                Assert.That(_brain.Position.magnitude, Is.LessThan(_brain.IsFlying ? 40f : Radius + 0.02f), $"{_brain.Phase} after {t:F1} s");
                Assert.That(float.IsNaN(_brain.Heading), Is.False);
            }

            Assert.That(_brain.Attacks(HeronAttack.Spear) + _brain.Attacks(HeronAttack.Dark), Is.GreaterThan(3));
            Assert.That(_brain.Attacks(HeronAttack.Skim), Is.GreaterThan(1));
        }

        [Test]
        public void WithNobodyLeft_ItGoesOnWithoutAFault()
        {
            Started(together: true);
            List<BossTarget> players = Players(South, West);
            Until(() => _brain.Phase == HeronPhase.Skim, players);
            var gone = new List<BossTarget> { new BossTarget(0, South, false), new BossTarget(1, West, false) };
            for (int i = 0; i < 1200; i++)
            {
                Tick(gone);
            }

            Assert.That(_brain.Phase, Is.EqualTo(HeronPhase.Stalk));
        }

        [Test]
        public void AfterAWipe_EverythingIsAsItWas()
        {
            Started(health: 0.4f);
            Until(() => _brain.Attack == HeronAttack.Skim && _brain.Phase == HeronPhase.Land, Players(South));
            _brain.Reset();
            Assert.That(_brain.Phase, Is.EqualTo(HeronPhase.Asleep));
            Assert.That(_brain.Burning, Is.EqualTo(4));
            Assert.That(_brain.Position, Is.EqualTo(Vector2.zero));
            Assert.That(_brain.Marks.Count + _brain.Repeats.Count, Is.Zero);
            Assert.That(_brain.Height, Is.Zero);
        }

        // ---- a planted echo -------------------------------------------------------------------------------------------------

        static readonly Vector2 East = new Vector2(9f, -3f);

        [Test]
        public void InTheDark_ItStrikesAtAnEchosLight_AndItsBillSticks([Values(true, false)] bool together)
        {
            Started(together);
            List<BossTarget> players = together ? Players(South, West) : Players(South);
            PutOutAll();
            Until(() => _brain.Phase == HeronPhase.Stalk && _brain.Attack == HeronAttack.Dark, players);
            _events.Clear();
            _hits.Clear();
            _brain.EchoLight = East;
            Until(() => _brain.Phase == HeronPhase.Stuck, players, 6f);
            HeronEvent lured = _events.First(one => one.Kind == HeronEventKind.Lured), fooled = _events.First(one => one.Kind == HeronEventKind.Fooled);
            Assert.That((lured.At - East).magnitude, Is.LessThan(0.05f));
            Assert.That((fooled.At - East).magnitude, Is.LessThan(0.05f));
            Assert.That(_hits.Any(hit => hit.Blow == HeronBlow.Spear), Is.False, "It strikes nobody.");
            Assert.That(_brain.StuckFor, Is.EqualTo(_config.BaitStuck));
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Burning, Is.Zero, "Only the players themselves get a lantern back that way.");
            float open = 0f;
            Until(() => _brain.Phase != HeronPhase.Stuck, () => { open += _brain.IsOpen ? Step : 0f; return players; });
            Assert.That(open, Is.InRange(1.5f, 2.5f));
        }

        [Test]
        public void AnEchosLight_ThatGoesOut_IsStillStruckAt()
        {
            Started();
            List<BossTarget> players = Players(South);
            Until(() => _brain.Phase == HeronPhase.Stalk, players);
            PutOutAll();
            _brain.EchoLight = East;
            Until(() => _brain.Lures == 1, players, 6f);
            _brain.EchoLight = null;
            Until(() => _brain.Phase == HeronPhase.Stuck, players, 4f);
            Assert.That((_events.First(one => one.Kind == HeronEventKind.Fooled).At - East).magnitude, Is.LessThan(0.05f));
        }

        [Test]
        public void WhileALanternBurns_AnEchoIsNoLight()
        {
            Started();
            PutOutAllButOne();
            _brain.EchoLight = East;
            for (int i = 0; i < 600 && _brain.Burning > 0; i++)
            {
                Tick(Players(South));
                Assert.That(_brain.Burning == 0 || _brain.Lures == 0, Is.True);
            }
        }

        [Test]
        public void OnceFooled_ItStrikesAtNoEchoForAWhile()
        {
            Started(together: true);
            List<BossTarget> players = Players(South, West);
            Until(() => _brain.Phase == HeronPhase.Stalk, players);
            float since = 0f;
            Until(() => _brain.Lures == 2, () =>
            {
                since += _brain.Lures == 1 ? Step : 0f;
                PutOutAll();
                _brain.EchoLight = East;
                return players;
            });
            Assert.That(since, Is.GreaterThanOrEqualTo(_config.BaitRest - 0.1f));
        }

        // ---- several attacks in a row (N351) --------------------------------------------------------------------------------

        static readonly float[] Two = { 0f, 1f }, Three = { 0f, 0f, 1f }, Five = { 0f, 0f, 0f, 0f, 1f };

        /// <summary>It is there with rows of this length, and nobody makes it beat its wings out of turn.</summary>
        void StartedInRows(float[] chances, int seed = 1, bool together = false, float health = 1f)
        {
            _config.UnderRange = 0f;
            _brain = new HeronBrain(_config, new RamCourt(Vector2.zero, Radius, new Vector2[0], new float[0], new float[0]), Lanterns, seed);
            _brain.Chain.Set(chances, 0.2f, 0.2f);
            Started(together, health);
        }

        /// <summary>Somebody lights every lantern again at once: the dark never comes.</summary>
        List<BossTarget> InTheLight(params Vector2[] stand)
        {
            for (int i = 0; i < Lanterns.Length; i++)
            {
                _brain.Lit(i, true);
            }

            return Players(stand);
        }

        int AllAttacks => ((HeronAttack[])System.Enum.GetValues(typeof(HeronAttack))).Sum(kind => _brain.Attacks(kind));

        /// <summary>How long it walks about before its next attack begins, once it does.</summary>
        float Rests(System.Func<List<BossTarget>> players)
        {
            Until(() => _brain.Phase == HeronPhase.Stalk, players);
            float rests = 0f;
            Until(() => _brain.Phase != HeronPhase.Stalk, () => { rests += Step; return players(); });
            return rests;
        }

        [Test]
        public void ThreeInARow_EachWithItsWholeWarning_AndThenItRestsLonger([Values(1, 2, 3, 4, 5)] int seed)
        {
            StartedInRows(Three, seed);
            for (int i = 0; i < 7; i++)
            {
                float rests = Rests(() => InTheLight(South));
                Assert.That(rests, Is.EqualTo(i == 0 ? _config.StalkTime : i % 3 == 0 ? _config.StalkTime * 1.4f : 0.2f).Within(0.04f), $"Before attack {i + 1}");
                Assert.That(AllAttacks, Is.EqualTo(i + 1));
                if (_brain.Phase == HeronPhase.Spear)
                {
                    Assert.That(_brain.Tell, Is.EqualTo(_config.SpearWindup).Within(0.01f));
                }
            }
        }

        [Test]
        public void AParryThatHoldsItsBill_EndsItsRow()
        {
            StartedInRows(Five);
            Until(() => Count(HeronEventKind.Struck) == 1, () => InTheLight(South));
            Assert.That(_brain.Chain.IsRunning, Is.True);
            _brain.Answer(parried: true);
            Until(() => _brain.Phase == HeronPhase.Stuck, () => InTheLight(South), 1f);
            Assert.That(_brain.StuckFor, Is.EqualTo(_config.StuckTime));
            Assert.That(_brain.Chain.IsRunning, Is.False);
            Assert.That(Rests(() => InTheLight(South)), Is.EqualTo(_config.StalkTime).Within(0.04f));
        }

        [Test]
        public void GettingOutOfItsWay_HoldsItsBill_OnlyAtTheEndOfItsRow_AndThenForLonger()
        {
            _config.RowSkim = _config.RowBuffet = 0f;
            StartedInRows(Two);
            Until(() => _brain.Phase == HeronPhase.Stuck, () => StepAside(South));
            Assert.That(Count(HeronEventKind.Struck), Is.EqualTo(2));
            Assert.That(Count(HeronEventKind.Answered), Is.EqualTo(2));
            Assert.That(_brain.StuckFor, Is.EqualTo(_config.StuckTime * 1.2f).Within(0.001f));
        }

        [Test]
        public void AWingThatCaughtNobody_MakesItStumble_OnlyAtTheEndOfItsRow([Values(true, false)] bool last)
        {
            _config.RowSpear = _config.RowBuffet = 0f;
            StartedInRows(last ? Two : Three);
            List<BossTarget> Jumping() => new List<BossTarget> { new BossTarget(0, new Vector3(South.x, _brain.Phase == HeronPhase.Skim ? 1.2f : 0f, South.y), true) };
            Until(() => _brain.Attacks(HeronAttack.Skim) == 1 && (_brain.Phase == HeronPhase.Reel || _brain.Phase == HeronPhase.Land && _brain.PhaseTime > 0.5f), Jumping);
            Assert.That(_brain.Phase, Is.EqualTo(last ? HeronPhase.Reel : HeronPhase.Land));
            if (last)
            {
                float reels = 0f;
                Until(() => _brain.Phase != HeronPhase.Reel, () => { reels += Step; return Jumping(); });
                Assert.That(reels, Is.EqualTo(_config.ReelTime * 1.2f).Within(0.05f));
            }
        }

        [Test]
        public void ANewPart_EndsItsRow([Values(true, false)] bool between)
        {
            StartedInRows(Five);
            Until(() => _brain.Chain.IsRunning && _brain.Phase == (between ? HeronPhase.Stalk : HeronPhase.Spear), () => InTheLight(South));
            _brain.HealthLeft = 0.5f;
            Tick(InTheLight(South));
            Assert.That(_brain.Chain.IsRunning, Is.False);
            Assert.That(Rests(() => InTheLight(South)), Is.GreaterThan(Mathf.Lerp(_config.StalkTime, _config.StalkTimeLate, 0.5f) - 0.04f));
        }

        [Test]
        public void WhatItDoesInTheDark_StandsAlone()
        {
            StartedInRows(Five);
            Until(() => _brain.Phase == HeronPhase.Stalk, Players(South));
            PutOutAll();
            Until(() => _brain.Attack == HeronAttack.Dark && _brain.Phase == HeronPhase.Spear, Players(South));
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Assert.That(_brain.Marks.Count, Is.EqualTo(_config.DarkStrikesAlone));
        }

        [Test]
        public void InARow_NeverThreeAlike_NorTwoFlightsRunning_AndOnlyTheFirstRoundIsLong([Values(1, 2, 3)] int seed)
        {
            StartedInRows(Five, seed, together: true, health: 0.2f);
            var row = new List<HeronAttack>();
            int began = 0, longest = 0;
            for (float t = 0f; t < 150f; t += Step)
            {
                Tick(InTheLight(South, West));
                if (AllAttacks == began)
                {
                    continue;
                }

                began = AllAttacks;
                if (_brain.Chain.Begun <= 1)
                {
                    row.Clear();
                }

                row.Add(_brain.Attack);
                longest = Mathf.Max(longest, row.Count);
                string so = string.Join(", ", row);
                int last = row.Count - 1;
                Assert.That(last < 2 || row[last] != row[last - 1] || row[last] != row[last - 2], Is.True, so);
                Assert.That(last < 1 || row[last] != HeronAttack.Skim || row[last - 1] != HeronAttack.Skim, Is.True, so);
                if (_brain.Phase == HeronPhase.Spear)
                {
                    Assert.That(_brain.Marks.Count, last == 0 ? Is.GreaterThan(2) : Is.EqualTo(2), so);
                }
            }

            Assert.That(longest, Is.EqualTo(BossChain.Longest));
        }

        [Test]
        public void WithoutRows_ItRestsAfterEveryAttack()
        {
            _config.UnderRange = 0f;
            Started();
            for (int i = 0; i < 8; i++)
            {
                Assert.That(Rests(() => InTheLight(South)), Is.EqualTo(_config.StalkTime).Within(0.04f));
            }
        }
    }
}
