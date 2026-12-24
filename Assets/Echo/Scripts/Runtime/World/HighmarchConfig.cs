using UnityEngine;

namespace Echo.World
{
    /// <summary>Tuning for what moves on Highmarch's road: weak bridge boards, the camp's lift, the winch and the lost parcels.</summary>
    [CreateAssetMenu(menuName = "Echo/Highmarch Config", fileName = "Highmarch")]
    public sealed class HighmarchConfig : ScriptableObject
    {
        [Header("Weak boards")]
        [Tooltip("One player may stand on a weak board this long before it breaks (s). Two wear it out twice as fast.")]
        [Min(0.05f)] public float BoardHold = 1.1f;

        [Tooltip("Wear a board loses per second while nobody stands on it (1 is all of it).")]
        [Min(0f)] public float BoardMend = 0.6f;

        [Tooltip("Share of wear at which it starts to shake.")]
        [Range(0f, 1f)] public float BoardCreakFrom = 0.15f;

        [Tooltip("How long the broken piece is seen falling (s).")]
        [Min(0f)] public float BoardFallTime = 1.2f;

        [Tooltip("When enabled, stepping onto a weak board starts a one-shot countdown that drops it even if the player steps off.")]
        public bool OneShotTrigger = false;

        [Tooltip("Countdown duration before a triggered one-shot board drops (s).")]
        [Min(0.05f)] public float OneShotDropTime = 0.5f;

        [Header("Falling off a bridge")]
        [Tooltip("Health lost by falling through or off a bridge.")]
        [Min(0f)] public float BridgeFallDamage = 12f;

        [Tooltip("This far below the deck counts as fallen (m).")]
        [Min(0.5f)] public float BridgeFallDepth = 2f;

        [Header("Lift")]
        [Tooltip("How fast it goes up and down (m/s).")]
        [Min(0.1f)] public float LiftSpeed = 1.8f;

        [Tooltip("Everyone living must be aboard this long before it starts (s).")]
        [Min(0f)] public float LiftHold = 0.6f;

        [Header("Lost parcels")]
        [Tooltip("A living player this near picks one up (m).")]
        [Min(0.1f)] public float ParcelRadius = 1.3f;

        [Tooltip("They must also be within this height of it (m).")]
        [Min(0.1f)] public float ParcelHeight = 2f;

        [Header("Winch")]
        [Tooltip("Strokes one player needs, going from lever to lever.")]
        [Min(1)] public int WinchStrokes = 4;

        [Tooltip("Strokes two players need, with a lever each.")]
        [Min(1)] public int WinchStrokesTogether = 14;

        [Tooltip("With two players, the wheel starts to run back this long after the last stroke (s).")]
        [Min(0f)] public float WinchHold = 0.75f;

        [Tooltip("Strokes it then loses per second.")]
        [Min(0f)] public float WinchRunBack = 3f;

        [Tooltip("A player this near is told how it works (m).")]
        [Min(0f)] public float WinchHintRange = 7f;

        [Tooltip("The wheel is shown going round no faster than all the way in this time (s).")]
        [Min(0.05f)] public float WinchTurnTime = 1.8f;

        [Tooltip("How many times the wheel goes round.")]
        [Min(0f)] public float WinchTurns = 2f;

        [Header("Messages")]
        [Tooltip("How long a line about the winch or a parcel stays up (s).")]
        [Min(0f)] public float MessageTime = 4f;
    }
}
