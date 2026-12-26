using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The Mirror Ray's numbers. Lengths in metres, times in seconds.</summary>
    [CreateAssetMenu(menuName = "Echo/Mirror Ray Config", fileName = "MirrorRay")]
    public sealed class MirrorRayConfig : ScriptableObject
    {
        [Header("The relays on its flanks")]
        [Tooltip("What both relays hold together against one player.")]
        [Min(1f)] public float MaxCharge = 320f;

        [Tooltip("Added for a second player.")]
        [Min(0f)] public float PartnerCharge = 560f;

        [Tooltip("One relay takes this much in one opening, then its lid falls shut: with two players both flanks are needed.")]
        [Min(1f)] public float RelayRoom = 105f;
        [Min(1f)] public float RelayRoomTogether = 85f;

        [Tooltip("What is left of its charge when it begins to rake twice, and when it hurries.")]
        public float[] Stages = { 0.6f, 0.3f };

        [Header("Gliding, between attacks")]
        [Min(0f)] public float GlideSpeed = 9f;
        [Min(0f)] public float GlideHeight = 2.7f;
        [Min(0f)] public float TurnSpeed = 115f;

        [Tooltip("It glides at least this long, whole and nearly spent.")]
        [Min(0f)] public float GlideTime = 1.2f;
        [Min(0f)] public float GlideTimeLate = 0.5f;

        [Tooltip("After this long it attacks from wherever it is.")]
        [Min(0f)] public float GlideMost = 3.2f;

        [Header("Rake: one wing low past its target")]
        [Tooltip("From the banking to the strike.")]
        [Min(0f)] public float RakeTell = 0.9f;

        [Tooltip("The second of two.")]
        [Min(0f)] public float SecondTell = 0.95f;

        [Tooltip("So long before a strike it stops aiming.")]
        [Min(0f)] public float AimLock = 0.28f;
        [Min(0.1f)] public float RakeSpeed = 18f;

        [Tooltip("It ends about this far past its target.")]
        [Min(0f)] public float RakeBeyond = 4.5f;

        [Tooltip("Where along the wing it wants to catch its target, from the middle of its body.")]
        [Min(0f)] public float RakeAim = 4.3f;

        [Tooltip("How far out the low wing reaches.")]
        [Min(0f)] public float RakeReach = 7.1f;
        [Min(0f)] public float RakeHalfDepth = 0.75f;

        [Tooltip("Feet this high clear the wing: even a short hop does, at the right moment.")]
        [Min(0f)] public float RakeHeight = 0.62f;
        [Min(0f)] public float RakeDamage = 24f;
        [Min(0f)] public float RakeKnockback = 13f;

        [Tooltip("The scraped relay stays open this long.")]
        [Min(0f)] public float RakeOpen = 2.5f;

        [Tooltip("Both do after a parry, which brings it down.")]
        [Min(0f)] public float CrashOpen = 3.2f;

        [Header("Breach: down into the water and up under its target")]
        [Min(0f)] public float DiveTime = 0.55f;

        [Tooltip("Under water it follows this fast, toward where its target will be so much later.")]
        [Min(0f)] public float UnderSpeed = 7.4f;
        [Min(0f)] public float UnderLead = 0.32f;
        [Min(0f)] public float UnderLeast = 1.1f;
        [Min(0f)] public float UnderMost = 2.4f;

        [Tooltip("The water swells this long before it bursts out; it follows no more.")]
        [Min(0f)] public float SwellTime = 0.48f;
        [Min(0f)] public float BurstRadius = 2.7f;

        [Tooltip("In the air this long, and this far.")]
        [Min(0.1f)] public float BreachTime = 0.95f;
        [Min(0f)] public float BreachDistance = 3.4f;
        [Min(0f)] public float BreachHeight = 3.6f;
        [Min(0f)] public float LandRadius = 3f;
        [Min(0f)] public float BreachDamage = 28f;
        [Min(0f)] public float BreachKnockback = 12f;
        [Min(0f)] public float BreachOpen = 2.5f;

        [Header("Skip: across the whole pool through whoever keeps to its edge")]
        [Min(0f)] public float SkipTell = 1f;
        [Min(0.1f)] public float SkipSpeed = 16f;

        [Tooltip("It touches the water about this often.")]
        [Min(1f)] public float SkipStep = 5.6f;
        [Min(0f)] public float SkipHalfWidth = 2f;
        [Min(0f)] public float SkipDamage = 28f;
        [Min(0f)] public float SkipKnockback = 15f;
        [Min(0f)] public float SkipOpen = 2.4f;

        [Tooltip("A player this long at the pool's edge draws it.")]
        [Min(0f)] public float CampTime = 3f;

        [Header("Tail: for whoever stays behind it")]
        [Min(0f)] public float LashTell = 0.5f;
        [Min(0.05f)] public float LashTime = 0.34f;
        [Min(0f)] public float LashRest = 0.45f;
        [Min(0f)] public float LashInner = 1.4f;
        [Min(0f)] public float LashReach = 8.6f;

        [Tooltip("To either side of straight behind (degrees).")]
        [Range(0f, 170f)] public float LashAngle = 95f;
        [Min(0f)] public float LashHeight = 0.6f;
        [Min(0f)] public float LashDamage = 18f;
        [Min(0f)] public float LashKnockback = 11f;

        [Header("Slap: both wings on the water, once its relays have given all they could")]
        [Tooltip("Its wings go up this long before.")]
        [Min(0f)] public float SlapTell = 0.55f;
        [Min(0f)] public float SlapRest = 0.3f;

        [Header("Rings of water")]
        [Min(0.1f)] public float WaveSpeed = 7.5f;
        [Min(0f)] public float WaveHalfWidth = 0.3f;

        [Tooltip("Feet this high are clear of them: a jump, or a shelf of salt.")]
        [Min(0f)] public float WaveHeight = 0.45f;

        [Tooltip("How far the ring of a breach runs, and those of its skips.")]
        [Min(0f)] public float WaveReach = 26f;
        [Min(0f)] public float RippleReach = 7f;

        [Tooltip("The low wing of a rake touches the water this long after it sets off (s) ...")]
        [Min(0f)] public float DipTime = 0.16f;

        [Tooltip("... the water heaps up there for so long (s): with less, the wave comes before anyone is down from their jump over the wing ...")]
        [Min(0.01f)] public float DipRise = 0.45f;

        [Tooltip("... and a wave runs out, this fast (m/s) ...")]
        [Min(0.1f)] public float DipSpeed = 6.5f;

        [Tooltip("... and this far (m).")]
        [Min(0f)] public float DipReach = 15f;
        [Min(0f)] public float WaveDamage = 12f;
        [Min(0f)] public float WaveKnockback = 8f;

        [Header("Its reflection, which repeats its last attack from the other side")]
        [Tooltip("From this much charge left, against one player and against two.")]
        [Range(0f, 1f)] public float EchoFrom = 0.5f;
        [Range(0f, 1f)] public float EchoFromTogether = 0.9f;

        [Tooltip("Against two, from here on it strikes almost together with it.")]
        [Range(0f, 1f)] public float TogetherFrom = 0.5f;

        [Tooltip("It rises for this long before it strikes.")]
        [Min(0f)] public float EchoTell = 1.15f;

        [Tooltip("Its blows, as a share of the Ray's own.")]
        [Min(0f)] public float EchoDamage = 0.75f;

        [Header("A player's own echo stirs the water too")]
        [Tooltip("So often while it moves or stands there (s), and after so much of its way (m).")]
        [Min(0.05f)] public float WadeEvery = 0.7f;
        [Min(0.1f)] public float WadeStride = 2.2f;

        [Tooltip("How far these rings run. They hurt nobody: they draw the Ray, and break its reflection.")]
        [Min(0f)] public float WadeReach = 8f;

        [Tooltip("It lies open this long after it has come up under an echo's waves instead of a player.")]
        [Min(0f)] public float LureOpen = 3.3f;

        [Header("Its body")]
        [Tooltip("While it is down nobody can stand closer to its middle line, from its rear to its brow.")]
        [Min(0f)] public float BodyRadius = 1.25f;
        [Min(0f)] public float BodyFront = 3.4f;
        [Min(0f)] public float BodyBack = 3f;

        [Tooltip("The glint on the low wing shows this long before it can be parried.")]
        [Min(0f)] public float ParryCueTime = 0.5f;

        [Header("Its end")]
        [Tooltip("When its charge is spent it drops onto the water in this time (s).")]
        [Min(0.05f)] public float FallTime = 0.65f;

        [Tooltip("And bursts into pieces so long after its last blow (s).")]
        [Min(0.1f)] public float BurstTime = 1.7f;
    }
}
