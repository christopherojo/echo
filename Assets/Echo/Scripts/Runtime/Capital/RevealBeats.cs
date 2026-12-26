using Echo.Bosses;
using Echo.World;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>Where the friend's coming into the hall has got to.</summary>
    public enum RevealStep
    {
        Comes,
        Greets,
        Sees,
        Draws,
        Changes,
        Over,
    }

    /// <summary>
    /// How the friend turns out to be the one, in seconds: he comes in as he always has, greets them as he always has, sees the crown, draws the
    /// sword that was theirs, and puts on the dark hood. Engine-free.
    /// </summary>
    public static class RevealBeats
    {
        /// <summary>How fast his arm goes while he draws it: his hand takes something from under the cloak and holds it up.</summary>
        public const float DrawPace = 1.35f;

        public const float Greets = 1.9f, Sees = Greets + LampGreeting.Length + 0.05f, Draws = Sees + 1.1f;

        /// <summary>The sword comes out from under his cloak, he lets go of it, and it stands in the floor.</summary>
        public const float SwordShows = Draws + 8 / 30f / DrawPace, SwordFalls = Draws + KeeperMoves.LampHangs / DrawPace, SwordStands = SwordFalls + 0.26f;

        public const float Changes = SwordStands + 0.45f, Over = Changes + KeeperMoves.Unveil;

        /// <summary>The crown rises from where the double fell, flies over his head, and is his.</summary>
        public const float CrownRises = Sees - 0.35f, CrownGoes = Sees + 0.9f, CrownThere = CrownGoes + 1.2f, CrownWorn = Changes + KeeperMoves.CrownShown;

        public static RevealStep StepAt(float time) => time < Greets ? RevealStep.Comes : time < Sees ? RevealStep.Greets : time < Draws ? RevealStep.Sees
            : time < Changes ? RevealStep.Draws : time < Over ? RevealStep.Changes : RevealStep.Over;

        /// <summary>How far the crown is on its way to him, 0 to 1.</summary>
        public static float CrownWay(float time) => Mathf.SmoothStep(0f, 1f, (time - CrownGoes) / (CrownThere - CrownGoes));

        /// <summary>The sword's way from his hand into the floor, 0 to 1: it falls, it isn't laid down.</summary>
        public static float SwordWay(float time)
        {
            float t = Mathf.Clamp01((time - SwordFalls) / (SwordStands - SwordFalls));
            return t * t;
        }

        /// <summary>It comes out lying, and hangs straight once he holds it up (degrees).</summary>
        public static float SwordTilt(float time) => 95f * (1f - Mathf.SmoothStep(0f, 1f, (time - SwordShows) / 0.75f));
    }
}
