using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Menus;
using Echo.Progression;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Every boss that beats the party begins anew: whole, and in its first form. With the testing switch it goes on from the last
    /// saved point of its health bar (N215). The Keeper and the Double have tests of their own.
    /// </summary>
    public class BossWipeTests : HandsOnTests
    {
        const float Hurt = 0.4f;

        static readonly string[] Bosses =
        {
            "Mill Hare", "Belfry Stag", "Customs Machine", "Guard-lord", "Mirror Ray", "Clockhorn Ram", "Kiln Pangolin", "Lantern Heron", "Valley Hounds",
        };

        /// <summary>What the tests ask of a boss, whichever it is.</summary>
        sealed class Fight
        {
            /// <summary>From here somebody goes north until it begins.</summary>
            public Vector3 From;
            public Func<bool> IsOn;
            public Func<int> Wipes;
            public Func<float> Left;
            public Action<float> Leave;
            public float[] Forms;
        }

        public override void Setup()
        {
            base.Setup();
            TestingCheats.Reset();
            JourneySave.DisableDiskIO = true;
        }

        public override void TearDown()
        {
            Time.captureFramerate = 0;
            TestingCheats.Reset();
            JourneySave.DisableDiskIO = false;
            JourneyProgression.Clear();
            base.TearDown();
        }

        static string StageOf(string boss) => boss switch
        {
            "Mill Hare" => SceneNames.Awakening,
            "Belfry Stag" => SceneNames.Greenwood,
            "Customs Machine" => SceneNames.WarFront,
            "Guard-lord" => SceneNames.WarFront,
            "Mirror Ray" => SceneNames.SaltPans,
            "Clockhorn Ram" => SceneNames.BuriedPass,
            "Kiln Pangolin" => SceneNames.Ashforge,
            "Lantern Heron" => SceneNames.Fenlight,
            _ => SceneNames.LostValley,
        };

        static T The<T>() where T : Object => Object.FindAnyObjectByType<T>();

        static Fight Find(string boss)
        {
            switch (boss)
            {
                case "Mill Hare":
                {
                    MillHareArena arena = The<MillHareArena>();
                    MillHare hare = arena.Hare;
                    return Of(() => hare.Health, new Vector3(13f, 0f, 197f), () => arena.State == MillFightState.Fighting, () => arena.Wipes, hare.Config.ShedAt);
                }

                case "Customs Machine":
                {
                    CustomsYard yard = The<CustomsYard>();
                    CustomsMachine machine = yard.Machine;
                    return Of(() => machine.Health, new Vector3(12f, machine.transform.position.y, 358f), () => machine.Brain.Phase != MachinePhase.Asleep, () => yard.Wipes);
                }

                case "Guard-lord":
                {
                    GuardLordCourt court = The<GuardLordCourt>();
                    GuardLord lord = court.Lord;
                    return Of(() => lord.Resolve, new Vector3(24.5f, 6.5f, 424f), () => court.State == CourtState.Fighting, () => court.Wipes, lord.Config.Stages);
                }

                case "Mirror Ray":
                {
                    RayPool pool = The<RayPool>();
                    return Of(() => pool.Ray.Charge, new Vector3(6f, 0.2f, 97f), () => pool.State == CourtState.Fighting, () => pool.Wipes, pool.Ray.Config.Stages);
                }

                case "Belfry Stag":
                {
                    StagArena arena = The<StagArena>();
                    BelfryStag stag = arena.Stag;
                    return Of(() => stag.Health, South(stag.Court.Middle, stag.Court.Radius, stag.Floor), () => arena.State == CourtState.Fighting, () => arena.Wipes, stag.Config.Stages);
                }

                case "Clockhorn Ram":
                {
                    RamArena arena = The<RamArena>();
                    ClockhornRam ram = arena.Ram;
                    return Of(() => ram.Health, South(ram.Court.Middle, ram.Court.Radius, ram.Floor), () => arena.State == CourtState.Fighting, () => arena.Wipes, ram.Config.Stages);
                }

                case "Kiln Pangolin":
                {
                    KilnArena arena = The<KilnArena>();
                    KilnPangolin pangolin = arena.Pangolin;
                    return Of(() => pangolin.Health, South(pangolin.Middle, pangolin.Radius, pangolin.Floor), () => arena.State == CourtState.Fighting, () => arena.Wipes, pangolin.Config.Stages);
                }

                case "Lantern Heron":
                {
                    HeronArena arena = The<HeronArena>();
                    LanternHeron heron = arena.Heron;
                    return Of(() => heron.Health, South(heron.Middle, heron.Radius, heron.Floor), () => arena.State == CourtState.Fighting, () => arena.Wipes, heron.Config.Stages);
                }

                default:
                {
                    HoundsCourt court = The<HoundsCourt>();
                    ValleyHounds pair = court.Hounds;
                    return new Fight
                    {
                        From = pair.Middle + Vector3.back * (pair.Radius - 1.5f),
                        IsOn = () => court.State == CourtState.Fighting,
                        Wipes = () => court.Wipes,
                        Left = () => pair.Brain.Share,
                        Leave = left =>
                        {
                            for (int i = 0; i < 2; i++)
                            {
                                pair.Brain.Dog(i).Health = pair.Brain.Dog(i).Strength * left;
                            }
                        },
                        Forms = pair.Config.Howls,
                    };
                }
            }
        }

        static Vector3 South(Vector2 middle, float radius, float floor) => new Vector3(middle.x, floor, middle.y - radius + 1f);

        static Fight Of(Health health, Vector3 from, Func<bool> isOn, Func<int> wipes, params float[] forms) => Of(() => health, from, isOn, wipes, forms);

        /// <summary>Some have another health for two than for one, so it is looked for each time.</summary>
        static Fight Of(Func<Health> health, Vector3 from, Func<bool> isOn, Func<int> wipes, params float[] forms) => new Fight
        {
            From = from,
            IsOn = isOn,
            Wipes = wipes,
            Left = () => health().Fraction,
            Leave = left => health().Set(health().Max * left),
            Forms = forms,
        };

        IEnumerator Enter(Fight fight)
        {
            float north = 0f;
            yield return Until(() =>
            {
                if (fight.IsOn())
                {
                    return true;
                }

                Put(One, fight.From + Vector3.forward * (north += 0.2f));
                return false;
            }, 1.2f, "The fight begins");
        }

        IEnumerator Lose(Fight fight, int wipes)
        {
            fight.Leave(Hurt);
            yield return Until(() =>
            {
                One.ReceiveHit(new IncomingHit(5000f, Vector3.back, 0f));
                return One.IsDead;
            }, 6f, "The party falls");
            yield return Until(() => fight.Wipes() == wipes, 1f, "And has lost");
            yield return Until(() => !One.IsDead, 12f, "Back on their feet");
            Assert.That(fight.IsOn(), Is.False);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator WhoeverLoses_BeginsAtTheBeginning_AndWithTheSwitchAtTheLastSavedPoint([ValueSource(nameof(Bosses))] string boss)
        {
            Time.captureFramerate = 60;
            yield return Load(StageOf(boss));
            yield return For(0.2f);
            Fight fight = Find(boss);
            yield return Enter(fight);
            Assert.That(fight.Left(), Is.EqualTo(1f));

            yield return Lose(fight, 1);
            Assert.That(fight.Left(), Is.EqualTo(1f));
            yield return Enter(fight);
            Assert.That(fight.Left(), Is.EqualTo(1f), "From the beginning");

            TestingCheats.KeepBossProgress = true;
            yield return Lose(fight, 2);
            yield return Enter(fight);
            float point = BossProgress.LastPassed(Hurt, fight.Forms);
            Assert.That(point, Is.InRange(Hurt, 0.99f));
            Assert.That(fight.Left(), Is.EqualTo(point).Within(0.002f), "From where its form began");

            TestingCheats.KeepBossProgress = false;
            yield return Lose(fight, 3);
            yield return Enter(fight);
            Assert.That(fight.Left(), Is.EqualTo(1f), "And without the switch from the beginning again");
        }

        [UnityTest]
        public IEnumerator TheCargoInTheCustomsYard_StandsAgainAfterALoss()
        {
            Time.captureFramerate = 60;
            yield return Load(SceneNames.WarFront);
            yield return For(0.2f);
            Fight fight = Find("Customs Machine");
            yield return Enter(fight);
            List<BreakableCrate> cargo = Object.FindObjectsByType<BreakableCrate>(FindObjectsSortMode.None)
                .Where(crate => crate.name.StartsWith("TL_SealedCargo") && Mathf.Abs(crate.Body.center.x - 12f) < 11f && Mathf.Abs(crate.Body.center.z - 365.5f) < 6f).ToList();
            Assert.That(cargo, Is.Not.Empty);
            foreach (BreakableCrate crate in cargo)
            {
                crate.ReceiveHit(new HitInfo(30f, AttackKind.Heavy, -1, Vector3.forward, 0f));
                Assert.That(crate.IsBroken, Is.True);
            }

            yield return Lose(fight, 1);
            foreach (BreakableCrate crate in cargo)
            {
                Assert.That(crate.IsBroken, Is.False);
                Assert.That(crate.GetComponentsInChildren<Renderer>().Any(renderer => renderer.enabled), Is.True, crate.name);
                Assert.That(crate.GetComponentsInChildren<Collider>().Any(body => body.enabled && !body.isTrigger), Is.True, crate.name);
            }
        }
    }
}
