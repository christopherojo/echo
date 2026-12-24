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

        [Header("Health, of each of the two")]
        [Min(1f)] public float MaxHealth = 360f;

        [Tooltip("Added for a second player.")]
        [Min(0f)] public float PartnerHealth = 300f;

        [Header("Against one player")]
        [Tooltip("Their blows do this share of their damage.")]
        [Range(0f, 1f)] public float AloneDamage = 0.75f;

        [Header("Where a blade bites: the open ribs, and nowhere else")]
        [Tooltip("A blow counts if it comes from at most this far off straight aside.")]
        [Range(0f, 90f)] public float RibsAngle = 52f;

        [Tooltip("The share of a blow's damage on the ribs of a dog that is on its guard, and of one that is open.")]
        [Min(0f)] public float RibsShare = 0.5f;
        [Min(0f)] public float OpenShare = 1.25f;

        [Tooltip("So much damage stops a dog that stands, creeps, lies flat or watches; after that it can't be stopped so for a while.")]
        [Min(1f)] public float StopDamage = 18f;
        [Min(0f)] public float SteadyTime = 7f;

        [Tooltip("An open dog that has taken this much springs away.")]
        [Min(1f)] public float OpenLimit = 50f;

        [Header("One goes down, the other gets it up again")]
        [Tooltip("So long until a fallen one stands again, with the other beside it, against two and against one.")]
        [Min(0.5f)] public float WakeTime = 7f;
        [Min(0.5f)] public float WakeTimeAlone = 13f;

        [Tooltip("How fast it wakes while the other is kept away from it, as a share.")]
        [Range(0f, 1f)] public float UnwatchedPace = 0.55f;

        [Tooltip("Ten damage on a fallen one's ribs set its waking back by this much, all blows together by at most the second.")]
        [Min(0f)] public float SetBack = 0.3f;
        [Min(0f)] public float SetBackMost = 3f;

        [Tooltip("The strength it wakes with, as a share of the whole. Each time it wakes it has less, down to the second.")]
        [Range(0.05f, 1f)] public float WakeStrength = 0.42f;
        [Range(0.05f, 1f)] public float WakeLeast = 0.24f;
        [Range(0f, 1f)] public float WakeLess = 0.06f;

        [Tooltip("The one that watches turns on whoever is this near.")]
        [Min(0f)] public float GuardReach = 5f;

        [Tooltip("It nudges for this long before it looks up, and shows its teeth for this long before it springs.")]
        [Min(0f)] public float NudgeTime = 1.3f;
        [Min(0f)] public float GuardTime = 0.75f;

        [Header("On their feet")]
        [Tooltip("As drawn: 11.")]
        [Min(1f)] public float RunSpeed = 11f;
        [Min(0f)] public float WalkSpeed = 2.6f;
        [Min(1f)] public float SpeedUp = 26f;
        [Min(1f)] public float RunTurn = 330f;
        [Min(1f)] public float WalkTurn = 250f;

        [Tooltip("Between two attacks they go round the party, one on each side, this far away.")]
        [Min(1f)] public float ProwlFar = 6.4f;
        [Min(0f)] public float ProwlTime = 1.5f;
        [Min(0f)] public float ProwlTimeLate = 0.8f;

        [Tooltip("Whoever comes this near to one that goes round gets it at them.")]
        [Min(0f)] public float NipReach = 3.1f;

        [Tooltip("Half as wide as a dog, and how far its body reaches before and behind its middle.")]
        [Min(0f)] public float BodyRadius = 0.42f;
        [Min(0f)] public float BodyFront = 0.85f;
        [Min(0f)] public float BodyBack = 0.75f;

        [Tooltip("Feet higher than this are over it.")]
        [Min(0f)] public float BodyHeight = 1f;

        [Header("Herding: both run round in a ring that closes")]
        [Min(0f)] public float HerdFar = 7.6f;
        [Min(0f)] public float HerdNear = 2.7f;
        [Min(0.1f)] public float HerdTime = 4.6f;

        [Tooltip("The ring's middle follows its prey this fast.")]
        [Min(0f)] public float HerdFollow = 2.4f;

        [Tooltip("Each keeps this far off the ring, one inside and one outside, so that they pass.")]
        [Min(0f)] public float HerdLane = 0.75f;
        [Min(0f)] public float HerdDamage = 18f;
        [Min(0f)] public float HerdKnockback = 9f;

        [Tooltip("Nobody is in it any more: they skid and are open.")]
        [Min(0f)] public float HerdOpen = 1.7f;

        [Header("Crossing: they stare, then cut through from both sides")]
        [Min(0f)] public float CrossFar = 8f;
        [Min(0f)] public float CrossLeast = 5.4f;
        [Min(0f)] public float StareTime = 1f;
        [Min(0f)] public float StareTimeAgain = 0.6f;

        [Tooltip("So long before they start their line is fixed.")]
        [Min(0f)] public float AimLock = 0.25f;

        [Tooltip("Each keeps this far to one side of the line, so that whoever is on it is between them.")]
        [Min(0f)] public float CrossLane = 0.78f;

        [Tooltip("Their teeth reach this far to the side they snap to, and this far to the other.")]
        [Min(0f)] public float BiteReach = 1.35f;
        [Min(0f)] public float BiteOther = 0.55f;
        [Min(0f)] public float BiteDamage = 22f;
        [Min(0f)] public float BiteKnockback = 10f;

        [Tooltip("After a bite into the air it skids, and is open for this long.")]
        [Min(0f)] public float SkidOpen = 1.75f;

        [Header("Over the back: one lies flat, the other leaps off it")]
        [Tooltip("It lies this far before its prey, and the other starts this far behind it.")]
        [Min(0f)] public float VaultFar = 6.2f;
        [Min(0f)] public float VaultRunUp = 7.4f;

        [Tooltip("The other starts so long after it lies flat.")]
        [Min(0f)] public float FlatTime = 0.45f;

        [Tooltip("It comes down where its prey will be so much later, between this far and this far from the back.")]
        [Min(0f)] public float VaultLead = 0.4f;
        [Min(0f)] public float VaultNear = 4.6f;
        [Min(0f)] public float VaultMost = 8.6f;
        [Min(0f)] public float LandRadius = 1.7f;
        [Min(0f)] public float LandDamage = 28f;
        [Min(0f)] public float LandKnockback = 11f;
        [Min(0f)] public float LandOpen = 1.4f;

        [Tooltip("The one that lay flat stays down this long after the leap.")]
        [Min(0f)] public float FlatOpen = 1.35f;

        [Header("Tug: one creeps up, takes hold and drags")]
        [Min(0f)] public float CreepFrom = 5.6f;
        [Min(0f)] public float CreepSpeed = 1.8f;

        [Tooltip("After this long it runs the rest of the way, low.")]
        [Min(0f)] public float CreepTime = 1.5f;
        [Min(0f)] public float GrabFrom = 2.7f;
        [Min(0f)] public float GrabStep = 1.2f;
        [Min(0f)] public float GrabReach = 2.05f;
        [Range(0f, 180f)] public float GrabAngle = 38f;
        [Min(0f)] public float GrabDamage = 6f;
        [Min(0f)] public float GrabOpen = 1.2f;
        [Min(0f)] public float TugSpeed = 2.3f;
        [Min(0f)] public float TugTime = 3.2f;
        [Min(0.05f)] public float TugEvery = 0.8f;
        [Min(0f)] public float TugDamage = 4f;

        [Tooltip("At the end it flings them away.")]
        [Min(0f)] public float FlingDamage = 14f;
        [Min(0f)] public float FlingKnockback = 13f;

        [Tooltip("So many presses of Attack shake it off.")]
        [Min(1)] public int Shakes = 5;
        [Min(0f)] public float ShakenOpen = 1f;

        [Tooltip("The other comes for them so long after it has taken hold.")]
        [Min(0f)] public float TugHelp = 1.7f;

        [Header("One that springs: at whoever is too near, and out of the ring")]
        [Min(0f)] public float PounceFar = 3.6f;
        [Min(0f)] public float PounceRadius = 1.15f;
        [Min(0f)] public float PounceDamage = 20f;
        [Min(0f)] public float PounceKnockback = 9f;
        [Min(0f)] public float PounceOpen = 1.25f;

        [Header("The other one: it comes from behind at whoever strikes an open one")]
        [Tooltip("So long after the opening began.")]
        [Min(0f)] public float ReliefTime = 0.6f;
        [Min(0f)] public float ReliefStare = 0.35f;
        [Min(0f)] public float ReliefFrom = 5f;

        [Header("Parried")]
        [Min(0f)] public float ReelOpen = 2.4f;

        [Tooltip("Stopped by blows while it stood.")]
        [Min(0f)] public float StopOpen = 1.3f;

        [Tooltip("The glint at its teeth begins so long before they can be parried.")]
        [Min(0f)] public float ParryCueTime = 0.45f;

        [Header("The howl: the light turns, and one of them is only a memory")]
        [Tooltip("At each of these shares of their strength together.")]
        public float[] Howls = { 0.68f, 0.36f };

        [Tooltip("What follows the first howl, and the second. After the last turn both are solid again, and at once when one goes down.")]
        public Turn[] FirstTurns = { new Turn { Night = true, Time = 11f }, new Turn { Night = false, Time = 11f } };
        public Turn[] SecondTurns = { new Turn { Night = true, Time = 7f }, new Turn { Night = false, Time = 7f }, new Turn { Night = true, Time = 7f }, new Turn { Night = false, Time = 7f } };

        [Tooltip("The light takes this long to turn.")]
        [Min(0.1f)] public float TurnTime = 1.5f;

        [Header("Arriving")]
        [Tooltip("The first one's leap, how much later the other's, and how long each is in the air.")]
        [Min(0f)] public float ArriveFirst = 0.5f;
        [Min(0f)] public float ArriveGap = 0.7f;
        [Min(0.1f)] public float ArriveAir = 0.9f;

        [Tooltip("They run once round the party this far away, and lie down this far before it.")]
        [Min(1f)] public float CircleFar = 6.5f;
        [Min(1f)] public float LieFar = 6.8f;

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

        public float Strength(bool together) => MaxHealth + (together ? PartnerHealth : 0f);
    }
}
