using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Echo.Arena;
using Echo.Bosses;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Every small foe and every boss that can be called, one after the other on the flat floor of the old arena: each comes, moves, hurts
    /// whoever stands still, can be hurt and beaten, leaves nothing behind, and comes again whole.
    /// </summary>
    public class BossGuestsPlayTests : PartyHands
    {
        static readonly string[] FoeNames =
        {
            "Lunger", "QuayCrab", "Spitter", "PanSkate", "Pipback", "Raker", "Ramkin", "FrontGuardGold", "FrontGuardTide", "Rimebell", "Leafwing",
            "Slagtoad", "Cinderfin", "Snuffwing", "Snarebloom", "Hookhand", "Wayguard", "Tollbell", "Stumplash", "Wakeblade", "Falselight", "Gleaner",
        };

        static readonly string[] BossNames =
        {
            "Mill Hare", "Bulwark", "Customs Machine", "Guard-lord", "Belfry Stag", "Drum Captain", "Clockhorn Ram", "Kiln Pangolin", "Valley Hounds", "The Double",
        };

        const float Radius = 14f;

        FoeList _foes;
        BossGuests _guests;
        HashSet<GameObject> _before;

        public override void TearDown()
        {
            Time.captureFramerate = 0;
            base.TearDown();
        }

        /// <summary>The builders are editor code, which this assembly doesn't know; the tests run in the Editor all the same.</summary>
        static object Built(string method, params object[] with) =>
            Type.GetType("Echo.Editor.BossGuestBuilder, Echo.Editor", throwOnError: true).GetMethod(method, BindingFlags.Public | BindingFlags.Static).Invoke(null, with);

        IEnumerator OnTheFloor(int players = 1)
        {
            Time.captureFramerate = 60;
            yield return LoadFor(SceneNames.Arena, players);
            foreach (Transform block in GameObject.Find("Arena").transform)
            {
                if (block.name != "Ground" && !block.name.StartsWith("Wall"))
                {
                    Object.Destroy(block.gameObject);
                }
            }

            SendGuardsAway();
            Object.FindAnyObjectByType<WaveArena>().enabled = false;
            _foes = (FoeList)Built("Foes");
            _guests = (BossGuests)Built("Build", null, Vector3.zero, Radius, Party, GameObject.Find("HUD"));
            for (int i = 0; i < players; i++)
            {
                Put(Player(i), new Vector3(i * 1.6f, 0f, -5f));
            }

            yield return AllFor(0.5f);
            _before = new HashSet<GameObject>(SceneManager.GetActiveScene().GetRootGameObjects());
        }

        BossGuest Guest(string title) => (BossGuest)_guests.All.First(guest => guest.Title == title);

        /// <summary>Whether somebody has been hurt since the last time; and makes them whole again.</summary>
        bool Hurt()
        {
            bool hurt = false;
            foreach (PlayerController player in Party.Players)
            {
                hurt |= player.Life.Health.Current < player.Life.Health.Max - 0.01f;
                if (!player.IsDead)
                {
                    player.Life.Health.Set(player.Life.Health.Max);
                }
            }

            return hurt;
        }

        /// <summary>Blows from all sides and of all kinds, one every few frames: what guards itself is open to one of them some time.</summary>
        static void Strike(IEnumerable<IHittable> at, int frame, float damage)
        {
            if (frame % 5 != 0)
            {
                return;
            }

            int turn = frame / 5;
            AttackKind[] kinds = { AttackKind.Light, AttackKind.AerialHeavy, AttackKind.Heavy };
            Vector3 way = Quaternion.Euler(0f, turn * 135f, 0f) * Vector3.forward;
            var hit = new HitInfo(damage, kinds[turn % kinds.Length], turn % 3, way, 0f, attackerIndex: 0, isEcho: true);
            foreach (IHittable one in at)
            {
                one.ReceiveHit(hit);
            }
        }

        /// <summary>
        /// Whether whoever strikes gives it time now. Some can only be beaten by one who does: a shell that is struck without end rolls without
        /// end, and as long as both hounds are struck neither gets the other up, before which none can fall for good.
        /// </summary>
        static bool Lets(float time, float after, float pause) => time > after && (time - after) % (1f + pause) < pause;

        /// <summary>What still lies about that could be run into, or that belongs to a fight. Sparks and sounds go by themselves.</summary>
        string[] Left() => SceneManager.GetActiveScene().GetRootGameObjects()
            .Where(one => !_before.Contains(one) && (one.GetComponentInChildren<Enemy>() != null || one.GetComponentInChildren<IHittable>() != null || one.GetComponentInChildren<MoltenPool>() != null))
            .Select(one => one.name).ToArray();

        // ---- the small foes -----------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(60000)]
        public IEnumerator TheseTests_KnowEverybodyWhoCanCome()
        {
            yield return OnTheFloor();
            Assert.That(_foes.Foes.Select(foe => foe.Prefab.name), Is.EquivalentTo(FoeNames));
            Assert.That(_guests.All.Select(guest => guest.Title), Is.EqualTo(BossNames));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AFoe_Comes_Fights_AndCanBeBeaten([ValueSource(nameof(FoeNames))] string prefab)
        {
            yield return OnTheFloor();
            FoeList.Foe foe = _foes.Foes.First(one => one.Prefab.name == prefab);
            var mouth = new Vector3(0f, 0f, 9f);
            for (int time = 0; time < 2; time++)
            {
                Put(One, new Vector3(0f, 0f, -5f));
                yield return AllFor(0.2f);
                Hurt();
                Enemy called = FoeList.Call(foe, mouth, Party.Players);
                Assert.That(called.Health.Fraction, Is.EqualTo(1f), "Whole");
                yield return AllUntil(() => called.HasArrived, 3f, $"{foe.Name} arrives");
                Vector3 from = called.transform.position;
                Assert.That((from - One.transform.position).magnitude, Is.LessThan(17f));

                // A trap waits for somebody to walk over it; everybody else comes for one who stands still.
                bool isTrap = called.Config is SnarebloomConfig, moved = FoeList.IsRooted(foe.Prefab), hurt = false;
                var did = new List<string>();
                for (float t = 0f; t < 40f && !(moved && hurt); t += Time.deltaTime)
                {
                    Vector3 to = called.transform.position - One.transform.position;
                    Hands[0].Stick = isTrap && to.magnitude > 0.2f ? new Vector2(to.x, to.z).normalized : Vector2.zero;
                    yield return AllFrame();
                    moved |= (called.transform.position - from).magnitude > 0.5f;
                    hurt |= Hurt();
                    string now = $"{t:0.0} {called.Melee?.State} at {called.transform.position.y:0.00}, {to.magnitude:0.0} away";
                    if (did.Count == 0 || did[did.Count - 1].Split(' ')[1] != now.Split(' ')[1])
                    {
                        did.Add(now);
                    }
                }

                Assert.That((moved, hurt), Is.EqualTo((true, true)), $"{foe.Name} moves, and hurts a player who stands still ({State(One)}; it did: {string.Join("; ", did.Take(24))})");
                Hands[0].Stick = Vector2.zero;

                int frame = 0;
                yield return AllUntil(() =>
                {
                    Hurt();
                    frame++;
                    if (called != null && !called.IsDead && !Lets(frame / 60f, 20f, 3f))
                    {
                        Strike(new IHittable[] { called }, frame, 20f);
                    }

                    return called == null || called.IsDead;
                }, 90f, $"{foe.Name} can be beaten");
                yield return AllFor(6f);
                Assert.That(called == null, Is.True, $"{foe.Name} is gone");
                Assert.That(Left(), Is.Empty, $"{foe.Name} leaves nothing behind");
            }
        }

        // ---- the bosses ---------------------------------------------------------------------------------------------------------

        /// <summary>How much strength a boss has left (0 to 1).</summary>
        static float Strength(GameObject rig)
        {
            foreach (MonoBehaviour part in rig.GetComponentsInChildren<MonoBehaviour>())
            {
                switch (part)
                {
                    case MillHare hare: return hare.Health.Fraction;
                    case Enemy bulwark: return bulwark.Health.Fraction;
                    case CustomsMachine machine: return machine.Health.Fraction;
                    case GuardLord lord: return lord.Resolve.Fraction;
                    case BelfryStag stag: return stag.Health.Fraction;
                    case DrumCaptain captain: return captain.Health.Fraction;
                    case ClockhornRam ram: return ram.Health.Fraction;
                    case KilnPangolin pangolin: return pangolin.Health.Fraction;
                    case ValleyHounds hounds: return hounds.Brain.Share;
                    case DoubleFight twin: return twin.Brain.Health / twin.Brain.MaxHealth;
                }
            }

            return 0f;
        }

        IEnumerator Called(BossGuest guest)
        {
            guest.Come();
            Assert.That((guest.IsHere, guest.IsBeaten), Is.EqualTo((true, false)));
            Assert.That(_guests.Here, Is.SameAs(guest));
            yield return AllUntil(() => guest.Stage == GuestStage.Fighting, 2f, $"{guest.Title} doesn't take long to come");
            yield return AllFrame();
            Assert.That(Strength(guest.Rig), Is.EqualTo(1f).Within(0.01f), $"{guest.Title} comes whole");
        }

        /// <summary>Struck from all sides until it falls.</summary>
        IEnumerator Beaten(BossGuest guest, float blow = 120f, float most = 240f)
        {
            int frame = 0;
            string last = "";
            yield return AllUntil(() =>
            {
                Hurt();
                frame++;
                if (guest.Stage == GuestStage.Fighting)
                {
                    last = guest.Rig.GetComponentInChildren<KilnPangolin>() is KilnPangolin one ? $"{one.Brain.Phase}, {one.Brain.Returns} of {one.Brain.ReturnsNeeded}, {one.Brain.Cracks} cracks"
                        : guest.Rig.GetComponentInChildren<ValleyHounds>() is ValleyHounds two ? $"{two.Brain.Figure}, {two.Brain.Wakes} wakes, down: {two.Brain.Fallen != null}" : "";
                    if (!Lets(frame / 60f, 30f, 7f))
                    {
                        Strike(guest.Rig.GetComponentsInChildren<IHittable>(), frame, blow);
                    }
                }

                return guest.IsBeaten;
            }, most, $"{guest.Title} can be beaten");
        }

        void AssertGone(BossGuest guest)
        {
            Assert.That((guest.IsHere, guest.Rig == null, _guests.Here == null), Is.EqualTo((false, true, true)), $"{guest.Title} is gone");
            Assert.That(Object.FindObjectsByType<BossBar>(FindObjectsSortMode.None), Is.Empty, $"{guest.Title}: no bar is left");
            Assert.That(Object.FindObjectsByType<HoundsBar>(FindObjectsSortMode.None), Is.Empty, $"{guest.Title}: no bar is left");
            Assert.That(Party.Players.Any(player => player.IsShutIn), Is.False, $"{guest.Title}: nobody is held in a fight that is over");
            Assert.That(Left(), Is.Empty, $"{guest.Title} leaves nothing behind");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator ABoss_Comes_Fights_CanBeBeaten_AndComesAgainWhole([ValueSource(nameof(BossNames))] string title)
        {
            yield return OnTheFloor();
            BossGuest guest = Guest(title);
            yield return Called(guest);
            Vector3 from = guest.Body.position;
            bool moved = false, hurt = false;
            for (float t = 0f; t < 40f && !(moved && hurt); t += Time.deltaTime)
            {
                yield return AllFrame();
                moved |= (guest.Body.position - from).magnitude > 0.5f;
                hurt |= Hurt();
            }

            Assert.That((moved, hurt), Is.EqualTo((true, true)), $"{title} moves, and hurts a player who stands still ({State(One)}; it is at {guest.Body.position})");
            Vector3 off = guest.Body.position;
            Assert.That(new Vector2(off.x, off.z).magnitude, Is.LessThan(Radius + 1.5f), $"{title} stays on the floor");

            yield return Beaten(guest);
            yield return AllUntil(() => !guest.IsHere, 14f, $"{title} doesn't lie there for ever");
            Assert.That(guest.IsBeaten, Is.True);
            yield return AllFor(1f);
            AssertGone(guest);

            yield return Called(guest);
            Beat(guest, 5);
            yield return AllFor(4f);
            guest.Leave();
            Assert.That(guest.IsBeaten, Is.False, "Sent away is not beaten.");
            yield return AllFor(1f);
            AssertGone(guest);

            yield return Called(guest);
            guest.Leave();
        }

        static void Beat(BossGuest guest, int blows)
        {
            for (int i = 0; i < blows; i++)
            {
                Strike(guest.Rig.GetComponentsInChildren<IHittable>(), i * 5, 10f);
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AgainstFour_TheyAreAsStrongAsAtHome()
        {
            yield return OnTheFloor(4);
            BossGuest guest = Guest("Clockhorn Ram");
            yield return Called(guest);
            var ram = guest.Rig.GetComponentInChildren<ClockhornRam>();
            Assert.That(ram.Health.Max, Is.EqualTo(BossNumbers.Health(ram.Config.MaxHealth, ram.Config.PartnerHealth, 4)).Within(0.1f));
            guest.Leave();
            yield return AllFrame();

            guest = Guest("Mill Hare");
            yield return Called(guest);
            var hare = guest.Rig.GetComponentInChildren<MillHare>();
            Assert.That(hare.Health.Max, Is.EqualTo(BossNumbers.Health(hare.Config.MaxHealth, 0f, 4)).Within(0.1f));
            Assert.That(hare.Config.RimHeight, Is.Zero, "No wall stands there.");
            guest.Leave();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheRamsCalves_ComeWithItsStages_AndGoWithIt()
        {
            yield return OnTheFloor(2);
            BossGuest guest = Guest("Clockhorn Ram");
            yield return Called(guest);
            var herd = guest.Rig.GetComponent<GuestHerd>();
            var ram = guest.Rig.GetComponentInChildren<ClockhornRam>();
            Assert.That(ram.Court.StandingWalls, Is.Zero);
            yield return AllUntil(() =>
            {
                Hurt();
                return ram.Court.StandingWalls == ram.Court.Walls;
            }, 25f, "Its boulders have fallen");

            int frame = 0;
            yield return AllUntil(() =>
            {
                Hurt();
                if (ram.Health.Fraction > ram.Config.Stages[0] - 0.05f)
                {
                    Strike(new IHittable[] { ram }, frame++, 60f);
                }

                return herd.Living.Count > 0;
            }, 60f, "Calves come with its second stage");
            Assert.That(herd.Living.All(calf => !calf.GivesMemory), Is.True);
            guest.Leave();
            yield return AllFor(1f);
            AssertGone(guest);
        }
    }
}
