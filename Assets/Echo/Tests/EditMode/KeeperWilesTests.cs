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
    /// <summary>
    /// What keeps skilled players awake in the Lantern Keeper's fight: blows held back, strings with two endings, an answer for whoever drinks,
    /// an echo of himself at the side; and what the players' own echoes do to him.
    /// </summary>
    public class KeeperWilesTests
    {
        const float Step = 1f / 60f, Radius = 18f;

        LanternKeeperConfig _config;
        KeeperBrain _brain;
        Vector2[] _at;
        bool[] _drinks;
        readonly List<KeeperHit> _hits = new List<KeeperHit>();
        readonly List<KeeperEvent> _events = new List<KeeperEvent>();

        [SetUp]
        public void SetUp()
        {
            Difficulty.Level = DifficultyLevel.AsMany;
            _config = ScriptableObject.CreateInstance<LanternKeeperConfig>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <param name="length">So many attacks each row has, 0 for none at all: then he has no tricks either.</param>
        void Begin(KeeperPart part, int fewer, int length, params Vector2[] players)
        {
            _brain = new KeeperBrain(_config, Radius, 5);
            _brain.SkipTo(part, fewer);
            if (length > 0)
            {
                _brain.Chain.Set(Enumerable.Range(1, BossChain.Longest).Select(i => i == length ? 1f : 0f).ToArray(), 0.2f, 0.2f);
            }

            _at = players;
            _drinks = new bool[players.Length];
            _hits.Clear();
            _events.Clear();
        }

        void Only(KeeperAct act, KeeperPart part, int fewer, params Vector2[] players)
        {
            Begin(part, fewer, 0, players);
            _brain.Wanted = act;
            Until(() => _brain.Act == act, 70f, act.ToString());
            _hits.Clear();
            _events.Clear();
        }

        void Tick()
        {
            _hits.AddRange(_brain.Tick(Step, _at.Select((at, i) => new BossTarget(i, new Vector3(at.x, 0f, at.y), true, drinking: _drinks[i])).ToList()));
            _events.AddRange(_brain.Events);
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

            Assert.Fail($"Never: {what}. {Now()}");
        }

        void For(float time, Action before = null)
        {
            for (float t = 0f; t < time; t += Step)
            {
                before?.Invoke();
                Tick();
            }
        }

        string Now() => $"{_brain.Part} {_brain.Act} {_brain.Time:F2} s at {_brain.Position}, party {string.Join(" ", _at)}";
        bool Said(KeeperEventKind kind) => _events.Any(one => one.Kind == kind);
        static Vector2[] Near => new[] { new Vector2(0f, -5f), new Vector2(3f, -5f) };

        // ---- Their echoes wear him down -------------------------------------------------------------------------------------

        [TestCase(KeeperPart.Pole, KeeperAct.Swing)]
        [TestCase(KeeperPart.Hooks, KeeperAct.Both)]
        [TestCase(KeeperPart.Hooks, KeeperAct.Dance)]
        [TestCase(KeeperPart.Crown, KeeperAct.Flail)]
        [TestCase(KeeperPart.Crown, KeeperAct.Stomp)]
        [TestCase(KeeperPart.Echo, KeeperAct.Palm)]
        [TestCase(KeeperPart.Echo, KeeperAct.Stamp)]
        public void TheirEchoes_StandHimOpen_InTheMiddleOfAnAttack(KeeperPart part, KeeperAct act)
        {
            Only(act, part, 0, Near);
            For(0.3f);
            Assert.That(_brain.Act, Is.EqualTo(act));
            Assert.That(_brain.OpensByStrain());
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Strained));
            Until(() => _brain.IsOpen, 1f, "open");
            Assert.That(_brain.OpenLeft, Is.EqualTo(_config.OpenStrained).Within(0.03f));
            Refuses("open already");
            int pieces = _brain.Pieces;
            Until(() => _brain.Act != KeeperAct.Open, 4f, "shut again");
            Assert.That(_brain.Pieces, Is.EqualTo(pieces), "That alone takes nothing of him");
            Refuses("just getting up");
            Until(() => _brain.CanBeStrained, 5f, "and then once more");
            Assert.That(_brain.OpensByStrain());
        }

        /// <summary>It stays due until he can fall.</summary>
        [Test]
        public void TheirEchoes_Wait_WhileHeChanges_OrIsInTheAir_OrOutside()
        {
            foreach ((KeeperPart part, KeeperAct change) in new[] { (KeeperPart.Pole, KeeperAct.Break), (KeeperPart.Hooks, KeeperAct.Rise) })
            {
                Begin(part, 1, 0, Near);
                Tick();
                _brain.Strike(0, _brain.Forward, false, 90000f, out _);
                Until(() => _brain.Act == change, 4f, change.ToString());
                Refuses("he draws from the crown");
            }

            Begin(KeeperPart.Crown, 1, 0, Near);
            Tick();
            _brain.Strike(0, _brain.Forward, false, 90000f, out _);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.FalseEnd));
            Refuses("he lies there");
            Until(() => _brain.Act == KeeperAct.Tear, 11f, "his echo comes");
            Refuses("it tears itself out");

            Begin(KeeperPart.Echo, 0, 0, Near);
            Tick();
            _brain.Strike(0, _brain.Forward, false, 90000f, out _);
            Until(() => _brain.Act == KeeperAct.Rouse, 4f, "it roars");
            Refuses("it roars");

            Only(KeeperAct.Leap, KeeperPart.Echo, 0, Near);
            Until(() => _brain.Lift > 3f, 3f, "in the air");
            Refuses("in the air");
            Only(KeeperAct.Away, KeeperPart.Echo, 1, Near);
            Until(() => _brain.IsOutside, 3f, "outside");
            Refuses("outside");
        }

        void Refuses(string when)
        {
            KeeperAct act = _brain.Act;
            KeeperOpening opening = _brain.Opening;
            Assert.That(_brain.OpensByStrain(), Is.False, when);
            Assert.That(_brain.Act, Is.EqualTo(act), when);
            Assert.That(_brain.Opening, Is.EqualTo(opening), when);
        }

        [Test]
        public void TheirEchoes_BreakTheirOwnDoubles_AndThatCountsForHalf()
        {
            Only(KeeperAct.Mirror, KeeperPart.Echo, 0, new Vector2(0f, -8f), new Vector2(5f, -8f));
            Until(() => _brain.Mirrors.Count > 0, 2f, "they come");
            foreach (KeeperMirror mirror in _brain.Mirrors.ToArray())
            {
                Assert.That(_brain.BreakMirror(mirror.Number));
                Assert.That(mirror.Broken);
                Assert.That(_brain.BreakMirror(mirror.Number), Is.False, "Only once");
            }

            Until(() => _brain.Act != KeeperAct.Mirror, 4f, "over");
            Assert.That(_hits, Is.Empty, "What is broken strikes nobody");
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Open));
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.HalfMirrored), "All of it is only for a parry");
        }

        [Test]
        public void TheirEchoes_BreakTheEchoOfABeatenBoss_ButOnlyAParryOpensTheGreatOne()
        {
            Only(KeeperAct.Call, KeeperPart.Echo, 0, Near);
            Until(() => _brain.Pasts.Count > 0, 4f, "one comes");
            int number = _brain.Pasts[0].Number, opened = _brain.Times(KeeperOpening.HalfMirrored);
            _brain.Wanted = KeeperAct.Bind; // it can't do that here
            Assert.That(_brain.BreakPast(number));
            Assert.That(_brain.BreakPast(number), Is.False, "Only once");
            Assert.That(_brain.Pasts[0].Broken);
            For(3f);
            Assert.That(_hits, Is.Empty);
            Assert.That(_brain.Times(KeeperOpening.HalfMirrored), Is.EqualTo(opened));
        }

        // ---- Held back ------------------------------------------------------------------------------------------------------

        [TestCase(KeeperPart.Pole, 1)]
        [TestCase(KeeperPart.Hooks, 0)]
        [TestCase(KeeperPart.Crown, 0)]
        [TestCase(KeeperPart.Echo, 0)]
        public void ABlowHeldBack_ComesLater_AndItsSignCountsDownToItAllTheSame(KeeperPart part, int fewer)
        {
            _config.HoldsBack = 1f;
            _config.SwingDrops = _config.DanceSnatches = _config.FlailBreaks = 0f;
            Begin(part, fewer, 1, Near);
            var held = new List<float>();
            var broken = new List<string>();
            var great = new[] { KeeperBlow.Lantern, KeeperBlow.Drop, KeeperBlow.LastCut, KeeperBlow.Flail, KeeperBlow.Crush };
            float now = 0f, holds = 0f, due = -1f;
            int who = -1, told = 0;
            For(300f, () =>
            {
                now += Step;
                if (_brain.IsHolding)
                {
                    holds += Step;
                    who = _brain.TargetId;
                    float left = due < 0f ? Mathf.Max(_brain.OwnBlow(who, _at[who]), _brain.TimeToHeavy(who, _at[who])) : -1f;
                    if (left > 0f)
                    {
                        due = now + left;
                        told++;
                    }
                }
                else if (holds > 0f)
                {
                    held.Add(holds);
                    holds = 0f;
                }

                // The great echo's lantern says by itself when it is down.
                bool comes = _hits.Any(hit => hit.Id == who && great.Contains(hit.Blow)) || _brain.Events.Any(one => one.Kind == KeeperEventKind.RingSent);
                if (due > 0f && (comes || now > due + 0.06f))
                {
                    if (!comes || Mathf.Abs(now - due) > 0.06f)
                    {
                        broken.Add($"{_brain.Act} {_brain.Time:F2}: {now - due:F2} s off");
                    }

                    due = -1f;
                }

                _hits.Clear();
            });
            Assert.That(held, Is.Not.Empty);
            Assert.That(held, Is.All.InRange(_config.HoldsFor.x - 2f * Step, _config.HoldsFor.y + 2f * Step));
            Assert.That(told, Is.GreaterThan(0));
            Assert.That(broken.Count, Is.LessThanOrEqualTo(told / 8), $"{told} times: {string.Join(", ", broken)}");
        }

        [Test]
        public void AtFirst_HeHoldsNothingBack()
        {
            _config.HoldsBack = 1f;
            Begin(KeeperPart.Pole, 0, 1, Near);
            For(60f, () => Assert.That(_brain.IsHolding, Is.False, Now()));
        }

        // ---- Strings with two endings ---------------------------------------------------------------------------------------

        /// <summary>What he went straight over to from another attack.</summary>
        HashSet<(KeeperAct From, KeeperAct To)> Turns(KeeperPart part, int length, float time)
        {
            Begin(part, 0, length, Near);
            var turns = new HashSet<(KeeperAct, KeeperAct)>();
            KeeperAct was = _brain.Act;
            For(time, () =>
            {
                if (_brain.Act != was)
                {
                    turns.Add((was, _brain.Act));
                    was = _brain.Act;
                }

                if (_brain.Act == KeeperAct.Dance && _config.DanceSnatches >= 1f && length > 0 && _brain.Time >= KeeperMoves.Dance[1].x)
                {
                    Assert.That(_brain.OwnBlow(0, _at[0]), Is.LessThanOrEqualTo(0f), "No sign for a cut that never comes");
                }
            });
            return turns;
        }

        [Test]
        public void ASwing_ComesBack_OrTurnsIntoTheBlowFromAbove()
        {
            _config.SwingDrops = 1f;
            HashSet<(KeeperAct, KeeperAct)> turns = Turns(KeeperPart.Pole, 1, 60f);
            Assert.That(turns, Has.Member((KeeperAct.Swing, KeeperAct.Drop)));
            Assert.That(turns, Has.No.Member((KeeperAct.Swing, KeeperAct.SwingBack)));
            _config.SwingDrops = 0f;
            turns = Turns(KeeperPart.Pole, 1, 60f);
            Assert.That(turns, Has.Member((KeeperAct.Swing, KeeperAct.SwingBack)));
            Assert.That(turns, Has.No.Member((KeeperAct.Swing, KeeperAct.Drop)));
        }

        [Test]
        public void TheDance_EndsWithItsLastCut_OrWithTheChainOffTheFloor()
        {
            _config.DanceSnatches = 1f;
            Assert.That(Turns(KeeperPart.Hooks, 1, 90f), Has.Member((KeeperAct.Dance, KeeperAct.Snatch)));
            _config.DanceSnatches = 0f;
            Assert.That(Turns(KeeperPart.Hooks, 1, 90f), Has.No.Member((KeeperAct.Dance, KeeperAct.Snatch)));
        }

        [Test]
        public void TheStrokes_BreakOff_IntoHisFootOrHisLeap()
        {
            _config.FlailBreaks = 1f;
            HashSet<(KeeperAct, KeeperAct)> turns = Turns(KeeperPart.Crown, 1, 600f);
            Assert.That(turns, Has.Member((KeeperAct.Flail, KeeperAct.Stomp)));
            Assert.That(turns, Has.Member((KeeperAct.Flail, KeeperAct.Pounce)));
        }

        /// <summary>Where a test has asked for attacks that stand alone there is none of all that.</summary>
        [Test]
        public void WithoutRows_HeHasNoTricks([Values] KeeperPart part)
        {
            _config.HoldsBack = _config.SwingDrops = _config.DanceSnatches = _config.FlailBreaks = 1f;
            Begin(part, 0, 0, Near);
            _brain.HasEchoes = true;
            For(60f, () =>
            {
                Assert.That(_brain.IsHolding, Is.False);
                Assert.That(_brain.Self, Is.Null);
            });
            Assert.That(_brain.Times(KeeperAct.Cast) + _brain.Times(KeeperAct.Fetch) + _brain.Times(KeeperAct.Rake), Is.Zero);
        }

        // ---- Whoever drinks -------------------------------------------------------------------------------------------------

        [TestCase(KeeperPart.Pole, 3f, KeeperAct.Drop)]
        [TestCase(KeeperPart.Pole, 6f, KeeperAct.Cast)]
        [TestCase(KeeperPart.Hooks, 3f, KeeperAct.Dance)]
        [TestCase(KeeperPart.Hooks, 7f, KeeperAct.Fetch)]
        [TestCase(KeeperPart.Crown, 5f, KeeperAct.Pounce)]
        [TestCase(KeeperPart.Echo, 8f, KeeperAct.Palm)]
        public void WhoeverDrinksBeforeHim_GetsAnAnswer_WithItsWholeWarning(KeeperPart part, float far, KeeperAct answer)
        {
            foreach (float often in new[] { 1f, 0f })
            {
                _config.AnswersDrink = often;
                Begin(part, 0, 1, Vector2.zero, new Vector2(9f, 9f));
                _at[0] = _brain.Position + _brain.Forward * far;
                Tick();
                _drinks[0] = true;
                For(0.1f);
                Assert.That(_brain.Act, Is.EqualTo(often > 0f ? answer : KeeperAct.Stalk));
                if (often > 0f)
                {
                    Assert.That(_brain.TargetId, Is.Zero);
                    _hits.Clear();
                    Until(() => _hits.Any(hit => hit.Id == 0), 3f, "it reaches them");
                    Assert.That(_brain.Time, Is.GreaterThan(BossNumbers.ShortestTell));
                }
            }
        }

        [Test]
        public void WhoeverDrinksBehindHisBack_IsLeftInPeace([Values(KeeperPart.Pole, KeeperPart.Hooks, KeeperPart.Crown)] KeeperPart part)
        {
            _config.AnswersDrink = 1f;
            Begin(part, 0, 1, Vector2.zero, new Vector2(0f, -10f));
            _at[0] = _brain.Position - _brain.Forward * 4f;
            Tick();
            _drinks[0] = true;
            For(0.1f);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Stalk));
        }

        // ---- An echo of himself ---------------------------------------------------------------------------------------------

        [Test]
        public void HisEcho_ComesWithinTheFirstTwoRows_AndTheFirstTimeOutOfHim([Values(KeeperPart.Hooks, KeeperPart.Crown)] KeeperPart part, [Values(1, 2)] int players)
        {
            Begin(part, 0, 3, Near.Take(players).ToArray());
            _brain.HasEchoes = true;
            int attacks = 0;
            Until(() => _brain.Self != null, 50f, "it comes", () => attacks += _brain.Events.Count(one => one.Kind == KeeperEventKind.Winds));
            Assert.That(attacks, Is.LessThanOrEqualTo(7));
            Assert.That(Said(KeeperEventKind.SelfCame));
            Assert.That((_brain.Self.At - _brain.Position).magnitude, Is.LessThan(0.2f));
            Assert.That(_brain.Self.StrikesAt, Is.GreaterThanOrEqualTo(_config.SelfForms - 0.001f), "They see it in time");
        }

        /// <summary>It goes for the other one, or comes before or after him: never do both strike the same one in the same moment. And its sign tells the truth.</summary>
        [Test]
        public void HisEcho_NeverStrikesSomebodyTogetherWithHim([Values(KeeperPart.Hooks, KeeperPart.Crown)] KeeperPart part, [Values(1, 2)] int players)
        {
            Vector2[] posts = new[] { new Vector2(-4f, -3f), new Vector2(4f, -3f) }.Take(players).ToArray();
            Begin(part, 0, 3, posts.ToArray());
            _brain.HasEchoes = true;
            var own = new List<(int Id, float Time, KeeperBlow Blow)>();
            var its = new List<(int Id, float Time, KeeperBlow Blow)>();
            var due = new float[players];
            float now = 0f;
            int told = 0, kept = 0;
            For(180f, () =>
            {
                now += Step;
                foreach (KeeperHit hit in _hits)
                {
                    bool self = hit.Blow == KeeperBlow.Self || hit.Blow == KeeperBlow.SelfDrop;
                    if (self || hit.Blow != KeeperBlow.Lamp && hit.Blow != KeeperBlow.Pull)
                    {
                        (self ? its : own).Add((hit.Id, now, hit.Blow));
                    }

                    if (self && due[hit.Id] > 0f)
                    {
                        kept += Mathf.Abs(now - due[hit.Id]) < 0.06f ? 1 : 0;
                        due[hit.Id] = 0f;
                    }
                }

                _hits.Clear();
                for (int i = 0; i < players; i++)
                {
                    // They go back to their posts when something has dragged them away.
                    _at[i] = _brain.PullOn(i) == Vector2.zero ? Vector2.MoveTowards(_at[i], posts[i], 4f * Step) : _at[i];
                    float left = Mathf.Max(_brain.TimeToSelf(i, _at[i], heavy: false), _brain.TimeToSelf(i, _at[i], heavy: true));
                    if (left > 0f && left < 0.1f && due[i] <= 0f)
                    {
                        due[i] = now + left;
                        told++;
                    }
                }
            });
            Assert.That(_brain.SelvesCame, Is.GreaterThan(2));
            Assert.That(its, Is.Not.Empty);
            foreach ((int id, float time, KeeperBlow blow) in its)
            {
                string together = string.Join(", ", own.Where(one => one.Id == id && Mathf.Abs(one.Time - time) < 0.2f).Select(one => $"{one.Blow} {one.Time - time:F2} s after"));
                Assert.That(together, Is.Empty, $"{blow} at {time:F1} s");
            }

            Assert.That(kept, Is.GreaterThanOrEqualTo(told * 0.9f), $"{kept} of {told}");
        }

        [Test]
        public void HisEcho_BreaksOnAParry_OrOnAnEchoOfTheirs_AndHeGoesOn([Values] bool parried)
        {
            Begin(KeeperPart.Hooks, 0, 3, Near);
            _brain.HasEchoes = true;
            Until(() => _brain.Self != null, 50f, "it comes");
            KeeperAct act = _brain.Act;
            if (parried)
            {
                _brain.Parried(KeeperBlow.Self, 0);
            }
            else
            {
                _brain.BreakSelf();
            }

            Assert.That(_brain.Self, Is.Null);
            Assert.That(_brain.Events.Any(one => one.Kind == KeeperEventKind.SelfBreaks));
            Assert.That(_brain.Act, Is.EqualTo(act), "That doesn't open him");
            _hits.Clear();
            For(_config.SelfRest - 0.1f, () => Assert.That(_brain.Self, Is.Null, "And for a while none comes"));
            Assert.That(_hits.Any(hit => hit.Blow == KeeperBlow.Self || hit.Blow == KeeperBlow.SelfDrop), Is.False);
        }

        [Test]
        public void HisEcho_StaysAway_WhileTwoFoesFightForHim_AndInHisFirstPart()
        {
            Begin(KeeperPart.Crown, 0, 3, Near);
            _brain.HasEchoes = true;
            _brain.Guests = 2;
            For(60f);
            Assert.That(_brain.SelvesCame, Is.Zero);
            Begin(KeeperPart.Pole, 0, 3, Near);
            _brain.HasEchoes = true;
            For(60f);
            Assert.That(_brain.SelvesCame, Is.Zero);
        }

        /// <summary>It is a memory: what it does he has done, and it comes from where he did it.</summary>
        [Test]
        public void HisEcho_RepeatsWhatHeDid_FromWhereHeDidIt()
        {
            Begin(KeeperPart.Pole, 1, 1, Near);
            _brain.HasEchoes = true;
            var deeds = new Dictionary<KeeperSelfKind, Vector2>();
            Until(() => deeds.Count == 2 && _brain.Act == KeeperAct.Stalk, 90f, "a swing and a blow from above", () =>
            {
                if (_brain.Events.Any(one => one.Kind == KeeperEventKind.LanternSwept))
                {
                    deeds[KeeperSelfKind.Swing] = _brain.Position;
                }
                else if (_brain.Act == KeeperAct.Drop && _brain.Events.Any(one => one.Kind == KeeperEventKind.Came))
                {
                    deeds[KeeperSelfKind.Drop] = _brain.Position;
                }
            });
            _brain.Strike(0, _brain.Forward, false, 90000f, out _);
            Until(() => _brain.Part == KeeperPart.Hooks && _brain.Act == KeeperAct.Stalk, 9f, "he has the hooks");
            int fromThere = 0, all = 0, last = -1;
            For(120f, () =>
            {
                KeeperSelf self = _brain.Self;
                if (self == null || self.Number == last)
                {
                    return;
                }

                last = self.Number;
                all++;
                bool there = (self.At - deeds[self.Kind]).magnitude < 0.2f;
                fromThere += there ? 1 : 0;
                Assert.That(there || (self.At - _brain.Position).magnitude < 0.2f, $"{self.Kind} at {self.At}");
            });
            Assert.That(all, Is.GreaterThan(2));
            Assert.That(fromThere, Is.GreaterThan(0));
        }

        // ---- The great echo -------------------------------------------------------------------------------------------------

        /// <summary>It comes down no further than <c>LeapFar</c> from its place: whoever stands out at the rim gets something that reaches them.</summary>
        [TestCase(-17f, false)]
        [TestCase(-4f, true)]
        public void TheGreatEcho_LeapsOnlyAtWhomItCanComeDownOn(float north, bool leaps)
        {
            Begin(KeeperPart.Echo, 0, 0, new Vector2(0f, north));
            For(90f);
            Assert.That(_brain.Times(KeeperAct.Leap) > 0, Is.EqualTo(leaps));
            Assert.That(_hits.Count, Is.GreaterThan(3));
        }
    }
}
