using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>How it holds its own against several who know each other well (N414), and what their echoes do to it (N427).</summary>
    public partial class DoubleBrainTests
    {
        static readonly float[] Charger = Shares((GuardMove.ChargedHeavy, 1f)), Cutter = Shares((GuardMove.LightCombo, 1f));

        /// <summary>It has its tricks, but none of them comes by itself: each test asks for the one it is about.</summary>
        void Tricky()
        {
            _brain.Tricks = 1f;
            _config.HunterChance = _config.CounterChance = _config.StanceChance = _config.StanceAnyway = _config.StanceGoesOn = 0f;
            _config.PairChance = _config.EchoMore = _config.StruckChance = _config.QuoteChance = _config.OtherChance = _config.DrinkChance = 0f;
            _config.HeavyEndChance = _config.FourthChance = _config.HoldChance = _config.LateChance = 0f;
            _config.BothAtOneChance = _config.ChangeOverChance = 0f;
            _config.ThrownFrom = 99f;
        }

        Vector2 Front => _brain.Body.At + _brain.Body.Forward * 1.2f;
        Vector2 Behind => _brain.Body.At - _brain.Body.Forward * 1.2f;

        bool Told(DoubleEventKind kind) => _told.Any(one => one.Kind == kind);

        /// <summary>An attack of its own begins: which one.</summary>
        DoubleStroke UntilItBegins(float most = 20f)
        {
            _told.Clear();
            Until(() => _told.Any(one => one.Kind == DoubleEventKind.Began && one.Who.IsBody), most, "It attacks");
            return _brain.Body.Stroke;
        }

        DoubleWound EchoHits(GuardMove move, float damage, Vector2 from) => _brain.Strike(0, move, 0, damage, from, move != GuardMove.LightCombo, 0f, _now, echo: true);

        /// <summary>Blows of the double and of an echo on the same player at the same moment.</summary>
        int Clashes(List<(float at, int id, DoubleFighter by)> blows) =>
            blows.Count(own => own.by.IsBody && blows.Any(other => !other.by.IsBody && other.id == own.id && Mathf.Abs(other.at - own.at) < 0.1f));

        void StepAndNote(List<(float at, int id, DoubleFighter by)> blows)
        {
            _hits.Clear();
            Step();
            blows.AddRange(_hits.Select(hit => (_now, hit.Id, hit.By)));
        }

        // ---- One opening isn't the whole fight -------------------------------------------------------------------------------

        [Test]
        public void NoBlowSkipsAPart()
        {
            Fight(ComboLover, Jumper);
            UntilOpen();
            Hit(0, GuardMove.Heavy, 9999f, Front);
            Assert.That(_brain.Part, Is.EqualTo(2));
            Assert.That(_brain.Health, Is.EqualTo(_brain.MaxHealth * _config.SecondPart).Within(0.1f));
            Hit(0, GuardMove.Heavy, 9999f, Front);
            Assert.That(_brain.Part, Is.EqualTo(3));
            Assert.That(_brain.Health, Is.EqualTo(_brain.MaxHealth * _config.ThirdPart).Within(0.1f));
            Hit(0, GuardMove.Heavy, 9999f, Front);
            Assert.That(_brain.IsDown, Is.True);
        }

        void HadEnough()
        {
            Fight(ComboLover, Jumper);
            Tricky();
            UntilOpen();
            for (int i = 0; i < 200 && _brain.IsOpen; i++)
            {
                Hit(i % 2, (GuardMove)(i % 7), 10f, Front);
            }
        }

        [Test]
        public void OneOpeningCostsItOnlySoMuch_ThenItChangesPlacesWithAnEcho()
        {
            HadEnough();
            Vector2 was = _brain.Body.At;
            float lost = 1f - _brain.Health / _brain.MaxHealth;
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Change));
            Assert.That(lost, Is.InRange(_config.OpeningBears, _config.OpeningBears + 0.03f));
            Assert.That(_brain.GiveWay(), Is.False, "Nothing opens it on its way");
            Assert.That(_brain.Helper, Is.Not.Null);
            Vector2 to = _brain.Helper.At;
            Assert.That((to - was).magnitude, Is.GreaterThan(4f), "Away from them");
            Until(() => Told(DoubleEventKind.Changed), _config.SwapTime + 0.1f, "They change places");
            Assert.That((_brain.Body.At - to).magnitude, Is.LessThan(0.3f));
            Assert.That(_brain.Planted.Concat<object>(_brain.Playing).Count(), Is.EqualTo(1), "Its echo stands among them");
            Until(() => Told(DoubleEventKind.EchoPlays), 3f, "And strikes there");
            Assert.That((_told.Last(one => one.Kind == DoubleEventKind.EchoPlays).At - was).magnitude, Is.LessThan(0.5f));
        }

        [Test]
        public void WhoeverGetsTheEchoFirst_KeepsItThere([Values] bool echo)
        {
            HadEnough();
            Vector2 was = _brain.Body.At;
            _brain.StrikeEcho(_brain.Helper, 0, GuardMove.Heavy, 0, 10f, _now, echo);
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Open));
            Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.FoiledOpen));
            Assert.That(_brain.Helper, Is.Null);
            for (float t = 0f; t < 1f; t += Tick)
            {
                Step();
            }

            Assert.That(_brain.Body.At, Is.EqualTo(was));
            Assert.That(Told(DoubleEventKind.Changed), Is.False);
        }

        [Test]
        public void WithoutTricks_AnOpeningIsAnOpening()
        {
            Fight(ComboLover, Jumper);
            UntilOpen();
            for (int i = 0; i < 30; i++)
            {
                Hit(i % 2, (GuardMove)(i % 7), 10f, Front);
            }

            Assert.That(_brain.IsOpen, Is.True);
        }

        [Test]
        public void ItsSwordHoldsLonger_AfterItWasKnockedAside()
        {
            Fight(ComboLover, Jumper);
            Step();
            DoubleWound first = Hit(0, GuardMove.LightCombo, 10f, Front);
            float each = _brain.Strain / first.Damage;
            for (int i = 0; i < 100 && !_brain.IsOpen; i++)
            {
                Hit(i % 2, (GuardMove)(i % 7), 15f, Front);
            }

            Assert.That(_brain.IsOpen, Is.True, "Knocked aside");
            Until(() => _brain.Body.Act == DoubleAct.Stalk, 10f, "On its feet again");
            DoubleWound second = Hit(0, GuardMove.LightCombo, 10f, Front);
            Assert.That(each / (_brain.Strain / second.Damage), Is.EqualTo(1f + _config.SwordLearns).Within(0.01f));
        }

        // ---- The same thing twice --------------------------------------------------------------------------------------------

        void UntilItCharges() => Until(() => _brain.Body.Act == DoubleAct.Attack && _brain.Body.Stroke.CanBeBroken && _brain.Body.Stroke.Time > 0.3f, 60f, "It charges");

        [Test]
        public void WhoeverBrokeItsCharge_FindsBladesInFrontOfTheNext()
        {
            Fight(Charger, Charger);
            Tricky();
            UntilItCharges();
            Assert.That(_brain.Body.Stroke.IsGuarded, Is.False);
            Assert.That(Hit(0, GuardMove.Heavy, 10f, Front).Taken, Is.EqualTo(DoubleTaken.BrokeCharge));
            UntilItCharges();
            Assert.That(_brain.Body.Stroke.IsGuarded, Is.True, "Its fence stands in front of it");
            Assert.That(Hit(0, GuardMove.Heavy, 10f, Front).Taken, Is.EqualTo(DoubleTaken.Answered));
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Riposte));
            UntilItCharges();
            Assert.That(_brain.Body.Stroke.IsGuarded, Is.False, "Only the one after it");
        }

        [Test]
        public void TheBladesInFrontOfItsCharge_StopNoEcho_AndNobodyBehindIt([Values] bool echo)
        {
            Fight(Charger, Charger);
            Tricky();
            UntilItCharges();
            Hit(0, GuardMove.Heavy, 10f, Front);
            UntilItCharges();
            Assert.That(_brain.Body.Stroke.IsGuarded, Is.True);
            DoubleWound wound = echo ? EchoHits(GuardMove.Heavy, 10f, Front) : Hit(0, GuardMove.Heavy, 10f, Behind);
            Assert.That(wound.Taken, Is.EqualTo(DoubleTaken.BrokeCharge));
        }

        [Test]
        public void ItsComboHasThreeEnds_AndEachMeetsWhoeverStandsThere([Values] DoubleEnding ending)
        {
            foreach (float distance in new[] { 1.3f, _config.LightCombo.From })
            {
                List<float> met = Play(GuardMove.LightCombo, _ => new Vector2(0f, distance), out DoubleStroke stroke, ending: ending);
                Assert.That(met.Count, Is.EqualTo(stroke.AllBlows.Length), $"from {distance} m");
                DoubleBlow last = stroke.AllBlows[stroke.AllBlows.Length - 1];
                Assert.That(stroke.AllBlows.Count(blow => blow.Opens), Is.EqualTo(ending == DoubleEnding.Heavy ? 0 : 1));
                Assert.That(last.Opens, Is.EqualTo(ending != DoubleEnding.Heavy), "Only the last one opens it");
                Assert.That(last.Parryable, Is.EqualTo(ending != DoubleEnding.Heavy));
                Assert.That(last.At - stroke.AllBlows[stroke.AllBlows.Length - 2].At, Is.GreaterThanOrEqualTo(0.45f), "Time to see it");
            }

            Assert.That(new DoubleStroke(_config, GuardMove.LightCombo, DoubleRhythm.Plain, 0, 0, ending: ending).AllBlows.Length, Is.EqualTo(ending == DoubleEnding.Fourth ? 4 : 3));
        }

        [Test]
        public void AfterAParriedThirdCut_AFourthFollowsTheNextTime()
        {
            Fight(Cutter, Cutter);
            Tricky();
            DoubleHit Cut(int which)
            {
                _hits.Clear();
                Until(() => _hits.Any(hit => hit.By == _brain.Body && hit.Stroke == _brain.Body.Stroke && hit.Stroke.Move == GuardMove.LightCombo && hit.Blow == which), 60f, "It lands");
                return _hits.Last(hit => hit.By == _brain.Body && hit.Blow == which);
            }

            _brain.Parried(Cut(2));
            Assert.That(_brain.IsOpen, Is.True);
            DoubleHit third = Cut(2);
            Assert.That(third.Stroke.Ending, Is.EqualTo(DoubleEnding.Fourth));
            _brain.Parried(third);
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Attack), "That one wasn't the last");
            _brain.Parried(Cut(3));
            Assert.That(_brain.IsOpen, Is.True, "This one was");
        }

        [Test]
        public void LaterItHoldsWhatItDoesMostBack()
        {
            Fight(ComboLover, ComboLover);
            Tricky();
            _config.HoldChance = 1f;
            HurtTo(0.6f);
            int held = 0;
            for (float t = 0f; t < 60f; t += Tick)
            {
                Step();
                foreach (DoubleStroke stroke in _brain.Events.Where(one => one.Kind == DoubleEventKind.Began && one.Who.IsBody).Select(one => one.Who.Stroke))
                {
                    float later = stroke.Windup - _config.For(stroke.Move).Windup;
                    Assert.That(Mathf.Min(Mathf.Abs(later), Mathf.Abs(later - _config.HeldBack)), Is.LessThan(0.001f), "As usual, or so much later");
                    held += later > 0.1f ? 1 : 0;
                    Assert.That(later > 0.1f && stroke.Move != _brain.Hand(stroke.Style).Attacks[0], Is.False, "Only what it does most");
                }
            }

            Assert.That(held, Is.GreaterThan(2));
        }

        // ---- All of them at once ---------------------------------------------------------------------------------------------

        [Test]
        public void WhoeverStrikesItsBackWhileItAttacksAnother_IsNext()
        {
            Fight(ComboLover, Jumper);
            Tricky();
            Until(() => _brain.Body.Act == DoubleAct.Attack && _brain.Body.Stroke.Time > 0.1f && _brain.CanBeReached, 20f, "It attacks");
            int other = 1 - _brain.Body.Stroke.Target;
            for (int i = 0; i < _config.BackBears; i++)
            {
                Assert.That(Hit(other, GuardMove.Heavy, 1f, Behind).Taken, Is.EqualTo(DoubleTaken.Cut));
            }

            Assert.That(UntilItBegins(8f).Target, Is.EqualTo(other));
            Assert.That(Told(DoubleEventKind.Opened), Is.False, "Without an opening between");
            UntilOpen();
        }

        [Test]
        public void InTheMiddleOfARow_ItTurnsToSomebodyElse()
        {
            Fight(ComboLover, ComboLover);
            Move(0, new Vector2(-2f, -5f));
            Move(1, new Vector2(2f, -5f));
            Tricky();
            _config.OtherChance = 1f;
            _brain.Chain.Set(new[] { 0f, 0f, 0f, 0f, 1f }, 0.2f, 0.2f);
            _told.Clear();
            Until(() => Told(DoubleEventKind.Opened), 40f, "A whole row");
            int[] targets = _told.Where(one => one.Kind == DoubleEventKind.Began && one.Who.IsBody).Select(one => one.Stroke.Target).ToArray();
            Assert.That(targets.Distinct().Count(), Is.EqualTo(2));
        }

        [Test]
        public void WhoeverDrinksNearIt_IsAnswered_AndFarAwayTheyMay([Values] bool near)
        {
            Fight(ComboLover, ComboLover);
            Tricky();
            _config.DrinkChance = 1f;
            Until(() => _brain.Body.Act == DoubleAct.Stalk && _brain.Body.Time > 0.1f, 5f, "On its feet");
            int first = _brain.Body.Target, other = 1 - first;
            Vector2 off = (_foes[other].At - _brain.Body.At).normalized;
            _foes[other] = new DoubleFoe(other, _brain.Body.At + off * (near ? 5f : _config.DrinkReach + 4f), drinks: true);
            DoubleStroke stroke = UntilItBegins(8f);
            Assert.That(stroke.Target, Is.EqualTo(near ? other : first));
            Assert.That(stroke.Windup, Is.GreaterThanOrEqualTo(0.45f), "With all its warning");
        }

        [Test]
        public void WhoeverKeepsFarAway_ItIsThrownAt()
        {
            Fight(ComboLover, Jumper);
            Tricky();
            _config.ThrownFrom = 6.5f;
            Move(0, new Vector2(0f, -16f));
            Move(1, new Vector2(1.5f, -16f));
            _brain.Stand(new Vector2(0f, 15f), 180f);
            _brain.Begin();
            _told.Clear();
            Until(() => Told(DoubleEventKind.Calls), 4f, "An echo steps out behind it");
            Assert.That(_brain.Helper.Helps, Is.EqualTo(DoubleHelp.Thrown));
            Vector2 from = _brain.Body.At;
            float called = _now;
            Until(() => _told.Any(one => one.Kind == DoubleEventKind.Landed && one.Who.IsBody), 4f, "It comes down");
            Assert.That((_brain.Body.At - from).magnitude, Is.GreaterThan(7f));
            Assert.That(_now - called, Is.GreaterThan(_config.CallTime + 0.6f), "One sees it coming");
        }

        // ---- Together with an echo -------------------------------------------------------------------------------------------

        [Test]
        public void TheSecondPartBeginsWithAPair_TheEchoRightAfterItsOwnLastBlow_FromTheOtherSide()
        {
            Fight(ComboLover, ComboLover);
            Tricky();
            HurtTo(0.6f);
            DoubleStroke own = UntilItBegins();
            DoublePlanted partner = _brain.Planted.Single(one => one.Paired);
            Assert.That(partner.Out.HasValue && (partner.Out.Value - _brain.Body.At).magnitude < 0.5f, Is.True, "It steps out of it");
            float lands = partner.In + partner.Of.Windup, last = own.AllBlows[own.AllBlows.Length - 1].At;
            Assert.That(lands, Is.GreaterThanOrEqualTo(0.6f), "Everybody has seen it by then");
            Assert.That(lands - last, Is.InRange(_config.PairApart - 0.05f, _config.PairApart + 0.35f));
            Vector2 prey = _foes[partner.Of.Target].At;
            Assert.That(Vector2.Dot(partner.At - prey, _brain.Body.At - prey), Is.LessThan(0f), "From the other side");
            var blows = new List<(float, int, DoubleFighter)>();
            for (float t = 0f; t < 4f; t += Tick)
            {
                StepAndNote(blows);
            }

            Assert.That(blows.Any(one => !one.Item3.IsBody), Is.True, "It meets somebody who only stands there");
            Assert.That(Clashes(blows), Is.Zero);
        }

        [Test]
        public void Alone_ItsEchoWaitsUntilItsOwnStrokeIsOver()
        {
            Fight(ComboLover);
            Tricky();
            _config.PairChance = 1f;
            HurtTo(0.6f);
            DoubleStroke own = UntilItBegins();
            Assert.That(_brain.Planted.Single(one => one.Paired).In, Is.GreaterThanOrEqualTo(own.Length - 0.02f));
            for (float t = 0f; t < 40f; t += Tick)
            {
                Step();
                Assert.That(_brain.Body.Act == DoubleAct.Attack && _brain.Playing.Any(one => one.Act == DoubleAct.Attack), Is.False, "Never both");
            }
        }

        /// <summary>Only where somebody would have to wait for longer than anybody waits may two fall together: hardly ever.</summary>
        [Test]
        public void ItAndItsEchoes_DontStrikeOneOfThemAtTheSameMoment([Values(1, 2, 3)] int seed)
        {
            Fight(ComboLover, ComboLover, seed);
            Tricky();
            _config.PairChance = _config.EchoMore = _config.HunterChance = 1f;
            _config.HoldChance = 0.5f;
            _config.HeavyEndChance = _config.FourthChance = 0.3f;
            HurtTo(0.6f);
            var blows = new List<(float, int, DoubleFighter)>();
            for (float t = 0f; t < 90f; t += Tick)
            {
                StepAndNote(blows);
            }

            Assert.That(blows.Count(one => !one.Item3.IsBody), Is.GreaterThan(8), "They do strike");
            Assert.That(Clashes(blows), Is.LessThanOrEqualTo(1));
        }

        /// <summary>The targets of each of the two in the last part, for each time they stood apart.</summary>
        List<(List<int> own, List<int> echo)> Splits(Action asks, List<(float, int, DoubleFighter)> blows)
        {
            const float seconds = 70f;
            Fight(ComboLover, ComboLover);
            Tricky();
            HurtTo(0.6f);
            HurtTo(0.3f);
            asks();
            var all = new List<(List<int> own, List<int> echo)>();
            for (float t = 0f; t < seconds; t += Tick)
            {
                StepAndNote(blows);
                foreach (DoubleEvent one in _brain.Events)
                {
                    if (one.Kind == DoubleEventKind.Split)
                    {
                        all.Add((new List<int>(), new List<int>()));
                    }
                    else if (one.Kind == DoubleEventKind.Began && all.Count > 0)
                    {
                        (one.Who.IsBody ? all[all.Count - 1].own : all[all.Count - 1].echo).Add(one.Who.Stroke.Target);
                    }
                }
            }

            Assert.That(all.Count, Is.GreaterThan(3));
            return all;
        }

        [Test]
        public void InTheLastPart_EachHasOneFirst_ThenBothGoAtTheSameOne_OneAfterTheOther()
        {
            var blows = new List<(float, int, DoubleFighter)>();
            List<(List<int> own, List<int> echo)> all = Splits(() => _config.BothAtOneChance = 1f, blows);
            Assert.That(all[0].echo, Has.No.Member(all[0].own[0]), "The first time each has one of them");
            foreach ((List<int> own, List<int> echo) in all.Skip(1).Take(all.Count - 2))
            {
                Assert.That(own.Concat(echo).Distinct().Count(), Is.EqualTo(1), "Later both have the same one");
            }

            Assert.That(Clashes(blows), Is.LessThanOrEqualTo(1));
        }

        [Test]
        public void InTheLastPart_TheyAlsoChangeOver()
        {
            List<(List<int> own, List<int> echo)> all = Splits(() => _config.ChangeOverChance = 1f, new List<(float, int, DoubleFighter)>());
            foreach ((List<int> own, List<int> _) in all.Skip(1).Where(one => one.own.Count > 1))
            {
                Assert.That(own[0], Is.Not.EqualTo(own[1]));
            }

            Assert.That(all.Skip(1).Count(one => one.own.Count > 1), Is.GreaterThan(1));
        }

        // ---- What they did, given back ---------------------------------------------------------------------------------------

        [Test]
        public void WhatSomebodyDidToIt_ComesBackAtThem_InTheSameOrder()
        {
            Fight(ComboLover, Jumper);
            Tricky();
            UntilOpen();
            GuardMove[] did = { GuardMove.Heavy, GuardMove.DashSlash, GuardMove.Aerial };
            foreach (GuardMove move in did)
            {
                Hit(1, move, 1f, Front);
            }

            Assert.That(_brain.Memory.LastBlows(1), Is.EqualTo(did));
            _config.QuoteChance = 1f;
            _told.Clear();
            Until(() => Told(DoubleEventKind.Quotes), 20f, "It raises its sword before its face");
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Quote));
            Assert.That(_brain.Body.Style, Is.EqualTo(1), "In their colour");
            Assert.That(_brain.Body.Lasts, Is.GreaterThanOrEqualTo(0.6f));
            _told.Clear();
            Until(() => Told(DoubleEventKind.Opened), 30f, "Then it lies open");
            DoubleStroke[] gave = _told.Where(one => one.Kind == DoubleEventKind.Began && one.Who.IsBody).Select(one => one.Stroke).ToArray();
            Assert.That(gave.Select(stroke => stroke.Move), Is.EqualTo(did));
            Assert.That(gave.All(stroke => stroke.Target == 1), Is.True);
            Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.QuoteOpen).Within(0.001f));
            Assert.That(_brain.IsQuoting, Is.False);
        }

        [Test]
        public void WhoeverHasNotStruckIt_HearsNothingOfThemselves()
        {
            Fight(ComboLover, Jumper);
            Tricky();
            _config.QuoteChance = 1f;
            for (float t = 0f; t < 30f; t += Tick)
            {
                Step();
            }

            Assert.That(Told(DoubleEventKind.Quotes), Is.False);
        }

        // ---- An echo lends it a hand -----------------------------------------------------------------------------------------

        void UntilItCalls()
        {
            Fight(ComboLover, ComboLover);
            Tricky();
            HurtTo(0.6f);
            _config.StruckChance = 1f;
            _told.Clear();
            Until(() => Told(DoubleEventKind.Calls), 30f, "An echo steps out to help it");
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Called));
            Assert.That(_brain.Helper.Helps, Is.EqualTo(DoubleHelp.Struck));
        }

        [Test]
        public void AnEchoStrikesItsBlade_AndTheChargedBlowComesAtOnce_FromFurtherAway()
        {
            UntilItCalls();
            Vector2 target = _foes[_brain.Body.Target].At;
            Assert.That(_brain.TimeToHeavy(_brain.Body, target), Is.GreaterThan(0.6f), "Red, and in time");
            Assert.That(_brain.TimeToBlow(_brain.Body, target), Is.Zero);
            float called = _now;
            _hits.Clear();
            Until(() => _hits.Any(hit => hit.By == _brain.Body), 3f, "It lands");
            DoubleHit blow = _hits.First(hit => hit.By == _brain.Body);
            Assert.That(_now - called, Is.EqualTo(_config.CallTime + _config.StruckWindup).Within(0.12f));
            Assert.That(blow.Parryable, Is.False);
            Assert.That(blow.Damage, Is.EqualTo(_config.ChargedHeavy.Damage));
            Assert.That(blow.Stroke.CanBeBroken, Is.False);
            Assert.That(blow.Stroke.Travel, Is.GreaterThan(_config.ChargedHeavy.Travel));
        }

        [Test]
        public void WhoeverStrikesThatEchoFirst_TakesItsHelpAway([Values] bool echo)
        {
            UntilItCalls();
            Assert.That(_brain.StrikeEcho(_brain.Helper, 0, GuardMove.LightCombo, 0, 10f, _now, echo).Taken, Is.EqualTo(DoubleTaken.Cut));
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Open));
            Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.FoiledOpen));
            _told.Clear();
            for (float t = 0f; t < 1f; t += Tick)
            {
                Step();
            }

            Assert.That(Told(DoubleEventKind.Helped), Is.False);
            Assert.That(_brain.Playing, Is.Empty);
        }

        // ---- What their echoes do to it (N427) -------------------------------------------------------------------------------

        [Test]
        public void ASwordItCanStop_AnEchoItCannot()
        {
            Fight(ComboLover, Jumper);
            Step();
            Assert.That(Hit(0, GuardMove.Heavy, 20f, Front).Taken, Is.EqualTo(DoubleTaken.Guarded));
            float strain = _brain.Strain;
            DoubleWound echo = EchoHits(GuardMove.Heavy, 20f, Front);
            Assert.That(echo.Taken, Is.EqualTo(DoubleTaken.Cut));
            Assert.That(echo.Damage, Is.EqualTo(20f * _brain.Memory.Through(0, GuardMove.Heavy) * _config.BackShare).Within(0.01f));
            Assert.That(_brain.Strain, Is.EqualTo(strain), "What it leaves are splinters");
        }

        [Test]
        public void AnEchoBreaksItsStance([Values] bool overTheFallen)
        {
            Fight(Parrier, Parrier);
            if (overTheFallen)
            {
                Step();
                Move(1, new Vector2(6f, 4f), alive: false);
                Until(() => _brain.StandsOver == 1, 15f, "It stands over them");
            }

            Until(() => _brain.Body.Act == DoubleAct.Stance, 60f, "It waits");
            Assert.That(EchoHits(GuardMove.LightCombo, 5f, Front).Taken, Is.EqualTo(DoubleTaken.BrokeGuard));
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Open));
            Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.StanceBrokenOpen));
            Assert.That(_brain.StandsOver, Is.LessThan(0), "And whoever lies there can be helped");
        }

        [Test]
        public void EnoughSplintersOpenIt_WheneverItCanBeOpened()
        {
            Fight(Parrier, Parrier);
            Step();
            Assert.That(_brain.GiveWay(), Is.True, "On its feet");
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Open));
            Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.StrainOpen));
            Assert.That(_brain.GiveWay(), Is.False, "It is open already");
            Until(() => _brain.Body.Act == DoubleAct.Attack && _brain.Body.Stroke.Time > 0.1f && _brain.Body.Height < 0.01f, 20f, "It strikes");
            Assert.That(_brain.GiveWay(), Is.True, "In the middle of an attack");
            Until(() => _brain.Body.Act == DoubleAct.Stance, 60f, "It waits");
            Assert.That(_brain.GiveWay(), Is.True, "In its stance");
        }

        [Test]
        public void SplintersWait_WhileItCannotBeOpened()
        {
            Fight(Jumper, Jumper);
            Until(() => _brain.Body.Height > 0.5f, 60f, "In the air");
            Assert.That(_brain.GiveWay(), Is.False);
            UntilOpen();
            Hit(0, GuardMove.Heavy, 9999f, Front);
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Break));
            Assert.That(_brain.GiveWay(), Is.False, "On its knees");
            Until(() => _brain.Body.Act == DoubleAct.Attack && _brain.CanBeReached, 20f, "It strikes");
            Hit(0, GuardMove.LightCombo, 1f, Behind, 0);
            Hit(0, GuardMove.LightCombo, 1f, Behind, 1);
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Slip));
            Assert.That(_brain.GiveWay(), Is.False, "It rolls away");
            _brain.Stand(Vector2.zero, 0f);
            Assert.That(_brain.GiveWay(), Is.False, "Before the fight");
        }

        [Test]
        public void TheEchoThatHunts_IsBrokenByOneOfTheirs()
        {
            Fight(ComboLover, Jumper);
            UntilItHunts();
            Step();
            Assert.That(_brain.StrikeEcho(_brain.Hunter, _brain.Hunter.Target, GuardMove.LightCombo, 0, 10f, _now, echo: true).Taken, Is.EqualTo(DoubleTaken.Cut));
            Assert.That(_brain.IsHunting, Is.False, "Gone for good");
            DoubleFighter held = _brain.Playing.Single(one => one.Act == DoubleAct.Met);
            _hits.Clear();
            _told.Clear();
            Until(() => _told.Any(one => one.Kind == DoubleEventKind.EchoBurst && one.Who == held), _config.MeetTime + 0.1f, "Blade on blade for a moment, then it breaks");
            Assert.That(_told.Any(one => one.Kind == DoubleEventKind.EchoesMet), Is.True);
            Assert.That(_hits.Any(hit => hit.By == held), Is.False);
            Assert.That(_brain.Playing, Has.No.Member(held));
        }

        [Test]
        public void AnEchoThatWaits_IsBrokenByOneOfTheirs_AndByNoSword()
        {
            Fight(Parrier, Parrier);
            HurtTo(0.6f);
            Until(() => _brain.Planted.Count > 0 && _brain.Planted[0].In < 1f, 40f, "It waits for its turn");
            DoublePlanted waits = _brain.Planted[0];
            Assert.That(waits.Stands.Act, Is.EqualTo(DoubleAct.Waits));
            Assert.That(_brain.StrikeEcho(waits.Stands, 0, GuardMove.Heavy, 0, 10f, _now).Taken, Is.EqualTo(DoubleTaken.Missed));
            Assert.That(_brain.Planted, Has.Member(waits));
            Assert.That(_brain.StrikeEcho(waits.Stands, 0, GuardMove.Heavy, 0, 10f, _now, echo: true).Taken, Is.EqualTo(DoubleTaken.Cut));
            Assert.That(_brain.Planted, Has.No.Member(waits));
            _told.Clear();
            Until(() => Told(DoubleEventKind.EchoBurst), _config.MeetTime + 0.1f, "It breaks");
            Assert.That(Told(DoubleEventKind.EchoPlays), Is.False);
        }

        [Test]
        public void WhateverForcesItOpen_BreaksItsEchoesToo()
        {
            Fight(ComboLover, ComboLover);
            Tricky();
            HurtTo(0.6f);
            UntilItBegins();
            Assert.That(_brain.Planted, Is.Not.Empty);
            Assert.That(_brain.GiveWay(), Is.True);
            Assert.That(_brain.Planted.Count + _brain.Playing.Count, Is.Zero);
        }

        // ---- And everything together -----------------------------------------------------------------------------------------

        [Test]
        public void WhenNobodyStrikesItsStance_ItMayGoStraightOn()
        {
            Fight(Parrier, Parrier);
            Tricky();
            _config.StanceChance = _config.StanceGoesOn = 1f;
            Until(() => _brain.Body.Act == DoubleAct.Stance, 60f, "It waits");
            Until(() => _brain.Body.Act != DoubleAct.Stance, 2f, "Not for ever");
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Stalk));
        }

        [Test]
        public void ItsAnswerStepsIntoIt_AndHurtsNobodyItsBladeDoesntReach([Values(2.6f, 3.2f)] float away)
        {
            Fight(Parrier, Parrier);
            Until(() => _brain.Body.Act == DoubleAct.Stance, 60f, "It waits");
            Vector2 was = _brain.Body.At, front = was + _brain.Body.Forward * away;
            Move(0, front);
            Move(1, was - _brain.Body.Forward * 9f);
            _hits.Clear();
            Assert.That(Hit(0, GuardMove.Heavy, 10f, front).Taken, Is.EqualTo(DoubleTaken.Answered));
            Until(() => _brain.Body.Act != DoubleAct.Riposte, 2f, "It has answered");
            Assert.That((_brain.Body.At - was).magnitude, Is.EqualTo(_config.RiposteStep).Within(0.03f));
            Assert.That(_hits.Any(hit => hit.Act == DoubleAct.Riposte), Is.EqualTo(away - _config.RiposteStep < _config.RiposteReach));
        }

        /// <summary>Everything as in a real fight, with as many as can play: nobody is forgotten, and there are never more of it than there is room for.</summary>
        [Test]
        public void WithAllItsTricks_ItFightsAnyNumberOfThem([Values(2, 3, 4)] int players)
        {
            FightMany(players);
            _brain.Tricks = 1.35f;
            _brain.Chain.Set(new[] { 0.1f, 0.2f, 0.3f, 0.2f, 0.2f }, 0.2f, 0.2f);
            foreach (float share in new[] { 1f, 0.6f, 0.3f })
            {
                HurtTo(share);
                _hits.Clear();
                for (float t = 0f; t < 90f; t += Tick)
                {
                    Step();
                    Assert.That(_brain.Planted.Count + _brain.Playing.Count + (_brain.IsHunting ? 1 : 0), Is.LessThanOrEqualTo(2));
                }

                for (int i = 0; i < players; i++)
                {
                    Assert.That(_hits.Exists(hit => hit.Id == i), Is.True, $"Player {i + 1} was left alone at {share}.");
                }
            }

            HurtTo(0f);
            Assert.That(_brain.IsDown, Is.True);
        }
    }
}
