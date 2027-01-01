using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Clockhorn Ram strikes twelve: a rhythm one can learn, and a long opening after it.</summary>
    public class RamTollTests : RamFightTests
    {
        /// <summary>It is in the second part, and has just begun to wind its spring for the twelve.</summary>
        void Strikes(System.Func<List<BossTarget>> players, bool together = false)
        {
            InPart(1, players, together);
            Until(() => _brain.Phase == RamPhase.Toll, players, 90f);
            _hits.Clear();
            _events.Clear();
        }

        [Test]
        public void NoStrokeComesFasterThanOneCanAnswer_AndTheRhythmIsTheSameInEveryBar()
        {
            Assert.That(RamToll.At(_config, 0), Is.GreaterThan(1.5f), "Its spring winds up first.");
            Assert.That(RamToll.NotchAt(_config, RamToll.Strokes - 1), Is.LessThan(RamToll.At(_config, 0)));
            for (int stroke = 1; stroke < RamToll.Strokes; stroke++)
            {
                float gap = RamToll.At(_config, stroke) - RamToll.At(_config, stroke - 1);
                Assert.That(gap, Is.GreaterThanOrEqualTo(0.45f), $"Stroke {stroke}");
                Assert.That(gap, Is.EqualTo(RamToll.Before(_config, stroke)).Within(0.001f));
                if (stroke > RamToll.Bar)
                {
                    Assert.That(gap, Is.EqualTo(RamToll.At(_config, stroke - RamToll.Bar) - RamToll.At(_config, stroke - RamToll.Bar - 1)).Within(0.001f), $"Stroke {stroke}");
                }
            }
        }

        [Test]
        public void ItsBody_IsWhereTheStrokeIs()
        {
            for (int stroke = 0; stroke < RamToll.Strokes; stroke++)
            {
                (string clip, float time) = RamToll.Pose(_config, stroke, 0f);
                if (RamToll.IsHooves(stroke))
                {
                    Assert.That(clip, Is.EqualTo("Stamp"));
                    Assert.That(time, Is.EqualTo(24 / 30f).Within(0.001f));
                    continue;
                }

                bool back = RamToll.ComesBack(stroke);
                Assert.That(clip, Is.EqualTo("Sweep"));
                Assert.That(RamToll.Pose(_config, stroke, RamToll.HalfSwing).Time, Is.EqualTo((back ? 37 : 17) / 30f).Within(0.001f));
                Assert.That(RamToll.Pose(_config, stroke, -RamToll.HalfSwing).Time, Is.EqualTo((back ? 45 : 24) / 30f).Within(0.001f));
            }
        }

        [Test]
        public void ItStrikesTwelve_OnlyFromTheSecondPartOn_Alone_AndThenItsSpringHasRunOut()
        {
            Started();
            InRows(of: 3);
            for (float t = 0f; t < 60f; t += Step)
            {
                Tick(Before());
                Assert.That(_brain.Phase, Is.Not.EqualTo(RamPhase.Toll));
            }

            Another(seed: 5);
            RamPhase was = RamPhase.Buried;
            InRows(of: 3);
            InPart(1, () => Before());
            Until(() =>
            {
                RamPhase before = was;
                was = _brain.Phase;
                Assert.That(was == RamPhase.Toll && before != RamPhase.Stalk, Is.False, "It never comes within a row.");
                return was == RamPhase.Toll;
            }, () => Before(), 90f);
            _events.Clear();
            Until(() => _brain.Phase != RamPhase.Toll, () => Before(), 12f);
            Assert.That(_events.Count(one => one.Kind == RamEventKind.Notch), Is.EqualTo(12));
            Assert.That(_events.Count(one => one.Kind == RamEventKind.Stroke), Is.EqualTo(12));
            Assert.That(_events.Count(one => one.Kind == RamEventKind.Hooves), Is.EqualTo(1), "Only the twelfth shakes the court.");
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Pant));
            Assert.That(_brain.PantFor, Is.EqualTo(_config.TollOpen));
            float held = 0f;
            Until(() => _brain.Phase != RamPhase.Pant, () => { held += Step; return Before(); });
            Assert.That(held, Is.EqualTo(_config.TollOpen).Within(0.05f));
        }

        [Test]
        public void EveryStrokeReachesWhoStandsBeforeIt_WhenItsSignSaysSo()
        {
            Strikes(() => Before());
            Vector2 at = _brain.Position + _brain.Forward * 2.9f;
            float horns = -1f, heavy = -1f;
            int struck = 0;
            Until(() =>
            {
                foreach (RamHit hit in _hits.Where(hit => hit.Blow == RamBlow.TollHorns || hit.Blow == RamBlow.TollHooves || hit.Blow == RamBlow.Stamp))
                {
                    struck++;
                    float said = hit.Blow == RamBlow.TollHorns ? horns : heavy;
                    Assert.That(said, Is.InRange(0f, 0.06f), $"{hit.Blow} {struck}");
                }

                _hits.Clear();
                horns = _brain.TimeToHorns(At(at));
                heavy = _brain.TimeToHeavy(At(at));
                Assert.That(horns > 0f && heavy > 0f, Is.False, "One sign for one blow.");
                return _brain.Phase != RamPhase.Toll;
            }, () => Players(at), 12f);
            Assert.That(struck, Is.EqualTo(12));
        }

        [Test]
        public void EachBar_IsAtSomebodyElse()
        {
            Strikes(() => Players(new Vector2(-4f, -3f), new Vector2(4f, -3f)), together: true);
            var after = new List<int>();
            int stroke = -1;
            Until(() =>
            {
                if (_brain.Stroke != stroke && _brain.Stroke % RamToll.Bar == 0 && _brain.Stroke < RamToll.Strokes)
                {
                    after.Add(_brain.TargetId);
                }

                stroke = _brain.Stroke;
                return _brain.Phase != RamPhase.Toll;
            }, () => Players(new Vector2(-4f, -3f), new Vector2(4f, -3f)), 12f);
            Assert.That(after.Count, Is.EqualTo(4));
            Assert.That(after[0] != after[1] && after[1] != after[2] && after[2] != after[3], Is.True, string.Join(" ", after));
        }

        [Test]
        public void OnlyTheLastTimeItsHornsComeBack_AParryFellsIt()
        {
            Strikes(() => Before());
            int held = 0;
            Until(() =>
            {
                bool horns = _hits.Any(hit => hit.Blow == RamBlow.TollHorns);
                _hits.Clear();
                if (horns)
                {
                    int stroke = _brain.Stroke;
                    _brain.Parried();
                    if (_brain.Phase == RamPhase.Toll)
                    {
                        held++;
                        Assert.That(stroke, Is.LessThanOrEqualTo(RamToll.Fells));
                    }
                }

                return _brain.Phase != RamPhase.Toll;
            }, () => Before(), 12f);
            Assert.That(held, Is.EqualTo(7));
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Reel), "Who holds to the end never hears the twelfth stroke.");
            Assert.That(_brain.IsOpen, Is.True);
        }
    }
}
