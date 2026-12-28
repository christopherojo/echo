using Echo.Session;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace Echo.Tests.EditMode
{
    public class PlayerDeviceRosterTests : InputTestFixture
    {
        Keyboard _keyboard;
        Mouse _mouse;
        Gamepad _padA;
        Gamepad _padB;
        PlayerDeviceRoster _roster;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _padA = InputSystem.AddDevice<Gamepad>();
            _padB = InputSystem.AddDevice<Gamepad>();
            _roster = new PlayerDeviceRoster();
        }

        [Test]
        public void Solo_PlayerOneOwnsEverySupportedDevice()
        {
            var touch = InputSystem.AddDevice<Touchscreen>();

            _roster.StartSolo(new InputDevice[] { _keyboard, _mouse, _padA, touch });

            Assert.That(_roster.PlayerCount, Is.EqualTo(1));
            Assert.That(_roster.DevicesFor(0), Is.EquivalentTo(new InputDevice[] { _keyboard, _mouse, _padA }));
        }

        [Test]
        public void Join_WithGamepad_MovesOnlyThatGamepad()
        {
            _roster.StartSolo(new InputDevice[] { _keyboard, _mouse, _padA, _padB });

            Assert.That(_roster.TryJoin(_padB, out int index), Is.True);

            Assert.That(index, Is.EqualTo(1));
            Assert.That(_roster.DevicesFor(1), Is.EquivalentTo(new InputDevice[] { _padB }));
            Assert.That(_roster.DevicesFor(0), Is.EquivalentTo(new InputDevice[] { _keyboard, _mouse, _padA }));
        }

        [Test]
        public void Join_WithKeyboard_MovesKeyboardAndMouseTogether()
        {
            _roster.StartSolo(new InputDevice[] { _keyboard, _mouse, _padA });

            Assert.That(_roster.TryJoin(_keyboard, out _), Is.True);

            Assert.That(_roster.DevicesFor(1), Is.EquivalentTo(new InputDevice[] { _keyboard, _mouse }));
            Assert.That(_roster.DevicesFor(0), Is.EquivalentTo(new InputDevice[] { _padA }));
        }

        [Test]
        public void WhatPlayerOneBeganWith_NobodyJoinsWith()
        {
            _roster.First = _padA;
            _roster.StartSolo(new InputDevice[] { _keyboard, _mouse, _padA, _padB });
            Assert.That(_roster.DevicesFor(0).Count, Is.EqualTo(4), "Alone they may use everything.");
            Assert.That(_roster.TryJoin(_padA, out _), Is.False);
            Assert.That(_roster.MayJoin(_padB), Is.True);
            Assert.That(_roster.TryJoin(_keyboard, out _), Is.True);
            Assert.That(_roster.DevicesFor(0), Is.EquivalentTo(new InputDevice[] { _padA, _padB }));

            _roster.First = _keyboard;
            _roster.StartSolo(new InputDevice[] { _keyboard, _mouse, _padA });
            Assert.That(_roster.TryJoin(_keyboard, out _), Is.False);
            Assert.That(_roster.TryJoin(_mouse, out _), Is.False, "The mouse goes with the keys.");
            Assert.That(_roster.TryJoin(_padA, out _), Is.True);
            Assert.That(_roster.DevicesFor(0), Is.EquivalentTo(new InputDevice[] { _keyboard, _mouse }));
        }

        [Test]
        public void Join_RefusedWhenPlayerOneWouldHaveNoDevices()
        {
            _roster.StartSolo(new InputDevice[] { _keyboard, _mouse });

            Assert.That(_roster.TryJoin(_keyboard, out _), Is.False);
            Assert.That(_roster.PlayerCount, Is.EqualTo(1));
        }

        [Test]
        public void Join_RefusedWhenFull()
        {
            var padC = InputSystem.AddDevice<Gamepad>();
            var padD = InputSystem.AddDevice<Gamepad>();
            _roster.StartSolo(new InputDevice[] { _keyboard, _padA, _padB, padC, padD });
            _roster.TryJoin(_padA, out _);
            _roster.TryJoin(_padB, out _);
            Assert.That(_roster.TryJoin(padC, out int last), Is.True);
            Assert.That(last, Is.EqualTo(3));

            Assert.That(_roster.TryJoin(padD, out _), Is.False);
            Assert.That(_roster.PlayerCount, Is.EqualTo(PlayerDeviceRoster.MaxPlayers));
        }

        [Test]
        public void Leave_ReturnsDevicesToPlayerOne()
        {
            _roster.StartSolo(new InputDevice[] { _keyboard, _padA });
            _roster.TryJoin(_padA, out int index);

            Assert.That(_roster.TryLeave(index), Is.True);

            Assert.That(_roster.PlayerCount, Is.EqualTo(1));
            Assert.That(_roster.DevicesFor(0), Is.EquivalentTo(new InputDevice[] { _keyboard, _padA }));
        }

        [Test]
        public void Leave_PlayerOneCannotLeave()
        {
            _roster.StartSolo(new InputDevice[] { _keyboard, _padA });

            Assert.That(_roster.TryLeave(0), Is.False);
        }

        [Test]
        public void AddDevice_WhenSolo_GoesToPlayerOne()
        {
            _roster.StartSolo(new InputDevice[] { _keyboard });

            Assert.That(_roster.AddDevice(_padA), Is.EqualTo(0));
            Assert.That(_roster.DevicesFor(0), Contains.Item(_padA));
        }

        [Test]
        public void AddDevice_InCoop_GoesToPlayerWithoutDevices()
        {
            _roster.StartSolo(new InputDevice[] { _keyboard, _padA });
            _roster.TryJoin(_padA, out _);
            _roster.RemoveDevice(_padA);

            Assert.That(_roster.AddDevice(_padB), Is.EqualTo(1));
        }

        [Test]
        public void AddDevice_MouseJoinsWhoeverHasTheKeyboard()
        {
            _roster.StartSolo(new InputDevice[] { _keyboard, _padA });
            _roster.TryJoin(_keyboard, out _);

            Assert.That(_roster.AddDevice(_mouse), Is.EqualTo(1));
        }

        [Test]
        public void AddDevice_InFullCoop_HeldUntilBackToSolo()
        {
            var padC = InputSystem.AddDevice<Gamepad>();
            _roster.StartSolo(new InputDevice[] { _keyboard, _padA, _padB });
            _roster.TryJoin(_padA, out int index);

            Assert.That(_roster.AddDevice(padC), Is.EqualTo(-1));
            Assert.That(_roster.PlayerIndexOf(padC), Is.EqualTo(-1));

            _roster.TryLeave(index);
            Assert.That(_roster.PlayerIndexOf(padC), Is.EqualTo(0));
        }

        /// <summary>N339: the first player may use the keys and a pad, also when their pad comes only after the second one has joined.</summary>
        [Test]
        public void AddDevice_InCoop_ASecondPadGoesToWhoeverHasOnlyTheKeys()
        {
            _roster.StartSolo(new InputDevice[] { _keyboard, _mouse, _padA });
            _roster.TryJoin(_padA, out _);

            Assert.That(_roster.AddDevice(_padB), Is.EqualTo(0));
            Assert.That(_roster.DevicesFor(0), Is.EquivalentTo(new InputDevice[] { _keyboard, _mouse, _padB }));
            Assert.That(_roster.DevicesFor(1), Is.EquivalentTo(new InputDevice[] { _padA }));
        }

        [Test]
        public void RemoveDevice_RemovesFromOwner()
        {
            _roster.StartSolo(new InputDevice[] { _keyboard, _padA });

            Assert.That(_roster.RemoveDevice(_padA), Is.EqualTo(0));
            Assert.That(_roster.DevicesFor(0), Is.EquivalentTo(new InputDevice[] { _keyboard }));
        }
    }
}
