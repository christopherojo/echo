using UnityEngine;

namespace Echo.World
{
    /// <summary>Tuning for the crossing of the War Front: the charging ranks, the archers and the fight in the gate.</summary>
    [CreateAssetMenu(menuName = "Echo/War Front Config", fileName = "WarFront")]
    public sealed class WarFrontConfig : ScriptableObject
    {
        [Header("How far it is heard")]
        [Tooltip("This near to the field, or on it, its sounds are at their loudest (m).")]
        [Min(0f)] public float HearFull = 6f;

        [Tooltip("This far off there is nothing to hear yet; from here on it fades in (m).")]
        [Min(0f)] public float HearFrom = 42f;

        [Header("Charging ranks")]
        [Tooltip("From one charge of a rank to its next (s). Must be longer than warning, crossing and fading together.")]
        [Min(0.1f)] public float Cycle = 3.4f;

        [Tooltip("Spears go up, come down level and the rank coils, before anything moves (s).")]
        [Min(0f)] public float Warning = 1.2f;

        [Tooltip("How long a rank takes to cross the field (s).")]
        [Min(0.1f)] public float Cross = 1.5f;

        [Tooltip("The rank's size along its run (m).")]
        [Min(0.1f)] public float FormationWidth = 2.4f;

        [Min(0f)] public float RankDamage = 15f;
        [Min(0f)] public float RankKnockback = 7f;

        [Header("Archers")]
        [Tooltip("The archers draw this long before they let go (s).")]
        [Min(0.1f)] public float DrawTime = 0.9f;

        [Tooltip("Rest between two volleys (s). Rest and draw together must be longer than an arrow's flight across the field.")]
        [Min(0f)] public float VolleyRest = 1.5f;

        [Tooltip("The same while two play (s).")]
        [Min(0f)] public float VolleyRestTogether = 0.75f;

        [Tooltip("How fast the arrows fly (m/s).")]
        [Min(1f)] public float ArrowSpeed = 15f;

        [Tooltip("The height they fly at over the field (m). A roll goes under them.")]
        [Min(0f)] public float ArrowHeight = 1.2f;

        [Tooltip("Feet above this are over them (m).")]
        [Min(0f)] public float ArrowClear = 1.25f;

        [Min(0f)] public float ArrowDamage = 10f;
        [Min(0f)] public float ArrowKnockback = 5f;

        [Header("The fight in the gate")]
        [Tooltip("The two sides lean on each other: harmless, but nobody gets past (s).")]
        [Min(0f)] public float LockTime = 1.1f;

        [Tooltip("They draw apart for the next blow (s).")]
        [Min(0.1f)] public float SwingTime = 0.8f;

        [Tooltip("They stand in the blow (s). It strikes at its start.")]
        [Min(0.05f)] public float ClashTime = 0.45f;

        [Tooltip("After this many clashes they break each other, and the way is open there for a moment.")]
        [Min(1)] public int Clashes = 3;

        [Tooltip("How long it stays open (s).")]
        [Min(0.1f)] public float OpenTime = 1.4f;

        [Tooltip("New fighters take shape in this time and only then close the gap (s). They wait for whoever stands in it.")]
        [Min(0.05f)] public float FormTime = 0.6f;

        [Tooltip("Blows from a player, or an echo, that break them sooner. A parried clash does it at once.")]
        [Min(1)] public int BlowsToBreak = 4;

        [Tooltip("How far a clash reaches past the ground they hold (m).")]
        [Min(0f)] public float ClashReach = 1f;

        [Min(0f)] public float ClashDamage = 12f;
        [Min(0f)] public float ClashKnockback = 8f;
    }
}
