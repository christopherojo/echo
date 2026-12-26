using System.Collections.Generic;
using Echo.Combat;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What stops people where a crate stands goes when the crate does.</summary>
    public class BreakableCrateSolidsTests
    {
        // Far from whatever scene is open.
        static readonly Vector3 Place = new Vector3(5000f, 0f, 5000f);

        readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        BreakableCrate Crate(Vector3 centre)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(box);
            box.name = "Crate";
            box.transform.position = Place + centre;
            box.GetComponent<Collider>().isTrigger = true; // as the installer leaves one that had no body
            return box.AddComponent<BreakableCrate>();
        }

        Collider Unseen(Vector3 centre, Vector3 size)
        {
            var box = new GameObject("Cargo");
            _made.Add(box);
            box.transform.position = Place + centre;
            var collider = box.AddComponent<BoxCollider>();
            collider.size = size;
            return collider;
        }

        static bool IsSolidAt(Vector3 at)
        {
            Physics.SyncTransforms();
            return Physics.CheckSphere(Place + at, 0.2f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        }

        static HitInfo Blow => new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f);

        [Test]
        public void MendedCrates_StandAsBefore_AndOnlyThoseInThere()
        {
            BreakableCrate one = Crate(Vector3.zero), other = Crate(Vector3.right * 20f);
            one.GetComponent<Collider>().isTrigger = false;
            Assert.That(IsSolidAt(Vector3.zero), Is.True);
            one.ReceiveHit(Blow);
            other.ReceiveHit(Blow);
            Assert.That(IsSolidAt(Vector3.zero), Is.False);
            BreakableCrate.MendAll(at => at.x < Place.x + 10f && at.x > Place.x - 10f);
            Assert.That(one.IsBroken, Is.False);
            Assert.That(one.GetComponent<Renderer>().enabled, Is.True);
            Assert.That(IsSolidAt(Vector3.zero), Is.True);
            Assert.That(other.IsBroken, Is.True);
            one.ReceiveHit(Blow);
            Assert.That(one.IsBroken, Is.True, "It can be broken once more.");
        }

        [Test]
        public void AnUnseenBoxThatStandsInForACrate_GoesWithIt()
        {
            Vector3 at = new Vector3(0f, 0.5f, 0f);
            BreakableCrate crate = Crate(at);
            Collider unseen = Unseen(at, new Vector3(1.1f, 1f, 1.1f));
            Assert.That(BreakableCrateSolids.Settle(new[] { crate }), Is.EqualTo(1));
            Assert.That(unseen.enabled, Is.False);
            Assert.That(IsSolidAt(at), Is.True, "The crate itself stops people now.");
            crate.ReceiveHit(Blow);
            Assert.That(IsSolidAt(at), Is.False, "Nothing is left of it.");
        }

        [Test]
        public void AnUnseenBoxThatServesMoreThanACrate_Stays()
        {
            BreakableCrate crate = Crate(new Vector3(0f, 0.5f, 0f));
            Collider wall = Unseen(new Vector3(2f, 0.5f, 0f), new Vector3(5f, 1f, 1f));
            Assert.That(BreakableCrateSolids.Settle(new[] { crate }), Is.Zero);
            Assert.That(wall.enabled, Is.True);
        }

        [Test]
        public void ABoxOneCanSee_IsNoStandIn()
        {
            Vector3 at = new Vector3(0f, 0.5f, 0f);
            BreakableCrate crate = Crate(at);
            GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(stone);
            stone.transform.position = Place + at;
            Assert.That(BreakableCrateSolids.Settle(new[] { crate }), Is.Zero);
            Assert.That(stone.GetComponent<Collider>().enabled, Is.True);
        }

        [Test]
        public void ACrateOnTopOfABrokenOne_ComesDownWithIt_ButNotTheOneBeside()
        {
            BreakableCrate below = Crate(new Vector3(0f, 0.5f, 0f));
            BreakableCrate above = Crate(new Vector3(0f, 1.5f, 0f));
            BreakableCrate beside = Crate(new Vector3(1.6f, 0.5f, 0f));
            Physics.SyncTransforms();
            below.ReceiveHit(Blow);
            Assert.That(above.IsBroken, Is.True);
            Assert.That(beside.IsBroken, Is.False);
        }
    }
}
