using System;
using UnityEngine;

namespace Echo.Tutorial
{
    public enum Lesson
    {
        Pursuit,
        Combo,
        Dodge,
        Parry,
        Death,
    }

    /// <summary>One remembered exchange: where it triggers, where the pair stands and which take it plays.</summary>
    [Serializable]
    public sealed class LessonSettings
    {
        [Tooltip("Take name in TutorialMemories.fbx, without the Guard/Assassin suffix.")]
        public string Take;

        [Tooltip("The first player to cross this Z starts the memory.")]
        public float TriggerZ;

        [Tooltip("Shared origin of both actors (they start at the same transform; the clips hold the offset).")]
        public Vector3 Origin;

        [Tooltip("Facing of the pair, degrees about Y (0 = north, 90 = east).")]
        public float Yaw;

        [Tooltip("Where the attacker finds the players (Z range): the whole garden, wall to wall. Only dodge and parry.")]
        public Vector2 PracticeZ;

        [Tooltip("A visible memory seam closes the court's exit at this Z until the lesson is passed. Negative: no seam.")]
        public float SeamZ = -1f;

        [Tooltip("Middle of that seam: the gates between the gardens don't stand in one line (m).")]
        public float SeamX;

        [Tooltip("The pair is lifted onto the land it runs over. Only where the ground isn't level.")]
        public bool FollowsGround;

        [Tooltip("Stand on this seal to replay the memory.")]
        public Vector3 ReplaySeal;
    }

    /// <summary>A beat of a take: the frame, and where on its court (m from the pair's origin: right, up, ahead).</summary>
    [Serializable]
    public struct MemoryBeat : IEquatable<MemoryBeat>
    {
        [Min(0)] public int Frame;
        public Vector3 At;

        public MemoryBeat(int frame, float right, float up, float ahead)
        {
            Frame = frame;
            At = new Vector3(right, up, ahead);
        }

        public bool Equals(MemoryBeat other) => Frame == other.Frame && At == other.At;
        public override bool Equals(object other) => other is MemoryBeat beat && Equals(beat);
        public override int GetHashCode() => (Frame, At).GetHashCode();
    }

    /// <summary>
    /// Layout and timing of the stretch from the first arch to the Fractured Bridge
    /// (docs/gameplay/opening/CLAUDE_TUTORIAL.md). Unity metres, +Z north. Times are scaled seconds, relative to each
    /// memory.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Tutorial Config", fileName = "Tutorial")]
    public sealed class TutorialConfig : ScriptableObject
    {
        [Header("Memories")]
        [Min(1f)] public float Fps = 30f;

        public LessonSettings Pursuit = new LessonSettings
        {
            Take = "Pursuit", TriggerZ = 13f, Origin = new Vector3(0.78f, 0f, 25.1f), Yaw = -15f, FollowsGround = true,
        };

        public LessonSettings Combo = new LessonSettings
        {
            Take = "Combo", TriggerZ = 32f, Origin = new Vector3(-1f, 0f, 39f), Yaw = 90f,
            PracticeZ = new Vector2(33f, 37f), SeamZ = 44.5f, SeamX = -8f, ReplaySeal = new Vector3(-5.5f, 0f, 34.5f),
        };

        public LessonSettings Dodge = new LessonSettings
        {
            // Turned so that the guard's roll goes from left to right across the picture (N292).
            Take = "DodgeRoll", TriggerZ = 50f, Origin = new Vector3(3f, 0f, 55f), Yaw = 25f,
            PracticeZ = new Vector2(45.5f, 62.3f), SeamZ = 62.3f, SeamX = 9f, ReplaySeal = new Vector3(-5.5f, 0f, 52.5f),
        };

        public LessonSettings Parry = new LessonSettings
        {
            Take = "Parry", TriggerZ = 68f, Origin = new Vector3(-1f, 0f, 75f), Yaw = 90f,
            PracticeZ = new Vector2(66.8f, 80.2f), SeamZ = 80.2f, SeamX = -9f, ReplaySeal = new Vector3(-5.5f, 0f, 70.5f),
        };

        public LessonSettings Death = new LessonSettings
        {
            Take = "LostBattle", TriggerZ = 82f, Origin = new Vector3(-4.5f, 0f, 85.9f), Yaw = 90f,
        };

        [Tooltip("Practice stops this far east or west of the road's middle: whoever looks out from the belvedere is left alone (m).")]
        [Min(1f)] public float CourtHalfWidth = 13f;

        [Tooltip("A memory waits for the party: it starts once the trailing player is this close behind the trigger (m)...")]
        [Min(0f)] public float PartyNearby = 10f;

        [Tooltip("...or after this long (s).")]
        [Min(0f)] public float PartyWait = 3f;

        [Tooltip("Stand on a replay seal this long to replay its memory (s).")]
        [Min(0f)] public float ReplaySealTime = 1f;

        [Tooltip("Radius of a replay seal (m).")]
        [Min(0.1f)] public float ReplaySealRadius = 0.9f;

        [Header("Pursuit")]
        [Tooltip("Crossing this Z completes the pursuit.")]
        public float PursuitDoneZ = 32f;

        [Tooltip("The low broken course across the street.")]
        public float RubbleZ = 28f;

        [Tooltip("Show the jump hint after standing this long just short of the rubble (s).")]
        [Min(0f)] public float RubbleStuckTime = 2f;

        [Header("Combo")]
        [Tooltip("Light swings in a full chain. A test checks it matches SwordAttacks.asset.")]
        [Min(1)] public int ComboLength = 3;

        [Tooltip("Local frames (30 fps) of the remembered guard's three contacts in the Combo take: one lesson dot fills at each.")]
        public int[] ComboContactFrames = { 16, 38, 64 };

        [Tooltip("In a court still being practised, with no progress for this long after the last viewing, the memory " +
            "comes back; after two viewings the hint shows too. Never while somebody has an attacker of the dodge or parry drill before them (s).")]
        [Min(0.5f)] public float ReminderIdle = 5f;

        [Tooltip("Somebody who has got no further for this long, while a lesson waits for them, is lit up in their own colour (s).")]
        [Min(0f)] public float CallAfter = 7f;

        [Tooltip("The same once their partner is through (s).")]
        [Min(0f)] public float CallAfterPartner = 2.5f;

        [Header("Dodge drill")]
        [Tooltip("The trace follows the player this long before it locks (s).")]
        [Min(0.1f)] public float DodgeAimTime = 0.85f;

        [Tooltip("From the lock (tell) to the fast lunge impact (s). Fast enough you must dodge-roll, not casually walk.")]
        [Min(0.1f)] public float DodgeStrikeDelay = 0.42f;

        [Tooltip("Half the width of the lunge's lane (m).")]
        [Min(0.1f)] public float DodgeLaneHalfWidth = 1f;

        [Tooltip("The attacker comes along when the player is further away than this, so that no lunge crosses half a garden (m).")]
        [Min(1f)] public float DodgeFurthest = 6.5f;

        [Tooltip("And steps back when they are nearer than this (m).")]
        [Min(0.5f)] public float DodgeNearest = 2.6f;

        [Tooltip("How fast it does either (m/s).")]
        [Min(1f)] public float DodgeApproachSpeed = 11f;

        [Tooltip("The lunge reaches this far past where the player stood at the lock (m).")]
        [Min(0f)] public float DodgeOvershoot = 1.8f;

        [Tooltip("Pause before the next trace (s).")]
        [Min(0f)] public float DodgeCooldown = 0.85f;

        [Tooltip("Consecutive successful dodge rolls required per player to pass the Dodge lesson.")]
        [Min(1)] public int DodgeRequiredStreak = 3;

        [Tooltip("Non-lethal damage dealt when caught by the dodge practice shadow (HP, always leaves at least 1 HP).")]
        [Min(0f)] public float DodgeDamage = 15f;

        [Header("Parry drill")]
        [Tooltip("The ring closes over this long; the contact comes as it closes (s).")]
        [Min(0.1f)] public float ParryWindup = 1.15f;

        [Tooltip("After two misses, the ring closes this many times slower once.")]
        [Min(1f)] public float ParrySlowFactor = 1.6f;

        [Min(0f)] public float ParryCooldown = 0.85f;

        [Tooltip("Consecutive successful parries required per player to pass the Parry lesson.")]
        [Min(1)] public int ParryRequiredStreak = 3;

        [Tooltip("Anything but 0: the parry sign shows on the blade, with the same times as in every fight (ParryCue).")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Tooltip("A press up to this long after the contact is told it was late (s).")]
        [Min(0f)] public float ParryLateTime = 0.35f;

        [Tooltip("What an unparried blow costs (HP, always leaves at least 1 HP). The rehearsal costs nothing.")]
        [Min(0f)] public float ParryDamage = 10f;

        [Tooltip("The attacker stands there this long after the contact before it goes, and comes again from another side (s).")]
        [Min(0f)] public float ParryLinger = 0.35f;

        [Tooltip("From the attacker to the one it strikes at, as the blade lands (m).")]
        [Min(0.5f)] public float ParryDistance = 1.7f;

        [Header("Death memory")]
        [Tooltip("Where blade meets blade, or stone: a spark and a ring (from Art/Blender/Claude/LostBattle/timeline.json).")]
        public MemoryBeat[] DeathContacts =
        {
            new MemoryBeat(30, 0.12f, 1.66f, -1.53f), new MemoryBeat(48, 0.14f, 1.29f, -1.05f), new MemoryBeat(104, -0.12f, 1.51f, -0.39f),
            new MemoryBeat(132, 0f, 0.03f, -1.07f), new MemoryBeat(160, -0.23f, 1.67f, 0.73f),
        };

        [Tooltip("The thrust that ends it: a flash of light where they meet, and the petals begin to fall.")]
        public MemoryBeat DeathBlow = new MemoryBeat(252, 0f, 1.1f, 0.79f);

        [Tooltip("The end of it is seen close, from low: from this frame on the camera leaves the players, who stand still until it is back...")]
        [Min(0)] public int DeathCloseFrom = 184;

        [Tooltip("...at this one it goes from the charge to the thrust...")]
        [Min(0)] public int DeathCloseCut = 246;

        [Tooltip("...and from this one back to them. A button ends it, and so does walking on.")]
        [Min(0)] public int DeathCloseUntil = 404;

        [Tooltip("The charge, over the assassin's shoulder. The first that nobody stands before is taken.")]
        public CloseShot[] DeathCharge =
        {
            new CloseShot(7.4f, 0.9f, -2.7f, 2.53f, 1f, 0f, 34f), new CloseShot(-4.88f, 0.9f, -2.7f, 0f, 1f, 0f, 34f),
            new CloseShot(7.4f, 0.9f, 2.7f, 2.53f, 1f, 0f, 34f),
        };

        [Tooltip("The thrust and the fall, from the side.")]
        public CloseShot[] DeathThrust =
        {
            new CloseShot(1.5f, 0.8f, -3.9f, 1.5f, 0.95f, 0f, 34f), new CloseShot(3.74f, 0.8f, -3.2f, 1.5f, 0.95f, 0f, 34f),
            new CloseShot(-0.74f, 0.8f, -3.2f, 1.5f, 0.95f, 0f, 34f), new CloseShot(2.6f, 0.8f, 3.8f, 1.5f, 0.95f, 0f, 34f),
        };

        [Tooltip("The camera leans this part of the way from the party to the battle...")]
        [Range(0f, 1f)] public float DeathLookShare = 0.45f;

        [Tooltip("...but never further than this, so that both players stay in the picture (m).")]
        [Min(0f)] public float DeathLookFurthest = 2.3f;

        [Tooltip("The camera's closest distance while they watch (m).")]
        [Min(1f)] public float DeathLookDistance = 17.5f;

        [Tooltip("A party that walks further away than this has its own view back (m).")]
        [Min(1f)] public float DeathLookLeave = 9f;

        [Tooltip("Seconds to hold and slowly fade out the assassin-kills-you memory scene (PT-15).")]
        [Min(0.5f)] public float DeathFadeDuration = 5.0f;

        [Header("Two players")]
        [Tooltip("The second player's dodge attacker stands this far to the right of the first's (m).")]
        [Min(0f)] public float PartnerSpacing = 2.4f;

        [Header("Hints")]
        [Tooltip("Misses before a binding-aware hint and the way on opens anyway.")]
        [Min(1)] public int MissesForHint = 2;

        [Tooltip("The same for the combo, where a miss is a broken chain. Higher, because loose swings break one easily.")]
        [Min(1)] public int ComboMissesForHint = 4;

        [Tooltip("Whoever fails the dodge or the parry this many times in a row sees its memory again (N274).")]
        [Min(1)] public int MissesForReplay = 3;

        [Tooltip("That memory plays so many times slower.")]
        [Min(1f)] public float ReplaySlowFactor = 1.5f;

        [Header("Things in the way")]
        [Tooltip("Heavy blows the barricade on the village road takes from each player.")]
        [Min(1)] public int BarricadeBlows = 1;

        [Tooltip("Charged heavy blows the walled-up village gate takes from each player.")]
        [Min(1)] public int WalledGateBlows = 1;

        [Tooltip("How long a disc of the echo gate goes on ringing (s): the echo's blow and the living one may be this far apart.")]
        [Min(0.1f)] public float EchoGateWindow = 1.8f;

        [Tooltip("From this near the remembered guard shows it, and the sign stands at it (m).")]
        [Min(1f)] public float LessonRange = 9f;

        [Tooltip("The remembered guard stays away this long after somebody struck it (s).")]
        [Min(0f)] public float LessonPause = 5f;

        [Header("The bridge that is hauled out")]
        [Tooltip("Blows on the lever of its winch that bring all of it, the same part with each. Anybody's will do.")]
        [Min(1)] public int BridgeStrokes = 3;

        [Tooltip("What one blow brings is on its way for so long (s); until then the lever is down.")]
        [Min(0.05f)] public float BridgeHaulTime = 0.95f;

        [Tooltip("The drum goes round so many times for all of it.")]
        [Min(0f)] public float BridgeDrumTurns = 4f;

        [Header("The first upgrade")]
        [Tooltip("Memory for each of the six lessons, until the party has its first level (ProgressionConfig.FirstLevelMemory).")]
        [Min(0)] public int LessonMemory = 10;

        [Tooltip("From this near the gate before the orchard gives what is still missing for the first level, and shows its sign (m).")]
        [Min(1f)] public float FirstUpgradeRange = 11f;

        [Header("Life")]
        [Tooltip("Whoever comes this near to the basin wounded gets its motes (m).")]
        [Min(0.5f)] public float BasinRadius = 1.8f;
        [Min(1)] public int BasinMotes = 3;
        [Min(1f)] public float BasinRefillTime = 10f;

        [Tooltip("Below this part of their life, somebody who has never drunk sees the flask over their head.")]
        [Range(0f, 1f)] public float DrinkBelow = 0.6f;

        [Header("Checkpoints")]
        [Tooltip("Forward-only checkpoints after the first arch (orders 1, 2, ...). Reached when a player crosses their Z: " +
            "among the lessons, before the bridge, and before and after the fights: the orchard, the mill court.")]
        public Vector3[] Checkpoints =
        {
            new Vector3(0f, 0.05f, 52f), new Vector3(2f, 0.05f, 96f), new Vector3(13f, 0.05f, 150f), new Vector3(13f, 0.05f, 197.5f),
            new Vector3(13f, 0.05f, 219f),
        };

        public LessonSettings Settings(Lesson lesson)
        {
            switch (lesson)
            {
                case Lesson.Pursuit: return Pursuit;
                case Lesson.Combo: return Combo;
                case Lesson.Dodge: return Dodge;
                case Lesson.Parry: return Parry;
                default: return Death;
            }
        }
    }
}
