using System.IO;
using Echo.Arena;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The best of the endless arena, in a file of its own.</summary>
    public class ArenaRecordsTests
    {
        string _path;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Application.temporaryCachePath, $"arena-{System.Guid.NewGuid():N}.json");
            ArenaRecords.CustomPath = _path;
        }

        [TearDown]
        public void TearDown()
        {
            ArenaRecords.CustomPath = null;
            if (File.Exists(_path))
            {
                File.Delete(_path);
            }
        }

        [Test]
        public void TheFirstRun_IsTheBest_AndIsStillThereNextTime()
        {
            Assert.That(ArenaRecords.For(2).IsNone, Is.True);
            Assert.That(ArenaRecords.Report(2, new ArenaRecord(7, 31, 1), out ArenaRecord before), Is.True);
            Assert.That(before.IsNone, Is.True);
            ArenaRecords.Reload();
            Assert.That(ArenaRecords.For(2), Is.EqualTo(new ArenaRecord(7, 31, 1)));
        }

        [Test]
        public void ALaterWaveIsBetter_ThenMoreFoes_AndMostBossesCountByThemselves()
        {
            ArenaRecords.Report(2, new ArenaRecord(9, 40, 1), out _);
            Assert.That(ArenaRecords.Report(2, new ArenaRecord(8, 90, 1), out _), Is.False);
            Assert.That(ArenaRecords.Report(2, new ArenaRecord(9, 40, 1), out _), Is.False);
            Assert.That(ArenaRecords.Report(2, new ArenaRecord(9, 41, 1), out ArenaRecord before), Is.True);
            Assert.That(before.Foes, Is.EqualTo(40));
            Assert.That(ArenaRecords.Report(2, new ArenaRecord(6, 5, 3), out _), Is.False);
            ArenaRecords.Reload();
            Assert.That(ArenaRecords.For(2), Is.EqualTo(new ArenaRecord(9, 41, 3)));
        }

        [Test]
        public void EachSizeOfParty_HasItsOwn()
        {
            for (int players = 1; players <= 4; players++)
            {
                ArenaRecords.Report(players, new ArenaRecord(players * 3, players, 0), out _);
            }

            ArenaRecords.Reload();
            for (int players = 1; players <= 4; players++)
            {
                Assert.That(ArenaRecords.For(players).Wave, Is.EqualTo(players * 3));
            }
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("no such thing")]
        [TestCase("{\"Best\":null}")]
        [TestCase("{\"Best\":[{\"Wave\":-4,\"Foes\":-1}]}")]
        public void ABrokenFile_CountsAsNone_AndTheNextRunIsKept(string text)
        {
            File.WriteAllText(_path, text);
            ArenaRecords.Reload();
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            Assert.That(ArenaRecords.For(1).IsNone, Is.True);
            Assert.That(ArenaRecords.For(4).IsNone, Is.True);
            Assert.That(ArenaRecords.Report(1, new ArenaRecord(3, 8, 0), out _), Is.True);
            ArenaRecords.Reload();
            Assert.That(ArenaRecords.For(1).Wave, Is.EqualTo(3));
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
        }

        [Test]
        public void AFileWithFewerParties_KeepsWhatItHas()
        {
            File.WriteAllText(_path, "{\"Best\":[{\"Wave\":4,\"Foes\":9,\"Bosses\":0}]}");
            ArenaRecords.Reload();
            Assert.That(ArenaRecords.For(1).Wave, Is.EqualTo(4));
            Assert.That(ArenaRecords.For(3).IsNone, Is.True);
        }
    }
}
