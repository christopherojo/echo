using UnityEngine;

namespace Echo.World
{
    /// <summary>The friend on the way in every kingdom: when he notices the party, and how fast he helps.</summary>
    [CreateAssetMenu(menuName = "Echo/Lamplighter Config", fileName = "Lamplighter")]
    public sealed class LamplighterConfig : ScriptableObject
    {
        [Header("Meeting")]
        [Tooltip("Somebody this near is greeted (m); this near even beside a fight.")]
        [Min(0f)] public float Near = 9.5f;
        [Min(0f)] public float VeryNear = 3.5f;

        [Tooltip("In Fenlight, where he looks away, only somebody this near is noticed (m).")]
        [Min(0f)] public float NearHome = 7.5f;

        [Tooltip("At the war's gate, so that it is up before anybody reaches it; and even beside a fight (m).")]
        [Min(0f)] public float NearGate = 13f;
        [Min(0f)] public float VeryNearGate = 7f;

        [Tooltip("An awake enemy this near to him is a fight (m).")]
        [Min(0f)] public float FightReach = 12f;

        [Header("What he does")]
        [Tooltip("Health each player gets from his lamp where it heals. Whoever isn't hurt gets it when they come back wounded (N281).")]
        [Min(0f)] public float Gift = 15f;

        [Tooltip("The scenes in which his lamp heals: only where his other help holds no health, and never in two kingdoms in a row (N293).")]
        public string[] LampHeals = { "SaltPans", "Fenlight" };

        [Tooltip("After the greeting, whoever is this near to him gets what is left of it (m).")]
        [Min(0f)] public float GiftReach = 5f;

        [Tooltip("The war's gate is up after so long (s).")]
        [Min(0.1f)] public float GateTime = 2.2f;

        [Tooltip("Between two lamps on the salt (s), and so long before a wave they flare up (s).")]
        [Min(0f)] public float LampEvery = 0.35f;
        [Min(0f)] public float LampWarning = 1.6f;

        [Tooltip("The basket is over the gorge after so long (s).")]
        [Min(0.1f)] public float BasketTime = 4.5f;

        [Tooltip("In the snow he waits for whoever is farther behind than this (m), and for guards this near to his way (m).")]
        [Min(0f)] public float LeadAhead = 8f;
        [Min(0f)] public float LeadFoes = 5f;

        [Tooltip("Whoever is farther behind him than this has gone their own way: for them he no longer waits (m).")]
        [Min(0f)] public float LeadLast = 22f;

        [Tooltip("Snow before his lamp melts from this near (m), in so long (s).")]
        [Min(0f)] public float MeltReach = 2.8f;
        [Min(0.1f)] public float MeltTime = 0.9f;

        [Tooltip("He holds the first press up at least and at most this long (s).")]
        [Min(0f)] public float PressLeast = 5f;
        [Min(0f)] public float PressMost = 14f;

        /// <summary>What his lamp has for each player in this scene; 0 for nothing.</summary>
        public float GiftIn(string scene) => System.Array.IndexOf(LampHeals, scene) >= 0 ? Gift : 0f;
    }
}
