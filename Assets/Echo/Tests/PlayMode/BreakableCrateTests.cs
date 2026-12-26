using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Menus;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Broken crates and barrels leave nothing solid behind, in the stages as they are built.</summary>
    public class BreakableCrateTests : HandsOnTests
    {
        static readonly string[] Stages =
        {
            SceneNames.Awakening, SceneNames.Greenwood, SceneNames.WarFront, SceneNames.TideLock, SceneNames.SaltPans, SceneNames.Highmarch, SceneNames.BuriedPass,
            SceneNames.Ashforge, SceneNames.Fenlight, SceneNames.LostValley, SceneNames.OldCapital,
        };

        // A market stall's own box stays: its goods stand behind the counter, where nobody walks.

        /// <summary>An unseen box longer than this is the edge of a place, not somebody's idea of a crate.</summary>
        const float EdgeLength = 8f;

        /// <summary>
        /// Rails are the edge of a place however short they are, and stand in or behind a wall one sees: a pot on that wall may have one through it.
        /// </summary>
        static bool IsEdge(Collider box) => box.name.Contains("Rail") || Mathf.Max(box.bounds.size.x, box.bounds.size.z) >= EdgeLength;

        static HitInfo Blow => new HitInfo(20f, AttackKind.Light, 0, Vector3.forward, 0f);

        [UnityTest]
        public IEnumerator NothingUnseenStandsWhereABrokenCrateWas([ValueSource(nameof(Stages))] string stage)
        {
            yield return Load(stage);
            yield return null;
            BreakableCrate[] crates = Object.FindObjectsByType<BreakableCrate>(FindObjectsSortMode.None);
            foreach (BreakableCrate crate in crates)
            {
                crate.ReceiveHit(Blow);
            }

            yield return new WaitForFixedUpdate();
            var left = new List<string>();
            foreach (BreakableCrate crate in crates)
            {
                Assert.That(crate.IsBroken, Is.True);
                Bounds body = crate.Body;
                foreach (Collider near in Physics.OverlapBox(body.center, body.extents * 0.4f, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                {
                    bool own = near.transform.IsChildOf(crate.transform);
                    if (own || BreakableCrateSolids.IsUnseenBox(near) && !IsEdge(near) && !near.name.EndsWith("Stall"))
                    {
                        left.Add($"{crate.name} at {body.center}: {near.name} {near.bounds}");
                    }
                }
            }

            Assert.That(left, Is.Empty, () => string.Join("\n", left));
        }

        /// <summary>Those that were drawn in one piece with the land were only pictures once.</summary>
        [UnityTest]
        public IEnumerator TheLandsOwnCrates_BreakUnderAPlayersSword([Values(SceneNames.Greenwood, SceneNames.BuriedPass)] string stage)
        {
            yield return Load(stage);
            yield return null;
            LooseGood[] goods = Object.FindObjectsByType<LooseGood>(FindObjectsSortMode.None);
            Assert.That(goods.Length, Is.GreaterThanOrEqualTo(9));
            Assert.That(goods.Where(good => good.GetComponent<BreakableCrate>() == null).Select(good => good.name), Is.Empty);

            BreakableCrate one = goods.Select(good => good.GetComponent<BreakableCrate>())
                .OrderBy(crate => Vector3.Distance(crate.Body.center, One.transform.position)).First(crate => crate.Body.size.y > 0.6f);
            float yaw = 0f;
            yield return Until(() =>
            {
                // From whichever side has room to stand.
                Vector3 way = Quaternion.Euler(0f, yaw += 30f, 0f) * Vector3.forward;
                Put(One, one.Body.center - Vector3.up * (one.Body.extents.y - 0.3f) - way * (one.Body.extents.x + 0.7f));
                One.transform.rotation = Quaternion.LookRotation(way);
                return yaw >= 360f || Physics.OverlapSphere(One.transform.position + Vector3.up, 0.35f, Physics.AllLayers, QueryTriggerInteraction.Ignore).All(near => near.transform.IsChildOf(One.transform));
            }, 5f, "Somewhere to stand");
            yield return Tap(Keys, Act.Light, () => one.IsBroken, 4f, "One blow breaks it");
        }

        [UnityTest]
        public IEnumerator TheCustomsYardsCargo_StopsAPlayer_UntilItIsBroken()
        {
            yield return Load(SceneNames.WarFront);
            yield return null;
            Object.FindAnyObjectByType<CustomsMachine>().enabled = false; // it would smash them itself
            var middle = new Vector3(12f, 0.75f, 365.5f);
            BreakableCrate[] cargo = Object.FindObjectsByType<BreakableCrate>(FindObjectsSortMode.None)
                .Where(crate => crate.name.StartsWith("TL_SealedCargo") && Mathf.Abs(crate.Body.center.x - 12f) < 11f && Mathf.Abs(crate.Body.center.z - 365.5f) < 6.1f
                    && crate.Body.min.y < 1.2f)
                .ToArray();
            Assert.That(cargo, Is.Not.Empty);
            BreakableCrate one = cargo.OrderBy(crate => Vector3.Distance(crate.Body.center, middle)).First();
            Vector3 place = one.Body.center;
            place.y = middle.y;
            Vector3 way = (place - middle).normalized;
            Vector3 from = place - way * (Mathf.Max(one.Body.extents.x, one.Body.extents.z) + 1.2f);

            float Away() => new Vector2(place.x - One.transform.position.x, place.z - One.transform.position.z).magnitude;
            float nearest = 0f;
            IEnumerator PushTowardsIt()
            {
                Put(One, from);
                nearest = float.MaxValue;
                for (float t = 0f; t < 1.5f && nearest > 0.3f; t += Time.deltaTime)
                {
                    Keys.Stick = new Vector2(place.x - One.transform.position.x, place.z - One.transform.position.z).normalized;
                    yield return Frame();
                    nearest = Mathf.Min(nearest, Away());
                }

                Keys.Stick = Vector2.zero;
                yield return Frame();
            }

            yield return PushTowardsIt();
            Assert.That(nearest, Is.GreaterThan(0.45f), "It is as solid as it looks.");
            foreach (BreakableCrate crate in cargo)
            {
                crate.ReceiveHit(Blow);
            }

            yield return PushTowardsIt();
            Assert.That(nearest, Is.LessThan(0.35f), () => $"Nothing in the way where it stood (player 1: {State(One)})");
        }
    }
}
