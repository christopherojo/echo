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
    /// How the friend turns out to be the one, in seconds: the hooded one of that night comes from far away, and on the way becomes the friend they
    /// know, who greets them as he always has. Then a page tells it. After it he sees the crown, draws the sword that was theirs, and puts on the
    /// dark hood again. Engine-free.
    /// </summary>
    public static class RevealBeats
    {
        /// <summary>How fast his arm goes while he draws it: his hand takes something from under the cloak and holds it up.</summary>
        public const float DrawPace = 1.35f;

        /// <summary>Light breaks out of the dark, the friend walks where the hooded one did, and nothing of that one is left.</summary>
        public const float Glows = 4.1f, Turns = 4.9f, Turned = Turns + 0.6f;

        public const float Greets = 6.2f, Sees = Greets + LampGreeting.Length + 0.05f, Draws = Sees + 1.1f;

        /// <summary>The page is told here, and all of this waits for its end.</summary>
        public const float Page = Sees;

        /// <summary>The sword comes out from under his cloak, he lets go of it, and it stands in the floor.</summary>
        public const float SwordShows = Draws + 8 / 30f / DrawPace, SwordFalls = Draws + KeeperMoves.LampHangs / DrawPace, SwordStands = SwordFalls + 0.26f;

        public const float Changes = SwordStands + 0.45f, Over = Changes + KeeperMoves.Unveil;

        /// <summary>The crown rises from where the double fell, flies over his head, and is his.</summary>
        public const float CrownRises = Sees + 0.1f, CrownGoes = Sees + 0.9f, CrownThere = CrownGoes + 1.2f, CrownWorn = Changes + KeeperMoves.CrownShown;

        public static RevealStep StepAt(float time) => time < Greets ? RevealStep.Comes : time < Sees ? RevealStep.Greets : time < Draws ? RevealStep.Sees
            : time < Changes ? RevealStep.Draws : time < Over ? RevealStep.Changes : RevealStep.Over;

        /// <summary>How much of the hooded one is still to be seen, 1 to 0.</summary>
        public static float Dark(float time) => 1f - Mathf.SmoothStep(0f, 1f, (time - Turns) / (Turned - Turns));

        /// <summary>How fast he has to go for what is left of the way, to be there when he greets (m/s).</summary>
        public static float Speed(float time, float left) => Mathf.Clamp(left / Mathf.Max(0.05f, Greets - 0.15f - time), 1.9f, 5f);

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
