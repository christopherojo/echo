using System.Collections;
using System.Linq;
using System.Text;
using Echo.Bosses;
using Echo.Player;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Somebody walks from the last ground of every stage into its way out, on the stick alone: no jumping, no pushing along
    /// a wall. The way on is taken as open; what opens it is tested with each stage.
    /// </summary>
    public sealed class WaysOutTests : HandsOnTests
    {
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TheWayOut_IsWalkedWithoutAJump(
            [Values("Awakening", "WarFront", "SaltPans", "Greenwood", "Highmarch", "MusterGround", "BuriedPass", "TangledMile", "Ashforge", "LastSpan", "Fenlight", "FenFerry", "LostValley")] string stage)
        {
            yield return Load(stage);
            yield return For(0.3f);
            SendGuardsAway();
            var exit = Object.FindAnyObjectByType<StageExit>(FindObjectsInactive.Include);
            Assert.That(exit, Is.Not.Null, "The stage has a way out.");
            for (Transform part = exit.transform; part != null; part = part.parent)
            {
                part.gameObject.SetActive(true); // Saltcoast's comes with the end of its last fight
            }

            // It only says where the way out is: left to itself it would take the party on its journey while the next stage loads.
            exit.enabled = false;
            if (!exit.IsOpen)
            {
                // As after Continue: its guard lies beaten, the great bridge hangs, and the ferry has landed.
                foreach (BossGround ground in Object.FindObjectsByType<BossGround>(FindObjectsSortMode.None))
                {
                    ground.SetDone(2);
                }

                yield return For(0.3f);
                Assert.That(exit.IsOpen, Is.True, "Beaten: the way is open.");
            }

            OpenTheWay();

            (float x, float y, float z)[] way = Way(stage);
            Put(One, Ground(way[0].x, way[0].y, way[0].z));
            yield return For(0.4f);
            for (int i = 1; i < way.Length; i++)
            {
                yield return Go(new Vector2(way[i].x, way[i].z), exit);
            }

            Assert.That(exit.Gate.Contains(One.transform.position), Is.True, () => $"Not in the way out: {State(One)}");
        }

        /// <summary>From open ground to the middle of the way out.</summary>
        static (float x, float y, float z)[] Way(string stage)
        {
            switch (stage)
            {
                case "Awakening": return new[] { (13f, 30f, 214f), (13f, 0f, 221f), (18f, 0f, 230f), (25.4f, 0f, 233.6f), (31.4f, 0f, 239f), (31.6f, 0f, 246f), (28f, 0f, 257f) };
                case "WarFront": return new[] { (24.5f, 30f, 437.5f), (24.5f, 0f, 444f), (25.2f, 0f, 454f), (28f, 0f, 463f) };
                case "SaltPans": return new[] { (-24f, 40f, 123f), (-33f, 0f, 123f), (-39f, 0f, 123f) };
                case "Greenwood": return new[] { (-1f, 40f, 214f), (-2.2f, 0f, 218f), (-2.2f, 0f, 225f) };
                case "Highmarch": return new[] { (32f, 29f, 140f), (32f, 0f, 149f), (32f, 0f, 158f) };
                case "MusterGround": return new[] { (0f, 2f, 12.5f), (0f, 0f, 16f), (-0.4f, 0f, 21f), (0.4f, 0f, 26f), (0.4f, 0f, 28.5f) };
                case "BuriedPass": return new[] { (24f, 14f, 142f), (15.6f, 0f, 147.2f), (11f, 0f, 151.4f), (6.4f, 0f, 156.4f), (2f, 0f, 161.4f), (0f, 0f, 165f), (0f, 0f, 173.5f) };
                case "TangledMile": return new[] { (18.5f, 19f, 56f), (18.6f, 0f, 61f), (21.4f, 0f, 66f), (26f, 0f, 70.4f), (28f, 0f, 73.4f) };
                case "Ashforge": return new[] { (-42f, 23f, 126f), (-42f, 0f, 130f), (-43.6f, 0f, 134.6f), (-42f, 0f, 140f), (-42f, 0f, 151.5f) };
                case "LastSpan": return new[] { (0f, 12f, 125.5f), (0f, 0f, 132f), (0f, 0f, 138f), (0f, 0f, 142f) };
                case "FenFerry": return new[] { (11.5f, 3f, 0.8f), (16.5f, 0f, 0.4f), (21f, 0f, 0f), (24.5f, 0f, 0f) };
                case "Fenlight": return new[] { (2f, 2f, 182f), (2f, 0f, 186f), (0.6f, 0f, 189.6f), (-0.6f, 0f, 194f), (-1f, 0f, 198f), (-1f, 0f, 208f) };
                default: return new[] { (6f, 21f, 214f), (8.4f, 0f, 221.4f), (8f, 0f, 229f), (6f, 0f, 240f) };
            }
        }

        static Vector3 Ground(float x, float y, float z)
        {
            var from = new Vector3(x, y + 1f, z);
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : from;
        }

        static void OpenTheWay()
        {
            foreach (BossGround ground in Object.FindObjectsByType<BossGround>(FindObjectsSortMode.None))
            {
                ground.enabled = false;
            }

            // Won, as far as this goes: otherwise they shut their gates again.
            foreach (MonoBehaviour fight in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(one => one is MillHareArena || one is GuardLordCourt))
            {
                fight.enabled = false;
            }

            // The race is won.
            foreach (Echo.Mile.SealGate gate in Object.FindObjectsByType<Echo.Mile.SealGate>(FindObjectsSortMode.None))
            {
                gate.SetDone(1);
            }

            foreach (string name in new[] { "Way On", "Way Back", "Mill Gate Ahead" })
            {
                foreach (Transform bar in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == name))
                {
                    bar.gameObject.SetActive(false);
                }
            }

            foreach (GuardLordDoor door in Object.FindObjectsByType<GuardLordDoor>(FindObjectsSortMode.None))
            {
                door.Burst();
            }

            // Crates give way to a sword.
            foreach (BreakableCrate crate in Object.FindObjectsByType<BreakableCrate>(FindObjectsSortMode.None))
            {
                crate.gameObject.SetActive(false);
            }
        }

        IEnumerator Go(Vector2 to, StageExit exit)
        {
            Vector2 Away() => to - new Vector2(One.transform.position.x, One.transform.position.z);
            float limit = Away().magnitude / 7f * 1.6f + 0.6f;
            var trail = new StringBuilder();
            float next = 0f;
            for (float t = 0f; t < limit && Away().magnitude > 0.5f && !exit.Gate.Contains(One.transform.position); t += Time.deltaTime)
            {
                if (t >= next)
                {
                    next += 0.25f;
                    trail.Append($"{t:F2} s {One.transform.position} {Time.timeScale:F0}; ");
                }

                Pad.Stick = Away().normalized;
                Keys.Stick = Pad.Stick;
                yield return Frame();
            }

            Pad.Stick = Keys.Stick = Vector2.zero;
            yield return Frame();
            Assert.That(Away().magnitude < 0.9f || exit.Gate.Contains(One.transform.position), Is.True, () => $"Stuck on the way to {to}: {State(One)}; in front: {InFront(to)}; inside: {Around()}; stunned {One.Life.IsStunned}; led by the game {One.InputSource.Scripted}; held by {One.Holder}; camera {Camera.main?.transform.forward}; way: {trail}");
        }

        /// <summary>Everything solid that the player's body stands in or touches: a cast doesn't tell of these.</summary>
        string Around() => string.Join(", ", Physics.OverlapCapsule(One.transform.position + Vector3.up * 0.5f, One.transform.position + Vector3.up * 1.4f, 0.45f, ~0, QueryTriggerInteraction.Ignore)
            .Where(solid => solid.GetComponentInParent<PlayerController>() == null).Select(solid => $"{solid.transform.parent?.name}/{solid.name} {solid.bounds}"));

        /// <summary>Everything solid that the player's body would meet on the way to a place, near first.</summary>
        string InFront(Vector2 to)
        {
            Vector3 at = One.transform.position;
            Vector3 way = new Vector3(to.x - at.x, 0f, to.y - at.z);
            var words = new StringBuilder();
            foreach (RaycastHit hit in Physics.CapsuleCastAll(at + Vector3.up * 0.75f - way.normalized * 0.3f, at + Vector3.up * 1.4f - way.normalized * 0.3f, 0.35f,
                way.normalized, way.magnitude + 0.3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(hit => hit.distance))
            {
                if (hit.collider.GetComponentInParent<PlayerController>() == null)
                {
                    words.Append($"{hit.collider.transform.parent?.name}/{hit.collider.name} at {hit.distance:F1} m, {hit.point}; ");
                }
            }

            return words.ToString();
        }
    }
}
