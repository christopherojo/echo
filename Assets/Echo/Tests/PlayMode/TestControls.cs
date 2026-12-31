using System;
using System.Collections;
using System.Collections.Generic;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    [Flags]
    enum Act
    {
        None = 0,
        Light = 1,
        Heavy = 2,
        Roll = 4,
        Jump = 8,
        Parry = 16,
        Echo = 32,
    }

    /// <summary>
    /// One player's hands in a test, on a keyboard or a pad. Sends the device's whole state every frame: on a busy machine
    /// the test input can drop a single queued press, and the next frame's state puts that right.
    /// </summary>
    sealed class TestControls
    {
        static readonly (Act act, Key key, GamepadButton button)[] Buttons =
        {
            (Act.Light, Key.J, GamepadButton.West), (Act.Heavy, Key.K, GamepadButton.North), (Act.Roll, Key.LeftShift, GamepadButton.LeftTrigger),
            (Act.Jump, Key.Space, GamepadButton.South), (Act.Parry, Key.L, GamepadButton.East), (Act.Echo, Key.E, GamepadButton.RightShoulder),
        };

        readonly InputDevice _device;

        public TestControls(InputDevice device)
        {
            _device = device;
        }

        /// <summary>X east, Y north; a keyboard rounds it to eight directions.</summary>
        public Vector2 Stick;
        public Act Held;

        public void Send()
        {
            if (_device is Gamepad)
            {
                var state = new GamepadState { leftStick = Vector2.ClampMagnitude(Stick, 1f), leftTrigger = (Held & Act.Roll) != 0 ? 1f : 0f };
                foreach ((Act act, Key _, GamepadButton button) in Buttons)
                {
                    if (act != Act.Roll && (Held & act) != 0)
                    {
                        state = state.WithButton(button);
                    }
                }

                InputSystem.QueueStateEvent(_device, state);
                return;
            }

            var keys = new List<Key>();
            foreach ((Act act, Key key, GamepadButton _) in Buttons)
            {
                if ((Held & act) != 0)
                {
                    keys.Add(key);
                }
            }

            const float push = 0.38f; // half way between straight and diagonal
            if (Stick.y > push) keys.Add(Key.W);
            if (Stick.y < -push) keys.Add(Key.S);
            if (Stick.x > push) keys.Add(Key.D);
            if (Stick.x < -push) keys.Add(Key.A);
            InputSystem.QueueStateEvent(_device, new KeyboardState(keys.ToArray()));
        }
    }

    /// <summary>Plays a scene through the players' devices: player 1 on <see cref="Keys"/> (and the pad, until someone joins on it).</summary>
    public abstract class HandsOnTests : SteadyInput
    {
        internal TestControls Keys { get; private set; }
        internal TestControls Pad { get; private set; }
        protected PlayerJoinManager Party { get; set; }
        protected PlayerController One => Party.Players[0];
        protected PlayerController Two => Party.Players[1];
        protected static EchoCaster Echoes(PlayerController player) => player.GetComponent<EchoCaster>();

        /// <summary>One echo in hand, as from a fountain: everybody begins without.</summary>
        protected static void GiveEcho(PlayerController player) => Echoes(player).Charges.Refill();

        /// <summary>Keeps virtual test input flowing reliably in batchmode even when another window takes focus (issue 11).</summary>
        public override void Setup()
        {
            base.Setup();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        /// <summary>Forgets who travelled to a stage: the next test that loads it would start with that party, in twos if they were two. Nor does a cheat outlive its test.</summary>
        public override void TearDown()
        {
            Echo.World.StageTravel.Abandon();
            PartyHandoff.Clear();
            Echo.Menus.TestingCheats.Reset();
            base.TearDown();
        }

        protected IEnumerator Load(string scene)
        {
            Keys = new TestControls(InputSystem.AddDevice<Keyboard>());
            Pad = new TestControls(InputSystem.AddDevice<Gamepad>());
            // A scene that isn't in the build is given by its path.
            yield return scene.EndsWith(".unity")
                ? UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single))
                : SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            Party = Object.FindAnyObjectByType<PlayerJoinManager>();
        }

        protected IEnumerator Frame()
        {
            Keys.Send();
            Pad.Send();
            yield return null;
        }

        protected IEnumerator For(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return Frame();
            }
        }

        protected IEnumerator Until(System.Func<bool> done, float maxSeconds, string what)
        {
            // Asked once a frame and never again after a yes: some of these count or do something themselves.
            bool isDone = done();
            for (float t = 0f; t < maxSeconds && !isDone; t += Time.deltaTime)
            {
                yield return Frame();
                isDone = done();
            }

            Assert.That(isDone, Is.True, () => $"{what} (player 1: {State(One)})");
        }

        /// <summary>What a player is up to, for a failed test's message.</summary>
        protected static string State(PlayerController player)
        {
            EchoCaster echo = Echoes(player);
            string echoInfo = echo != null ? $", echo {echo.Phase} ({echo.Charges?.Ready ?? -1} chg)" : "";
            return $"at {player.transform.position}, health {player.Life.Health.Current:F0}{(player.IsDead ? ", dead" : "")}{(player.IsStunned ? ", stunned" : "")}, " +
                $"{(player.IsGrounded ? "grounded" : "in the air")}, velocity {player.Velocity}, attack {(player.IsAttacking ? player.CurrentAttack.ToString() : "none")}, " +
                $"controller {(player.GetComponent<CharacterController>().enabled ? "on" : "OFF")}, script {(player.isActiveAndEnabled ? "on" : "OFF")}, paused {GamePause.IsPaused}, time x{Time.timeScale}, devices {player.InputSource?.Devices.Count}{echoInfo}";
        }

        /// <summary>Holds a button until it has done its work, then lets go for a frame.</summary>
        internal IEnumerator Do(TestControls hands, Act act, System.Func<bool> done, string what)
        {
            hands.Held = act;
            yield return Until(done, 1f, what);
            hands.Held = Act.None;
            yield return Frame();
        }

        /// <summary>Taps a button again and again until it has done its work, as anybody would whose first press came too early.</summary>
        internal IEnumerator Tap(TestControls hands, Act act, System.Func<bool> done, float maxSeconds, string what)
        {
            int frame = 0;
            yield return Until(() =>
            {
                hands.Held = frame++ % 6 < 3 ? act : Act.None;
                return done();
            }, maxSeconds, what);
            hands.Held = Act.None;
            yield return Frame();
        }

        /// <summary>A crate that stands in the way gets smashed, as anybody would.</summary>
        static void SmashCratesBeside(PlayerController player)
        {
            foreach (Collider near in Physics.OverlapSphere(player.transform.position + Vector3.up * 0.6f, 1f))
            {
                var crate = near.GetComponentInParent<Echo.World.BreakableCrate>();
                if (crate != null && !crate.IsBroken)
                {
                    crate.ReceiveHit(new HitInfo(20f, AttackKind.Light, 0, player.transform.forward, 0f));
                }
            }
        }

        internal IEnumerator WalkTo(TestControls hands, PlayerController player, Vector3 place, float maxSeconds = 4f)
        {
            Vector2 Away() => new Vector2(place.x - player.transform.position.x, place.z - player.transform.position.z);
            for (float t = 0f; t < maxSeconds && Away().magnitude > 0.3f; t += Time.deltaTime)
            {
                hands.Stick = Away().normalized;
                SmashCratesBeside(player);
                yield return Frame();
            }

            hands.Stick = Vector2.zero;
            yield return Frame();
            Assert.That(Away().magnitude, Is.LessThan(0.6f), () => $"Walk to {place} (at {player.transform.position}; beside them: {Beside(player)})");
        }

        /// <summary>What a walk may have ended at, for the message.</summary>
        static string Beside(PlayerController player)
        {
            var names = new List<string>();
            foreach (Collider near in Physics.OverlapSphere(player.transform.position + Vector3.up, 0.75f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!near.transform.IsChildOf(player.transform))
                {
                    names.Add(near.transform.parent != null ? $"{near.transform.parent.name}/{near.name}" : near.name);
                }
            }

            return names.Count > 0 ? string.Join(", ", names) : "nothing";
        }

        /// <summary>Takes away every enemy but these. Groups that still hold some back for two players send no more.</summary>
        protected static void SendGuardsAway(params Enemy[] but)
        {
            foreach (Enemy foe in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (Array.IndexOf(but, foe) < 0)
                {
                    Object.Destroy(foe.gameObject);
                }
            }

            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                post.enabled &= post.ReserveCount == 0;
            }
        }

        protected static void Put(PlayerController player, Vector3 position)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.SetPositionAndRotation(position + Vector3.up * 0.05f, Quaternion.identity);
            body.enabled = true;
        }

        /// <summary>A guard between two lands has just fallen: a clasp of the crown rises, the way on is shut until somebody has it, and player 1 takes it.</summary>
        protected IEnumerator TakeClasp(BossGround ground, int part)
        {
            yield return For(0.1f);
            BossCrownDrop clasp = Object.FindAnyObjectByType<BossCrownDrop>();
            Assert.That(clasp, Is.Not.Null, "Every boss of the journey leaves a part of the crown.");
            Assert.That(clasp.GetComponent<CrownPiece>().Piece, Is.EqualTo(part));
            Assert.That(ground.Done, Is.EqualTo(1), "Beaten, but it is still there.");
            Assert.That(ground.WayOnOpen, Is.False, "Not without it.");
            yield return Until(() => clasp.IsShown || clasp.IsCollected, 14f, "It rises");
            Put(One, clasp.transform.position);
            yield return Until(() => clasp.IsCollected, 3f, "They take it");
            Assert.That(CrownProgressOverlay.IsShardRecovered(part), Is.True);
            yield return Until(() => ground.WayOnOpen, 8f, "The way on opens");
            Assert.That(ground.Done, Is.EqualTo(2));
        }

        protected IEnumerator Join()
        {
            // One long frame on a busy machine must not end the hold too early.
            for (float t = 0f; t < 1f || Party.Players.Count < 2 && t < 4f; t += Time.unscaledDeltaTime)
            {
                InputSystem.QueueStateEvent(InputSystem.GetDevice<Gamepad>(),
                    new GamepadState().WithButton(GamepadButton.Start));
                yield return null;
            }

            yield return For(0.2f);
            Assert.That(Party.Players.Count, Is.EqualTo(2));
        }
    }
}
