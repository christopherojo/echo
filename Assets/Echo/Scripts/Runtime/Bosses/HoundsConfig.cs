using System;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The two Hounds' numbers. Lengths in metres, times in seconds, angles in degrees.</summary>
    [CreateAssetMenu(menuName = "Echo/Hounds Config", fileName = "ValleyHounds")]
    public sealed class HoundsConfig : ScriptableObject
    {
        /// <summary>One light after another once they have howled: in it only this dog is solid.</summary>
        [Serializable]
        public struct Turn
        {
            [Tooltip("Night: Dusk is solid and Dawn a memory. Otherwise the other way round.")]
            public bool Night;
            [Min(0f)] public float Time;
        }

        [Header("How large they are")]
        [Tooltip("As drawn a dog is 1.5 m high at the withers. The two and the pairs seen far off grow by it, and so do its own leaps and its reach; the reaches below are set for this size.")]
        [Min(0.5f)] public float Size = 1.5f;

        [Header("Health, of each of the two")]
        [Min(1f)] public float MaxHealth = 330f;

        [Tooltip("Added for a second player.")]
        [Min(0f)] public float PartnerHealth = 220f;

        [Header("Against one player")]
        [Tooltip("Their blows do this share of their damage.")]
        [Range(0f, 1f)] public float AloneDamage = 1f;

        [Header("Where a blade bites: only while one is open, best between the open ribs")]
        [Tooltip("A blow is on the ribs if it comes from at most this far off straight aside.")]
        [Range(0f, 90f)] public float RibsAngle = 58f;

        [Tooltip("The share of a blow's damage on the ribs of an open dog, and anywhere else on it.")]
        [Min(0f)] public float OpenShare = 1.25f;
        [Min(0f)] public float ElsewhereShare = 0.5f;

        [Tooltip("And of a plunging smash, which meets the blades on its back.")]
        [Min(0f)] public float AboveShare = 0.15f;

        [Tooltip("An open dog that has taken this much from one player, or from two, springs away.")]
        [Min(1f)] public float OpenLimit = 65f;
        [Min(1f)] public float OpenLimitTogether = 105f;

        [Tooltip("Against three and four an opening, and the breaking off of a rescue, bear so many times what they bear against two.")]
        [Min(1f)] public float ManySwords = 1.5f;

        [Header("One goes down, the other gets it up again")]
        [Tooltip("So long until a fallen one stands again, with the other beside it, against two and against one.")]
        [Min(0.5f)] public float WakeTime = 4.8f;
        [Min(0.5f)] public float WakeTimeAlone = 7.5f;

        [Tooltip("How fast it wakes while the other is kept away from it, as a share. The last bit it never does alone.")]
        [Range(0f, 1f)] public float UnwatchedPace = 0.2f;

        [Tooltip("Ten damage on a fallen one's ribs set its waking back by this much, all blows together by at most the second.")]
        [Min(0f)] public float SetBack = 0.3f;
        [Min(0f)] public float SetBackMost = 2f;

        [Tooltip("The strength it wakes with, as a share of the whole. Each time it wakes it has less, down to the second.")]
        [Range(0.05f, 1f)] public float WakeStrength = 0.42f;
        [Range(0.05f, 1f)] public float WakeLeast = 0.24f;
        [Range(0f, 1f)] public float WakeLess = 0.06f;

        [Tooltip("While it nudges the fallen one it can be hurt: this much damage in one go, from one player or from two, breaks it off, and the waking is set back by so long.")]
        [Min(1f)] public float BreakDamage = 50f;
        [Min(1f)] public float BreakDamageTogether = 85f;
        [Min(0f)] public float BreakBack = 1f;

        [Tooltip("The first time one is down the other keeps at least this share of its strength until it has got it up again: everybody sees that once. Later both can be down.")]
        [Range(0f, 1f)] public float RescueShare = 0.14f;

        [Tooltip("The one that watches turns on whoever is this near.")]
        [Min(0f)] public float GuardReach = 6f;

        [Tooltip("It nudges for this long before it looks up, and shows its teeth for this long before it springs.")]
        [Min(0f)] public float NudgeTime = 2f;
        [Min(0f)] public float GuardTime = 0.6f;

        [Tooltip("The same against two.")]
        [Min(0f)] public float NudgeTimeTogether = 0.9f;
        [Min(0f)] public float GuardTimeTogether = 0.4f;

        [Header("On their feet")]
        [Tooltip("As drawn: 11.")]
        [Min(1f)] public float RunSpeed = 12f;
        [Min(0f)] public float WalkSpeed = 2.6f;
        [Min(1f)] public float SpeedUp = 26f;
        [Min(1f)] public float RunTurn = 330f;
        [Min(1f)] public float WalkTurn = 250f;

        [Tooltip("Between two attacks they go round the party, one on each side, this far away.")]
        [Min(1f)] public float ProwlFar = 6.8f;
        [Min(0f)] public float ProwlTime = 0.7f;
        [Min(0f)] public float ProwlTimeLate = 0.35f;

        [Tooltip("Against two they wait this share of that.")]
        [Range(0f, 1f)] public float ProwlTogether = 0.5f;

        [Tooltip("Whoever comes this near to one that goes round gets it at them.")]
        [Min(0f)] public float NipReach = 3.9f;

        [Tooltip("How often one springs at once at somebody who begins to drink while they go round (share), if its leap gets that far.")]
        [Range(0f, 1f)] public float DrinkAnswer = 0.5f;

        [Tooltip("After several figures in a row (how many: BossChains) they go round them for so much longer, for each figure beyond the first (s).")]
        [Min(0f)] public float RowRest = 0.4f;

        [Header("Where their prey is going")]
        [Tooltip("They strike where somebody will be by the time the blow is there: this share of the way, at most so far ahead (m). At 0 one only has to walk on.")]
        [Range(0f, 1f)] public float Lead = 0.95f;
        [Min(0f)] public float LeadMost = 4.2f;

        [Tooltip("Running, one still bends after its prey this fast (degrees a second), until so long before its teeth close (s): from then on whoever turns back, rolls or jumps is out of it.")]
        [Min(0f)] public float Steer = 150f;
        [Min(0f)] public float SteerLock = 0.3f;

        [Tooltip("Every so many charges it comes on one side and steps over to the other so long before its teeth close (s).")]
        [Min(1)] public int JinkEvery = 3;
        [Min(0f)] public float JinkAt = 0.42f;

        [Tooltip("In the air it still bends so much after its prey (m/s).")]
        [Min(0f)] public float AirSteer = 1.8f;

        [Tooltip("Every so many springs it stays down for so long and waits for the first wrong step (s).")]
        [Min(1)] public int HoldEvery = 3;
        [Min(0f)] public float HoldTime = 0.3f;

        [Tooltip("Before the first snap of a chain, and before it takes hold, it draws back for so long: time enough to see what comes (s).")]
        [Min(0f)] public float SnapHold = 0.2f;
        [Min(0f)] public float GrabHold = 0.14f;

        [Tooltip("Its last strides before a bite may be this fast, to be there in time (m/s).")]
        [Min(1f)] public float BiteSpeed = 15f;

        [Tooltip("It missed, but its prey is still this near before it (m), within this angle to either side: it goes on at once, one time. Whoever got past its shoulder has it open.")]
        [Min(0f)] public float AgainFar = 5.4f;
        [Range(0f, 180f)] public float AgainAngle = 62f;

        [Tooltip("Half as wide as a dog, and how far its body reaches before and behind its middle.")]
        [Min(0f)] public float BodyRadius = 0.6f;
        [Min(0f)] public float BodyFront = 1.25f;
        [Min(0f)] public float BodyBack = 1.1f;

        [Tooltip("Feet higher than this are over it.")]
        [Min(0f)] public float BodyHeight = 1.15f;

        [Header("Hunting: one stands before its prey and holds its eyes, the other comes from the side")]
        [Tooltip("So many attacks in one hunt, against one player and against two. Against two each has its own prey, and they swap half way.")]
        [Min(1)] public int HuntBlowsAlone = 3;
        [Min(1)] public int HuntBlows = 4;

        [Tooltip("The next one begins so long after the last one's danger is over against one player; so long after the last one began against two.")]
        [Min(0f)] public float HuntGapAlone = 0.45f;
        [Min(0f)] public float HuntGap = 0.3f;

        [Tooltip("The one that holds their eyes stands this far off.")]
        [Min(0f)] public float LureFar = 4.4f;

        [Tooltip("The other looks for its place for at most this long, then stands and stares for so long: that is the warning.")]
        [Min(0f)] public float StalkTime = 0.75f;
        [Min(0f)] public float HuntStare = 0.36f;

        [Tooltip("Against two it looks for its place for at most this long.")]
        [Min(0f)] public float StalkTimeTogether = 0.45f;

        [Tooltip("From how far it leaps, and how far the leap takes it.")]
        [Min(0f)] public float LeapFrom = 6f;
        [Min(0f)] public float LeapFar = 5.6f;

        [Tooltip("A chain of quick snaps: from how far, how many, how long each takes, and how far it steps after its prey with each at most.")]
        [Min(0f)] public float SnapFrom = 4f;
        [Min(1)] public int SnapCount = 3;
        [Min(0.1f)] public float SnapTime = 0.48f;
        [Min(0f)] public float SnapStep = 3f;
        [Min(0f)] public float SnapReach = 2.6f;
        [Range(0f, 180f)] public float SnapAngle = 34f;
        [Min(0f)] public float SnapDamage = 12f;
        [Min(0f)] public float SnapKnockback = 4f;
        [Min(0f)] public float SnapOpen = 1.15f;

        [Tooltip("It gives way, snarling, from this near and this fast for so long, and then it charges.")]
        [Min(0f)] public float BackFrom = 4.8f;
        [Min(0f)] public float BackSpeed = 4.6f;
        [Min(0f)] public float BackTime = 0.8f;

        [Header("Chains: a second blow of another kind follows the first. Against two from the start, against one after the first howl")]
        [Tooltip("After a leap it snaps upwards at whoever jumped, so long after it has landed, against two and against one, and up to this height (m).")]
        [Min(0f)] public float ChainRest = 0.2f;
        [Min(0f)] public float ChainRestAlone = 0.4f;
        [Min(0f)] public float HighSnap = 2.6f;

        [Tooltip("After quick snaps, and as the second blow of a drive, it leaps this high (m) and lands like one that comes off the other's back: that can't be parried.")]
        [Min(0f)] public float HighLeap = 1.9f;

        [Tooltip("After a charge it wheels round, stares for so long and comes again.")]
        [Min(0f)] public float ComeBackStare = 0.2f;

        [Header("One drives and the other cuts off; one pretends and the other comes")]
        [Tooltip("The first one runs from this far, after it has stared for so long (against one: the stare of the crossing).")]
        [Min(1f)] public float DriveFrom = 8f;
        [Min(0f)] public float DriveStare = 0.5f;

        [Tooltip("The second blow falls so long after the first, against two and against one.")]
        [Min(0.1f)] public float DriveGap = 0.5f;
        [Min(0.1f)] public float DriveGapAlone = 0.85f;

        [Tooltip("The one that pretends runs for so long before it stops.")]
        [Min(0.05f)] public float FeintRun = 0.24f;

        [Header("Herding: both run round in a ring that closes")]
        [Min(0f)] public float HerdFar = 8.2f;
        [Min(0f)] public float HerdNear = 3.3f;
        [Min(0.1f)] public float HerdTime = 3.4f;

        [Tooltip("The ring's middle follows its prey this fast.")]
        [Min(0f)] public float HerdFollow = 2.8f;

        [Tooltip("Each keeps this far off the ring, one inside and one outside, so that they pass.")]
        [Min(0f)] public float HerdLane = 1.1f;

        [Tooltip("Against two one of them cuts through the ring so many times before it closes.")]
        [Min(0)] public int HerdCuts = 2;
        [Min(0f)] public float HerdDamage = 18f;
        [Min(0f)] public float HerdKnockback = 9f;

        [Tooltip("Nobody is in it any more: they skid and are open.")]
        [Min(0f)] public float HerdOpen = 1.45f;

        [Header("Crossing: they stare, then cut through from both sides")]
        [Min(0f)] public float CrossFar = 8f;
        [Min(0f)] public float CrossLeast = 5.4f;
        [Min(0f)] public float StareTime = 0.75f;
        [Min(0f)] public float StareTimeAgain = 0.5f;

        [Tooltip("So long before they start their line is fixed.")]
        [Min(0f)] public float AimLock = 0.25f;

        [Tooltip("Each keeps this far to one side of the line, so that whoever is on it is between them.")]
        [Min(0f)] public float CrossLane = 0.8f;

        [Tooltip("Their teeth reach this far to the side they snap to, and this far to the other.")]
        [Min(0f)] public float BiteReach = 2f;
        [Min(0f)] public float BiteOther = 0.5f;
        [Min(0f)] public float BiteDamage = 24f;
        [Min(0f)] public float BiteKnockback = 10f;

        [Tooltip("After a bite into the air it skids, and is open for this long.")]
        [Min(0f)] public float SkidOpen = 1.25f;

        [Header("Over the back: one lies flat, the other leaps off it")]
        [Tooltip("It lies this far before its prey, and the other starts this far behind it.")]
        [Min(0f)] public float VaultFar = 6.6f;
        [Min(0f)] public float VaultRunUp = 8f;

        [Tooltip("The other starts so long after it lies flat.")]
        [Min(0f)] public float FlatTime = 0.35f;

        [Tooltip("It comes down between this far and this far from the back.")]
        [Min(0f)] public float VaultNear = 5f;
        [Min(0f)] public float VaultMost = 9f;
        [Min(0f)] public float LandRadius = 2.2f;
        [Min(0f)] public float LandDamage = 28f;
        [Min(0f)] public float LandKnockback = 11f;
        [Min(0f)] public float LandOpen = 1.1f;

        [Tooltip("The one that lay flat stays down this long after the leap.")]
        [Min(0f)] public float FlatOpen = 1.2f;

        [Header("Tug: one creeps up, takes hold and drags")]
        [Min(0f)] public float CreepFrom = 6f;
        [Min(0f)] public float CreepSpeed = 2.2f;

        [Tooltip("After this long it runs the rest of the way, low.")]
        [Min(0f)] public float CreepTime = 1.1f;
        [Min(0f)] public float GrabFrom = 3.5f;
        [Min(0f)] public float GrabStep = 1.4f;
        [Min(0f)] public float GrabReach = 2.7f;
        [Range(0f, 180f)] public float GrabAngle = 38f;
        [Min(0f)] public float GrabDamage = 6f;
        [Min(0f)] public float GrabOpen = 1.05f;
        [Min(0f)] public float TugSpeed = 2.8f;
        [Min(0f)] public float TugTime = 2.6f;
        [Min(0.05f)] public float TugEvery = 0.8f;
        [Min(0f)] public float TugDamage = 4f;

        [Tooltip("At the end it flings them away.")]
        [Min(0f)] public float FlingDamage = 14f;
        [Min(0f)] public float FlingKnockback = 13f;

        [Tooltip("So many presses of Attack shake it off.")]
        [Min(1)] public int Shakes = 5;
        [Min(0f)] public float ShakenOpen = 1f;

        [Tooltip("The other comes for them so long after it has taken hold.")]
        [Min(0f)] public float TugHelp = 1.3f;

        [Header("One that springs: at whoever is too near, and out of the ring")]
        [Min(0f)] public float PounceFar = 3.8f;
        [Min(0f)] public float PounceRadius = 1.5f;
        [Min(0f)] public float PounceDamage = 22f;
        [Min(0f)] public float PounceKnockback = 9f;
        [Min(0f)] public float PounceOpen = 0.95f;

        [Header("The other one: it comes from behind at whoever strikes an open one")]
        [Tooltip("So long after the opening began.")]
        [Min(0f)] public float ReliefTime = 0.5f;

        [Tooltip("The same against two, where one of them can watch out for the other.")]
        [Min(0f)] public float ReliefTimeTogether = 0.25f;
        [Min(0f)] public float ReliefStare = 0.35f;
        [Min(0f)] public float ReliefFrom = 5.6f;

        [Header("A planted echo: one of them goes for it, and its teeth stay in it")]
        [Tooltip("The nearer one goes for it, from this far at most (m).")]
        [Min(0f)] public float BaitReach = 10f;

        [Tooltip("So long it is held, and open; and so long the other one only stands there before it comes for whoever strikes the held one (s).")]
        [Min(0f)] public float BaitHold = 2.1f;
        [Min(0f)] public float BaitAlarm = 0.9f;

        [Tooltip("Afterwards neither falls for one for so long, and for so much longer after each time (s).")]
        [Min(0f)] public float BaitRest = 20f;
        [Min(0f)] public float BaitRestMore = 8f;

        [Header("Parried")]
        [Tooltip("So long it is open, against one and against two.")]
        [Min(0f)] public float ReelOpen = 2.1f;
        [Min(0f)] public float ReelOpenTogether = 1.7f;

        [Tooltip("Against two an attack that only missed leaves it open for this share of its time.")]
        [Range(0.1f, 1f)] public float OpenTogether = 0.8f;

        [Tooltip("Broken off by blows while it dragged somebody or nudged the fallen one.")]
        [Min(0f)] public float StopOpen = 1.5f;

        [Tooltip("The sign at its teeth: 0 for none.")]
        [Min(0f)] public float ParryCueTime = 0.45f;

        [Header("The howl: the light turns, and one of them is only a memory")]
        [Tooltip("At each of these shares of their strength together.")]
        public float[] Howls = { 0.68f, 0.36f };

        [Tooltip("What follows the first howl, and the second. After the last turn both are solid again, and at once when one goes down.")]
        public Turn[] FirstTurns = { new Turn { Night = true, Time = 8f }, new Turn { Night = false, Time = 8f } };
        public Turn[] SecondTurns = { new Turn { Night = false, Time = 6f }, new Turn { Night = true, Time = 6f }, new Turn { Night = false, Time = 6f } };

        [Tooltip("The light takes this long to turn.")]
        [Min(0.1f)] public float TurnTime = 1.5f;

        [Header("Arriving")]
        [Tooltip("The first one's leap, how much later the other's, and how long each is in the air.")]
        [Min(0f)] public float ArriveFirst = 0.5f;
        [Min(0f)] public float ArriveGap = 0.7f;
        [Min(0.1f)] public float ArriveAir = 0.9f;

        [Tooltip("They run once round the party this far away, and lie down this far before it.")]
        [Min(1f)] public float CircleFar = 7f;
        [Min(1f)] public float LieFar = 7.2f;

        [Tooltip("Whoever walks this far while they come cuts it short; this far, and they get up.")]
        [Min(0f)] public float SkipStep = 6f;
        [Min(0f)] public float RiseStep = 0.5f;

        [Tooltip("They get up by themselves after this long.")]
        [Min(0f)] public float LieMost = 9f;

        [Header("Both down: it is over")]
        [Tooltip("They lie for this long, then go to the tree.")]
        [Min(0f)] public float LieStill = 1.6f;
        [Min(0.1f)] public float HomeSpeed = 7f;
        [Min(0f)] public float HomeMost = 14f;

        public float Break(bool together) => together ? BreakDamageTogether : BreakDamage;
        public float Limit(bool together) => together ? OpenLimitTogether : OpenLimit;
        public float Strength(bool together) => MaxHealth + (together ? PartnerHealth : 0f);
    }
}
