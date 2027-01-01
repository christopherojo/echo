using System;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One of the Ferry Warden's moves. The times follow its take: change them only with it.</summary>
    [Serializable]
    public struct FerryMove
    {
        [Tooltip("Take: the blow lands, or the run or the leap begins, here (s). Until then the body says what comes.")]
        [Min(0f)] public float Tell;

        [Tooltip("Take: from here on she no longer turns after anybody (s).")]
        [Min(0f)] public float Lock;

        [Tooltip("Turning until then (degrees per second).")]
        [Min(0f)] public float TurnSpeed;

        [Tooltip("Take: after the blow her feet aren't set until here (s): on a steep deck she slides. Nought: they always are.")]
        [Min(0f)] public float UnsetUntil;

        [Tooltip("Take: here she walks again (s). For a leap or a run it counts from where that ends.")]
        [Min(0f)] public float Ends;

        [Tooltip("She steps so far ahead with the blow (m).")]
        [Min(0f)] public float Step;

        [Min(0f)] public float Damage;

        [Tooltip("Speed it knocks a player away with (m/s).")]
        [Min(0f)] public float Knockback;
    }

    /// <summary>
    /// The fight against the Ferry Warden, and the ferry it is fought on (docs/gameplay/guard-boss-ferry/DESIGN.md). Arrays hold one
    /// number for each of her three stages. Her takes come from Art/Blender/Claude/FerryWarden (30 frames a second).
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Ferry Warden Config", fileName = "FerryWarden")]
    public sealed class FerryWardenConfig : ScriptableObject
    {
        [Header("Strength")]
        [Min(1f)] public float MaxHealth = 700f;

        [Tooltip("More of it for a partner.")]
        [Min(0f)] public float PartnerHealth = 900f;

        [Tooltip("The second and the third stage begin at these shares of her health.")]
        public float[] Stages = { 0.66f, 0.33f };

        [Tooltip("What a blow does while she stands firm, the reeds shut round her (share).")]
        [Range(0f, 1f)] public float FirmShare = 0.4f;

        [Tooltip("The same for a blow of a player's echo: the reeds keep out blades, not memories (share).")]
        [Range(0f, 1f)] public float FirmShareEcho = 1f;

        [Tooltip("One opening costs her no more than this share of the whole bar: then she tears herself loose.")]
        [Range(0.05f, 1f)] public float OpeningCosts = 0.3f;

        [Tooltip("What a blow does while she is wide open (times).")]
        [Min(1f)] public float OpenShare = 1.35f;

        [Header("The deck")]
        [Tooltip("Half its length and half its width (m).")]
        public Vector2 DeckHalf = new Vector2(14f, 10.5f);

        [Tooltip("So much of each corner is cut away (m).")]
        [Min(0f)] public float DeckCut = 4.5f;
        [Min(0f)] public float MastRadius = 0.55f;

        [Header("How it leans")]
        [Tooltip("It is where the weights want it after about this long (s).")]
        [Min(0.05f)] public float LeanFollow = 1.1f;

        [Tooltip("1: it never swings past that. Less: it does.")]
        [Range(0.2f, 1.5f)] public float LeanDamping = 0.72f;

        [Tooltip("Never further than this (degrees).")]
        [Min(0f)] public float LeanMost = 6.5f;

        [Tooltip("So far she alone makes it lean at the very edge (degrees), by stage.")]
        public float[] OwnWeight = { 4f, 4f, 5f };

        [Tooltip("The same for a player who is alone, and for each of two.")]
        [Min(0f)] public float WeightAlone = 2.1f;
        [Min(0f)] public float WeightTogether = 1.1f;

        [Tooltip("The same for one load.")]
        [Min(0f)] public float WeightLoad = 0.7f;

        [Header("Players on it")]
        [Tooltip("They begin to slide when it is steeper than this (degrees) ...")]
        [Min(0f)] public float PlayerSlidesFrom = 1.6f;

        [Tooltip("... and at its steepest they slide so fast (m/s). They run 7.")]
        [Min(0f)] public float PlayerSlide = 1.6f;

        [Tooltip("The same, times this, while she is wide open: whoever strikes her there has their hands full.")]
        [Range(0f, 1f)] public float PlayerSlideOpen = 0.3f;

        [Tooltip("What falling overboard costs. It never takes the last of anybody's health.")]
        [Min(0f)] public float OverboardDamage = 15f;

        [Header("Her footing")]
        [Tooltip("While her feet aren't set, she slides when it is steeper than this (degrees) ...")]
        [Min(0f)] public float GripUnset = 4.2f;

        [Tooltip("... as she lands from a stamp, her legs wide ...")]
        [Min(0f)] public float GripStamp = 5.2f;

        [Tooltip("... as she has rocked the deck for the last time ...")]
        [Min(0f)] public float GripRock = 4.7f;

        [Tooltip("... and otherwise.")]
        [Min(0f)] public float GripSet = 5.7f;

        [Tooltip("It has to be that steep for so long (s).")]
        [Min(0f)] public float SlipAfter = 0.15f;

        [Tooltip("How soon she gathers speed (m/s² for each degree), and how fast she gets at most (m/s).")]
        [Min(0f)] public float SlidePull = 1.7f;
        [Min(0f)] public float SlideFastest = 8f;

        [Tooltip("She finds her feet again when it is flatter than this (degrees).")]
        [Min(0f)] public float SlideCatch = 2f;

        [Tooltip("For so long after getting up she minds her feet, and only what is too steep for set feet takes her along (s).")]
        [Min(0f)] public float WaryTime = 6f;

        [Tooltip("After sliding at the same side so many times running she braces herself with the oar there.")]
        [Min(1)] public int BracesAfter = 2;

        [Tooltip("She holds on for so long at most (s).")]
        [Min(0f)] public float BraceTime = 3f;

        [Header("Wide open for so long (s)")]
        [Tooltip("Crashed into a rail that breaks, or into the mast.")]
        [Min(0f)] public float CrashTime = 3.2f;

        [Tooltip("On the brink, where a rail was.")]
        [Min(0f)] public float BrinkTime = 2.4f;

        [Tooltip("A load took her feet away.")]
        [Min(0f)] public float DownTime = 2.7f;

        [Tooltip("Her chop parried.")]
        [Min(0f)] public float ReelTime = 1.9f;

        [Tooltip("The players' echoes have left so much on her that she can't hold herself.")]
        [Min(0f)] public float StrainTime = 2.6f;

        [Tooltip("Then she gets up (s).")]
        [Min(0f)] public float RiseTime = 0.76f;

        [Header("Between moves")]
        [Tooltip("Shortest time between two moves (s).")]
        public float[] Pauses = { 0.8f, 0.5f, 0.32f };
        [Min(0f)] public float WalkSpeed = 2.4f;

        [Tooltip("After somebody far away (m/s).")]
        [Min(0f)] public float HurrySpeed = 4.6f;
        [Min(0f)] public float TurnSpeed = 200f;

        [Tooltip("She walks at people until they are this near (m).")]
        [Min(0f)] public float Near = 2.7f;

        [Tooltip("From here on somebody is far away (m).")]
        [Min(0f)] public float Far = 6.5f;

        [Tooltip("When she has walked after somebody for so long without getting near she leaps or runs, by stage (s).")]
        public float[] ChaseTimes = { 2.2f, 1.6f, 1.2f };

        [Header("Her blows in rows (how long they are: BossChains)")]
        [Tooltip("With nothing to go on with for so long the row is over (s).")]
        [Min(0f)] public float RowWaits = 1.6f;

        [Tooltip("Within a row she goes to a load only when it is this near (m).")]
        [Min(0f)] public float RowGoes = 3f;

        [Tooltip("After a row of several she is out of breath for so long, longer after a longer one: every blow counts whole, and her feet aren't set, so that a deck that leans takes her along (s).")]
        [Min(0f)] public float WindedTime = 1.6f;

        [Tooltip("The same by stage: less of it the further the fight has gone (share).")]
        public float[] WindedShares = { 1f, 0.8f, 0.65f };

        [Header("Three and four, and the hardest difficulties")]
        [Tooltip("Of three and four, whoever she hasn't gone for in so long is next (s).")]
        [Min(0f)] public float LeftAlone = 10f;

        [Tooltip("On the two hardest difficulties she runs across the deck sooner by this share, and by twice as much on the last.")]
        [Range(0f, 0.45f)] public float LanceSooner = 0.2f;

        [Header("Against habits")]
        [Tooltip("From the second stage on she holds back so many of her chops (share) ...")]
        [Range(0f, 1f)] public float HeldChops = 0.25f;

        [Tooltip("... for so long, the oar high over her head: from, to (s).")]
        public Vector2 HoldTime = new Vector2(0.35f, 0.45f);

        [Tooltip("Take of the chop: there she holds it (s).")]
        [Min(0f)] public float HoldAt = 0.66f;

        [Tooltip("She leaps to where somebody who runs will be after this long (s).")]
        [Min(0f)] public float LeapAhead = 0.75f;

        [Tooltip("So often she goes for somebody because they drink (share) ...")]
        [Range(0f, 1f)] public float DrinkAnswer = 0.5f;

        [Tooltip("... if they are no further away than this (m).")]
        [Min(0f)] public float DrinkReach = 10f;

        [Header("Her echo, from the second stage on")]
        [Tooltip("What a blow of its does, of the same blow of hers (share).")]
        [Range(0f, 1f)] public float EchoShare = 0.6f;

        [Tooltip("It runs her lance once more so long after her (s).")]
        [Min(0.6f)] public float EchoLag = 1.2f;

        [Tooltip("The two of them rock the deck from two ends: at least this long from one time to the next (s).")]
        [Min(0f)] public float PairEvery = 22f;

        [Tooltip("So often she stamps at the second end after she has come down there, by stage. Her echo answers each time.")]
        public int[] PairStamps = { 0, 1, 2 };

        [Tooltip("Its stomp comes so long after hers (s): half the time from one of hers to the next.")]
        [Min(0.6f)] public float PairBeat = 1.1f;

        [Tooltip("How far from the middle the two ends are (m).")]
        [Min(1f)] public float PairFar = 8f;

        [Tooltip("She only begins where she stands when that is so far out (1 is the edge); from further in she leaps to an end first.")]
        [Range(0f, 1f)] public float PairOut = 0.4f;

        [Tooltip("So hard each of these stomps drives the deck down (degrees per second).")]
        [Min(0f)] public float PairKick = 21f;

        [Tooltip("What her echo weighs on the deck, of her own weight (share).")]
        [Range(0f, 1.5f)] public float PairWeight = 1f;

        [Header("Chop: the blade comes down before her. Can be parried, and that opens her; missed, it sticks.")]
        public FerryMove Chop = new FerryMove { Tell = 0.933f, Lock = 0.82f, TurnSpeed = 220f, UnsetUntil = 1.87f, Ends = 2.4f, Step = 1.7f, Damage = 24f, Knockback = 11f };

        [Tooltip("How far ahead of her the oar comes down, and half its width (m). A player's own half width comes on top, here and below.")]
        public Vector2 ChopReach = new Vector2(3.7f, 0.3f);

        [Header("Butt: a short thrust with the other end. Can be parried, but that only stops it.")]
        public FerryMove Butt = new FerryMove { Tell = 0.667f, Lock = 0.52f, TurnSpeed = 320f, Ends = 1.28f, Step = 1.2f, Damage = 15f, Knockback = 12f };

        [Tooltip("From the second stage on, a second one follows.")]
        public FerryMove ButtAgain = new FerryMove { Tell = 0.6f, Lock = 0.45f, TurnSpeed = 320f, Ends = 1.28f, Step = 1.2f, Damage = 15f, Knockback = 12f };
        public Vector2 ButtReach = new Vector2(2.4f, 0.35f);

        [Header("Scoop: the blade along the planks, and up over her shoulder. Jump it, or aside.")]
        public FerryMove Scoop = new FerryMove { Tell = 0.8f, Lock = 0.68f, TurnSpeed = 240f, UnsetUntil = 1.45f, Ends = 2.15f, Step = 1.8f, Damage = 18f, Knockback = 15f };
        public Vector2 ScoopReach = new Vector2(3.6f, 0.5f);

        [Tooltip("The middle of the blade is so far to her right (m).")]
        public float ScoopAside = 0.33f;

        [Header("Stamp: down with both feet. Her side of the deck goes down, and everything loose runs to her.")]
        public FerryMove Stamp = new FerryMove { Tell = 1.2f, Lock = 0.7f, TurnSpeed = 90f, UnsetUntil = 1.77f, Ends = 2.15f, Step = 0.8f, Damage = 18f, Knockback = 11f };

        [Tooltip("She leaves the deck here (s).")]
        [Min(0f)] public float StampUp = 0.77f;
        [Min(0f)] public float StampReach = 2.6f;

        [Tooltip("So hard it drives the deck down on her side (degrees per second).")]
        [Min(0f)] public float StampKick = 9f;

        [Tooltip("Loose loads start towards her so fast (m/s).")]
        [Min(0f)] public float StampPull = 3.2f;

        [Header("Leap: across the deck. In the air she weighs nothing.")]
        public FerryMove Leap = new FerryMove { Tell = 0.733f, Lock = 0.7f, TurnSpeed = 420f, UnsetUntil = 0.62f, Ends = 1f, Damage = 22f, Knockback = 13f };
        [Min(0.1f)] public float LeapTime = 0.95f;
        [Min(0f)] public float LeapHeight = 3.2f;

        [Tooltip("Never further than this (m).")]
        [Min(1f)] public float LeapMost = 16f;
        [Min(0f)] public float LeapReach = 2.5f;

        [Header("Lance: right across with the oar under her arm. For whoever stays in one place or holds a charged blow.")]
        public FerryMove Lance = new FerryMove { Tell = 1.267f, Lock = 1.02f, TurnSpeed = 260f, UnsetUntil = 0.95f, Ends = 1.55f, Damage = 24f, Knockback = 15f };
        [Min(1f)] public float LanceSpeed = 11.5f;
        [Min(1f)] public float LanceMost = 22f;

        [Tooltip("How far ahead of her the blade is, and half its width (m).")]
        public Vector2 LanceReach = new Vector2(2.9f, 0.9f);

        [Tooltip("Somebody who stays within so few metres (m) ...")]
        [Min(0f)] public float CampRadius = 2f;

        [Tooltip("... for so long gets it (s).")]
        [Min(0f)] public float CampTime = 4.5f;

        [Tooltip("So does somebody who holds a charged blow for so long (s).")]
        [Min(0f)] public float ChargeTime = 0.7f;

        [Tooltip("At least this long between two of them (s).")]
        [Min(0f)] public float LanceEvery = 6f;

        [Header("Shove: a loose load across the deck, from the second stage on. Jump it.")]
        public FerryMove Shove = new FerryMove { Tell = 0.7f, Lock = 0.55f, TurnSpeed = 260f, UnsetUntil = 1f, Ends = 1.4f, Step = 0.8f, Damage = 16f, Knockback = 13f };
        [Min(1f)] public float ShoveSpeed = 10.5f;

        [Tooltip("How far ahead of her the oar itself goes, and half the width of its blade (m).")]
        public Vector2 ShoveReach = new Vector2(3.4f, 0.55f);

        [Tooltip("One that comes at her while she stands firm she stops and sends back, at most this often (s). The next one knocks her down.")]
        [Min(0f)] public float CatchEvery = 7f;

        [Tooltip("She goes to a load no further away than this (m).")]
        [Min(0f)] public float ShoveLooks = 10f;

        [Header("Between two stages. She can be struck, and fully.")]
        [Tooltip("She strikes the deck here (s), and every lashing bursts.")]
        [Min(0f)] public float BurstAt = 0.93f;
        [Min(0f)] public float BurstTime = 2.28f;

        [Tooltip("She has the ballast on her shoulders here (s).")]
        [Min(0f)] public float YokeAt = 0.77f;
        [Min(0f)] public float YokeTime = 2.75f;

        [Header("Rock: astride at the mast, in the last stage. Jump the loads; both to the side that goes down last.")]
        [Tooltip("The first swing, each further one, and getting out of it (s).")]
        [Min(0f)] public float RockIn = 0.9f;
        [Min(0f)] public float RockSwing = 1.067f;
        [Min(0f)] public float RockOut = 0.833f;

        [Tooltip("Before the end of a swing her foot comes down (s).")]
        [Min(0f)] public float RockStomp = 0.133f;
        [Min(1)] public int RockSwings = 3;

        [Tooltip("How far she throws it (degrees), and how fast loose loads start off (m/s).")]
        [Min(0f)] public float RockPush = 3.6f;
        [Min(0f)] public float RockThrow = 4.6f;

        [Tooltip("So hard each stomp drives that side down (degrees per second).")]
        [Min(0f)] public float RockKick = 8f;

        [Tooltip("Where the lead on that side comes down: so far beside her and ahead of her (m) ...")]
        public Vector2 RockLead = new Vector2(1.55f, -0.3f);

        [Tooltip("... and it catches whoever is so near to it (m), a player's own half width counted in ...")]
        [Min(0f)] public float RockReach = 1.2f;

        [Tooltip("... and lower than this (m): it hangs at the height of a chest.")]
        [Min(0f)] public float RockHigh = 1.8f;
        [Min(0f)] public float RockDamage = 14f;
        [Min(0f)] public float RockKnockback = 9f;

        [Tooltip("At least this long between two of them (s).")]
        [Min(0f)] public float RockEvery = 15f;

        [Header("Loads")]
        [Min(0f)] public float LoadRadius = 0.72f;
        [Min(0f)] public float LoadHeight = 1.15f;

        [Tooltip("How soon a loose one gathers speed (m/s² for each degree), and what holds it (the same as so many degrees).")]
        [Min(0f)] public float LoadPull = 1.4f;
        [Min(0f)] public float LoadHold = 1.6f;
        [Min(0f)] public float LoadFastest = 5.5f;

        [Tooltip("A blow sends a loose one off so fast (m/s): a light one, a heavy one.")]
        public Vector2 LoadStruck = new Vector2(1.6f, 3f);

        [Tooltip("Faster than this it hurts players (m/s).")]
        [Min(0f)] public float LoadHurts = 2.4f;
        [Min(0f)] public float LoadDamage = 10f;
        [Min(0f)] public float LoadKnockback = 9f;

        [Tooltip("Faster than this it takes her feet away, and breaks (m/s).")]
        [Min(0f)] public float LoadFells = 2.5f;

        [Header("Other")]
        [Tooltip("Takes the oar in, turns round and sets it down (s).")]
        [Min(0f)] public float EntranceTime = 6.36f;

        [Tooltip("Her two steps come down here (s) and drive the deck down so hard (degrees per second).")]
        public Vector2 EntranceSteps = new Vector2(3.8f, 4.67f);
        [Min(0f)] public float EntranceKick = 9f;

        [Tooltip("How long before the blow the glint shows (s).")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Tooltip("After this much damage while she stands firm she stamps ...")]
        [Min(1f)] public float Patience = 65f;

        [Tooltip("... of which so much wears off each second.")]
        [Min(0f)] public float PatienceBack = 9f;

        [Tooltip("Whoever she slides into.")]
        [Min(0f)] public float BodyDamage = 10f;
        [Min(0f)] public float BodyKnockback = 10f;
        [Min(0f)] public float BodyRadius = 0.95f;
        [Min(0f)] public float BodyHeight = 3f;

        [Tooltip("She keeps this far from the rail (m).")]
        [Min(0f)] public float EdgeSelf = 1.6f;

        [Header("What only the ferry sounds like (Art/Audio/Claude/make_ferry.py)")]
        public AudioClip Creak;
        public AudioClip Thump;
        public AudioClip Skid;
        public AudioClip Splinter;
        public AudioClip Splash;

        [Header("The crossing")]
        [Tooltip("The ferry goes no faster than this (m/s).")]
        [Min(0f)] public float CrossingSpeed = 2.6f;

        static float At(float[] values, int stage) => values.Length == 0 ? 0f : values[Mathf.Clamp(stage, 0, values.Length - 1)];
        public float Pause(int stage) => At(Pauses, stage);
        public float ChaseTime(int stage) => At(ChaseTimes, stage);
        public float Winded(int stage) => WindedTime * At(WindedShares, stage);
        public int Stamps(int stage) => PairStamps.Length == 0 ? 0 : PairStamps[Mathf.Clamp(stage, 0, PairStamps.Length - 1)];
        public float Weight(int stage) => At(OwnWeight, stage);
    }
}
