using System;
using System.Collections.Generic;
using Echo.Menus;
using UnityEngine;

namespace Echo.Progression
{
    /// <summary>
    /// The beginning of one boss fight, for testing: a place a few steps before it, and what of the stage is done by then. Like a
    /// saved checkpoint (<see cref="SavedCheckpoint"/>), but written down here instead of played to.
    /// </summary>
    public sealed class BossStart
    {
        const int Lessons = (1 << 5) - 1, AtTheMill = 4 << 8;
        const int HeldLogs = 1 << 8 | 1 << 9 | 3;
        const int IsleSeen = 4;

        static readonly string[] CoastTo = { "WarFront", "GuardPost", "TideLock", "Lamplighter" };
        static readonly string[] CapitalTo =
        {
            "CapitalScales", "BridgeRunner", "CapitalHand", $"CapitalIsle={IsleSeen | 3}", "SecondWave", "GuardPost|King's Square", "GuardPost|Shore", "GuardPost|Lake",
        };

        /// <summary>In the order of the journey.</summary>
        public static readonly IReadOnlyList<BossStart> All = new[]
        {
            new BossStart("Mill Hare", SceneNames.Awakening, 4, new Vector3(13f, 0.05f, 197.5f), 0f,
                "AwakeningDirector", $"TutorialDirector={Lessons | AtTheMill}", "WayBarrier", "EchoGate", "BridgeRelicPickup", "ExpandedMechanicsTrials=3", "FirstUpgrade", "WaveArena", "Lamplighter"),
            new BossStart("Customs Machine", SceneNames.WarFront, 2, new Vector3(12f, 0f, 354f), 0f, CoastTo),
            new BossStart("Guard-lord", SceneNames.WarFront, 7, new Vector3(24.5f, 5.5f, 418f), 0f, With(CoastTo, "CustomsYard", "WaveArena", "FlowingWaterBarrier")),
            new BossStart("Mirror Ray", SceneNames.SaltPans, 3, new Vector3(6f, 1.3f, 89.4f), 0f,
                "GuardPost", "MoveDoor", "BellSeal=104", "LeverSeal", "ValveSeal", "SealedGate=7", "Lamplighter"),
            new BossStart("Belfry Stag", SceneNames.Greenwood, 5, new Vector3(28.4f, 15f, 190.3f), -90f,
                "GuardPost", $"Timber={HeldLogs}", "RingedTree", "TimberGate", "LiftSnag", "PartyLift=2", "Lamplighter"),
            new BossStart("Drum Captain", SceneNames.MusterGround, 1, new Vector3(0f, -2.4f, -23f), 0f),
            new BossStart("Clockhorn Ram", SceneNames.BuriedPass, 2, new Vector3(30.2f, 13.5f, 119.6f), 0f, "GuardPost", "GaleWagon", "Lamplighter"),
            new BossStart("Kiln Pangolin", SceneNames.Ashforge, 2, new Vector3(-39.4f, 22f, 96f), 0f,
                "GuardPost", "HandWheel", "SlagField=2", "CastingYard", "CastGear", "Hoist=7", "Lamplighter"),
            new BossStart("Cablewright", SceneNames.LastSpan, 3, new Vector3(0.6f, 9.45f, 87f), 0f, "GuardPost", "HangingBridge", "RunawayWinch"),
            new BossStart("Lantern Heron", SceneNames.Fenlight, 3, new Vector3(2f, 0.4f, 147f), 0f, "FireSpot|Beacon", "LanternTown=7", "Lagoon", "GuardPost", "Lamplighter"),
            new BossStart("Ferry Warden", SceneNames.FenFerry, 1, new Vector3(-12f, 1.65f, 0f), 90f),
            new BossStart("The two Hounds", SceneNames.LostValley, 1, new Vector3(-12f, 17f, 183.6f), 40f,
                "KiteMaker|First", "HoundsRun", "MillHome", "MarketHome", "WashingHome", $"ValleyMorning={0x321}", "GuardPost"),
            new BossStart("Bridge Runner", SceneNames.OldCapital, 2, new Vector3(39.4f, 7f, 63f), 35f,
                "CapitalScales", $"CapitalIsle={IsleSeen | 1}", "GuardPost|Forecourt", "GuardPost|Way Down", "GuardPost|King's Square"),
            new BossStart("The Double", SceneNames.OldCapital, 3, new Vector3(0f, 0.4f, 177.6f), 0f, CapitalTo),
            new BossStart("Lantern Keeper", SceneNames.OldCapital, 3, new Vector3(0f, 0.4f, 177.6f), 0f, With(CapitalTo, "CapitalHall=2")),
        };

        readonly string[] _done;

        /// <param name="order">The stage's own checkpoint there, or a number between two of them.</param>
        /// <param name="done">A kind of thing, or a kind and a part of its name after a bar; how far it is after "=", otherwise 1.</param>
        BossStart(string title, string scene, int order, Vector3 place, float yaw, params string[] done)
        {
            Title = title;
            Scene = scene;
            Order = order;
            Place = place;
            Yaw = yaw;
            _done = done;
        }

        public string Title { get; }
        public string Scene { get; }
        public int Order { get; }
        public Vector3 Place { get; }

        /// <summary>The way to the boss (degrees round the upright axis).</summary>
        public float Yaw { get; }

        /// <summary>What is written down as done.</summary>
        public IReadOnlyList<string> Done => _done;

        public SavedCheckpoint Checkpoint() => new SavedCheckpoint { Lit = true, Order = Order, Position = Place, Yaw = Yaw, Boss = this };

        /// <summary>Which things of the stage are done, by the ids they have there ("Kind:Path/Name").</summary>
        public List<SavedWork> WorksOf(IEnumerable<string> ids)
        {
            var works = new List<SavedWork>();
            foreach (string id in ids)
            {
                foreach (string one in _done)
                {
                    if (Fits(id, one, out int far))
                    {
                        works.Add(new SavedWork { Id = id, Done = far });
                        break;
                    }
                }
            }

            return works;
        }

        /// <summary>Whether <paramref name="what"/>, as it is written above, means the thing with that id.</summary>
        public static bool Fits(string id, string what, out int far)
        {
            string[] sides = what.Split('=');
            string[] parts = sides[0].Split('|');
            far = sides.Length > 1 ? int.Parse(sides[1], System.Globalization.CultureInfo.InvariantCulture) : 1;
            return id.StartsWith(parts[0] + ":", StringComparison.Ordinal) && (parts.Length == 1 || id.IndexOf(parts[1], parts[0].Length, StringComparison.Ordinal) >= 0);
        }

        static string[] With(string[] some, params string[] more)
        {
            var all = new List<string>(some);
            all.AddRange(more);
            return all.ToArray();
        }
    }
}
