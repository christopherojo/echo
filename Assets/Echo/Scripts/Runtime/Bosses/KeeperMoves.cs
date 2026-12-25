using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The times and ways of the Lantern Keeper's clips that his brain and his body share, from Art/Blender/Claude/LanternKeeper/contact.json.
    /// Frames are 30 a second; places are to his right, up, and ahead.
    /// </summary>
    public static class KeeperMoves
    {
        const float Rate = 30f;

        public const float HangLamp = 4f, LampHangs = 54 / Rate, TurnRound = 1.6f, Greet = 92 / Rate, Unveil = 5f, UnveilChange = 108 / Rate, HatDown = 64 / Rate, CrownShown = 70 / Rate;

        /// <summary>From the lamp on its hook until he fights.</summary>
        public const float Entrance = HangLamp + TurnRound + Greet + Unveil;

        public const float SwingNext = 48 / Rate, SwingGoesBack = 33 / Rate, SwingBackNext = 43 / Rate;
        public const float DropFrom = 30 / Rate, DropTo = 33 / Rate;
        public const float ProdFrom = 13 / Rate, ProdTo = 16 / Rate;
        public const float ShutAt = 1.2f;
        public const float Reel = 20 / Rate, ReelOpens = 4 / Rate, Rally = 0.8f, CrownReel = 0.8f, CrownRally = 32 / Rate;
        public const float Trip = 26 / Rate, TripOpens = 11 / Rate, TripEnd = 26 / Rate;
        public const float Break = 2.4f, BreakChange = 1f;
        public const float BothLeaves = 0.9f, BothLands = 1f, BothHome = 44 / Rate;
        public const float SnatchFrom = 18 / Rate, SnatchTo = 22 / Rate;
        public const float BindAt = 1.42f;
        public const float Hop = 34 / Rate;
        public const float Rise = 92 / Rate, RiseDropsHooks = 13 / Rate, RiseShreds = 2f;
        public const float BeamStart = 1.2f, BeamEnd = 0.8f;
        public const float LampUp = 35 / Rate;
        public const float PullFrom = 27 / Rate, HandsClose = 93 / Rate, HandsClosed = 96 / Rate;
        public const float Kneel = 2f, LetGo = 4.2f, CrownLeaves = 40 / Rate, CrownDown = 84 / Rate, CrownAhead = 0.64f;

        /// <summary>From and to, for each cut of the dance and each stroke of the flail.</summary>
        public static readonly Vector2[] Dance = { new Vector2(14, 18) / Rate, new Vector2(25, 29) / Rate, new Vector2(48, 52) / Rate };
        public static readonly Vector2[] Flail = { new Vector2(16, 20) / Rate, new Vector2(28, 32) / Rate, new Vector2(40, 44) / Rate, new Vector2(52, 56) / Rate };

        // The lantern's way, one place a frame.
        const int SwingFirst = 12, BackFirst = 8, DropFirst = 22;

        static readonly Vector3[] SwingWay =
        {
            At(1.22f, -1.36f, 1.26f), At(1.24f, -1.18f, 1.34f), At(1.24f, -1.10f, 1.36f), At(1.29f, -1.04f, 1.39f), At(1.36f, -1.01f, 1.40f), At(1.43f, -0.99f, 1.42f), At(1.49f, -0.99f, 1.43f),
            At(1.54f, -1.00f, 1.44f), At(1.79f, -0.79f, 1.46f), At(2.07f, -0.51f, 1.53f), At(2.24f, -0.12f, 1.45f), At(2.26f, 0.51f, 1.21f), At(1.92f, 1.67f, 0.91f), At(0.75f, 2.85f, 0.88f),
            At(-0.95f, 3.06f, 1.01f), At(-2.19f, 2.20f, 1.08f), At(-2.51f, 1.10f, 1.11f), At(-2.20f, 0.30f, 1.09f), At(-1.64f, -0.00f, 1.05f), At(-1.20f, 0.02f, 0.98f), At(-0.92f, 0.13f, 0.91f),
            At(-0.78f, 0.32f, 0.86f), At(-0.71f, 0.53f, 0.80f), At(-0.70f, 0.73f, 0.76f), At(-0.76f, 0.91f, 0.72f), At(-0.90f, 1.07f, 0.69f),
        };

        static readonly Vector3[] BackWay =
        {
            At(-1.61f, -1.23f, 1.48f), At(-1.12f, -1.41f, 1.24f), At(-1.00f, -1.02f, 1.19f), At(-1.08f, -0.84f, 1.31f), At(-1.22f, -0.85f, 1.48f), At(-1.40f, -0.92f, 1.67f), At(-1.41f, -1.25f, 1.73f),
            At(-1.43f, -0.58f, 1.20f), At(-1.44f, 0.19f, 0.67f), At(-1.67f, 1.04f, 0.34f), At(-1.67f, 1.90f, 0.61f), At(-0.62f, 2.70f, 1.36f), At(1.01f, 2.94f, 1.62f), At(2.32f, 2.24f, 1.35f),
            At(2.73f, 1.20f, 0.99f), At(2.47f, 0.42f, 0.70f), At(1.92f, 0.10f, 0.56f), At(1.45f, 0.12f, 0.54f), At(1.15f, 0.21f, 0.58f), At(0.99f, 0.38f, 0.67f), At(0.92f, 0.55f, 0.79f),
        };

        static readonly Vector3[] DropWay =
        {
            At(0.30f, -0.73f, 3.15f), At(0.29f, -0.86f, 2.97f), At(0.30f, -0.89f, 2.81f), At(0.36f, -0.91f, 2.58f), At(0.35f, -1.00f, 2.60f), At(0.29f, -0.75f, 3.13f), At(0.18f, 0.50f, 3.51f),
            At(0.10f, 1.73f, 3.22f), At(0.07f, 2.54f, 2.22f), At(0.09f, 2.80f, 1.11f), At(0.12f, 2.58f, 0.09f), At(0.14f, 1.97f, 0.06f), At(0.11f, 1.62f, 0.52f),
        };

        static Vector3 At(float right, float ahead, float up) => new Vector3(right, up, ahead);

        public static bool IsSwing(KeeperAct act) => act == KeeperAct.Swing || act == KeeperAct.SwingBack;

        /// <summary>The part of a swing that runs slower, so that pole and lantern can be told apart (s of the clip).</summary>
        static (float From, float To) Slow(KeeperAct act) => act == KeeperAct.Swing ? (22 / Rate, 30 / Rate) : (16 / Rate, 24.5f / Rate);

        /// <summary>Where in its clip an act is.</summary>
        public static float ClipTime(KeeperAct act, float time, float pace)
        {
            if (!IsSwing(act))
            {
                return time;
            }

            (float from, float to) = Slow(act);
            float takes = (to - from) / pace;
            return time <= from ? time : time < from + takes ? from + (time - from) * pace : to + time - from - takes;
        }

        /// <summary>And the other way round.</summary>
        public static float ActTime(KeeperAct act, float clip, float pace)
        {
            if (!IsSwing(act))
            {
                return clip;
            }

            (float from, float to) = Slow(act);
            return clip <= from ? clip : clip < to ? from + (clip - from) / pace : clip + (to - from) * (1f / pace - 1f);
        }

        /// <summary>The frames of a swing in which the pole counts, and those in which the lantern does (on its own way).</summary>
        public static Vector2 PoleFrames(KeeperAct act) => act == KeeperAct.Swing ? new Vector2(22, 26) : new Vector2(16, 20);
        public static Vector2 LanternFrames(KeeperAct act) => act == KeeperAct.Swing ? new Vector2(23.2f, 28.6f) : new Vector2(17.2f, 22.7f);

        /// <summary>The way the pole points (degrees, to his right) at that frame.</summary>
        public static float PoleBearing(KeeperAct act, float frame) => act == KeeperAct.Swing
            ? Mathf.LerpUnclamped(77f, -16f, (frame - 22f) / 4f) : Mathf.LerpUnclamped(-75f, 22f, (frame - 16f) / 4f);

        /// <summary>By how many frames the lantern on its chain hangs back behind the pole.</summary>
        public static float Behind(KeeperAct act, float frame, float most)
        {
            if (!IsSwing(act))
            {
                return 0f;
            }

            float start = act == KeeperAct.Swing ? 20f : 14f;
            float away = Mathf.Clamp01((frame - start) / 4f), back = Mathf.Clamp01((frame - start - 11f) / 5f);
            return most * Mathf.SmoothStep(0f, 1f, away) * (1f - Mathf.SmoothStep(0f, 1f, back));
        }

        /// <summary>Where on its way the lantern is (frame of the way).</summary>
        public static float LanternFrame(KeeperAct act, float time, float pace, float behind)
        {
            float frame = ClipTime(act, time, pace) * Rate;
            return frame - Behind(act, frame, behind);
        }

        /// <summary>Where the lantern is at a frame of its way: to his right, up, ahead.</summary>
        public static Vector3 Lantern(KeeperAct act, float frame)
        {
            (Vector3[] way, int first) = act switch
            {
                KeeperAct.Swing => (SwingWay, SwingFirst),
                KeeperAct.SwingBack => (BackWay, BackFirst),
                _ => (DropWay, DropFirst),
            };
            float at = Mathf.Clamp(frame - first, 0f, way.Length - 1.001f);
            int i = (int)at;
            Vector3 a = way[Mathf.Max(0, i - 1)], b = way[i], c = way[i + 1], d = way[Mathf.Min(way.Length - 1, i + 2)];
            float t = at - i;
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        /// <summary>The frames of the way whose light stays behind in the air.</summary>
        public static Vector2 ArcFrames(KeeperAct act) => act switch
        {
            KeeperAct.Swing => new Vector2(22.6f, 28.8f),
            KeeperAct.SwingBack => new Vector2(16.6f, 23.2f),
            _ => new Vector2(27.6f, 31.9f),
        };

        /// <summary>The way it looks ahead (degrees, to his right).</summary>
        public static float Bearing(Vector3 place) => Mathf.Atan2(place.x, place.z) * Mathf.Rad2Deg;
    }
}
