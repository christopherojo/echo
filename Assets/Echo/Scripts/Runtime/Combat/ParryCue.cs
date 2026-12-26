using Echo.Audio;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>
    /// When to parry, engine-free: a glint on the blade that snaps open a fixed time before the blow lands, however long the
    /// wind-up is, and draws in until it does. The parry lesson and the enemies' blades share it.
    /// </summary>
    public static class ParryCue
    {
        const float OpenTime = 0.05f;
        const float SizeAtContact = 0.5f;

        // The blows that were on their way last, wherever from. Every boss and every blade reports them to Show.
        static readonly (Vector3 from, float time)[] Coming = new (Vector3, float)[8];
        static int _told;

        /// <summary>The glint's size (m, centre to tip) at its largest.</summary>
        public const float FullSize = 0.75f;

        /// <param name="timeToHit">Seconds until the blow lands.</param>
        /// <param name="lead">How long before the blow the glint shows (s); 0 for none.</param>
        /// <returns>0 (hidden) to 1 (full size).</returns>
        public static float Size(float timeToHit, float lead)
        {
            if (timeToHit <= 0f || timeToHit > lead)
            {
                return 0f;
            }

            float since = lead - timeToHit;
            return Mathf.Clamp01(since / OpenTime) * Mathf.Lerp(1f, SizeAtContact, since / lead);
        }

        /// <summary>True while a blow is on its way from within this distance (m), long before it glints: a roll is a dodge then.</summary>
        public static bool IsComing(Vector3 at, float within)
        {
            foreach ((Vector3 from, float time) in Coming)
            {
                float since = Time.time - time;
                if (time > 0f && since >= 0f && since < 0.1f && (from - at).sqrMagnitude < within * within)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Shows <paramref name="glint"/> on a blade's tip for this moment, or hides it.</summary>
        public static void Show(StarFlash glint, Vector3 tip, float timeToHit, float lead)
        {
            if (timeToHit > 0f)
            {
                Coming[_told++ & 7] = (tip, Time.time);
            }

            float size = Size(timeToHit, lead);
            if (size <= 0f)
            {
                glint.Hide();
                return;
            }

            if (!glint.gameObject.activeSelf)
            {
                SoundPlayer.PlayCue(lib => lib.Gleam, volume: 0.4f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: tip);
            }

            // A little toward the camera, so the blade doesn't cut through it.
            Camera view = Camera.main;
            Vector3 toView = view != null ? (view.transform.position - tip).normalized * 0.3f : Vector3.zero;
            glint.Show(tip + toView, size * FullSize, 0f, 1f);
        }
    }
}
