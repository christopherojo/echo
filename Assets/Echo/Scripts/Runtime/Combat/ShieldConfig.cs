using UnityEngine;

namespace Echo.Combat
{
    /// <summary>A shield carried in front: what it covers, how it turns, and how it breaks.</summary>
    [CreateAssetMenu(menuName = "Echo/Shield Config", fileName = "Shield")]
    public sealed class ShieldConfig : ScriptableObject
    {
        [Tooltip("Whole angle it covers (degrees). Blows from outside it get through.")]
        [Range(0f, 360f)] public float Cover = 160f;

        [Tooltip("How fast its bearer turns it to face someone (degrees per second).")]
        [Min(0f)] public float TurnSpeed = 150f;

        [Tooltip("Heavy blows it takes before it breaks, from players or their echoes. Light blows never wear it down.")]
        [Min(1)] public int HeaviesToBreak = 3;

        [Tooltip("How long it stays broken before it is whole again (s).")]
        [Min(0f)] public float BrokenTime = 4f;
    }
}
