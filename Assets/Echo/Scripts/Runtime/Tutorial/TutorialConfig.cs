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

        [Tooltip("Last frame to play (30 fps). Negative plays the whole take.")]
        public int EndFrame = -1;

        [Tooltip("Practice area, south part of the court (Z range), once the lesson is passed; until then it reaches the seam. Unused for pursuit and death.")]
        public Vector2 PracticeZ;

        [Tooltip("A visible memory seam closes the court's exit at this Z until the lesson is passed. Negative: no seam.")]
        public float SeamZ = -1f;

        [Tooltip("Stand on this seal to replay the memory.")]
        public Vector3 ReplaySeal;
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
            Take = "Pursuit", TriggerZ = 13f, Origin = new Vector3(0f, 0f, 25f), Yaw = 0f,
        };

        public LessonSettings Combo = new LessonSettings
        {
            Take = "Combo", TriggerZ = 32f, Origin = new Vector3(-1f, 0f, 39f), Yaw = 90f,
            PracticeZ = new Vector2(33f, 37f), SeamZ = 44f, ReplaySeal = new Vector3(-5.5f, 0f, 34.5f),
        };

        public LessonSettings Dodge = new LessonSettings
        {
            Take = "Dodge", TriggerZ = 50f, Origin = new Vector3(-1f, 0f, 57f), Yaw = 90f,
            PracticeZ = new Vector2(51f, 56f), SeamZ = 62f, ReplaySeal = new Vector3(-5.5f, 0f, 52.5f),
        };

        public LessonSettings Parry = new LessonSettings
        {
            Take = "Parry", TriggerZ = 68f, Origin = new Vector3(-1f, 0f, 75f), Yaw = 90f,
            PracticeZ = new Vector2(69f, 74f), SeamZ = 80f, ReplaySeal = new Vector3(-5.5f, 0f, 70.5f),
        };

        public LessonSettings Death = new LessonSettings
        {
            Take = "Death", TriggerZ = 82f, Origin = new Vector3(-1f, 0f, 88f), Yaw = 90f, EndFrame = 32,
        };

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
            "comes back (combo, dodge and parry); after two viewings the hint shows too (s).")]
        [Min(0.5f)] public float ReminderIdle = 5f;

        [Header("Dodge drill")]
        [Tooltip("The trace follows the player this long before it locks (s).")]
        [Min(0.1f)] public float DodgeAimTime = 0.85f;

        [Tooltip("From the lock (tell) to the fast lunge impact (s). Fast enough you must dodge-roll, not casually walk.")]
        [Min(0.1f)] public float DodgeStrikeDelay = 0.36f;

        [Tooltip("Half the width of the lunge's lane (m).")]
        [Min(0.1f)] public float DodgeLaneHalfWidth = 1.25f;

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

        [Tooltip("The blade glints this long before the contact (s). A test checks it matches the enemies' own glint, so the lesson " +
            "teaches the timing of a real fight.")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Tooltip("A press up to this long after the contact is told it was late (s).")]
        [Min(0f)] public float ParryLateTime = 0.35f;

        [Header("Death memory")]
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

        [Header("Checkpoints")]
        [Tooltip("Forward-only checkpoints after the first arch (orders 1, 2, ...). Reached when a player crosses their Z: " +
            "the three courts, the fork, the village road, the pear gate, past the Orchard fight, before the mill court, " +
            "and the landing past the mill.")]
        public Vector3[] Checkpoints =
        {
            new Vector3(0f, 0f, 34f), new Vector3(0f, 0f, 52f), new Vector3(0f, 0f, 70f), new Vector3(2f, 0f, 96f),
            new Vector3(12f, 0f, 118f), new Vector3(13f, 0f, 150f), new Vector3(13f, 0f, 187f),
            new Vector3(13f, 0f, 197.5f), new Vector3(13f, 0f, 219f),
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
