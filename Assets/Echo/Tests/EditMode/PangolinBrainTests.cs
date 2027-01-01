using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Kiln Pangolin in a round court round the origin, as large as in the scene.</summary>
    public class PangolinBrainTests
    {
        const float Step = 1f / 60f;
        const float Radius = 16.7f;

        PangolinConfig _config;
        PangolinBrain _brain;
        readonly List<PangolinHit> _hits = new List<PangolinHit>();
        readonly List<PangolinEvent> _events = new List<PangolinEvent>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<PangolinConfig>();
            _brain = new PangolinBrain(_config, new RamCourt(Vector2.zero, Radius, new Vector2[0], new float[0], new float[0]));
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

        int Count(PangolinEventKind kind) => _events.Count(one => one.Kind == kind);

        static readonly Vector2 Far = new Vector2(0f, -12f);

        // ---- rolling ----------------------------------------------------------------------------------------------------

        [Test]
        public void ItRollsFirst_FromEdgeToEdge_AndSitsDazedAfterwards()
        {
            Started();
            Until(() => _brain.Phase == PangolinPhase.Roll, Players(Far));
            Until(() => _brain.Phase != PangolinPhase.Roll, Players(new Vector2(200f, 0f)));

            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Uncurl));
            Assert.That(Count(PangolinEventKind.Launch), Is.EqualTo(_config.RollsAlone));
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Position.magnitude, Is.LessThan(Radius - _config.EdgeKeep + 0.01f), "It ends up inside.");
        }

        [Test]
        public void TheBall_NeverLeavesTheCourt_AtAnyFrameRate([Values(1f / 30f, 1f / 144f)] float dt)
        {
            Started(together: true, health: 0.2f);
            List<BossTarget> players = Players(new Vector2(9f, 9f), new Vector2(-11f, 3f));
            for (float t = 0f; t < 40f; t += dt)
            {
                _brain.Tick(dt, players);
                Assert.That(_brain.Position.magnitude, Is.LessThan(Radius - _config.BallRadius + 0.05f));
            }
        }

        [Test]
        public void AgainstTwo_ItTakesTurns()
        {
            Started(together: true);
            Vector2 one = new Vector2(-10f, -8f), two = new Vector2(10f, -8f);
            Until(() => _brain.Phase == PangolinPhase.Roll, Players(one, two));
            var after = new List<int>();
            Until(() => _brain.Phase != PangolinPhase.Roll, () =>
            {
                if (_brain.Events.Any(happened => happened.Kind == PangolinEventKind.Launch))
                {
                    after.Add(_brain.TargetId);
                }

                return Players(one, two);
            });
            Assert.That(after.Count, Is.GreaterThan(2));
            Assert.That(Enumerable.Range(1, after.Count - 1).All(i => after[i] != after[i - 1]), Is.True, string.Join(",", after));
        }

        [Test]
        public void WhoeverStandsInItsWay_IsStruckOnce_AndItRollsOn()
        {
            Started();
            Until(() => _hits.Count > 0, Players(Far));
            Assert.That(_hits[0].Blow, Is.EqualTo(PangolinBlow.Roll));
            Vector2 at = _brain.Position;
            Until(() => _events.Count > 0 && _events[_events.Count - 1].Kind == PangolinEventKind.Bounce, Players(Far));
            Assert.That(_hits.Count, Is.EqualTo(1));
            Assert.That((_brain.Position - at).magnitude, Is.GreaterThan(1f));
        }

        /// <summary>Strikes back every roll, or every one but the first few, until the go is over.</summary>
        void StrikeEveryRoll(List<BossTarget> players, int spared = 0)
        {
            Until(() => _brain.Phase == PangolinPhase.Roll, players);
            int before = Count(PangolinEventKind.Launch) - 1, struck = 0;
            Until(() =>
            {
                int rolls = Count(PangolinEventKind.Launch) - before;
                if (_brain.Phase == PangolinPhase.Roll && rolls > spared && rolls > struck && _brain.SendBack(-_brain.Forward))
                {
                    struck = rolls;
                    Assert.That(_brain.Returns, Is.EqualTo(rolls - spared));
                }

                return _brain.Phase != PangolinPhase.Roll;
            }, players);
        }

        [Test]
        public void StruckBackOftenEnough_ItBurstsOpen_ButOnlyAtTheLastRoll([Values(false, true)] bool together)
        {
            Started(together);
            List<BossTarget> players = Players(Far, new Vector2(4f, 11f));
            StrikeEveryRoll(players);
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Back));
            Assert.That(_brain.Returns, Is.EqualTo(together ? _config.Rolls : _config.RollsAlone), "The row goes on to its end first.");
            Assert.That(_brain.Share(fromAbove: true), Is.EqualTo(_config.BackShare), "On its back even a smash counts.");
            Tick(players);
            Assert.That(Count(PangolinEventKind.Cracked), Is.EqualTo(1));
            Until(() => _brain.Phase == PangolinPhase.Stalk, players, _config.BackOpen + 0.1f);
        }

        [Test]
        public void TheLastRollAlone_DoesNotBurstIt()
        {
            Started(together: true);
            StrikeEveryRoll(Players(Far, new Vector2(4f, 11f)), spared: _config.Rolls - 1);
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Uncurl), "It has to be struck back before as well.");
            Assert.That(Count(PangolinEventKind.Cracked), Is.Zero);
        }

        [Test]
        public void AParry_SendsItAside_ToTheSideThePlayerLooksAt([Values(-60f, -10f, 10f, 60f, 100f)] float looks)
        {
            Started();
            Until(() => _brain.Phase == PangolinPhase.Roll, Players(Far));
            float back = _brain.Heading + 180f, a = (back + looks) * Mathf.Deg2Rad;
            Assert.That(_brain.TurnAside(new Vector2(Mathf.Sin(a), Mathf.Cos(a))), Is.True);
            float went = Mathf.DeltaAngle(back, _brain.Heading);
            Assert.That(Mathf.Sign(went), Is.EqualTo(Mathf.Sign(looks)));
            Assert.That(Mathf.Abs(went), Is.InRange(_config.AsideLeast - 0.1f, _config.AsideMost + 0.1f));
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Roll), "It only goes elsewhere.");
        }

        [Test]
        public void OneBlow_SendsItBackOnlyOnce()
        {
            Started();
            Until(() => _brain.Phase == PangolinPhase.Roll, Players(Far));
            Assert.That(_brain.SendBack(Vector2.up), Is.True);
            Assert.That(_brain.SendBack(Vector2.up), Is.False);
            Assert.That(_brain.Returns, Is.EqualTo(1));
        }

        [Test]
        public void StruckBack_ItGoesOnWithItsRow()
        {
            Started();
            List<BossTarget> nobody = Players(new Vector2(200f, 0f));
            Until(() => _brain.Phase == PangolinPhase.Roll, Players(Far));
            _brain.SendBack(Vector2.up);
            Until(() => _brain.Phase != PangolinPhase.Roll, nobody);
            Assert.That(Count(PangolinEventKind.Launch), Is.EqualTo(_config.RollsAlone));
        }

        // ---- its tricks ---------------------------------------------------------------------------------------------------

        /// <summary>Always about to roll again, so that a test sees many of them.</summary>
        void OnlyRolls(int seed, float health)
        {
            _config.StalkTime = _config.StalkTimeLate = 0f;
            _config.PourRest = 1000f;
            _brain = new PangolinBrain(_config, new RamCourt(Vector2.zero, Radius, new Vector2[0], new float[0], new float[0]), seed);
            Started(together: true, health: health);
        }

        [Test]
        public void Whole_ItOnlyRolls_ButNeverTwiceAtOnePace()
        {
            OnlyRolls(3, 1f);
            List<BossTarget> players = Players(Far, new Vector2(5f, 11f));
            float last = 0f;
            for (float t = 0f; t < 40f; t += Step)
            {
                Tick(players);
                Assert.That(_brain.Trick, Is.EqualTo(PangolinTrick.None));
                if (_brain.Events.Any(one => one.Kind == PangolinEventKind.Launch))
                {
                    Assert.That(Mathf.Abs(_brain.Speed - last), Is.GreaterThan(0.5f));
                    last = _brain.Speed;
                }
            }

            Assert.That(last, Is.GreaterThan(0f));
        }

        [Test]
        public void Hurt_ItMixesItsRolls_NeverOneTrickTwice_AndTheLastIsNeverPlain([Values(0.5f, 0.2f)] float health, [Values(1, 2, 3)] int seed)
        {
            OnlyRolls(seed, health);
            List<BossTarget> players = Players(Far, new Vector2(5f, 11f));
            var seen = new List<PangolinTrick>();
            int legs = 0;
            for (float t = 0f; t < 120f; t += Step)
            {
                PangolinTrick plans = _brain.Trick;
                Tick(players);
                legs = _brain.Phase == PangolinPhase.Curl ? 0 : legs;
                if (_brain.Events.Any(one => one.Kind == PangolinEventKind.Launch))
                {
                    legs++;
                    Assert.That(plans == PangolinTrick.None || seen.Count == 0 || plans != seen[seen.Count - 1], Is.True);
                    Assert.That(legs < _config.Rolls || plans != PangolinTrick.None, Is.True, "The last one has a trick in it.");
                    seen.Add(plans);
                }
            }

            Assert.That(seen.Distinct().Count(), Is.EqualTo(4), string.Join(", ", seen));
        }

        /// <summary>The signs must be true: every roll that strikes somebody who stands was announced in time, and what is announced comes.</summary>
        [Test]
        public void ItsSigns_NeverLie([Values(1f, 0.5f, 0.2f)] float health, [Values(4, 5, 6)] int seed)
        {
            OnlyRolls(seed, health);
            List<BossTarget> players = Players(new Vector2(-2f, -8f), new Vector2(5f, 6f));
            var gold = new float[2];
            var due = new float[] { -1f, -1f };
            // In the game nobody can stand inside the ball while it spins.
            var under = new bool[2];
            int rolls = 0, landings = 0;
            for (float t = 0f; t < 90f; t += Step)
            {
                bool wasInAir = _brain.IsInAir;
                Tick(players);
                foreach (PangolinHit hit in _brain.Phase == PangolinPhase.Roll ? _hits : new List<PangolinHit>())
                {
                    if (hit.Blow == PangolinBlow.Roll)
                    {
                        rolls++;
                        Assert.That(under[hit.Id] || gold[hit.Id] > Echo.Combat.ParryCue.StarLead, Is.True, $"Too short a sign at {t:F2} s");
                        due[hit.Id] = -1f;
                    }
                    else if (hit.Blow == PangolinBlow.Land)
                    {
                        landings++;
                        Assert.That(wasInAir, Is.True);
                    }
                }

                _hits.Clear();
                for (int i = 0; i < 2; i++)
                {
                    float blow = _brain.TimeToBlow(players[i].Position), heavy = _brain.TimeToHeavy(players[i].Position);
                    Assert.That(blow > 0f && heavy > 0f, Is.False, "One sign for one blow.");
                    bool signs = blow > 0f && blow <= Echo.Combat.ParryCue.Lead && (_brain.Phase == PangolinPhase.Roll || _brain.Phase == PangolinPhase.Curl);
                    if (signs)
                    {
                        due[i] = t + blow + 0.2f;
                    }

                    under[i] = _brain.Digs ? (new Vector2(players[i].Position.x, players[i].Position.z) - _brain.Position).magnitude < _config.BallRadius : under[i];
                    gold[i] = signs ? gold[i] + Step : 0f;
                    Assert.That(due[i] < 0f || t <= due[i], Is.True, $"Announced for {due[i]:F2} s, and nothing came to {i} ({_brain.Phase}, {_brain.Trick}, digs {_brain.Digs}, {_brain.Position}, {_brain.Heading:F0}, for {_brain.TargetId}).");
                }
            }

            Assert.That(rolls, Is.GreaterThan(4));
            Assert.That(landings, health < 1f ? Is.GreaterThan(0) : (NUnit.Framework.Constraints.IResolveConstraint)Is.Zero);
        }

        [Test]
        public void ALeap_CanBeLeftInTime_AndNoBlowTurnsIt()
        {
            _config.FeintShare = _config.AgainShare = new[] { 0f };
            _config.LeapShare = new[] { 1f };
            OnlyRolls(1, 1f);
            Vector2 one = Far, two = new Vector2(5f, 11f);
            Until(() => _brain.IsInAir, Players(one, two));
            Assert.That(_brain.TimeToHeavy(new Vector3(one.x, 0f, one.y)), Is.EqualTo(_config.LeapTime).Within(Step * 2f));
            Assert.That(_config.LeapTime, Is.GreaterThan(Echo.Combat.ParryCue.Lead), "Time for the whole sign.");
            Assert.That(_brain.SendBack(Vector2.up), Is.False);
            _hits.Clear();
            Until(() => !_brain.IsInAir, Players(one + Vector2.right * (_config.LeapReach + 0.4f), two));
            Assert.That(_hits, Is.Empty);
            Assert.That(_brain.Spins, Is.True);
            Assert.That(_brain.SendBack(Vector2.up), Is.False, "Nor while it spins on the spot.");
            Assert.That(_brain.TargetId, Is.EqualTo(1), "Then it comes for the other.");
        }

        [Test]
        public void StruckThroughTheMetal_ItBurstsOnTheFarSide()
        {
            Started(health: 0.6f);
            Until(() => _brain.Phase == PangolinPhase.Roll, Players(Far), 60f);
            // It is struck on the way out from the middle, back through it, whenever the metal runs.
            Until(() =>
            {
                Vector2 middle = -_brain.Position;
                if (_brain.Pours && _brain.Phase == PangolinPhase.Roll && middle.magnitude > _config.PourRadius + 1f && Vector2.Dot(middle, _brain.Forward) < 0f)
                {
                    _brain.SendBack(middle);
                }

                return _brain.Cracks > 0;
            }, Players(Far), 120f);
            Assert.That(_brain.Position.magnitude, Is.GreaterThanOrEqualTo(_config.PourRadius), "Where a sword can reach it.");
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Back));
        }

        // ---- its coat -----------------------------------------------------------------------------------------------------

        [Test]
        public void RolledUp_EveryBlowRings_AndOnItsFeetASmashGlancesOff()
        {
            Started();
            Until(() => _brain.Phase == PangolinPhase.Stalk, Players(Far));
            Assert.That(_brain.Share(fromAbove: false), Is.EqualTo(_config.CoatShare).Within(0.001f));
            Assert.That(_brain.Share(fromAbove: true), Is.Zero);
            Until(() => _brain.Phase == PangolinPhase.Roll, Players(Far));
            Assert.That(_brain.Share(fromAbove: false), Is.Zero);
        }

        [Test]
        public void BrokenBlades_LeaveItsCoatThinner()
        {
            Started(together: true);
            List<BossTarget> players = Players(new Vector2(-9f, -9f), new Vector2(9f, -9f));
            Until(() => _brain.Attacks(PangolinAttack.Throw) > 0 && _brain.Blades.Out == _config.Blades, players);
            Assert.That(_brain.Coat, Is.GreaterThan(_config.CoatShare + 0.1f), "Its back is bare while they are out.");

            Until(() => Enumerable.Range(0, _brain.Blades.Count).Any(i => _brain.Blades.State(i) == BladeState.Stands), players);
            int standing = Enumerable.Range(0, _brain.Blades.Count).First(i => _brain.Blades.State(i) == BladeState.Stands);
            Assert.That(_brain.StrikeBlade(standing, _config.BladeHealth * 0.6f), Is.False);
            Assert.That(_brain.StrikeBlade(standing, _config.BladeHealth * 0.6f), Is.True);
            Until(() => _brain.Blades.Out == 0, players);
            Assert.That(_brain.Blades.Broken, Is.EqualTo(1));
            Assert.That(_brain.Coat, Is.EqualTo(Mathf.Lerp(_config.CoatShare, _config.BareShare, 1f / _config.BladesToBare)).Within(0.001f));
            _brain.Reset();
            Assert.That(_brain.Coat, Is.EqualTo(_config.CoatShare));
        }

        // ---- its blades grow again --------------------------------------------------------------------------------------------

        /// <summary>Breaks everything it throws until so many are gone.</summary>
        void BreakBlades(int count, System.Func<List<BossTarget>> players) => Until(() =>
        {
            for (int i = 0; i < _brain.Blades.Count && _brain.Blades.Broken < count; i++)
            {
                if (_brain.Blades.State(i) == BladeState.Stands)
                {
                    _brain.BreakBlade(i);
                }
            }

            return _brain.Blades.Broken >= count;
        }, players, 90f);

        [Test]
        public void BrokenBlades_GrowAgain_AwayFromEverybody_AfterAWhile([Values(false, true)] bool together)
        {
            Started(together);
            System.Func<List<BossTarget>> players = () => together ? Players(new Vector2(-9f, -9f), new Vector2(9f, -9f)) : Players(new Vector2(-9f, -9f));
            BreakBlades(4, players);
            float bare = 0f;
            Until(() =>
            {
                bare += Step;
                return _brain.Phase == PangolinPhase.Regrow;
            }, players);
            Assert.That(bare, Is.GreaterThan(_config.BareTime - Step * 3f), "It stays bare long enough to be worth it.");
            Assert.That(_brain.Share(fromAbove: false), Is.GreaterThan(_config.CoatShare), "It can be struck while they grow.");
            Until(() => _brain.Phase != PangolinPhase.Regrow, players, _config.RegrowBrace + _config.RegrowMost + 0.1f);
            Assert.That(_brain.Blades.Broken, Is.Zero);
            Assert.That(Count(PangolinEventKind.BladeGrown), Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void StruckHardEnoughWhileTheyGrow_ItIsFelled_AndStaysBare()
        {
            Started(together: true);
            System.Func<List<BossTarget>> players = () => Players(new Vector2(-9f, -9f), new Vector2(9f, -9f));
            BreakBlades(6, players);
            Until(() => _brain.Phase == PangolinPhase.Regrow && _brain.PhaseTime > 0.2f, players);
            _brain.Hurt(_config.RegrowStop * 0.5f);
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Regrow), "One blow is not enough.");
            _brain.Hurt(_config.RegrowStop * 0.5f);
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Reel));
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Blades.Broken, Is.GreaterThan(0));
            float later = 0f;
            Until(() =>
            {
                later += Step;
                return _brain.Phase == PangolinPhase.Regrow;
            }, players);
            Assert.That(later, Is.GreaterThan(_config.RegrowAgain - 0.1f), "It does not try again at once.");
        }

        [Test]
        public void Chased_ItStillGetsRoundToGrowingThem()
        {
            Started();
            System.Func<List<BossTarget>> close = () => Players(_brain.Position + _brain.Forward * 3f);
            BreakBlades(3, () => Players(Far));
            Until(() => _brain.Phase == PangolinPhase.Regrow, close, 60f);
        }

        /// <summary>
        /// The whole fight by numbers: players who stay near it and strike whenever they may, send most balls back, break some blades and
        /// go after it when it grows them. It must fall in good time, though its coat always comes back.
        /// </summary>
        [Test]
        public void ItsCoatComesBack_ButTheFightEnds([Values(false, true)] bool together, [Values(0, 2)] int breaks)
        {
            Started(together);
            int party = together ? 2 : 1, broke = 0;
            float whole = _config.MaxHealth + _config.PartnerHealth * (party - 1), left = whole, time = 0f, wait = 0f;
            for (; time < 420f && left > 0f; time += Step)
            {
                Vector2 side = new Vector2(_brain.Forward.y, -_brain.Forward.x) * 3f;
                Tick(together ? Players(_brain.Position + side, _brain.Position - side) : Players(_brain.Position + side));
                if (_events.Count > 0 && _events[_events.Count - 1].Kind == PangolinEventKind.Thrown)
                {
                    broke = 0;
                }

                for (int i = 0; i < _brain.Blades.Count && broke < breaks; i++)
                {
                    if (_brain.Blades.State(i) == BladeState.Stands)
                    {
                        _brain.BreakBlade(i);
                        broke++;
                    }
                }

                // One swing of twelve every six tenths of a second each, and every other ball comes back.
                if ((wait -= Step) > 0f)
                {
                    continue;
                }

                wait = 0.6f;
                if (_brain.Phase == PangolinPhase.Roll && !_brain.Digs && _brain.Speed > 5f && Mathf.Repeat(time, 2.4f) < 1.2f)
                {
                    _brain.SendBack(-_brain.Forward);
                }

                float damage = 12f * party * _brain.Share(fromAbove: false);
                if (damage > 0f)
                {
                    _brain.Hurt(damage);
                    left -= damage;
                    _brain.HealthLeft = Mathf.Max(0.001f, left / whole);
                }
            }

            TestContext.WriteLine($"{party} player(s), {breaks} blades a throw: {time:F0} s");
            Assert.That(left, Is.LessThanOrEqualTo(0f), $"{left / whole:P0} left after {time:F0} s");
            Assert.That(time, Is.GreaterThan(40f), "Nor does it fall at once.");
        }

        // ---- its blades ------------------------------------------------------------------------------------------------------

        [Test]
        public void Blades_LandInsideTheCourt_AndFlyHomeThroughWhoeverIsBetween()
        {
            Started(together: true);
            List<BossTarget> players = Players(new Vector2(-9f, -9f), new Vector2(9f, -9f));
            Until(() => _brain.Blades.Out > 0, players);
            Until(() => Enumerable.Range(0, _brain.Blades.Count).All(i => _brain.Blades.State(i) != BladeState.Flies), players, 3f);
            for (int i = 0; i < _brain.Blades.Count; i++)
            {
                Assert.That(_brain.Blades.At(i).magnitude, Is.LessThan(Radius - 0.8f));
            }

            _hits.Clear();
            Until(() => _brain.Blades.State(0) == BladeState.Homes, Players(new Vector2(200f, 0f), new Vector2(201f, 0f)));
            Vector2 between = Vector2.Lerp(_brain.Blades.At(0), _brain.Position, 0.4f);
            Until(() => _brain.Blades.State(0) == BladeState.Gone, () => Players(between, new Vector2(200f, 0f)), 3f);
            Assert.That(_hits.Any(hit => hit.Blow == PangolinBlow.Blade && hit.Id == 0), Is.True);
            Assert.That(_brain.Blades.Broken, Is.Zero, "It came home.");
        }

        [Test]
        public void WhoeverStandsStill_IsHitByABlade_AndTheFanLiesRoundThem()
        {
            Started();
            List<BossTarget> players = Players(new Vector2(0f, -11f));
            Until(() => _brain.Blades.Out == _config.BladesAlone, players);
            _hits.Clear();
            Until(() => _hits.Any(hit => hit.Blow == PangolinBlow.Blade), players, 2f);
        }

        // ---- close to it --------------------------------------------------------------------------------------------------------

        [Test]
        public void Claws_StrikeTwice_AndOnlyAParryOfTheSecondFellsIt()
        {
            Started();
            System.Func<List<BossTarget>> stays = () => Players(_brain.Position + _brain.Forward * 3f);
            Until(() => _brain.Phase == PangolinPhase.Rake, stays);
            Assert.That(_brain.TimeToBlow(new Vector3(0f, 0f, 200f)), Is.LessThan(0f));
            _hits.Clear();
            Until(() => _hits.Count(hit => hit.Blow == PangolinBlow.Rake) == 2, stays, 2f);

            Until(() => _brain.Phase == PangolinPhase.Rake, stays);
            Until(() => _brain.Swipe == 0, stays);
            Assert.That(_brain.Parried(), Is.False);
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Rake), "The first is only stopped.");
            Until(() => _brain.Swipe == 1, stays);
            Assert.That(_brain.Parried(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Reel));
            Assert.That(_brain.Share(fromAbove: false), Is.EqualTo(1f));
        }

        [Test]
        public void WhoeverStaysBesideIt_MeetsItsTail_UnlessTheyJump([Values(false, true)] bool jumps)
        {
            Started();
            System.Func<List<BossTarget>> beside = () =>
            {
                Vector2 at = _brain.Position - _brain.Forward * 3.4f;
                return new List<BossTarget> { new BossTarget(0, new Vector3(at.x, jumps && _brain.TailBites ? 1.2f : 0f, at.y), true) };
            };
            Until(() => _brain.Phase == PangolinPhase.Whip, beside);
            _hits.Clear();
            Until(() => _brain.Phase != PangolinPhase.Whip, beside);
            Assert.That(_hits.Count(hit => hit.Blow == PangolinBlow.Whip), Is.EqualTo(jumps ? 0 : 1));
        }

        [Test]
        public void ItsTail_IsAnnouncedToTheMoment()
        {
            Started();
            System.Func<List<BossTarget>> beside = () => Players(_brain.Position - _brain.Forward * 3.4f);
            Until(() => _brain.Phase == PangolinPhase.Whip, beside);
            _hits.Clear();
            Vector2 at = _brain.Position - _brain.Forward * 3.4f;
            float due = _brain.TimeToHeavy(new Vector3(at.x, 0f, at.y)), took = 0f;
            Until(() =>
            {
                took += Step;
                return _hits.Count > 0;
            }, beside, 2f);
            Assert.That(took, Is.EqualTo(due).Within(Step * 3f));
        }

        /// <summary>Round so far from straight behind it, with the clock (degrees), and so far out (m).</summary>
        Vector2 RoundIt(float degrees, float away)
        {
            float a = (_brain.Heading + 180f + degrees) * Mathf.Deg2Rad;
            return _brain.Position + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * away;
        }

        /// <summary>N406: where the front edge of its tail is was measured in the clip. Whoever stands there is struck in that frame, near its root as at its tip.</summary>
        [TestCase(24, 3.2f, 22f)]
        [TestCase(25, 2.4f, 80f)]
        [TestCase(27, 4f, 100f)]
        [TestCase(30, 3.2f, 179f)]
        [TestCase(33, 4.7f, 216f)]
        [TestCase(37, 3.2f, 325f)]
        public void ItsTail_StrikesAsItIsSeenToArrive(int frame, float away, float edge)
        {
            Started();
            Until(() => _brain.Phase == PangolinPhase.Whip, () => Players(_brain.Position - _brain.Forward * 3.4f));
            _hits.Clear();

            // It touches them half a player earlier.
            Vector2 at = RoundIt(edge + 0.4f / away * Mathf.Rad2Deg, away);
            float due = _brain.TimeToHeavy(new Vector3(at.x, 0f, at.y));
            Until(() => _hits.Count > 0, Players(at), 2f);
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Whip));
            Assert.That(_brain.PhaseTime, Is.EqualTo(frame / 30f).Within(0.035f));
            Assert.That(due, Is.EqualTo(frame / 30f).Within(0.035f), "And its sign says so.");
        }

        /// <summary>At 30/30 s it lies from 145 to 166 degrees round, four metres out. Behind it one is safe, on it not.</summary>
        [TestCase(130f, 0)]
        [TestCase(155f, 1)]
        public void ItsTail_HurtsNobodyItHasPassed(float round, int struck)
        {
            Started();
            Until(() => _brain.Phase == PangolinPhase.Whip, () => Players(_brain.Position - _brain.Forward * 3.4f));
            Until(() => _brain.PhaseTime >= 1f, Players(new Vector2(200f, 0f)), 2f);
            _hits.Clear();
            List<BossTarget> there = Players(RoundIt(round, 4f));
            Tick(there);
            Assert.That(_hits.Count, Is.EqualTo(struck));
            Until(() => _brain.Phase != PangolinPhase.Whip, there, 2f);
            Assert.That(_hits.Count(hit => hit.Blow == PangolinBlow.Whip), Is.EqualTo(struck));
        }

        [Test]
        public void ItsTail_NeverComesTwiceRunning()
        {
            Started();
            System.Func<List<BossTarget>> beside = () => Players(_brain.Position + new Vector2(_brain.Forward.y, -_brain.Forward.x) * 3f);
            Until(() => _brain.Phase == PangolinPhase.Whip, beside);
            Until(() => _brain.Phase == PangolinPhase.Stalk, beside);
            Until(() => _brain.Phase != PangolinPhase.Stalk, beside);
            Assert.That(_brain.Phase, Is.Not.EqualTo(PangolinPhase.Whip));
        }

        [Test]
        public void ItsTail_ComesRoundOnce_PastEverybody()
        {
            Started(together: true);
            Until(() => _brain.Phase == PangolinPhase.Whip, () => Players(_brain.Position - _brain.Forward * 3.4f, _brain.Position + _brain.Forward * 4f));
            _hits.Clear();
            Until(() => _brain.Phase != PangolinPhase.Whip, () => Players(_brain.Position - _brain.Forward * 3.4f, _brain.Position + _brain.Forward * 4f));
            Assert.That(_hits.Select(hit => hit.Id).OrderBy(id => id), Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void TooManyBlowsOnItsGuard_GetAnAnswer()
        {
            Started();
            Until(() => _brain.Phase == PangolinPhase.Stalk, Players(Far));
            _brain.Hurt(_config.Temper + 1f);
            Tick(Players(Far));
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Curl), "Nobody is near: it rolls.");
        }

        // ---- one attack after another ----------------------------------------------------------------------------------------------

        /// <summary>From now on always so many attacks in a row.</summary>
        void Rows(int length) => _brain.Chain.Set(Enumerable.Range(1, length).Select(i => i == length ? 1f : 0f).ToArray(), beat: 0.2f, openMore: 0.2f);

        /// <summary>How many attacks have begun.</summary>
        int Begun => System.Enum.GetValues(typeof(PangolinAttack)).Cast<PangolinAttack>().Sum(kind => _brain.Attacks(kind));

        /// <summary>Somebody who always stands right before it.</summary>
        List<BossTarget> InFront() => Players(_brain.Position + _brain.Forward * 3f);

        [Test]
        public void ThreeAttacksInARow_ThenItSitsThereOpen_AndIsOnItsGuardAsAlways()
        {
            Started();
            Rows(3);
            float pause = 0f, longest = 0f;
            Until(() => _brain.IsOpen, () =>
            {
                pause = Begun > 0 && _brain.Phase == PangolinPhase.Stalk ? pause + Step : 0f;
                longest = Mathf.Max(longest, pause);
                return InFront();
            });
            Assert.That(Begun, Is.EqualTo(3));
            Assert.That(longest, Is.LessThan(_brain.Chain.Beat + Step * 3f), "No rest between them.");
            Assert.That(_brain.SitsFor, Is.EqualTo(_config.WindedOpen * 1.4f).Within(0.001f), "Longer than after two.");
            Until(() => !_brain.IsOpen, InFront, 3f);
            float guard = 0f;
            Until(() => _brain.Phase != PangolinPhase.Stalk, () =>
            {
                guard += Step;
                return InFront();
            }, 4f);
            Assert.That(guard, Is.GreaterThan(_config.StalkTime - Step * 2f));
        }

        [Test]
        public void WithMoreToCome_ItOnlyUnrolls_AndIsntOpen()
        {
            Started();
            Rows(2);
            Until(() => _brain.Phase == PangolinPhase.Uncurl, InFront);
            Assert.That(_brain.Unrolls, Is.True);
            Assert.That(_brain.IsOpen, Is.False);
            Assert.That(_brain.Share(fromAbove: false), Is.EqualTo(_config.CoatShare));
            Until(() => Begun == 2, InFront, _config.UnrollTime + 0.5f);
        }

        [Test]
        public void InARow_EveryBlowOnItsFeetHasItsWholeSign([Values(false, true)] bool beside)
        {
            Started();
            Rows(5);
            float sign = 0f;
            int blows = 0;
            for (float t = 0f; t < 90f; t += Step)
            {
                Vector2 way = beside ? new Vector2(_brain.Forward.y, -_brain.Forward.x) : _brain.Forward;
                List<BossTarget> players = Players(_brain.Position + way * 3f);
                Tick(players);
                foreach (PangolinHit hit in _hits)
                {
                    if (hit.Blow == PangolinBlow.Rake || hit.Blow == PangolinBlow.Whip)
                    {
                        blows++;
                        Assert.That(sign, Is.GreaterThan(BossNumbers.ShortestTell), $"{hit.Blow}, {_brain.PhaseTime:F2} s into it");
                    }
                }

                _hits.Clear();
                sign = Mathf.Max(_brain.TimeToBlow(players[0].Position), _brain.TimeToHeavy(players[0].Position)) > 0f ? sign + Step : 0f;
            }

            Assert.That(blows, Is.GreaterThan(4));
        }

        [Test]
        public void ARow_HasOneGoOfRollsAtMost_AndNothingThreeTimesRunning([Values(false, true)] bool together)
        {
            Started(together);
            Rows(5);
            List<BossTarget> players = together ? Players(new Vector2(-8f, -6f), new Vector2(7f, 4f)) : Players(new Vector2(-8f, -6f));
            var row = new List<PangolinAttack>();
            int begun = 0, longest = 0;
            for (float t = 0f; t < 150f; t += Step)
            {
                Tick(players);
                if (Begun == begun)
                {
                    continue;
                }

                begun = Begun;
                if (_brain.Chain.Begun == 1)
                {
                    row.Clear();
                }

                row.Add(_brain.Attack);
                string all = string.Join(", ", row);
                Assert.That(row.Count, Is.LessThanOrEqualTo(5), all);
                Assert.That(row.Count(one => one == PangolinAttack.Roll), Is.LessThanOrEqualTo(1), all);
                Assert.That(row.Count < 3 || row.Skip(row.Count - 3).Distinct().Count() > 1, Is.True, all);
                longest = Mathf.Max(longest, row.Count);
            }

            Assert.That(longest, Is.GreaterThan(2));
        }

        [Test]
        public void ParriedOffItsFeet_ItsRowIsOver_AndItRestsAsAlways()
        {
            Started();
            Rows(5);
            Until(() => _brain.Swipe == 1, InFront);
            Assert.That(_brain.Chain.GoesOn, Is.True);
            int begun = Begun;
            Assert.That(_brain.Parried(), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Assert.That(_brain.SitsFor, Is.EqualTo(_config.ReelOpen));
            float rests = 0f;
            Until(() => Begun > begun, () =>
            {
                rests += Step;
                return InFront();
            }, 10f);
            Assert.That(rests, Is.GreaterThan(_config.ReelOpen + _config.StalkTime - Step * 3f));
        }

        [Test]
        public void BurstOpen_ItsRowIsOver()
        {
            Started();
            Rows(5);
            List<BossTarget> players = Players(Far, new Vector2(4f, 11f));
            StrikeEveryRoll(players);
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Back));
            Assert.That(_brain.Chain.GoesOn, Is.False);
            int begun = Begun;
            Until(() => _brain.Phase == PangolinPhase.Stalk, players, _config.BackOpen + 0.1f);
            Assert.That(Begun, Is.EqualTo(begun), "It lies there as long as always.");
        }

        [Test]
        public void HurtIntoItsNextStage_ItsRowEndsWithTheAttackUnderWay()
        {
            Started();
            Rows(5);
            Until(() => _brain.Phase == PangolinPhase.Rake, InFront);
            int begun = Begun;
            _brain.HealthLeft = _config.Stages[0];
            Until(() => _brain.IsOpen, InFront, 3f);
            Assert.That(Begun, Is.EqualTo(begun));
        }

        [Test]
        public void ARowOfOne_IsAsWithoutAny()
        {
            var alone = new PangolinBrain(_config, new RamCourt(Vector2.zero, Radius, new Vector2[0], new float[0], new float[0])) { Together = true, HealthLeft = 0.5f };
            alone.Begin();
            Started(together: true, health: 0.5f);
            Rows(1);
            List<BossTarget> players = Players(new Vector2(-8f, -6f), new Vector2(7f, 4f));
            for (float t = 0f; t < 90f; t += Step)
            {
                Tick(players);
                alone.Tick(Step, players);
                Assert.That((_brain.Phase, _brain.Attack, _brain.Position), Is.EqualTo((alone.Phase, alone.Attack, alone.Position)), $"At {t:F2} s");
            }
        }

        // ---- the furnace -----------------------------------------------------------------------------------------------------------

        [Test]
        public void TheFurnace_WarnsBeforeItPours_AndOnlyLater()
        {
            Started();
            List<BossTarget> players = Players(Far);
            for (float t = 0f; t < 20f; t += Step)
            {
                Tick(players);
            }

            Assert.That(Count(PangolinEventKind.PourWarns), Is.Zero, "Not while it is whole.");
            _brain.HealthLeft = _config.Stages[0];
            Until(() => _brain.PourWarns, players, 1f);
            Assert.That(_brain.Pours, Is.False);
            Until(() => _brain.Pours, players, _config.PourWarning + 0.1f);
            Until(() => !_brain.Pours, players, _config.PourTime + 0.1f);
            Until(() => _brain.Pours, players, _config.PourRest + _config.PourWarning + 0.1f);
        }

        [Test]
        public void ThroughTheMetal_ItCatchesFire_AndLeavesATrail()
        {
            Started(health: 0.5f);
            // Always on the far side of the middle, so that it has to roll through.
            Until(() => Count(PangolinEventKind.Trail) > 3, () => Players(_brain.Position.sqrMagnitude > 0.1f ? -_brain.Position.normalized * 12f : Far), 60f);
            Assert.That(Count(PangolinEventKind.Alight), Is.GreaterThan(0));
        }

        // ---- the whole fight --------------------------------------------------------------------------------------------------------

        [Test]
        public void ItNeverWaits_AndUsesEverythingItHas()
        {
            Started(together: true);
            float idle = 0f, longest = 0f;
            List<BossTarget> players = Players(new Vector2(-8f, -6f), new Vector2(7f, 4f));
            for (float t = 0f; t < 90f; t += Step)
            {
                Tick(players);
                idle = _brain.Phase == PangolinPhase.Stalk ? idle + Step : 0f;
                longest = Mathf.Max(longest, idle);
            }

            Assert.That(longest, Is.LessThan(_config.StalkMost + 0.1f));
            Assert.That(_brain.Attacks(PangolinAttack.Roll), Is.GreaterThan(2));
            Assert.That(_brain.Attacks(PangolinAttack.Throw), Is.GreaterThan(1));
            Assert.That(_brain.Attacks(PangolinAttack.Rake) + _brain.Attacks(PangolinAttack.Whip), Is.GreaterThan(0));
            Assert.That(_hits.Select(hit => hit.Id).Distinct().Count(), Is.EqualTo(2), "Nowhere in the court is it safe to stand.");
        }

        /// <summary>Whoever stays put and only breaks what comes to stand beside them is struck again and again, at the edge as in the middle.</summary>
        [Test]
        public void NowhereIsSafe_EvenWhileItGrowsItsBlades([Values(0f, 5f, 10f, 15.8f)] float out_, [Values(0f, 130f, 250f)] float bearing)
        {
            Started(health: 0.9f);
            float a = bearing * Mathf.Deg2Rad;
            Vector2 place = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * out_;
            List<BossTarget> players = Players(place);
            for (float t = 0f; t < 75f; t += Step)
            {
                Tick(players);
                for (int i = 0; i < _brain.Blades.Count; i++)
                {
                    if (_brain.Blades.State(i) == BladeState.Stands && (_brain.Blades.At(i) - place).magnitude < 3f)
                    {
                        _brain.BreakBlade(i);
                    }
                }
            }

            Assert.That(_hits.Count, Is.GreaterThan(5));
            Assert.That(Count(PangolinEventKind.BladeGrown), Is.GreaterThan(0));
        }

        [Test]
        public void Reset_PutsItBackToSleep()
        {
            Started(together: true, health: 0.3f);
            Until(() => _brain.Pours && _brain.Blades.Out > 0, Players(Far, new Vector2(3f, 9f)), 60f);
            _brain.Reset();
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Asleep));
            Assert.That(_brain.Pours || _brain.PourWarns, Is.False);
            Assert.That(_brain.Blades.Out, Is.Zero);
            Assert.That(_brain.Position, Is.EqualTo(Vector2.zero));
        }
    }
}
