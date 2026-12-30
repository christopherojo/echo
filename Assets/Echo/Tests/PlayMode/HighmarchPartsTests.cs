using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Menus;
using Echo.Player;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The parts of Highmarch's road (weak bridge, lift, winch, parcels, guards, cave roof), each built from plain boxes far
    /// from anything in the twin-bell stage and played with the players' own devices.
    /// </summary>
    public class HighmarchPartsTests : HandsOnTests
    {
        static readonly Vector3 Site = new Vector3(400f, 5f, 400f);

        HighmarchConfig _config;

        static Vector3 At(float x, float y, float z) => Site + new Vector3(x, y, z);

        IEnumerator Begin()
        {
            yield return Load(SceneNames.TideLock);
            _config = ScriptableObject.CreateInstance<HighmarchConfig>();
        }

        [TearDown]
        public void DropConfig() => Object.Destroy(_config);

        static void Set(object target, string field, object value)
        {
            FieldInfo found = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(found, Is.Not.Null, $"{target.GetType().Name}.{field}");
            found.SetValue(target, value);
        }

        /// <summary>A component with its fields set before it wakes, as a scene would have them.</summary>
        static T Part<T>(params (string field, object value)[] fields) where T : MonoBehaviour
        {
            var holder = new GameObject(typeof(T).Name);
            holder.SetActive(false);
            var part = holder.AddComponent<T>();
            foreach ((string field, object value) in fields)
            {
                Set(part, field, value);
            }

            holder.SetActive(true);
            return part;
        }

        /// <summary>A solid box between two corners, seen from the site.</summary>
        static GameObject Box(Vector3 min, Vector3 max)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = Site + (min + max) * 0.5f;
            box.transform.localScale = max - min;
            return box;
        }

        static Caption Strip()
        {
            var strip = new GameObject("Strip", typeof(RectTransform));
            strip.SetActive(false);
            var text = new GameObject("Words", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(strip.transform, false);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var caption = strip.AddComponent<Caption>();
            Set(caption, "_text", text);
            return caption;
        }

        IEnumerator Kill(PlayerController player) =>
            Until(() =>
            {
                player.ReceiveHit(new IncomingHit(500f, Vector3.back, 0f));
                return player.IsDead;
            }, 4f, "Dies");

        [UnityTest]
        public IEnumerator AWeakBoard_HoldsARunner_BreaksUnderWhoeverStands_AndReturnsAfterAWipe()
        {
            yield return Begin();
            Box(new Vector3(-4f, -1f, -8f), new Vector3(4f, 0f, 0f));
            Box(new Vector3(-1.5f, -0.2f, 0f), new Vector3(1.5f, 0f, 6f));
            Box(new Vector3(-1.5f, -0.2f, 7.6f), new Vector3(1.5f, 0f, 10f));
            Box(new Vector3(-4f, -1f, 10f), new Vector3(4f, 0f, 18f));

            // Past the middle, so the nearest bank is not the one a player from the near side set out from.
            var board = new GameObject("Board", typeof(BoxCollider));
            board.transform.position = At(0f, -0.1f, 6.8f);
            board.GetComponent<BoxCollider>().size = new Vector3(3f, 0.2f, 1.6f);
            var model = new GameObject("Model").transform;
            model.SetParent(board.transform, false);
            var bridge = Part<WeakBridge>(("_joinManager", Party), ("_config", _config), ("_boards", new[] { board.transform }),
                ("_from", At(0f, 0f, 0f)), ("_to", At(0f, 0f, 10f)), ("_halfWidth", 1.5f), ("_fromBank", At(0f, 0f, -3f)), ("_toBank", At(0f, 0f, 13f)));

            Put(One, At(0f, 0f, -3f));
            yield return For(0.2f);
            float worst = 0f;
            Pad.Stick = Vector2.up;
            yield return Until(() =>
            {
                worst = Mathf.Max(worst, bridge.Boards[0].Wear);
                return One.transform.position.z > Site.z + 12f;
            }, 5f, "Runs across");
            Pad.Stick = Vector2.zero;
            yield return For(0.2f);
            Assert.That(bridge.IsBroken(0), Is.False, "Holds a runner.");
            Assert.That(worst, Is.GreaterThan(0f).And.LessThan(0.5f), "But felt them.");

            float health = One.Life.Health.Current;
            yield return WalkTo(Pad, One, At(0f, 0f, 6.8f));
            yield return Until(() => bridge.Boards[0].IsCreaking && model.localPosition != Vector3.zero, 1f, "Shakes first");
            yield return Until(() => bridge.IsBroken(0), 2f, "Breaks");
            yield return Until(() => bridge.Falls == 1, 2f, "Falls through");
            yield return For(0.2f);
            Assert.That(Vector3.Distance(One.transform.position, At(0f, 0f, 13f)), Is.LessThan(0.5f), "Back on the far bank, where they came from.");
            Assert.That(One.Life.Health.Current, Is.EqualTo(health - 40f).Within(0.01f));
            yield return Until(() => !board.activeSelf, 2f, "The piece is gone");

            yield return Kill(One);
            yield return Until(() => !One.IsDead, 8f, "Comes back");
            yield return Until(() => !bridge.IsBroken(0) && board.activeSelf, 1f, "The board is back");
            Assert.That(Vector3.Distance(board.transform.position, At(0f, -0.1f, 6.8f)), Is.LessThan(0.001f));

            Put(One, At(0f, 0f, -3f));
            yield return For(0.2f);
            yield return WalkTo(Pad, One, At(0f, 0f, 6.8f));
            yield return Until(() => bridge.Falls == 2, 4f, "It bears them, then breaks again");
            yield return For(0.2f);
            Assert.That(Vector3.Distance(One.transform.position, At(0f, 0f, -3f)), Is.LessThan(0.5f), "Back on the near bank, though they fell nearer the far one.");
        }

        [UnityTest]
        public IEnumerator AHoleWithoutBoards_StillPutsThemBack()
        {
            yield return Begin();
            Box(new Vector3(-4f, -1f, -8f), new Vector3(4f, 0f, 0f));
            var bridge = Part<WeakBridge>(("_joinManager", Party), ("_config", _config), ("_from", At(0f, 0f, 0f)), ("_to", At(0f, 0f, 10f)),
                ("_fromBank", At(0f, 0f, -3f)), ("_toBank", At(0f, 0f, 13f)));
            Put(One, At(0f, 0f, -1f));
            yield return For(0.2f);
            Pad.Stick = Vector2.up;
            yield return Until(() => bridge.Falls == 1, 3f, "Runs off into the hole");
            Pad.Stick = Vector2.zero;
            yield return For(0.2f);
            Assert.That(One.transform.position.y, Is.EqualTo(Site.y).Within(0.2f));
            Assert.That(One.transform.position.z, Is.LessThan(Site.z));
        }

        GameObject _topGate;
        GameObject _bottomGate;
        PartyLift _lift;

        void BuildLift()
        {
            Box(new Vector3(-4f, -1f, -9f), new Vector3(4f, 0f, -1.5f));
            Box(new Vector3(-4f, 3.5f, 1.5f), new Vector3(4f, 4f, 9f));
            GameObject platform = Box(new Vector3(-1.5f, -0.3f, -1.5f), new Vector3(1.5f, 0f, 1.5f));
            platform.AddComponent<Rigidbody>().isKinematic = true;
            _topGate = Box(new Vector3(-1.5f, 4f, 1.5f), new Vector3(1.5f, 6f, 1.7f));
            _bottomGate = Box(new Vector3(-1.5f, 0f, -1.7f), new Vector3(1.5f, 2f, -1.5f));
            _lift = Part<PartyLift>(("_joinManager", Party), ("_config", _config), ("_platform", platform.transform), ("_bottom", Site.y), ("_top", Site.y + 4f),
                ("_area", new Rect(Site.x - 1.5f, Site.z - 1.5f, 3f, 3f)), ("_topGate", _topGate), ("_bottomGate", _bottomGate),
                ("_topWait", At(0f, 4f, 3f)), ("_bottomWait", At(0f, 0f, -3f)));
        }

        static float Above(PlayerController player) => player.transform.position.y - Site.y;

        [UnityTest]
        public IEnumerator TheLift_TakesOnePlayerUpAndDown_AndComesWhenCalled()
        {
            yield return Begin();
            BuildLift();
            Assert.That(_bottomGate.activeSelf, Is.False);
            Assert.That(_topGate.activeSelf, Is.True);

            Put(One, At(0f, 4f, 3f));
            yield return For(1.5f);
            Assert.That(_lift.Ride.Phase, Is.EqualTo(LiftPhase.AtBottom), "Not before it has been ridden up.");

            Put(One, At(0f, 0f, -4f));
            yield return For(0.2f);
            yield return WalkTo(Pad, One, At(0f, 0f, 0f));
            int teleports = One.TeleportCount;
            yield return Until(() => _lift.Ride.Phase == LiftPhase.Rising, 1.5f, "Leaves");
            Assert.That(_bottomGate.activeSelf, Is.True);
            int frames = 0;
            int airborne = 0;
            yield return Until(() =>
            {
                frames++;
                airborne += One.IsGrounded ? 0 : 1;
                return _lift.Ride.Phase == LiftPhase.AtTop;
            }, 5f, "Arrives");
            Assert.That(airborne, Is.LessThanOrEqualTo(2), $"Stands on it all the way up ({frames} frames).");
            Assert.That(Above(One), Is.EqualTo(4f).Within(0.15f));
            Assert.That(One.TeleportCount, Is.EqualTo(teleports), "Carried, not placed.");
            Assert.That(_topGate.activeSelf, Is.False);
            yield return For(1f);
            Assert.That(_lift.Ride.Phase, Is.EqualTo(LiftPhase.AtTop), "Waits until they have stepped off.");

            yield return WalkTo(Pad, One, At(0f, 4f, 3f));
            yield return WalkTo(Pad, One, At(0f, 4f, 0f));
            yield return Until(() => _lift.Ride.Phase == LiftPhase.Sinking, 1.5f, "Goes down again");
            airborne = 0;
            yield return Until(() =>
            {
                airborne += One.IsGrounded ? 0 : 1;
                return _lift.Ride.Phase == LiftPhase.AtBottom;
            }, 5f, "Is down");
            Assert.That(airborne, Is.LessThanOrEqualTo(2), "Stands on it all the way down.");
            Assert.That(Above(One), Is.EqualTo(0f).Within(0.15f));

            // Fallen back up, so to speak: now it comes for them.
            Put(One, At(0f, 4f, 3f));
            yield return Until(() => _lift.Ride.Phase == LiftPhase.AtTop, 5f, "Comes up empty");
        }

        [UnityTest]
        public IEnumerator TheLift_WaitsForALivingPartner()
        {
            yield return Begin();
            BuildLift();
            Put(One, At(0f, 0f, -5f));
            yield return For(0.2f);
            yield return Join();
            Put(One, At(-0.8f, 0f, 0f));
            Put(Two, At(0.8f, 0f, -4f));
            yield return For(1.5f);
            Assert.That(_lift.Ride.Phase, Is.EqualTo(LiftPhase.AtBottom), "Not without the other one.");
            yield return WalkTo(Pad, Two, At(0.8f, 0f, 0f));
            yield return Until(() => _lift.Ride.Phase == LiftPhase.AtTop, 6f, "Takes both");
            Assert.That(Above(One), Is.EqualTo(4f).Within(0.15f));
            Assert.That(Above(Two), Is.EqualTo(4f).Within(0.15f));

            Put(One, At(-0.8f, 4f, 5f));
            Put(Two, At(0.8f, 4f, 5f));
            yield return Kill(Two);
            Put(One, At(-0.8f, 4f, 0f));
            yield return Until(() => _lift.Ride.Phase == LiftPhase.Sinking, 1.5f, "Doesn't wait for a fallen one");
        }

        /// <summary>A winch with its levers 7.8 m apart, a gate, and a post on call.</summary>
        Winch BuildWinch(out LiftGate gate, out GuardPost relief, out WinchLever[] levers, GuardPost roomGuard = null, WinchIce ice = null)
        {
            Box(new Vector3(-12f, -1f, -12f), new Vector3(12f, 0f, 12f));
            GameObject bars = Box(new Vector3(-1f, 0f, 9f), new Vector3(1f, 2f, 9.2f));
            gate = Part<LiftGate>(("_gate", bars.transform), ("_block", bars.GetComponent<Collider>()), ("_travel", Vector3.down * 2f), ("_time", 0.3f));
            var lunger = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Prefabs/Lunger.prefab").GetComponent<Enemy>();
            relief = Part<GuardPost>(("_joinManager", Party), ("_prefabs", new[] { lunger }), ("_places", new[] { At(0f, 0f, -11f) }), ("_yaws", new[] { 0f }), ("_onCall", true));
            levers = new WinchLever[2];
            for (int i = 0; i < 2; i++)
            {
                levers[i] = Part<WinchLever>(("_arm", new GameObject("Arm").transform));
                levers[i].transform.position = At(i == 0 ? -3.9f : 3.9f, 0.8f, 2f);
                levers[i].gameObject.AddComponent<BoxCollider>().size = new Vector3(1.5f, 1.6f, 1.5f);
            }

            var winch = Part<Winch>(("_joinManager", Party), ("_config", _config), ("_levers", levers), ("_wheel", new GameObject("Wheel").transform), ("_gates", new[] { gate }),
                ("_relief", new[] { relief }), ("_roomGuard", roomGuard), ("_ice", ice));
            winch.transform.position = At(0f, 0.8f, 2f);
            return winch;
        }

        static readonly Vector3[] BeforeTheLevers = { new Vector3(-3.9f, 0f, 0.4f), new Vector3(3.9f, 0f, 0.4f) };

        [UnityTest]
        public IEnumerator TheWinch_IsWoundByOnePlayer_GoingFromLeverToLever()
        {
            yield return Begin();
            Winch winch = BuildWinch(out LiftGate gate, out GuardPost relief, out WinchLever[] levers);
            Put(One, At(-3.9f, 0f, -11f));
            yield return For(0.3f);
            Assert.That(levers.Count(lever => lever.Glows), Is.EqualTo(1), "One of them, from however far off.");
            for (int i = 0; i < _config.WinchStrokes; i++)
            {
                int side = i % 2;
                Assert.That(gate.IsOpen, Is.False);
                yield return WalkTo(Pad, One, Site + BeforeTheLevers[side]);
                Assert.That(levers[side].Glows, Is.True, "The one whose turn it is glows.");
                Assert.That(levers[1 - side].Glows, Is.False, "Never both.");
                Pad.Stick = Vector2.up;
                yield return For(0.08f);
                Pad.Stick = Vector2.zero;
                float before = winch.Share;
                yield return Do(Pad, Act.Light, () => winch.Share > before, $"Stroke {i + 1}");
                yield return For(0.6f);
                Assert.That(levers[side].IsDown, Is.True);
                Assert.That(levers[1 - side].IsDown, Is.EqualTo(winch.IsTurned), "Throwing one lifts the other.");
            }

            Assert.That(winch.IsTurned, Is.True);
            Assert.That(gate.IsOpen, Is.True);
            yield return Frame();
            Assert.That(levers.Any(lever => lever.Glows), Is.False, "Its work is done.");
            Assert.That(relief.Alive, Is.Empty, "Nobody comes running for one player.");
            yield return For(1f);
            Assert.That(gate.WayClear, Is.True);
        }

        [UnityTest]
        public IEnumerator TheWinch_NeedsBothPlayers_AndItsNoiseCallsGuards()
        {
            yield return Begin();
            yield return Join();
            Winch winch = BuildWinch(out LiftGate gate, out GuardPost relief, out WinchLever[] levers);
            Put(One, Site + BeforeTheLevers[0]);
            Put(Two, Site + BeforeTheLevers[1]);
            yield return For(0.4f);
            Assert.That(relief.Alive, Is.Empty);
            Assert.That(relief.Cleared, Is.False, "Empty isn't beaten.");

            yield return Do(Keys, Act.Light, () => winch.Share > 0f, "The first stroke");
            yield return Frame();
            yield return Frame();
            Assert.That(relief.Alive.Count, Is.EqualTo(1), "The noise brings one.");
            Object.Destroy(relief.Alive[0].gameObject);
            yield return For(1.6f);
            Assert.That(winch.Share, Is.Zero, "Left alone it runs back.");
            Assert.That(levers[0].IsDown || levers[1].IsDown, Is.False);

            for (int i = 0; i < 60 && !winch.IsTurned; i++)
            {
                float before = winch.Share;
                yield return Tap(levers[0].Glows ? Keys : Pad, Act.Light, () => winch.Share > before, 2f, $"Stroke {i + 1}");
                yield return For(0.3f);
            }

            Assert.That(winch.IsTurned, Is.True, "A pair winds it.");
            Assert.That(gate.IsOpen, Is.True);
            Assert.That(relief.Cleared, Is.True);
        }

        /// <summary>Whoever struck one sees the other light up, and so on. Never both, never none.</summary>
        [UnityTest]
        public IEnumerator TheGlow_RunsOverToTheOtherLever_WithEveryStroke([Values(1, 2)] int players)
        {
            yield return Begin();
            if (players == 2)
            {
                yield return Join();
                Put(Two, At(6f, 0f, -6f));
            }

            Winch winch = BuildWinch(out _, out _, out WinchLever[] levers);
            Put(One, At(-6f, 0f, -6f));
            yield return Frame();
            var blow = new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f);
            int needed = players == 2 ? _config.WinchStrokesTogether : _config.WinchStrokes;
            for (int stroke = 0; stroke < needed; stroke++)
            {
                int turn = stroke % 2;
                Assert.That(winch.Next, Is.EqualTo(turn), $"Stroke {stroke + 1}");
                Assert.That(levers[turn].Glows && !levers[1 - turn].Glows, Is.True, $"Before stroke {stroke + 1}: exactly the one that is next.");
                float before = winch.Share;
                levers[1 - turn].ReceiveHit(blow);
                Assert.That(winch.Share, Is.EqualTo(before), "The other one doesn't count,");
                Assert.That(levers[turn].Glows && !levers[1 - turn].Glows, Is.True, "and the light stays where it is.");
                levers[turn].ReceiveHit(blow);
                Assert.That(winch.Share, Is.GreaterThan(before));
                bool last = stroke == needed - 1;
                Assert.That(levers[turn].Glows, Is.False, "It goes out at the very blow,");
                Assert.That(levers[1 - turn].Glows, Is.EqualTo(!last), "and the other one lights up, as long as there is something to do.");
                Assert.That(levers[turn].PassesOn, Is.EqualTo(!last), "A spark runs over.");
                yield return Frame();
                Assert.That(levers.Count(lever => lever.Glows), Is.EqualTo(last ? 0 : 1));
            }

            Assert.That(winch.IsTurned, Is.True);
        }

        /// <summary>The testing page's way past it (<see cref="IRiddle"/>): everything happens that happens when it is wound.</summary>
        [UnityTest]
        public IEnumerator TheWinch_CanBeSolved_AndOpensItsGate()
        {
            yield return Begin();
            Winch winch = BuildWinch(out LiftGate gate, out _, out WinchLever[] levers);
            Put(One, At(0f, 0f, -6f));
            yield return For(0.2f);
            IRiddle riddle = winch;
            Assert.That(riddle.IsSolved, Is.False);
            riddle.Solve();
            Assert.That(riddle.IsSolved, Is.True);
            Assert.That(winch.Done, Is.EqualTo(2), "The save has it.");
            Assert.That(levers.Any(lever => lever.Glows), Is.False);
            yield return For(1f);
            Assert.That(gate.WayClear, Is.True);
        }

        [UnityTest]
        public IEnumerator TheWinch_IsFastInIce_UntilItsHallIsFree()
        {
            yield return Begin();
            var lunger = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Prefabs/Lunger.prefab").GetComponent<Enemy>();
            Put(One, At(-3.9f, 0f, 0.4f));
            var guard = Part<GuardPost>(("_joinManager", Party), ("_prefabs", new[] { lunger }), ("_places", new[] { At(0f, 0f, -11f) }), ("_yaws", new[] { 0f }));
            Transform lump = Box(new Vector3(-4.4f, 0.4f, 1.5f), new Vector3(-3.4f, 1.6f, 2.5f)).transform;
            Object.Destroy(lump.GetComponent<Collider>());
            var ice = Part<WinchIce>(("_ice", new[] { lump }));
            Winch winch = BuildWinch(out _, out _, out WinchLever[] levers, guard, ice);
            yield return For(0.3f);
            Assert.That(winch.IsFrozen, Is.True);
            levers[0].ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return For(0.2f);
            Assert.That(winch.Share, Is.Zero, "A blow only chips the ice.");
            Assert.That(levers.Any(lever => lever.Glows), Is.False, "Nothing glows while it can't be thrown.");

            yield return Until(() =>
            {
                foreach (Enemy one in guard.Alive.ToArray())
                {
                    one.ReceiveHit(new HitInfo(9999f, AttackKind.Heavy, -1, Vector3.back, 0f));
                }

                return guard.Cleared;
            }, 5f, "The hall is free");
            Assert.That(levers.Any(lever => lever.Glows), Is.False, "Not before the ice is gone.");
            yield return Until(() => !winch.IsFrozen, _config.WinchThaw + 0.5f, "The ice melts");
            yield return Frame();
            Assert.That(levers[0].Glows, Is.True, "Now one of them glows,");
            Assert.That(levers[1].Glows, Is.False, "and only one.");
            yield return Until(() => ice.IsGone && !lump.gameObject.activeSelf, _config.WinchThaw, "All of it goes");
            levers[0].ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return For(0.2f);
            Assert.That(winch.Share, Is.GreaterThan(0f));
        }

        [UnityTest]
        public IEnumerator TheYardsDoor_SlamsBehindTheParty_AndOpensOnceTheGuardsAreBeaten()
        {
            yield return Begin();
            yield return Join();
            Box(new Vector3(-20f, -1f, -12f), new Vector3(20f, 0f, 30f));
            var lunger = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Prefabs/Lunger.prefab").GetComponent<Enemy>();
            Put(One, At(-1f, 0f, -6f));
            Put(Two, At(1f, 0f, -6f));
            var guard = Part<GuardPost>(("_joinManager", Party), ("_prefabs", new[] { lunger }), ("_places", new[] { At(0f, 0f, 26f) }), ("_yaws", new[] { 0f }));
            Collider block = Box(new Vector3(-3f, 0f, -0.3f), new Vector3(3f, 4f, 0.3f)).GetComponent<Collider>();
            var door = Part<YardDoor>(("_joinManager", Party), ("_config", _config), ("_guard", guard), ("_left", new GameObject("Left").transform), ("_right", new GameObject("Right").transform),
                ("_block", block), ("_insideZ", Site.z + 0.5f), ("_slamZ", Site.z + 2.6f), ("_farZ", Site.z + 7.8f), ("_middle", At(0f, 0f, 10f)));
            yield return For(0.3f);
            Assert.That(door.WayClear, Is.True);
            Put(One, At(-1f, 0f, 4f));
            yield return For(0.3f);
            Assert.That(door.WayClear, Is.True, "It waits for the other one.");
            Put(Two, At(1f, 0f, 4f));
            yield return For(0.5f);
            Assert.That(door.IsShut, Is.True);
            Assert.That(door.WayClear, Is.False);

            yield return Until(() =>
            {
                foreach (Enemy one in guard.Alive.ToArray())
                {
                    one.ReceiveHit(new HitInfo(9999f, AttackKind.Heavy, -1, Vector3.back, 0f));
                }

                return guard.Cleared;
            }, 5f, "The yard is free");
            yield return Until(() => door.WayClear, 4f, "And the way back open again");
        }

        [UnityTest]
        public IEnumerator OverTheEdge_OneIsSetDownWhereOneStood()
        {
            yield return Begin();
            Box(new Vector3(-10f, -1f, -10f), new Vector3(10f, 0f, 0f));
            var edge = Part<CliffEdge>(("_joinManager", Party), ("_config", _config),
                ("_middles", Enumerable.Range(-20, 41).Select(i => At(i * 0.5f, 0f, 0f)).ToArray()), ("_inward", Enumerable.Repeat(new Vector2(0f, -1f), 41).ToArray()));
            Put(One, At(0f, 0f, -4f));
            yield return For(0.3f);
            float health = One.Life.Health.Current;
            Pad.Stick = Vector2.up;
            yield return Until(() => edge.Falls == 1, 5f, "Over the edge");
            Pad.Stick = Vector2.zero;
            yield return For(0.3f);
            Assert.That(One.transform.position.y, Is.EqualTo(Site.y).Within(0.3f));
            Assert.That(One.transform.position.z, Is.LessThan(Site.z - _config.EdgeSafe + 0.2f), "Well inside.");
            Assert.That(One.Life.Health.Current, Is.LessThan(health).And.GreaterThan(0f));
        }

        [UnityTest]
        public IEnumerator AGuardPost_HasMoreGuards_WhileTwoPlay()
        {
            yield return Begin();
            Box(new Vector3(-30f, -1f, -10f), new Vector3(30f, 0f, 10f));
            var lunger = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Prefabs/Lunger.prefab").GetComponent<Enemy>();
            Put(One, At(3f, 0f, 0f));
            var post = Part<GuardPost>(("_joinManager", Party), ("_prefabs", new[] { lunger, lunger, lunger }), ("_places", new[] { At(16f, 0f, 0f), At(18f, 0f, 3f), At(18f, 0f, -3f) }),
                ("_yaws", new[] { 270f, 270f, 270f }), ("_forTwo", 2));
            yield return For(0.3f);
            Assert.That(post.Alive.Count, Is.EqualTo(1));

            yield return Join();
            Put(Two, At(2f, 0f, 1f));
            yield return For(0.3f);
            Assert.That(post.Alive.Count, Is.EqualTo(1), "Nobody appears out of thin air before the party's eyes.");
            Put(One, At(-20f, 0f, 0f));
            Put(Two, At(-20f, 0f, 1f));
            yield return For(0.3f);
            Assert.That(post.Alive.Count, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator AGuardPost_StaggersLargeTwoPlayerGroups_AndReinforcesAsEnemiesFall()
        {
            yield return Begin();
            yield return Join();
            Box(new Vector3(-30f, -1f, -10f), new Vector3(30f, 0f, 10f));
            var lunger = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Prefabs/Lunger.prefab").GetComponent<Enemy>();
            var spitter = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Prefabs/Spitter.prefab").GetComponent<Enemy>();
            Put(One, At(-9f, 0f, 0f));
            Put(Two, At(-9f, 0f, 2f));
            var prefabs = new[] { lunger, lunger, spitter, lunger, lunger, spitter, lunger };
            var places = new[] { At(4f, 0f, 0f), At(6f, 0f, 2f), At(6f, 0f, -2f), At(8f, 0f, 1f), At(8f, 0f, -1f), At(10f, 0f, 2f), At(10f, 0f, -2f) };
            var yaws = new[] { 270f, 270f, 270f, 270f, 270f, 270f, 270f };
            var post = Part<GuardPost>(("_joinManager", Party), ("_prefabs", prefabs), ("_places", places), ("_yaws", yaws), ("_forTwo", 4));
            yield return For(0.3f);

            Assert.That(post.Alive.Count, Is.EqualTo(4), "At most 4 guards stand at once so 2P has room to move.");
            Assert.That(post.ReserveCount, Is.EqualTo(3), "Remaining 2P guards wait in reserve.");
            Assert.That(post.Alive.Any(g => g.name == "Spitter"), Is.True, "Opening wave keeps mixed enemy types.");

            // Defeat 2 of the opening 4 -> 2 reinforcements rise!
            void Fell(Enemy guard) => guard.ReceiveHit(new HitInfo(9999f, AttackKind.Heavy, -1, Vector3.back, 0f));
            Fell(post.Alive[0]);
            Fell(post.Alive[1]);
            yield return For(0.3f);

            Assert.That(post.Alive.Count, Is.EqualTo(4), "Two reinforcements rose once two fell.");
            Assert.That(post.ReserveCount, Is.EqualTo(1));
            Assert.That(post.Cleared, Is.False);

            // Defeat everyone remaining -> final reserve rises and clearing all marks post Cleared.
            for (int round = 0; round < 3 && !post.Cleared; round++)
            {
                foreach (Enemy guard in new List<Enemy>(post.Alive))
                {
                    Fell(guard);
                }

                yield return For(0.3f);
            }

            Assert.That(post.Cleared, Is.True);
            Assert.That(post.Alive, Is.Empty);
            Assert.That(post.ReserveCount, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator AGuardPost_IsMannedAgainAfterAWipe_UnlessItWasCleared()
        {
            yield return Begin();
            Box(new Vector3(-10f, -1f, -10f), new Vector3(10f, 0f, 10f));
            var lunger = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Prefabs/Lunger.prefab").GetComponent<Enemy>();
            Vector3[] places = { At(-3f, 0f, 0f), At(3f, 0f, 0f) };
            var post = Part<GuardPost>(("_joinManager", Party), ("_prefabs", new[] { lunger, lunger }), ("_places", places), ("_yaws", new[] { 90f, 180f }));
            int emptied = 0;
            post.Emptied += () => emptied++;
            yield return For(1f);
            Assert.That(post.Alive.Count, Is.EqualTo(2));
            Assert.That(Vector3.Distance(post.Alive[0].transform.position, places[0]), Is.LessThan(0.3f), "Stands there until someone comes.");
            Assert.That(Vector3.Angle(post.Alive[0].transform.forward, Vector3.right), Is.LessThan(5f));

            void Fell(Enemy guard) => guard.ReceiveHit(new HitInfo(9999f, AttackKind.Heavy, -1, Vector3.back, 0f));
            Enemy survivor = post.Alive[1];
            Fell(post.Alive[0]);
            yield return For(0.2f);
            Assert.That(post.Alive.Count, Is.EqualTo(1));
            Assert.That(post.Cleared, Is.False);

            yield return Kill(One);
            yield return Until(() => !One.IsDead, 8f, "Comes back");
            yield return Until(() => post.Alive.Count == 2, 1f, "Manned again");
            yield return Frame();
            Assert.That(survivor == null, Is.True, "Afresh, not beside the old ones.");

            foreach (Enemy guard in new List<Enemy>(post.Alive))
            {
                Fell(guard);
            }

            yield return Until(() => post.Cleared, 1f, "Cleared");
            Assert.That(emptied, Is.EqualTo(1));
            yield return Kill(One);
            yield return Until(() => !One.IsDead, 8f, "Comes back");
            yield return For(0.5f);
            Assert.That(post.Alive, Is.Empty);
            Assert.That(emptied, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ARoof_OpensForEveryAreaUnderIt()
        {
            yield return Begin();
            Box(new Vector3(-12f, -1f, -4f), new Vector3(12f, 0f, 4f));
            Renderer roof = Box(new Vector3(-12f, 5f, -4f), new Vector3(12f, 5.2f, 4f)).GetComponent<Renderer>();
            var reveal = Part<InteriorReveal>(("_joinManager", Party), ("_interior", new Bounds(At(-8f, 1f, 0f), new Vector3(4f, 4f, 4f))),
                ("_more", new[] { new Bounds(At(8f, 1f, 0f), new Vector3(4f, 4f, 4f)) }), ("_hideWhileInside", new[] { roof }));
            foreach ((float x, bool inside) in new[] { (0f, false), (8f, true), (0f, false), (-8f, true) })
            {
                Put(One, At(x, 0f, 0f));
                yield return For(0.2f);
                Assert.That(reveal.AnyoneInside, Is.EqualTo(inside), $"At {x}");
                Assert.That(roof.shadowCastingMode, Is.EqualTo(inside ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On), $"At {x}");
            }
        }
    }
}
