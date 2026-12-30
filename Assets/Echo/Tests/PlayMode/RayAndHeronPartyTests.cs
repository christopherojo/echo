using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Menus;
using Echo.Player;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Mirror Ray and the Lantern Heron in their own places, with four who play. What they decide is tested without a scene; this is about the rest.</summary>
    public class RayAndHeronPartyTests : PartyHands
    {
        static T The<T>() where T : Object => Object.FindAnyObjectByType<T>();

        void Heal()
        {
            foreach (PlayerController player in Party.Players.Where(player => !player.IsDead))
            {
                player.Life.Health.Set(player.Life.Health.Max);
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TheRay_IsAfterAllFour_OpensForAllFour_AndSwingsItsTailMeanwhile()
        {
            yield return LoadFor(SceneNames.SaltPans, 4);
            SendGuardsAway();
            RayPool pool = The<RayPool>();
            MirrorRay ray = The<MirrorRay>();
            for (int i = 0; i < 4; i++)
            {
                Put(Player(i), new Vector3(3f + 2f * i, 0.2f, 99f));
            }

            yield return AllUntil(() => pool.State == CourtState.Fighting, 3f, "It begins");
            Assert.That(ray.Charge.Max, Is.EqualTo(BossNumbers.Health(ray.Config.MaxCharge, ray.Config.PartnerCharge, 4)));
            var hunted = new HashSet<int>();
            bool both = false;
            int sweeps = 0, lashes = 0, openings = 0;
            yield return AllUntil(() =>
            {
                Heal();
                MirrorRayBrain brain = ray.Brain;
                if (brain.Phase == RayPhase.Strike)
                {
                    hunted.Add(brain.TargetId);
                }

                bool lies = brain.Phase == RayPhase.Drift;
                if (lies && brain.Openings != openings)
                {
                    // Two at each of its relays.
                    openings = brain.Openings;
                    RayPose pose = brain.Pose;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 at = pose.Position + pose.Right * (i % 2 == 0 ? -3.2f : 3.2f) - pose.Forward * (i < 2 ? 3.1f : 1.6f);
                        Put(Player(i), new Vector3(at.x, 0.2f, at.y));
                    }
                }

                both |= lies && brain.IsOpen(0) && brain.IsOpen(1);
                if (lies && brain.TailTime >= 0f && brain.Lashes != lashes)
                {
                    lashes = brain.Lashes;
                    sweeps++;
                }

                return hunted.Count == 4 && both && sweeps > 1;
            }, 120f, "Everybody has their turn, and its tail comes round while its relays are open");
            Assert.That(ray.HitsDealt, Is.GreaterThan(3), "Nobody got out of its way.");
        }

        /// <summary>One of four down was a storm for the other three.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TheHeron_WhileOneOfFourIsDown_SendsItsEchoAfterOneAtATime()
        {
            yield return LoadFor(SceneNames.Fenlight, 4);
            SendGuardsAway();
            HeronArena arena = The<HeronArena>();
            LanternHeron heron = arena.Heron;
            Vector3 On(Vector2 off) => new Vector3(heron.Middle.x + off.x, heron.Floor + 0.2f, heron.Middle.y + off.y);
            Vector2[] places = { new Vector2(-9f, -2f), new Vector2(0f, -10f), new Vector2(9f, -2f), new Vector2(0f, 9f) };
            for (int i = 0; i < 4; i++)
            {
                Put(Player(i), On(places[i]));
            }

            yield return AllUntil(() => arena.State == CourtState.Fighting, 5f, "It begins");
            yield return AllUntil(() => { Heal(); return heron.Brain.Phase == HeronPhase.Stalk; }, 12f, "It is down");
            Player(3).ReceiveHit(new IncomingHit(100000f, Vector3.forward, 0f));
            yield return AllUntil(() => Player(3).IsDowned, 2f, "One of them is down");

            int most = 0, came = 0;
            var known = new HashSet<HeronRepeat>();
            for (float t = 0f; t < 9f; t += Time.deltaTime)
            {
                Heal();
                foreach (FireSpot lantern in heron.Lanterns.Where(lantern => lantern.Burns))
                {
                    // No light keeps its echo off.
                    lantern.PutOut();
                }

                yield return AllFrame();
                came += heron.Brain.Repeats.Count(known.Add);
                most = Mathf.Max(most, heron.Brain.Repeats.Count);
            }

            Assert.That(Player(3).IsDowned, Is.True, "Nobody has helped them up.");
            Assert.That(most, Is.EqualTo(1), "One at a time, before its second part");
            Assert.That(came, Is.InRange(6, 9));
        }
    }
}
