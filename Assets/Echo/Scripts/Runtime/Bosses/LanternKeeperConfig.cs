using System;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The Lantern Keeper's numbers. Lengths in metres, times in seconds, angles in degrees.</summary>
    [CreateAssetMenu(menuName = "Echo/Lantern Keeper Config", fileName = "LanternKeeper")]
    public sealed class LanternKeeperConfig : ScriptableObject
    {
        [Serializable]
        public struct Blow
        {
            [Min(0f)] public float Damage;

            [Tooltip("How far it gets, from the spot between his feet (m).")]
            [Min(0f)] public float Reach;

            [Tooltip("How far it throws or pushes whoever is caught (m).")]
            [Min(0f)] public float Push;

            [Tooltip("What he needs after it before he does the next thing (s).")]
            [Min(0f)] public float After;

            public Blow(float damage, float reach, float push, float after)
            {
                Damage = damage;
                Reach = reach;
                Push = push;
                After = after;
            }
        }

        [Header("The crown: six pieces, two for each part of the fight")]
        [Min(1f)] public float PieceHealth = 220f;
        [Min(1f)] public float PieceHealthAlone = 105f;

        [Tooltip("What goes through from the side and from behind while he is shut, as a share of the blow.")]
        [Range(0f, 1f)] public float SideShare = 0.3f;

        [Tooltip("But such blows never take the last of a piece: this share of it is left for an opening.")]
        [Range(0f, 1f)] public float SideLeaves = 0.5f;

        [Tooltip("What a blow on the open breast does, as a share.")]
        [Min(0f)] public float BreastShare = 1.4f;

        [Tooltip("From his front up to this far to either side a blow meets the cloak, or the open breast.")]
        [Range(0f, 180f)] public float FrontAngle = 78f;

        [Tooltip("A blow from above meets the points of the crown: damage to whoever strikes it, and how far they fly.")]
        public Blow Points = new Blow(10f, 0f, 4f, 0f);

        [Tooltip("After a piece has fallen he is open for this much longer, and then catches himself.")]
        [Min(0f)] public float AfterPiece = 0.7f;

        [Header("How long he is open")]
        [Min(0f)] public float OpenLantern = 1.8f;
        [Min(0f)] public float OpenBurst = 3.6f;
        [Min(0f)] public float OpenBoth = 4f;
        [Min(0f)] public float OpenOne = 1f;
        [Min(0f)] public float OpenDance = 1.8f;
        [Min(0f)] public float OpenTrip = 4f;
        [Min(0f)] public float OpenBeam = 4f;
        [Min(0f)] public float OpenGrasp = 3.4f;
        [Min(0f)] public float OpenFlail = 1.4f;

        [Header("How he moves")]
        [Tooltip("With the pole: near them, and when they are far away.")]
        [Min(0f)] public float WalkSpeed = 1.7f;
        [Min(0f)] public float StrideSpeed = 3.4f;
        [Min(0f)] public float PoleTurn = 170f;

        [Tooltip("The distance he likes with the pole.")]
        [Min(0f)] public float PoleDistance = 2.7f;

        [Tooltip("With the hooks. The players run 7.")]
        [Min(0f)] public float RunSpeed = 6.5f;
        [Min(0f)] public float HooksTurn = 380f;

        [Tooltip("In the air, and when he has somewhere to be.")]
        [Min(0f)] public float DriftSpeed = 3f;
        [Min(0f)] public float DriftFast = 5.5f;
        [Min(0f)] public float CrownTurn = 200f;

        [Tooltip("Between two attacks, in each part (least and most).")]
        public Vector2 PolePause = new Vector2(0.45f, 0.9f);
        public Vector2 HooksPause = new Vector2(0.3f, 0.65f);
        public Vector2 CrownPause = new Vector2(0.6f, 1f);

        [Tooltip("So much more between two attacks against one player.")]
        [Min(0f)] public float AlonePause = 0.4f;

        [Tooltip("Whoever he has left alone this long comes first.")]
        [Min(1f)] public float LeaveAlone = 9f;

        [Tooltip("Nearer than this the pole and the lantern swing past over them.")]
        [Min(0f)] public float Inside = 1.15f;

        [Header("First part: the pole and the lantern")]
        public Blow Pole = new Blow(10f, 2.3f, 0.8f, 0.6f);
        public Blow Lantern = new Blow(18f, 3.2f, 1.8f, 0.6f);
        public Blow Drop = new Blow(22f, 2.9f, 2.4f, 0.8f);

        [Tooltip("Half the width the lantern comes down on.")]
        [Min(0f)] public float DropHalf = 0.45f;
        public Blow Prod = new Blow(8f, 1.8f, 2f, 0.5f);

        [Tooltip("The lantern hangs on a chain: it strikes this much after the pole. The slower swing gives it that time.")]
        [Range(0.2f, 1f)] public float SwingPace = 0.5f;
        [Range(0f, 4f)] public float LanternBehind = 2f;

        [Header("The arcs that hang in the air")]
        [Tooltip("He shuts the lantern when so many hang, or so long after the first.")]
        [Min(1)] public int ArcsForShut = 4;
        [Min(0f)] public float ArcsTime = 9f;
        [Tooltip("They cut one after the other. Push: none; Reach: the width of each.")]
        public Blow Arc = new Blow(14f, 0.6f, 0f, 0.8f);
        [Min(0.01f)] public float ArcEvery = 0.2f;

        [Tooltip("Before each one cuts it flares for this long.")]
        [Min(0f)] public float ArcFlare = 0.32f;

        [Tooltip("So many cut loose in one round, and the lantern bursts open.")]
        [Min(1)] public int CutsForBurst = 3;
        [Min(1)] public int CutsForBurstAlone = 2;

        [Header("Second part: two hooks and one chain")]
        public Blow Both = new Blow(20f, 6f, 1f, 0.9f);

        [Tooltip("Both have to parry within this time.")]
        [Min(0f)] public float BothWithin = 0.35f;

        [Tooltip("The hooks fly to where you are this long before they land; that far beside it they miss.")]
        [Min(0f)] public float BothAims = 0.1f;
        [Min(0f)] public float BothHalf = 0.9f;

        [Tooltip("Against one player the second hook comes this much later.")]
        [Min(0f)] public float BothApart = 0.5f;

        public Blow Dance = new Blow(12f, 2f, 0.6f, 0.8f);
        public Blow DanceLast = new Blow(20f, 2.1f, 2.4f, 0.8f);
        [Tooltip("He comes this far with each cut.")]
        [Min(0f)] public float DanceStep = 1.5f;

        public Blow Snatch = new Blow(10f, 2.3f, 3f, 0.7f);
        [Tooltip("Whoever is this high above the floor is over the chain.")]
        [Min(0f)] public float SnatchHigh = 0.35f;

        [Header("Tied together")]
        [Min(0f)] public float TieTime = 9f;
        [Min(1f)] public float TieLength = 6f;

        [Tooltip("The chain is this long at first if they stand further apart, and draws in that fast (m/s).")]
        [Min(0f)] public float TieDraws = 2.5f;

        [Tooltip("From this share of its length on it tightens, and holds back more and more.")]
        [Range(0f, 1f)] public float TieTightens = 0.8f;

        [Tooltip("To take his legs away both run past him at least this fast (m/s), the same way.")]
        [Min(0f)] public float TripPace = 2.5f;

        [Tooltip("For so long after an attack he still doesn't see it coming.")]
        [Min(0f)] public float TripGrace = 0.35f;

        [Tooltip("He ties them again no sooner than this after the last time.")]
        [Min(0f)] public float TieRest = 9f;

        [Tooltip("Alone: your own echo follows this long behind you.")]
        [Min(0f)] public float EchoBehind = 1.5f;

        [Header("Third part: the lighthouse")]
        public Blow Beam = new Blow(14f, 19f, 2.6f, 0f);
        [Min(0f)] public float BeamWidth = 1.4f;
        [Min(0f)] public float BeamTime = 9f;

        [Tooltip("Degrees in a second. 45: at the rim twice as fast as a player, within 8 m they keep up.")]
        [Min(0f)] public float BeamTurn = 44f;

        [Tooltip("Each time the outline has grown clearer it turns this much faster (share).")]
        [Min(0f)] public float BeamFaster = 0.13f;

        [Tooltip("His body turns this long before the light does.")]
        [Min(0f)] public float BeamWarns = 0.6f;

        [Tooltip("Both strike the lantern from the two dark sides within this time.")]
        [Min(0f)] public float BeamWithin = 0.6f;

        [Header("A lamp for you")]
        [Min(0.1f)] public float LampTime = 8f;
        [Min(0.1f)] public float LampTimeAlone = 12f;
        [Min(0f)] public float LampAway = 12f;
        [Min(1)] public int LampBlows = 2;
        [Min(0f)] public float LampAfter = 0.5f;

        [Header("Holds you both")]
        [Tooltip("When his hands close.")]
        public Blow Hands = new Blow(24f, 2.6f, 3.5f, 0.9f);
        [Min(0f)] public float PullReach = 12f;
        [Min(0f)] public float PullSpeed = 4.6f;

        [Tooltip("What running against it costs, every half second.")]
        [Min(0f)] public float PullDamage = 4f;

        [Tooltip("Both strike him within this time. Alone: one blow no earlier than the second before his hands close.")]
        [Min(0f)] public float GraspWithin = 0.5f;
        [Min(0f)] public float GraspLast = 0.7f;

        [Header("Swings the lantern")]
        public Blow Flail = new Blow(12f, 2.2f, 1.2f, 0.8f);
        [Min(0f)] public float FlailSpeed = 5f;

        [Header("Somebody in the light")]
        [Tooltip("Undisturbed for this long the outline grows clearer, so many times at most.")]
        [Min(0.1f)] public float OutlineTime = 12f;
        [Min(1)] public int OutlineSteps = 3;

        [Header("The end")]
        [Tooltip("Beside him for so long, within this distance, one on each side.")]
        [Min(0f)] public float VigilTime = 2f;
        [Min(0f)] public float VigilReach = 2.4f;

        [Header("To be seen")]
        [Tooltip("The gold glint shows this long before a blow that can be parried.")]
        [Min(0f)] public float ParryCueTime = 0.34f;

        [Tooltip("Nobody stands inside him (m).")]
        [Min(0f)] public float BodyRadius = 0.42f;

        public float PieceStrength(bool together) => together ? PieceHealth : PieceHealthAlone;
        public int CutsToBurst(bool together) => together ? CutsForBurst : CutsForBurstAlone;
    }
}
