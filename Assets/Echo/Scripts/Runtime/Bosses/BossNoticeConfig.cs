using System;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>How each boss notices the party when it is met for the first time. A boss that isn't here has only its name shown.</summary>
    [CreateAssetMenu(menuName = "Echo/Boss Notice Config", fileName = "BossNotices")]
    public sealed class BossNoticeConfig : ScriptableObject
    {
        public BossNotice[] Bosses =
        {
            // It lies turned away with its rack up; its head comes up, it looks round and stands.
            new BossNotice
            {
                Title = "BELFRY STAG", Bone = "head", Notices = 1.2f, Wakes = 1.2f, Over = 2.1f, Back = 3.3f, Hears = PartySound.StepsOnStone, Glint = 0.07f,
                Round = 35f, Away = 4.2f, Up = 0.5f, Wide = 32f, Behind = 4.6f, Side = 2.5f, Above = 0.9f,
            },

            // Under its snow. The camera is behind its horns as it gets up; it shakes itself in the fight's view.
            new BossNotice
            {
                Title = "CLOCKHORN RAM", Bone = "head", Notices = 1.2f, Wakes = 1.2f, Over = 2.1f, Back = 3.3f, Hears = PartySound.RollingStone, Glint = 0.07f,
                Round = 30f, Away = 4.6f, Up = 0.5f, Wide = 32f, Behind = 4.6f, Side = 3f, Above = 1.3f,
            },

            // A ball asleep: there is no head to be seen until it unrolls.
            new BossNotice
            {
                Title = "KILN PANGOLIN", Bone = "head", Hidden = true, Place = new Vector3(0f, 1.5f, 0f), Notices = 1.2f, Wakes = 1.2f, Over = 2.1f, Back = 3.3f,
                Hears = PartySound.StepsOnStone, Glint = 0.06f,
                Round = 25f, Away = 5f, Up = 0.4f, Wide = 36f, Behind = 4.6f, Side = 2.3f, Above = 1.1f,
            },

            // She drums with her back to them: from her side first, then past her face until she has turned to them and greets the stands.
            new BossNotice
            {
                Title = "DRUM CAPTAIN", Bone = "Head", Notices = 1.4f, Wakes = 1.4f, Over = 2.3f, Back = 3.4f, Hears = PartySound.StepsOnStone,
                Round = 75f, Away = 3.2f, Up = 0.1f, Wide = 34f, Behind = 2.9f, Side = 1.5f, Above = 0.4f,
            },

            // From a little below, as he looks down at the cable he winds.
            new BossNotice
            {
                Title = "THE CABLEWRIGHT", Bone = "Head", Notices = 1.2f, Wakes = 1.2f, Over = 1.9f, Back = 3.2f, Hears = PartySound.StepsOnWood,
                Round = 30f, Away = 3f, Up = -0.3f, Wide = 34f, Behind = 2.8f, Side = 1.4f, Above = 0.35f,
            },

            // It is somewhere above the fog, so there is no face: from high over the far shore, until it dives past the camera at them.
            new BossNotice
            {
                Title = "LANTERN HERON", Place = new Vector3(0f, 1f, 0f), Notices = 0f, Wakes = 0f, Over = 0f, Back = 3.1f, Hears = PartySound.None, Glint = 0f,
                Behind = 10f, Side = 2f, Above = 9f, WideBehind = 46f,
            },

            // She rows with her back to them. In the second picture she turns round to them, away from the camera.
            new BossNotice
            {
                Title = "THE FERRY WARDEN", Bone = "Head", Notices = 1.2f, Wakes = 1f, Over = 2.5f, Back = 3.8f, Hears = PartySound.StepsOnWood,
                Round = 70f, Away = 3.2f, Up = 0f, Wide = 34f, Behind = 3.1f, Side = -1.6f, Above = 0.45f,
            },

            // Behind the court's north door, which rattles; then from over the door, until it flies open below the camera.
            new BossNotice
            {
                Title = "GUARD-LORD", Place = new Vector3(0f, 1.7f, 2.4f), Notices = 1.2f, Wakes = 1.4f, Over = 1.6f, Back = 2.5f, Hears = PartySound.StepsOnStone, Glint = 0f,
                Round = 20f, Away = 5f, Up = 0.3f, Wide = 38f, Behind = -1.5f, Side = 0f, Above = 3.2f,
            },

            // It only stands there. It wakes in the fight's view.
            new BossNotice
            {
                Title = "CUSTOMS MACHINE", Bone = "Head", Notices = 1.2f, Wakes = 2.7f, Over = 1.9f, Back = 3.1f, Hears = PartySound.StepsOnStone,
                Round = 25f, Away = 3.4f, Up = 0.2f, Wide = 36f, Behind = 4f, Side = 2.3f, Above = 1.1f,
            },

            new BossNotice
            {
                Title = "MILL HARE", Bone = "Head", Notices = 1.2f, Wakes = 2.6f, Over = 1.8f, Back = 2.9f, Hears = PartySound.StepsOnStone,
                Round = 30f, Away = 4f, Up = 0.2f, Wide = 34f, Behind = 3.8f, Side = 2f, Above = 0.7f,
            },

            // It never stops gliding, so the first picture is taken from the party's side. Its wings are wide: from high above it.
            new BossNotice
            {
                Title = "MIRROR RAY", Bone = "head", Notices = 1.2f, Wakes = 3f, Over = 1.9f, Back = 3f, Hears = PartySound.StepsInWater, Glint = 0.08f,
                ByParty = true, Round = 30f, Away = 7f, Up = 0.6f, Wide = 40f, Behind = 8f, Side = 5f, Above = 3.5f, WideBehind = 42f,
            },
        };

        /// <summary>The one with that name, or null.</summary>
        public BossNotice Of(string title) => Array.Find(Bosses, one => one.Title == title);
    }
}
