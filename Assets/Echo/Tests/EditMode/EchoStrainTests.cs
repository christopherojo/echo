using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>N427: echoes wear a boss down until it stands open, go after their foe and strike harder with somebody.</summary>
    public class EchoStrainTests
    {
        BossChainConfig _config;
        EchoStrain _strain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<BossChainConfig>();
            _strain = new EchoStrain(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static HitInfo Blow(AttackKind kind, int charge = 0, bool finisher = false) =>
            new HitInfo(10f, kind, 0, Vector3.forward, 0f, finisher, 0, charge, isEcho: true);

        [Test]
        public void HeavierBlows_LeaveMore()
        {
            int light = EchoStrain.Weight(Blow(AttackKind.Light));
            int finisher = EchoStrain.Weight(Blow(AttackKind.Light, finisher: true));
            int heavy = EchoStrain.Weight(Blow(AttackKind.Heavy));
            int full = EchoStrain.Weight(Blow(AttackKind.Heavy, 2));
            Assert.That(light, Is.EqualTo(1));
            Assert.That(finisher, Is.GreaterThan(light));
            Assert.That(full, Is.GreaterThan(heavy));
            Assert.That(full, Is.LessThan(_strain.Needed(1)), "No single blow opens a boss.");
        }

        [Test]
        public void EnoughOfThem_OpenIt_AndMoreAreNeededForMorePlayers()
        {
            Assert.That(_strain.Needed(2), Is.GreaterThan(_strain.Needed(1)));
            Assert.That(_strain.Needed(4), Is.GreaterThan(_strain.Needed(3)));
            for (int i = 0; i < _strain.Needed(1); i++)
            {
                Assert.That(_strain.IsDue(1), Is.False);
                Assert.That(_strain.Add(1, 1), Is.True);
            }

            Assert.That(_strain.IsDue(1), Is.True);
            Assert.That(_strain.IsDue(2), Is.False);

            // It waits for as long as the boss can't open.
            _strain.Tick(60f, due: true);
            Assert.That(_strain.IsDue(1), Is.True);

            _strain.Spend();
            Assert.That(_strain.Points, Is.Zero);
            Assert.That(_strain.Add(1, 1), Is.False, "It has only just been open.");
            _strain.Tick(_config.StrainRest + 0.01f);
            Assert.That(_strain.Add(1, 1), Is.True);
        }

        [Test]
        public void WithoutNewOnes_TheyFallOffOneByOne()
        {
            _strain.Add(4, 2);
            for (float t = 0f; t < _config.StrainHolds; t += 0.1f)
            {
                _strain.Tick(0.1f);
            }

            Assert.That(_strain.Points, Is.EqualTo(4), "They hold for a while.");
            for (float t = 0f; t < _config.StrainFalls * 2.2f; t += 0.1f)
            {
                _strain.Tick(0.1f);
            }

            Assert.That(_strain.Points, Is.EqualTo(2));
        }

        [Test]
        public void Together_IsForAShortWhile_AndOnlyForThatFoe()
        {
            StruckTogether.Clear();
            var one = new Foe();
            StruckTogether.Note(one, 10f);
            Assert.That(StruckTogether.IsOn(one, 10.5f), Is.True);
            Assert.That(StruckTogether.IsOn(one, 10f + StruckTogether.Window + 0.1f), Is.False);
            Assert.That(StruckTogether.IsOn(new Foe(), 10.5f), Is.False);
            Assert.That(StruckTogether.IsOn(null, 10.5f), Is.False);
            StruckTogether.Clear();
        }

        sealed class Foe : IHittable
        {
            public bool ReceiveHit(in HitInfo hit) => false;
        }

        [Test]
        public void AnEchoAimsAtTheNearSideOfABigBody_NotAtItsMiddle()
        {
            var body = new Bounds(new Vector3(0f, 2f, 10f), new Vector3(4f, 4f, 6f));
            var from = new Vector3(0f, 1f, 0f);
            Vector3 place = EchoAim.PlaceOn(body, from, new Vector3(2f, 2f, 2f));
            Assert.That(place.z, Is.InRange(7f, 7.6f));
            Assert.That(place.y, Is.EqualTo(1f), "No higher and no lower than it struck.");
            var high = new Bounds(new Vector3(0f, 6f, 10f), new Vector3(4f, 2f, 6f));
            Assert.That(EchoAim.PlaceOn(high, from, new Vector3(2f, 2f, 2f)).y, Is.GreaterThan(4f), "It goes up to one that flies.");
        }

        [Test]
        public void TheNextBlow_IsTheOneToAimFor_AndAfterTheLastItStaysThere()
        {
            var recording = new EchoRecording(1);
            Assert.That(recording.TryGetNextHit(0f, out _), Is.False);
            for (int i = 1; i <= 3; i++)
            {
                recording.AddHit(i, new SwingHitbox(i, Vector3.forward * i, Quaternion.identity, Vector3.one, default));
            }

            recording.TryGetNextHit(-1f, out SwingHitbox next);
            Assert.That(next.SwingId, Is.EqualTo(1));
            recording.TryGetNextHit(1.5f, out next);
            Assert.That(next.SwingId, Is.EqualTo(2));
            recording.TryGetNextHit(9f, out next);
            Assert.That(next.SwingId, Is.EqualTo(3));
        }
    }
}
