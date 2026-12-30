using UnityEngine;

namespace Echo.Valley
{
    /// <summary>The Lost Valley: what each home needs before its people can rest, and what the valley gives back for it.</summary>
    [CreateAssetMenu(menuName = "Echo/Valley Config", fileName = "LostValley")]
    public sealed class ValleyConfig : ScriptableObject
    {
        [Header("Every home at rest")]
        [Tooltip("The people finish what they were doing for so long before they let go (s), and what is left of them needs so long to reach the bridge (s).")]
        [Min(0f)] public float FinishTime = 3.6f;
        [Min(0.1f)] public float StreamTime = 1.8f;

        [Tooltip("An arch takes so long to rise (s), and the next one starts so much later (s).")]
        [Min(0.05f)] public float ArchTime = 1.1f;
        [Min(0f)] public float ArchGap = 0.45f;

        [Tooltip("The violet haze draws back from the home this far (m) in so long (s).")]
        [Min(0f)] public float ClearReach = 44f;
        [Min(0.1f)] public float ClearTime = 6f;

        [Tooltip("The kite rises this much with every home (m), and the camera leans toward the bridge for so long (s) with so much weight (a player is 1).")]
        [Min(0f)] public float KiteRise = 3.4f;
        [Min(0f)] public float LeanTime = 4.4f;
        [Min(0f)] public float LeanWeight = 1.3f;

        [Header("The deep")]
        [Tooltip("Ground counts as firm with this much of it on all sides (m).")]
        [Min(0f)] public float FirmReach = 0.5f;

        [Header("Whatever is carried")]
        [Tooltip("Whoever stands still beside it for so long takes it up (s).")]
        [Min(0f)] public float TakeTime = 0.6f;

        [Tooltip("Left lying for so long (s) with nobody this near it (m), it goes back to where it was found; at once out of the water or off the land.")]
        [Min(0f)] public float ReturnAfter = 6f;
        [Min(0f)] public float ReturnNear = 5f;

        [Header("The mill")]
        [Tooltip("How fast the wheel turns when nobody holds it, with the brake on, and once the mill is at rest (degrees per second).")]
        [Min(1f)] public float FreeSpin = 58f;
        [Min(1f)] public float HeldSpin = 19f;
        [Min(1f)] public float RestSpin = 12f;

        [Tooltip("The brake takes hold this quickly, and the water takes over again this quickly (degrees per second, each second).")]
        [Min(1f)] public float BrakeGrip = 46f;
        [Min(1f)] public float WaterPush = 15f;

        [Tooltip("Faster than this it throws whoever rides on it (degrees per second).")]
        [Min(1f)] public float ThrowSpin = 36f;

        [Tooltip("Somebody this near the brake holds it (m).")]
        [Min(0.1f)] public float BrakeReach = 1.6f;

        [Tooltip("With three or four players one of the wheel's seats lies on the crank: somebody lifts it from a place this wide (m), so far beside it (m), while another takes the crank. It turns up this far (degrees), this quickly (s).")]
        [Min(0.1f)] public float LiftReach = 1.1f;
        [Min(0f)] public float LiftBeside = 2.1f;
        [Range(0f, 90f)] public float LiftTurn = 46f;
        [Min(0.05f)] public float LiftTime = 0.5f;

        [Tooltip("The crank is taken up from this near and put in its place from this near (m). Whoever carries it keeps this share of their speed.")]
        [Min(0.1f)] public float TakeReach = 1.3f;
        [Min(0.1f)] public float SetReach = 2.3f;
        [Range(0.1f, 1f)] public float CrankSpeed = 0.82f;

        [Header("The washing line's pole")]
        [Tooltip("Hands this far from its middle (m), and it slips when the two are this much further apart than that (m).")]
        [Min(0.5f)] public float Grip = 2.1f;
        [Min(0.1f)] public float Slack = 1.7f;

        [Tooltip("What is left of their speed: two at it, somebody who plays alone, and one of two who drags it by themself.")]
        [Range(0.1f, 1f)] public float TogetherSpeed = 0.78f;
        [Range(0.1f, 1f)] public float AloneSpeed = 0.56f;
        [Range(0.1f, 1f)] public float DragSpeed = 0.34f;

        [Tooltip("It goes up once its middle is this near its place (m), in so long (s).")]
        [Min(0.1f)] public float RaiseReach = 3.6f;
        [Min(0.1f)] public float RaiseTime = 1.3f;

        [Tooltip("An end that is taken up comes to their hands this fast (m/s), and the pole creaks once every so many metres (m).")]
        [Min(0.1f)] public float LiftSpeed = 2.6f;
        [Min(0.1f)] public float CreakEvery = 1.7f;

        [Tooltip("With three or four players all but the two at the pole hold the line up while it is put under it: each at a place this wide (m), the first so far along the line from its middle and the next so much further (m). The line comes up by this share.")]
        [Min(0.1f)] public float LineReach = 1.2f;
        [Min(0f)] public float LineFrom = 3.6f;
        [Min(0f)] public float LineApart = 2.8f;
        [Range(0f, 1f)] public float LineLift = 0.45f;

        [Header("The guest who never came")]
        [Tooltip("Somebody has to stand this near the place (m) for so long, with two players and alone (s). An attack or a roll holds it up.")]
        [Min(0.1f)] public float GuestReach = 1.25f;
        [Min(0.1f)] public float GuestTime = 14f;
        [Min(0.1f)] public float GuestTimeAlone = 9f;

        [Tooltip("With three or four players there is a guest for each of them, and each of them stands for one, for so long (s).")]
        [Min(0.1f)] public float GuestTimeEach = 7f;

        [Tooltip("Left alone it waits so long (s), then goes back at this share of the pace.")]
        [Min(0f)] public float GuestGrace = 1.6f;
        [Range(0f, 1f)] public float GuestLoss = 0.4f;

        [Tooltip("The second group comes at this share of it.")]
        [Range(0f, 1f)] public float SecondGroupAt = 0.45f;

        [Tooltip("How long after that the loaf is taken out of the baker's hands (s).")]
        [Min(0f)] public float GiveTime = 0.8f;

        [Header("The person with the kite")]
        [Tooltip("They notice whoever comes this near (m).")]
        [Min(0.1f)] public float MeetReach = 10f;

        [Tooltip("How long the kite flies to the bell (s), and how far above the straight way (m).")]
        [Min(0.1f)] public float KiteFlight = 5f;
        [Min(0f)] public float KiteArc = 5f;

        [Tooltip("How long they take to turn to light (s).")]
        [Min(0.1f)] public float FarewellTime = 2.4f;

        [Header("The Hounds, running along the ridges")]
        [Tooltip("How fast (m/s), and how long the second one is behind the first (s).")]
        [Min(0.1f)] public float HoundsSpeed = 11f;
        [Min(0f)] public float HoundsGap = 0.55f;
    }
}
