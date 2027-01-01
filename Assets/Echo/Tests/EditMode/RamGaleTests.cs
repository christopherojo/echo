using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Clockhorn Ram's wind: it draws everybody in, then it lets go.</summary>
    public class RamGaleTests : RamFightTests
    {
        /// <summary>It has just begun to spin its horns, on open ground: no wall stands, and none comes down.</summary>
        void Rises()
        {
            _config.BoulderWait = 1000f;
            Started();
            Until(() => _brain.Phase == RamPhase.Gale, () => Before(), 60f);
            _hits.Clear();
            for (int wall = 0; wall < _court.Walls; wall++)
            {
                _court.Break(wall);
            }
        }

        /// <summary>Until it is over, with somebody who walks by themselves and is moved by the wind. Returns where they end up.</summary>
        Vector2 Blows(Vector2 at, System.Func<Vector2, Vector2> walks)
        {
            Until(() => _brain.Phase != RamPhase.Gale, () =>
            {
                at = _court.Inside(at + (walks(at) + _brain.Drift(at)) * Step, 0.4f);
                return Players(at);
            }, 5f);
            return at;
        }

        /// <summary>A place so far from it, toward the side of the court where there is more room.</summary>
        Vector2 FarFromIt(float far) => _brain.Position + (_brain.Position.magnitude > 1f ? -_brain.Position.normalized : Vector2.up) * far;

        [Test]
        public void ItDrawsEverybodyIn_ThenThrowsThemOut()
        {
            Rises();
            Vector2 at = FarFromIt(6f), off = at - _brain.Position;
            Assert.That(_brain.Drift(at), Is.EqualTo(Vector2.zero), "First one hears its horns spin up.");
            Until(() => _brain.PhaseTime > _config.GaleFrom + _config.GaleRise, Players(at));
            Assert.That(Vector2.Dot(_brain.Drift(at), off.normalized), Is.EqualTo(-_config.GalePull).Within(0.01f));
            Assert.That(_config.GalePull, Is.LessThan(7f), "One can run from it.");
            Until(() => _brain.Throws > 0f, Players(at));
            Assert.That(Vector2.Dot(_brain.Drift(at), off.normalized), Is.GreaterThan(3f));
        }

        [Test]
        public void WhoStaysIsDrawnIntoTheBlast_AndWhoRunsIsNot()
        {
            Rises();
            Blows(FarFromIt(8f), _ => Vector2.zero);
            Assert.That(_hits.Count(hit => hit.Blow == RamBlow.Blast), Is.EqualTo(1));

            Another(seed: 5);
            Rises();
            Vector2 way = FarFromIt(1f) - _brain.Position;
            Blows(FarFromIt(3f), at => way * (_brain.PhaseTime > 0.6f ? 7f : 0f));
            Assert.That(_hits.Any(hit => hit.Blow == RamBlow.Blast), Is.False);
        }

        [Test]
        public void TheBlast_IsToldLongBefore_AndToEverybodyItReaches()
        {
            Rises();
            Vector2 at = FarFromIt(3f);
            float told = _brain.TimeToHeavy(At(at));
            Assert.That(told, Is.GreaterThan(1.5f));
            Assert.That(_brain.TimeToHeavy(At(_brain.Position - (at - _brain.Position))), Is.EqualTo(told), "Behind it as well: there is no quiet side.");
            Assert.That(_brain.TimeToHeavy(At(FarFromIt(_config.GaleRadius + 0.5f))), Is.LessThan(0f));
            float waited = 0f;
            Until(() => _hits.Any(hit => hit.Blow == RamBlow.Blast), () => { waited += Step; return Players(at); }, 5f);
            Assert.That(waited, Is.EqualTo(told).Within(0.05f));
        }

        [Test]
        public void BehindAWall_TheAirIsStill()
        {
            Rises();
            Vector2 middle = FarFromIt(3f), way = (middle - _brain.Position).normalized;
            _court.Land(0, middle, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg);
            Vector2 lee = FarFromIt(4.4f);
            Until(() => _brain.Draws >= 1f, Players(lee));
            Assert.That(_brain.Drift(lee), Is.EqualTo(Vector2.zero));
            Assert.That(_brain.Drift(_brain.Position - way * 4.4f), Is.Not.EqualTo(Vector2.zero));
            Until(() => _brain.Phase != RamPhase.Gale, Players(lee));
            Assert.That(_hits.Any(hit => hit.Blow == RamBlow.Blast), Is.False);
        }

        [Test]
        public void TheWind_PushesNobodyOverTheEdge()
        {
            Rises();
            Vector2 out2 = _brain.Position.sqrMagnitude > 0.01f ? _brain.Position.normalized : Vector2.up, edge = out2 * (Radius - 0.5f);
            Until(() => _brain.Throws > 0.5f, Players(edge));
            Assert.That(_brain.Drift(edge), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void AfterOneGale_ThereIsNoOtherForAWhile()
        {
            Started();
            float since = 100f, least = 100f;
            RamPhase was = _brain.Phase;
            int gales = 0;
            for (float t = 0f; t < 120f; t += Step)
            {
                Tick(Before());
                since += Step;
                if (_brain.Phase != was && _brain.Phase == RamPhase.Gale)
                {
                    gales++;
                    least = Mathf.Min(least, since);
                }

                since = _brain.Phase == RamPhase.Gale ? 0f : since;
                was = _brain.Phase;
            }

            Assert.That(gales, Is.GreaterThanOrEqualTo(3));
            Assert.That(least, Is.GreaterThan(_config.GaleRest - 0.1f));
        }
    }
}
