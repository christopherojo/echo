using System;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One of the Cablewright's moves. The times follow its take: change them only with it.</summary>
    [Serializable]
    public struct WrightMove
    {
        [Tooltip("Take: the blow, the throw or the run begins here (s). Until then the body says what comes.")]
        [Min(0f)] public float Tell;

        [Tooltip("Take: from here on it no longer turns after anybody (s).")]
        [Min(0f)] public float Lock;

        [Tooltip("Turning until then (degrees per second).")]
        [Min(0f)] public float TurnSpeed;

        [Tooltip("Take: how long it needs after the move before it walks again (s).")]
        [Min(0f)] public float Rest;

        [Min(0f)] public float Damage;

        [Tooltip("Speed it knocks a player away with (m/s).")]
        [Min(0f)] public float Knockback;
    }

    /// <summary>
    /// The fight against the Cablewright (docs/gameplay/guard-boss/DESIGN.md). Arrays hold one number for each of its three stages.
    /// Its takes come from Art/Blender/Claude/Cablewright (30 frames a second).
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Cablewright Config", fileName = "Cablewright")]
    public sealed class CablewrightConfig : ScriptableObject
    {
        [Header("Strength")]
        [Min(1f)] public float MaxHealth = 460f;

        [Tooltip("More of it for a partner who is there when the fight starts.")]
        [Min(0f)] public float PartnerHealth = 520f;

        [Tooltip("The second and the third stage begin at these shares of its health.")]
        public float[] Stages = { 0.66f, 0.33f };

        [Tooltip("What a blow does while the line is wound in and the wheel is full (share).")]
        [Range(0f, 1f)] public float ArmouredShare = 0.35f;

        [Tooltip("What a blow does while it is nailed fast or parried (times).")]
        [Min(1f)] public float OpenShare = 1.5f;

        [Header("The pin in the ground")]
        [Tooltip("Blows until it is nailed fast, for one player. A light one counts one, a heavy one two.")]
        [Min(1)] public int NotchesAlone = 5;

        [Tooltip("The same for two.")]
        [Min(1)] public int NotchesTogether = 8;

        [Tooltip("So many more for the third one a fight is meant for, and again for the fourth. Never for more than one beyond those who really stand there.")]
        [Min(0)] public int NotchesForEach = 2;

        [Tooltip("With two pins out each needs this share of that.")]
        [Range(0.1f, 1f)] public float NotchesOfTwo = 0.75f;

        [Tooltip("Nailed fast, it stands open this long (s).")]
        [Min(0f)] public float NailedTime = 4.2f;

        [Tooltip("The same between two nailed pins (s).")]
        [Min(0f)] public float NailedTwiceTime = 5.6f;

        [Tooltip("After a parried throw (s). A parried cuff does not open it.")]
        [Min(0f)] public float ParryOpenTime = 1.9f;

        [Header("Between moves")]
        [Tooltip("Shortest time between two moves (s).")]
        public float[] Pauses = { 0.85f, 0.6f, 0.42f };

        [Tooltip("After a row of several moves it gets its breath, standing still with its wheel bare (s); longer after a longer row.")]
        [Min(0f)] public float WindedTime = 1.6f;

        [Tooltip("The same, times this, while its line is out.")]
        [Range(0f, 1f)] public float OutPause = 0.7f;
        [Min(0f)] public float WalkSpeed = 2.7f;

        [Tooltip("After somebody far away (m/s).")]
        [Min(0f)] public float HurrySpeed = 4.4f;
        [Min(0f)] public float SideSpeed = 1.9f;
        [Min(0f)] public float TurnSpeed = 210f;

        [Tooltip("It walks at people until they are this near (m).")]
        [Min(0f)] public float Near = 5.5f;

        [Header("Cast: swung round twice, thrown at somebody. Can be parried; missed, the pin sticks.")]
        public WrightMove Cast = new WrightMove { Tell = 0.95f, Lock = 0.78f, TurnSpeed = 240f, Rest = 0.45f, Damage = 22f, Knockback = 12f };

        [Tooltip("The second one, in the last stage, follows out of the first.")]
        public WrightMove CastAgain = new WrightMove { Tell = 0.7f, Lock = 0.55f, TurnSpeed = 420f, Rest = 0.45f, Damage = 22f, Knockback = 12f };

        [Tooltip("The pin flies this fast (m/s) ...")]
        [Min(1f)] public float PinSpeed = 24f;

        [Tooltip("... and sticks this far behind whoever it was meant for (m), but ...")]
        [Min(0f)] public float PinPast = 1.6f;

        [Tooltip("... at least this far from its thrower (m).")]
        [Min(0f)] public float PinLeast = 5f;
        [Min(0f)] public float PinRadius = 0.5f;

        [Tooltip("How long before the blow the glint shows (s).")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Header("Round: runs round the pin, and the line mows at knee height. Jump it.")]
        public WrightMove Round = new WrightMove { Tell = 0.75f, Lock = 0.75f, TurnSpeed = 260f, Rest = 0.55f, Damage = 18f, Knockback = 10f };

        [Tooltip("How far round (degrees).")]
        public float[] RoundTurn = { 360f, 540f, 540f };

        [Tooltip("How fast (degrees per second).")]
        public float[] RoundSpeed = { 135f, 165f, 190f };

        [Tooltip("It lets the line out to this length as it runs (m) ...")]
        [Min(0f)] public float RoundReach = 9.5f;

        [Tooltip("... this fast (m/s).")]
        [Min(0f)] public float RoundPayOut = 3.2f;

        [Tooltip("In the last stage it may turn back after this much of the way (share). It stands for a moment first (s).")]
        [Range(0f, 1f)] public float TurnBackAt = 0.55f;
        [Min(0f)] public float TurnBackWait = 0.5f;

        [Tooltip("Feet at least this high are clear of the line (m).")]
        [Min(0f)] public float LineHeight = 0.5f;

        [Tooltip("Half the line's thickness, a player's own included (m).")]
        [Min(0f)] public float LineHalfWidth = 0.32f;

        [Header("Ripple: a hump runs along the line to the pin. Jump it, or off the line.")]
        public WrightMove Ripple = new WrightMove { Tell = 0.7f, Lock = 0.5f, TurnSpeed = 260f, Rest = 1f, Damage = 16f, Knockback = 9f };

        [Min(1f)] public float RippleSpeed = 13f;

        [Tooltip("It throws whoever is this near to the hump (m) ...")]
        [Min(0f)] public float RippleRadius = 0.8f;

        [Tooltip("... and, as it reaches the pin, whoever is this near to that (m).")]
        [Min(0f)] public float RippleBurst = 2.2f;

        [Tooltip("Feet at least this high are clear of either (m).")]
        [Min(0f)] public float RippleHeight = 0.55f;

        [Header("Zip: flies along its line to the pin, wheel first, and tears it out. Get off the line.")]
        public WrightMove Zip = new WrightMove { Tell = 0.8f, Lock = 0.6f, TurnSpeed = 420f, Rest = 0.75f, Damage = 24f, Knockback = 14f };

        [Min(1f)] public float ZipSpeed = 17f;
        [Min(0f)] public float ZipHalfWidth = 1.25f;

        [Header("Haul: drags its pins home. Jump them.")]
        public WrightMove Haul = new WrightMove { Tell = 0.6f, Lock = 0.4f, TurnSpeed = 420f, Rest = 0.35f, Damage = 16f, Knockback = 10f };

        [Min(1f)] public float HaulSpeed = 13f;
        [Min(0f)] public float HaulRadius = 0.8f;
        [Min(0f)] public float HaulHeight = 0.6f;

        [Header("Cuff: a short swing of the pin at whoever is close. Can be parried.")]
        public WrightMove Cuff = new WrightMove { Tell = 0.6f, Lock = 0.45f, TurnSpeed = 230f, Rest = 0.6f, Damage = 18f, Knockback = 10f };

        [Tooltip("The other way back, from the second stage on.")]
        public WrightMove CuffBack = new WrightMove { Tell = 0.5f, Lock = 0.35f, TurnSpeed = 230f, Rest = 0.65f, Damage = 18f, Knockback = 10f };

        [Tooltip("It cuffs at anyone this near (m).")]
        [Min(0f)] public float CuffRange = 3.3f;
        [Min(0f)] public float CuffReach = 3.7f;

        [Tooltip("To either side of its front (degrees).")]
        [Range(0f, 180f)] public float CuffAngle = 65f;

        [Tooltip("Never more than this many in a row.")]
        [Min(1)] public int CuffsInARow = 2;

        [Header("Shove: turns once and bats with the wheel. For whoever stays at its back, or strikes on and on.")]
        public WrightMove Shove = new WrightMove { Tell = 0.5f, Lock = 0f, TurnSpeed = 0f, Rest = 0.5f, Damage = 14f, Knockback = 14f };

        [Min(0f)] public float ShoveReach = 2.8f;

        [Tooltip("How long the wheel is out there (s).")]
        [Min(0f)] public float ShoveTime = 0.22f;

        [Tooltip("After this much damage outside an opening ...")]
        [Min(1f)] public float Patience = 70f;

        [Tooltip("... of which so much wears off each second.")]
        [Min(0f)] public float PatienceBack = 9f;

        [Tooltip("At its back for this long (s).")]
        [Min(0f)] public float BehindTime = 0.7f;

        [Tooltip("At least this long between two of them (s).")]
        [Min(0f)] public float ShoveEvery = 4f;

        [Header("Other times")]
        [Tooltip("Lays the bridge's cable down, takes up the pin and swings it (s).")]
        [Min(0f)] public float EntranceTime = 3.6f;

        [Tooltip("Between two stages it hauls everything in, and its wheel runs up (s). It can be struck, and fully.")]
        [Min(0f)] public float GatherTime = 1.7f;

        [Header("Its body")]
        [Min(0f)] public float BodyRadius = 0.9f;
        [Min(0f)] public float BodyHeight = 3f;

        [Tooltip("It stays this far from the edge of its ground, and its pins stick this far from it (m).")]
        [Min(0f)] public float EdgeSelf = 1.3f;
        [Min(0f)] public float EdgePin = 3.4f;

        [Header("The bridge that hangs in the cleft on the way to it")]
        [Tooltip("Blows until its pin is nailed fast. A light one counts one, a heavy one two.")]
        [Min(1)] public int BridgeNotches = 3;

        [Tooltip("How hard the cable hauls it up, and how soon it stops swinging.")]
        [Min(1f)] public float BridgePull = 34f;
        [Min(0f)] public float BridgeDrag = 7.5f;
    }
}
