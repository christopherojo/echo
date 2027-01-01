using UnityEngine;

namespace Echo.Echoes
{
    /// <summary>Tuning for the planted echo (D34, test version).</summary>
    [CreateAssetMenu(menuName = "Echo/Echo Config", fileName = "EchoConfig")]
    public sealed class EchoConfig : ScriptableObject
    {
        [Header("Charges")]
        [Tooltip("Most charges a player can hold.")]
        [Min(1)] public int MaxCharges = 3;

        [Tooltip("So many echoes of one player can be out at the same time (N425). One more, and the oldest makes room.")]
        [Range(1, 6)] public int AtOnce = 3;

        [Tooltip("Charges a player starts with. None: the fountain before the echo gate gives the first one.")]
        [Min(0)] public int StartCharges = 0;

        [Tooltip("Parts that make one charge.")]
        [Min(1)] public int PartsPerCharge = 3;

        [Tooltip("Parts earned by a parry. Plain light hits, and hits by the echo itself, earn nothing.")]
        [Min(0)] public int ParryParts = 3;

        [Tooltip("Parts earned by landing the light combo's finisher (once per swing).")]
        [Min(0)] public int FinisherParts = 1;

        [Tooltip("Parts earned by a heavy that stops an enemy's attack or breaks the Bulwark (once per swing).")]
        [Min(0)] public int StopAttackParts = 1;

        [Header("Recording")]
        [Tooltip("How long your moves are recorded, from the press of the button on (s).")]
        [Min(0.2f)] public float RecordTime = 2f;

        [Tooltip("An attack still going when time runs out may finish, for at most this much longer (s).")]
        [Min(0f)] public float FinishAttackTime = 0.8f;

        [Tooltip("In a fight nobody waits for the rest of the time: once a blow has struck a foe and you have only walked or stood for this long, the recording is over (s).")]
        [Min(0.1f)] public float QuietTime = 0.35f;

        [Tooltip("Once a blow has struck a foe, the whole recording lasts no longer than this (s), and as much longer as upgrades add. Away from foes it has its full time, for bells, discs and bait (N417).")]
        [Min(0.2f)] public float FightTime = 1.4f;

        [Header("Replay")]
        [Tooltip("Pause between the end of the recording and the echo starting to move (s).")]
        [Min(0f)] public float ReplayDelay = 0.05f;

        [Tooltip("With a foe where its first blow falls, it rushes through everything before that blow in this time (s), however long you took. Away from foes it keeps your own time, for bells, discs and bait.")]
        [Min(0.05f)] public float RushTime = 0.25f;

        [Tooltip("The last of it before the first blow is not hurried: the swing itself (s).")]
        [Min(0f)] public float RushKeeps = 0.35f;

        [Tooltip("A foe this near the place of its first blow makes it rush (m).")]
        [Min(0f)] public float RushReach = 3.5f;

        [Tooltip("Echo damage compared with yours, on ordinary enemies. They add their own share when a blade and an echo strike them together.")]
        [Range(0f, 4f)] public float DamageScale = 1.5f;

        [Tooltip("Echo damage compared with yours, on bosses (N427).")]
        [Range(0f, 4f)] public float BossScale = 2f;

        [Tooltip("And so many times that when a living player has just struck the same boss.")]
        [Range(1f, 4f)] public float TogetherScale = 1.5f;

        [Header("Going after a foe (N427)")]
        [Tooltip("An echo with blows in it goes to a foe this near to where they were struck (m), and strikes it there. Not if one of them met a bell, a disc or anything else that isn't fought: then somebody counts on its place.")]
        [Min(0f)] public float SeekDistance = 9f;

        [Tooltip("How fast it goes there (m/s).")]
        [Min(1f)] public float SeekSpeed = 30f;

        [Tooltip("How fast it repeats everything when it is after a foe, against what its player did.")]
        [Range(1f, 2f)] public float SeekPace = 1.25f;

        [Header("Aim help")]
        [Tooltip("On: the echo slides toward a nearby enemy as it swings, since your own hits may have pushed the enemy away. Off: it repeats your exact path.")]
        public bool AimHelp = true;

        [Tooltip("Farthest the echo may slide from your recorded path (m).")]
        [Min(0f)] public float AimHelpDistance = 1.5f;

        [Tooltip("How long before a swing connects the echo starts sliding (s).")]
        [Min(0f)] public float AimHelpLead = 0.25f;

        [Tooltip("How fast it slides (m/s).")]
        [Min(0.1f)] public float AimHelpSpeed = 8f;

        [Header("Help at once: the button in the middle of a move (N419)")]
        [Tooltip("What each costs, in parts of a charge (Parts Per Charge make a whole one).")]
        [Min(0)] public int PushParts = 1;
        [Min(0)] public int DodgeParts = 1;
        [Min(0)] public int StrikeParts = 2;
        [Min(0)] public int GuardParts = 2;

        [Tooltip("In the air: how fast it sends its player on, where the stick points (m/s), and for how long nothing slows them (s).")]
        [Min(0f)] public float PushSpeed = 13f;
        [Min(0f)] public float PushTime = 0.18f;

        [Tooltip("In the air: how fast it sends its player up (m/s).")]
        [Min(0f)] public float PushUp = 7f;

        [Tooltip("Out of a roll: for so long it takes whatever would strike its player (s).")]
        [Min(0f)] public float DodgeSafeTime = 0.35f;

        [Tooltip("Parts that come back when it really took a blow in that time.")]
        [Min(0)] public int DodgeBack = 1;

        [Tooltip("A heavy whose blade it strikes goes this much further (m).")]
        [Min(0f)] public float StrikeLunge = 2.6f;

        [Tooltip("For so long it holds its blade up for its player (s).")]
        [Min(0f)] public float GuardTime = 1.5f;

        [Tooltip("How long it can be seen when it only lends a hand (s).")]
        [Min(0.05f)] public float HelpShows = 0.45f;

        [Header("Look")]
        [Tooltip("How solid the echo is while it replays (0 to 1).")]
        [Range(0f, 1f)] public float ReplayAlpha = 0.5f;

        [Tooltip("How solid the marker at your starting point is as recording begins; it grows clearer until the echo starts.")]
        [Range(0f, 1f)] public float MarkerAlpha = 0.12f;

        [Tooltip("How long the echo takes to fade away (s).")]
        [Min(0.01f)] public float FadeTime = 0.4f;
    }
}
