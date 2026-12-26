using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Who joins the Lantern Keeper, and when.</summary>
    public class KeeperCompanyTests
    {
        const float Step = 1f / 60f;

        LanternKeeperConfig _config;
        KeeperCompany _company;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<LanternKeeperConfig>();
            _company = new KeeperCompany(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <summary>Who comes in this time.</summary>
        (int Fighters, int Shooters) After(float seconds, bool together = true, bool calm = true, int alive = 0, int shooters = 0)
        {
            int fighters = 0, shoot = 0;
            for (float t = 0f; t < seconds; t += Step)
            {
                KeeperGuest guest = _company.Tick(Step, calm, together, alive, shooters);
                fighters += guest == KeeperGuest.Fighter ? 1 : 0;
                shoot += guest == KeeperGuest.Shooter ? 1 : 0;
            }

            return (fighters, shoot);
        }

        [Test]
        public void NobodyComes_SoonAfterHeHasDrawnFromTheCrown()
        {
            Assert.That(After(_config.CompanyFirst - 0.1f), Is.EqualTo((0, 0)));
            Assert.That(After(0.3f), Is.EqualTo((1, 0)));
            _company.Reset();
            Assert.That(After(_config.CompanyFirst - 0.1f), Is.EqualTo((0, 0)));
        }

        [Test]
        public void NeverMoreThanTwoAtOnce_AndOnlyOneBesideSomebodyAlone()
        {
            Assert.That(After(60f, alive: _config.Company), Is.EqualTo((0, 0)));
            Assert.That(After(60f, together: false, alive: _config.CompanyAlone), Is.EqualTo((0, 0)));
            Assert.That(_config.Company, Is.LessThanOrEqualTo(2));
            Assert.That(_config.CompanyAlone, Is.LessThanOrEqualTo(1));
        }

        [Test]
        public void OnlySoManyInAll()
        {
            (int fighters, int shooters) = After(300f);
            Assert.That(fighters + shooters, Is.EqualTo(_config.CompanyInAll));
            Assert.That(shooters, Is.EqualTo(1), "Every third one shoots");
            _company.Reset();
            (fighters, shooters) = After(300f, together: false);
            Assert.That(fighters + shooters, Is.EqualTo(_config.CompanyInAllAlone));
        }

        [Test]
        public void ASecondShooter_NeverComes()
        {
            Assert.That(After(300f, alive: 1, shooters: 1).Shooters, Is.Zero);
        }

        [Test]
        public void NobodyComes_WhileHeAsksForAllTheirEyes()
        {
            Assert.That(After(60f, calm: false), Is.EqualTo((0, 0)));
            Assert.That(After(0.1f), Is.EqualTo((1, 0)), "But as soon as it is calm");
        }
    }
}
