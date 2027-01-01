using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The Lantern Heron's numbers. Lengths in metres, times in seconds.</summary>
    [CreateAssetMenu(menuName = "Echo/Lantern Heron Config", fileName = "LanternHeron")]
    public sealed class HeronConfig : ScriptableObject
    {
        [Header("Health")]
        [Min(1f)] public float MaxHealth = 580f;

        [Tooltip("Added for a second player.")]
        [Min(0f)] public float PartnerHealth = 580f;

        [Tooltip("Below the first of these shares of its health its echo repeats its strikes; after each it is quicker and strikes more often.")]
        public float[] Stages = { 0.62f, 0.3f };

        [Header("Against one player")]
        [Tooltip("Its blows do this share of their damage.")]
        [Range(0f, 1f)] public float AloneDamage = 0.8f;

        [Header("What a blow does to it")]
        [Tooltip("A blow on its stilts, from the ground (share). One from the air only rings.")]
        [Min(0f)] public float LegShare = 0.3f;

        [Tooltip("The same while it stumbles, after a flight in which its wing caught nobody.")]
        [Min(0f)] public float ReelShare = 0.7f;

        [Tooltip("What a blow does while its bill is stuck.")]
        [Min(0f)] public float StuckShare = 1.35f;

        [Tooltip("After this much damage to its stilts it beats its wings at once.")]
        [Min(1f)] public float Temper = 48f;

        [Tooltip("One opening costs it at most this share of its whole health; then it tears its bill loose.")]
        [Range(0.05f, 1f)] public float OpenMost = 0.3f;

        [Header("On its feet, between attacks")]
        [Min(0f)] public float WalkSpeed = 3.4f;
        [Min(0f)] public float TurnSpeed = 170f;

        [Tooltip("It walks about for this long, whole and nearly beaten.")]
        [Min(0f)] public float StalkTime = 0.9f;
        [Min(0f)] public float StalkTimeLate = 0.35f;

        [Tooltip("How far from its target it likes to walk.")]
        [Min(0f)] public float Round = 8f;

        [Header("Spear: at one player after the other")]
        [Tooltip("From its middle to where its bill meets the floor (Art/Blender/Claude/LanternHeron/reach.json).")]
        [Min(0f)] public float Reach = 7.99f;

        [Tooltip("It draws back for this long before the first strike of a round, and before each one after it.")]
        [Min(0f)] public float SpearWindup = 1.05f;
        [Min(0f)] public float SpearNext = 0.62f;

        [Tooltip("So much shorter after each of its stages (a factor).")]
        [Range(0.5f, 1f)] public float SpearQuicker = 0.92f;

        [Tooltip("Its aim follows whoever it is meant for this fast (m/s; a player runs 7), and stands still this long before the strike.")]
        [Min(0f)] public float LightSpeed = 4.6f;
        [Min(0f)] public float LightStands = 0.32f;

        [Tooltip("Whoever was this near to where it aims when that stopped, and is not struck, has answered the strike.")]
        [Min(0f)] public float CloseRadius = 0.95f;
        [Min(0f)] public float SpearRadius = 1f;
        [Min(0f)] public float SpearHeight = 3f;
        [Min(0f)] public float SpearDamage = 28f;
        [Min(0f)] public float SpearKnockback = 12f;

        [Tooltip("The bill stays in the floor this long before it goes on.")]
        [Min(0f)] public float SpearHold = 0.13f;

        [Tooltip("After its first stage it hangs back before a strike this often (share of its strikes, once a round at most), for so much longer (s).")]
        [Range(0f, 1f)] public float SpearHeld = 0.25f;
        [Min(0f)] public float SpearHeldFor = 0.4f;

        [Tooltip("So often its bill comes for whoever drinks (share), with its whole warning.")]
        [Range(0f, 1f)] public float DrinkAnswer = 0.5f;

        [Tooltip("It strikes at everybody once, and against two so many times more; and more again after each of its stages, against two and against one.")]
        [Min(0)] public int ExtraStrikes = 1;
        [Min(0)] public int MoreStrikes = 1;
        [Min(0)] public int MoreStrikesAlone = 1;

        [Tooltip("0: no gold sign on its bill. Anything else: the usual one, whose times are the same everywhere.")]
        [Min(0f)] public float ParryCueTime = 0.5f;

        [Header("Stuck")]
        [Tooltip("With no more strikes left unanswered than this, and the last one answered, its bill sits fast in the floor for long; with only one of the two, not for long.")]
        [Min(0)] public int Misses = 1;
        [Tooltip("With three or more who stand so many more of them may fail: to answer its bill in a round, or to get out of the way of its wing in a flight.")]
        [Min(0)] public int SpareMany = 1;
        [Min(0f)] public float StuckTime = 2.9f;
        [Min(0f)] public float StuckBriefly = 1.4f;

        [Tooltip("The same when the players' echoes have brought it down (s).")]
        [Min(0f)] public float StrainStuck = 2.6f;

        [Header("Its echo repeats a strike, in the same place, but not where light lies")]
        [Min(0f)] public float RepeatDelay = 0.9f;
        [Min(0f)] public float RepeatRadius = 1f;
        [Min(0f)] public float RepeatHeight = 2.4f;
        [Min(0f)] public float RepeatDamage = 16f;
        [Min(0f)] public float RepeatKnockback = 7f;

        [Tooltip("While it flies, or while a partner is down, its echo strikes at everybody left, this long after the last time (s).")]
        [Min(0.1f)] public float WaterEvery = 1.1f;

        [Tooltip("Its bill comes free, and its echo strikes there so long after it has drawn back (seconds of warning).")]
        [Min(0f)] public float FreedWarning = 0.7f;

        [Header("Buffet: for whoever stays under it")]
        [Min(0f)] public float UnderRange = 3.4f;
        [Min(0f)] public float UnderTime = 0.85f;

        [Tooltip("So far the ring runs that its wings beat out of the water (m).")]
        [Min(0f)] public float BuffetReach = 5.1f;

        [Tooltip("Feet this high are clear of it.")]
        [Min(0f)] public float BuffetHeight = 1f;
        [Min(0f)] public float BuffetDamage = 16f;
        [Min(0f)] public float BuffetKnockback = 16f;

        [Header("Skim: across the court, one wing low over the water")]
        [Min(1f)] public float FlySpeed = 17f;
        [Min(1f)] public float SkimSpeed = 14.5f;

        [Tooltip("How high it flies between passes; over the court it comes down to the water.")]
        [Min(0f)] public float FlyHeight = 4f;

        [Tooltip("The low wing reaches from here to there beside its way.")]
        [Min(0f)] public float WingFrom = 0.9f;
        [Min(0f)] public float WingTo = 6.8f;

        [Tooltip("Feet this high are clear of the wing.")]
        [Min(0f)] public float WingHeight = 0.95f;
        [Min(0f)] public float WingDamage = 22f;
        [Min(0f)] public float WingKnockback = 15f;

        [Tooltip("So many times in one go, against one and against two; from its last stage on once more.")]
        [Min(1)] public int Passes = 1;
        [Min(1)] public int PassesTogether = 2;

        [Tooltip("No parry holds its wing. But when that caught nobody in the whole flight, it lands off balance: it slides on towards them and takes so long to find its feet (s).")]
        [Min(0f)] public float ReelTime = 1.6f;

        [Tooltip("It slides this fast at first (m/s).")]
        [Min(0f)] public float ReelSlide = 7f;

        [Header("Several attacks in a row; how many is in BossChains (N351)")]
        [Tooltip("How often a round of its bill, a flight and its wings come next (weights); the wings only for whoever is under them. What it did last counts half, and not at all after twice; it never flies twice running.")]
        [Min(0f)] public float RowSpear = 0.5f;
        [Min(0f)] public float RowSkim = 0.3f;
        [Min(0f)] public float RowBuffet = 0.6f;

        [Tooltip("A round of its bill that follows another attack of a row is for no more than so many of them, however many stand. Whoever was left out comes first in the next.")]
        [Min(1)] public int RowStrikes = 2;

        [Header("How much of it can be seen")]
        [Tooltip("With none of the court's lanterns burning, with one, with two and so on (1: all of it).")]
        public float[] Seen = { 0f, 0.2f, 0.45f, 0.75f, 1f };

        [Tooltip("While a lantern still burns, its flower and its crown glow at least this much; as it strikes they flare up. With none left they are out, and only its eyes can be seen.")]
        [Range(0f, 1f)] public float Eyes = 0.25f;

        [Tooltip("As it wakes, its wings blow out so many of the lanterns.")]
        [Min(0)] public int WakeBlows = 2;

        [Tooltip("In the dark its eyes glow over their true size: half as long as this, and half as high (m).")]
        public Vector2 EyeSize = new Vector2(0.36f, 0.085f);

        [Tooltip("At least this much of it, while the party's own lantern is near it; and while its bill sits fast.")]
        [Range(0f, 1f)] public float SeenByLamp = 0.65f;
        [Range(0f, 1f)] public float SeenStuck = 0.85f;

        [Tooltip("The party's own lantern shows it, and keeps its echo away, this far round (m).")]
        [Min(0f)] public float CarriedReach = 5f;

        [Header("Dark: with every lantern out")]
        [Tooltip("Then the lanterns catch again by themselves after so long, against two and against one, one after the other (s).")]
        [Min(0.1f)] public float DarkLasts = 14f;
        [Min(0.1f)] public float DarkLastsAlone = 10f;
        [Min(0f)] public float ReturnEvery = 0.3f;

        [Min(1)] public int DarkStrikes = 6;
        [Min(1)] public int DarkStrikesAlone = 4;
        [Min(0f)] public float DarkWindup = 0.66f;

        [Tooltip("So many answers in one round while it is dark hold its bill, and a spark lights one lantern at once.")]
        [Min(1)] public int DarkAnswers = 3;
        [Min(1)] public int DarkAnswersAlone = 2;

        [Tooltip("Light lies this far round one of the court's lanterns: there its echo never strikes.")]
        [Min(0f)] public float LampReach = 10.5f;

        [Header("Dark: a planted echo is the only light left, and it strikes at that")]
        [Tooltip("It draws back for at least so long for it, and afterwards its bill sits in the floor for so long (s).")]
        [Min(0f)] public float BaitWindup = 0.55f;
        [Min(0f)] public float BaitStuck = 2.5f;

        [Tooltip("Afterwards it strikes at no echo for so long, and for so much longer after each time (s).")]
        [Min(0f)] public float BaitRest = 16f;
        [Min(0f)] public float BaitRestMore = 8f;

        [Header("The darker it is, the more each player's cloak shines, for themselves and their partner")]
        [Tooltip("So brightly with none of the court's lanterns burning, with one, with two and so on (share).")]
        public float[] Cloaks = { 1f, 0.6f, 0.35f, 0.15f, 0f };

        [Tooltip("The pool of light round them: how far it reaches from over their head (m), and how bright it is. It must not reach the heron's head.")]
        [Min(0f)] public float CloakReach = 4.6f;
        [Min(0f)] public float CloakStrength = 1.9f;

        [Tooltip("The bright edge of the figure itself.")]
        [Range(0f, 1f)] public float CloakEdge = 0.9f;

        [Tooltip("A planted echo shines so much brighter than that (a factor): it is a light.")]
        [Min(0f)] public float EchoShines = 1.5f;

        [Header("How it comes: out of the sky")]
        [Tooltip("Its shadow goes round the court once in so long, and then it dives for so long (s). After a lost try it only dives.")]
        [Min(0f)] public float ArriveCircle = 2.5f;
        [Min(0.05f)] public float ArriveDive = 0.65f;

        [Tooltip("So high up it circles (m): out of the picture, only its shadow is seen.")]
        [Min(0f)] public float ArriveHigh = 18f;

        [Tooltip("Its entrance can be cut short after so long (s).")]
        [Min(0f)] public float ArriveSkip = 0.4f;

        [Header("Its body")]
        [Tooltip("Nobody stands nearer than this to one of its feet.")]
        [Min(0f)] public float FootRadius = 0.5f;

        [Tooltip("Its middle stays this far from the court's edge while it is on its feet.")]
        [Min(0f)] public float EdgeKeep = 1.6f;

        /// <summary>How much of it shows with so many of the court's lanterns burning (0 to 1).</summary>
        public float SeenWith(int burning) => Seen.Length == 0 ? 1f : Seen[Mathf.Clamp(burning, 0, Seen.Length - 1)];

        /// <summary>How brightly the players' cloaks shine with so many of them burning (0 to 1).</summary>
        public float CloaksWith(int burning) => Cloaks.Length == 0 ? 0f : Cloaks[Mathf.Clamp(burning, 0, Cloaks.Length - 1)];
    }
}
