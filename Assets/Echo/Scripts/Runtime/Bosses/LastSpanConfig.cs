using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The way through the gorge to the Cablewright: the runaway winch in its yard.</summary>
    [CreateAssetMenu(menuName = "Echo/Last Span Config")]
    public sealed class LastSpanConfig : ScriptableObject
    {
        [Header("The runaway winch")]
        [Tooltip("How fast it swings its lines round (degrees a second): one line for one player, two for two.")]
        public Vector2 TurnSpeed = new Vector2(95f, 74f);

        [Tooltip("The same with four lines in a cross, for three and four players: slower, so that one comes by as often as with two.")]
        [Min(1f)] public float TurnSpeedCross = 42f;

        [Tooltip("From standing still to its full speed (s).")]
        [Min(0.05f)] public float SpinUp = 0.9f;

        [Tooltip("How long its lines are (m).")]
        [Min(1f)] public float LineLength = 6.3f;

        [Tooltip("The end of a line trails behind by so much (degrees).")]
        [Min(0f)] public float Trail = 16f;

        [Tooltip("Whoever has their feet this high is over the line (m).")]
        [Min(0.1f)] public float LineHeight = 0.5f;

        [Tooltip("Half a line's width, for being struck by it (m).")]
        [Min(0.05f)] public float HalfWidth = 0.32f;

        [Tooltip("What a line does. It never takes the last of a life.")]
        [Min(0f)] public float Damage = 10f;
        [Min(0f)] public float Knockback = 9f;

        [Tooltip("The same player isn't struck again for so long (s).")]
        [Min(0f)] public float Mercy = 0.8f;

        [Header("Its pins")]
        [Tooltip("Notches until a pin is fast; a light blow is one, a heavy one two.")]
        [Min(1)] public int Notches = 5;

        [Tooltip("A line that comes over a loose pin wrenches it up again by so many.")]
        [Min(0)] public int Wrench = 1;

        [Tooltip("With several lines, too few pins hold for so long (s), and then come up by so many notches.")]
        [Min(0.1f)] public float HoldTime = 3.2f;
        [Min(1)] public int Torn = 3;

        [Header("Held")]
        [Tooltip("It winds the bridge up in so long (s).")]
        [Min(0.1f)] public float HaulTime = 3.2f;
    }
}
