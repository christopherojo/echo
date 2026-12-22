using System.Collections.Generic;
using Echo.Combat;
using Echo.Session;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace Echo.Tests.EditMode
{
    /// <summary>What the party keeps from one stage to the next.</summary>
    public class PartyHandoffTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _padA;
        Gamepad _padB;
        PlayerDeviceRoster _roster;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _padA = InputSystem.AddDevice<Gamepad>();
            _padB = InputSystem.AddDevice<Gamepad>();
            _roster = new PlayerDeviceRoster();
        }

        public override void TearDown()
        {
            PartyHandoff.Clear();
            base.TearDown();
        }

        static List<InputDevice> Devices(params InputDevice[] devices) => new List<InputDevice>(devices);

        [Test]
        public void Restore_GivesEachPlayerTheirOwnDevicesBack()
        {
            _roster.Restore(new[] { Devices(_keyboard), Devices(_padB) }, new InputDevice[] { _keyboard, _padB });
            Assert.That(_roster.PlayerCount, Is.EqualTo(2));
            Assert.That(_roster.DevicesFor(0), Is.EquivalentTo(new InputDevice[] { _keyboard }));
            Assert.That(_roster.DevicesFor(1), Is.EquivalentTo(new InputDevice[] { _padB }));
        }

        [Test]
        public void Restore_DropsWhatIsGone_ButKeepsThePlayer()
        {
            _roster.Restore(new[] { Devices(_keyboard), Devices(_padB) }, new InputDevice[] { _keyboard });
            Assert.That(_roster.PlayerCount, Is.EqualTo(2), "Their pad may come back.");
            Assert.That(_roster.DevicesFor(1), Is.Empty);
        }

        [Test]
        public void Restore_ASoloPlayerAlsoGetsWhatWasPluggedInOnTheWay()
        {
            _roster.Restore(new[] { Devices(_keyboard) }, new InputDevice[] { _keyboard, _padA });
            Assert.That(_roster.PlayerCount, Is.EqualTo(1));
            Assert.That(_roster.DevicesFor(0), Is.EquivalentTo(new InputDevice[] { _keyboard, _padA }));
        }

        [Test]
        public void TheRecord_IsForItsOwnStageOnly_AndFollowsJoinsAndLeaves()
        {
            Assert.That(PartyHandoff.For("WarFront"), Is.Null);
            var state = new PartyState("WarFront", 1);
            state.Members.Add(new PartyMember { Health = 40f, EchoParts = 3, Devices = Devices(_keyboard) });
            PartyHandoff.Set(state);
            Assert.That(PartyHandoff.For("Awakening"), Is.Null);
            Assert.That(PartyHandoff.For("WarFront").Shards, Is.EqualTo(1));

            _roster.StartSolo(new InputDevice[] { _keyboard, _padA });
            Assert.That(_roster.TryJoin(_padA, out _), Is.True);
            state.Follow(_roster);
            Assert.That(state.Members.Count, Is.EqualTo(2));
            Assert.That(state.Members[0].Health, Is.EqualTo(40f), "Player 1 keeps what they came with.");
            Assert.That(state.Members[1].Health, Is.Null, "Someone new starts fresh.");
            Assert.That(state.Members[1].Devices, Is.EquivalentTo(new InputDevice[] { _padA }));

            Assert.That(_roster.TryLeave(1), Is.True);
            state.Follow(_roster);
            Assert.That(state.Members.Count, Is.EqualTo(1));
        }

        [Test]
        public void Health_IsCarried_ButNeverDeadOrOverfull()
        {
            var health = new Health(100f);
            health.Set(35f);
            Assert.That(health.Current, Is.EqualTo(35f));
            health.Set(0f);
            Assert.That(health.Current, Is.EqualTo(35f));
            health.Set(500f);
            Assert.That(health.Current, Is.EqualTo(100f));
        }
    }
}
