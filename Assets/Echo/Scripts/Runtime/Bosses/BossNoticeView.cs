using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>Where the camera stands while a boss notices the party, as plain arithmetic.</summary>
    public static class BossNoticeView
    {
        /// <summary>Wider than this it isn't a picture any more, even if somebody is outside it (degrees).</summary>
        public const float Widest = 62f;

        /// <summary>A player reaches so high (m), and so much room is left round them (a factor).</summary>
        const float Tall = 1.8f, Room = 1.15f;

        /// <summary>In each picture the camera comes nearer by this share, so that it never stands quite still.</summary>
        const float Nearer = 0.1f;

        /// <summary>The way without its rise, one metre long; <paramref name="otherwise"/> if there is none.</summary>
        public static Vector3 Flat(Vector3 way, Vector3 otherwise)
        {
            way.y = 0f;
            return way.sqrMagnitude > 0.01f ? way.normalized : otherwise;
        }

        /// <param name="ahead">Where the angle is counted from: level, one metre long.</param>
        /// <param name="share">How far the picture has come (0 to 1).</param>
        public static Vector3 Close(BossNotice notice, Vector3 eye, Vector3 ahead, float share) =>
            eye + (Quaternion.AngleAxis(notice.Round, Vector3.up) * ahead * notice.Away + Vector3.up * notice.Up) * (1f - Nearer * share);

        /// <param name="toParty">From the boss to the party: level, one metre long.</param>
        public static Vector3 Over(BossNotice notice, Vector3 eye, Vector3 toParty, float share) =>
            eye + (Vector3.Cross(Vector3.up, toParty) * notice.Side - toParty * notice.Behind + Vector3.up * notice.Above) * (1f - Nearer * share);

        /// <summary>The field of view (degrees) that has all of them in it from head to foot, and is never narrower than <paramref name="least"/>.</summary>
        /// <param name="feet">Where they stand.</param>
        public static float Fit(Vector3 from, Vector3 aim, IReadOnlyList<Vector3> feet, float least, float aspect)
        {
            Quaternion back = Quaternion.Inverse(Quaternion.LookRotation(aim - from));
            float half = Mathf.Tan(least * 0.5f * Mathf.Deg2Rad);
            foreach (Vector3 foot in feet)
            {
                half = Mathf.Max(half, Mathf.Max(Reach(back * (foot - from), aspect), Reach(back * (foot + Vector3.up * Tall - from), aspect)) * Room);
            }

            return Mathf.Min(Mathf.Max(least, Widest), 2f * Mathf.Atan(half) * Mathf.Rad2Deg);
        }

        /// <summary>How far from the middle of the picture it is, as the tangent of the angle up or down.</summary>
        static float Reach(Vector3 seen, float aspect) => seen.z < 0.1f ? 0f : Mathf.Max(Mathf.Abs(seen.y), Mathf.Abs(seen.x) / aspect) / seen.z;
    }
}
