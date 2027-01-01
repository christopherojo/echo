using System.Linq;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    public enum MileWay
    {
        /// <summary>Over the short branch of the fork, with every push that helps.</summary>
        Short,

        /// <summary>Round by the tower, with every push that helps.</summary>
        Long,

        /// <summary>Round by the tower without a single echo: over the stone and the great root, and with the moving pieces.</summary>
        Careful,
    }

    /// <summary>The ways over the Tangled Mile for a <see cref="MileRunner"/>, after docs/gameplay/tangled-mile/layout.json (its gaps, hurdles and ways).</summary>
    static class MileWays
    {
        /// <summary>The moving pieces, in the order of the layout.</summary>
        const int M1 = 0, M2 = 1, M3 = 2;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static MileLeg Run(float x, float y, float z) => new MileLeg { To = V(x, y, z) };
        static MileLeg Do(MileTask task, float x, float y, float z) => new MileLeg { Task = task, To = V(x, y, z) };
        static MileLeg Leap(Vector3 off, Vector3 over, Vector3 to) => new MileLeg { Task = MileTask.Leap, Off = off, Over = over, To = to };
        static MileLeg Onto(Vector3 off, int piece) => new MileLeg { Task = MileTask.Leap, Off = off, OnPiece = piece };
        static MileLeg Across(int from, int to) => new MileLeg { Task = MileTask.Leap, OffPiece = from, OnPiece = to };
        static MileLeg OffPiece(int piece, Vector3 over, Vector3 to) => new MileLeg { Task = MileTask.Leap, OffPiece = piece, Over = over, To = to };

        // ---- The stage before and behind the course -----------------------------------------------------------------------------

        /// <summary>From the cave through the hollow and over the gap.</summary>
        public static MileLeg[] OverTheGap => new[]
        {
            Run(-50f, 6.2f, -6.6f), Run(-44f, 4.6f, -8.4f), Run(-38.5f, 2.6f, -7.4f), Run(-33f, 0.7f, -4f), Run(-28f, 0f, -0.5f), Run(-21.5f, 0f, 1.2f), Run(-17f, 0f, 2.4f),
            Leap(V(-12.05f, 0f, 2f), V(-6.55f, 1.48f, 2f), V(-4f, 1.5f, 2f)), Run(-2.2f, 1.5f, 3f),
        };

        public static MileLeg[] ThroughTheSnatchers => new[]
        {
            Run(0.2f, 1.5f, 3.2f), Run(2.6f, 1.8f, 4.7f), Do(MileTask.Decoy, 5.3f, 3.36f, 15.4f), Run(6.4f, 4f, 18f), Run(8.8f, 4f, 19.7f),
        };

        public static MileLeg[] PastTheKnot => new[]
        {
            Run(11.5f, 4.3f, 19.6f), Run(14f, 4.6f, 19f), Do(MileTask.Cut, 23.4f, 5.6f, 14.7f),
        };

        public static MileLeg[] UnderTheHammers => new[]
        {
            Run(27f, 6.3f, 10.6f), Run(30.2f, 7f, 9f), Run(33.4f, 7f, 8.8f), Do(MileTask.Hold, 34f, 7.1f, 14.6f),
        };

        public static MileLeg[] IntoTheCourt => new[] { Run(34.1f, 7.6f, 18.6f), Run(34.6f, 8f, 21.4f), Run(36.6f, 8f, 27f) };

        public static MileLeg[] ToTheStart => new[] { Run(29.5f, 8f, 32.2f), Run(26.4f, 8f, 33.1f), Run(22.4f, 8.5f, 34.3f), Run(19f, 8.6f, 34.5f), Run(16.2f, 8.6f, 34.5f) };

        public static MileLeg[] ToTheSlide => new[] { Run(21f, 18.6f, 49.4f), Run(22f, 18.6f, 47.8f) };

        public static MileLeg[] FromTheSlideToTheStart => new[] { Run(19.6f, 8.6f, 35.6f), Run(16.2f, 8.6f, 34.5f) };

        /// <summary>From the bell through the gate, and into the way out.</summary>
        public static MileLeg[] ToAshforge => new[]
        {
            Run(18.4f, 18.6f, 54.6f), Run(18.6f, 18.7f, 57.6f), Run(18.6f, 18.8f, 61.5f), Run(21.4f, 19.1f, 66f), Run(26f, 19.3f, 70.4f), Run(28f, 19.2f, 73.4f),
        };

        // ---- The course ----------------------------------------------------------------------------------------------------------

        public static MileLeg[] Course(MileWay way)
        {
            bool careful = way == MileWay.Careful;
            return (careful ? OverTheStone : OverTheFirstGap).Concat(ToTheFork).Concat(way == MileWay.Short ? ShortBranch : LongBranch)
                .Concat(careful ? OverTheGreatRoot : OverTheSecondGap).Concat(Home).ToArray();
        }

        static MileLeg[] OverTheFirstGap => new[] { Leap(V(10.05f, 8.6f, 34.5f), V(3.85f, 8.62f, 34.4f), V(1.8f, 8.7f, 34f)) };

        static MileLeg[] OverTheStone => new[]
        {
            Run(11f, 8.6f, 34.9f), Leap(V(10.1f, 8.6f, 36.4f), V(7.92f, 8.6f, 37.8f), V(7f, 8.6f, 38.4f)), Leap(V(6.12f, 8.6f, 37.73f), V(3.57f, 8.62f, 35.8f), V(2f, 8.7f, 34.6f)),
        };

        static MileLeg[] ToTheFork => new[]
        {
            Do(MileTask.Under, -10.7f, 10.1f, 33.25f),
            Leap(V(-11.35f, 10.16f, 33.4f), V(-14.45f, 10.22f, 34.4f), V(-16.4f, 10.33f, 35f)),
            Do(MileTask.Cut, -23.4f, 10.9f, 35.6f),
            Onto(V(-25.45f, 10.98f, 35.4f), M1),
            OffPiece(M1, V(-37.15f, 11.12f, 34.8f), V(-39.4f, 11.25f, 34.4f)),
            Run(-42.5f, 11.42f, 34f),
            Leap(V(-46.55f, 11.59f, 34.2f), V(-49.65f, 11.59f, 34.8f), V(-51.6f, 11.52f, 35.3f)),
            // The hurdle: early enough to be over it at its near side.
            Leap(V(-53.17f, 11.47f, 35.8f), V(-55.6f, 11.4f, 36.2f), V(-57.6f, 11.3f, 36.4f)),
        };

        static MileLeg[] ShortBranch => new[]
        {
            Run(-60.6f, 11.19f, 36.5f), Run(-62f, 11.19f, 36.9f),
            Leap(V(-62.4f, 11.19f, 39.05f), V(-62.4f, 12.6f, 44.85f), V(-62.4f, 12.6f, 46.6f)),
            Leap(V(-62.4f, 12.6f, 48.3f), V(-62.4f, 13.99f, 53.95f), V(-61.4f, 14f, 56f)),
        };

        static MileLeg[] LongBranch => new[]
        {
            Run(-61.5f, 11.2f, 36.4f), Run(-64.6f, 11.2f, 36.25f), Run(-68f, 11.45f, 37.2f), Run(-72f, 12.1f, 39.2f), Run(-75.4f, 12.7f, 42.8f), Run(-76f, 12.8f, 46f),
            Run(-76.35f, 12.8f, 48.8f), Run(-75.4f, 13.2f, 52f), Run(-72.9f, 13.65f, 54.4f), Run(-67.2f, 13.9f, 56.2f), Run(-62f, 14f, 56.6f),
        };

        static MileLeg[] OverTheSecondGap => new[] { Run(-56.2f, 14.2f, 57f), Leap(V(-51.05f, 14.41f, 57f), V(-44.85f, 14.53f, 57f), V(-42.6f, 14.75f, 56.6f)) };

        static MileLeg[] OverTheGreatRoot => new[]
        {
            Run(-56.4f, 14.2f, 57.4f), Run(-54f, 14.3f, 58.4f), Run(-52.2f, 14.1f, 60.1f), Run(-50.6f, 13.9f, 61.2f), Run(-47.6f, 13.8f, 61.8f), Run(-45.8f, 14f, 61.2f),
            Run(-44.5f, 14.15f, 60.4f), Run(-43.9f, 14.5f, 58.9f), Run(-43.4f, 14.65f, 57f),
        };

        static MileLeg[] Home => new[]
        {
            Run(-38.5f, 15.2f, 55.85f),
            Onto(V(-34.65f, 15.48f, 55.2f), M2), Across(M2, M3), OffPiece(M3, V(-21.55f, 16.92f, 54f), V(-19.4f, 17f, 53.5f)),
            Run(-15.6f, 17.2f, 52.8f),
            Leap(V(-9.45f, 17.48f, 52.4f), V(-6.35f, 17.52f, 52.6f), V(-4.6f, 17.6f, 52.85f)),
            Leap(V(-2.65f, 17.7f, 53.05f), V(-0.2f, 17.83f, 53.2f), V(1.4f, 17.93f, 53.1f)),
            Leap(V(4.55f, 18.08f, 52.8f), V(7.85f, 18.26f, 52.4f), V(9.8f, 18.33f, 52.25f)),
            Run(15.2f, 18.5f, 51.8f),
            Do(MileTask.Ring, 21f, 18.6f, 51.6f),
        };
    }
}
