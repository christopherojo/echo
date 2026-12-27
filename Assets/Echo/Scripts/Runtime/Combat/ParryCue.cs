using Echo.Audio;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>What the parry sign looks like at one moment.</summary>
    public readonly struct ParryPose
    {
        /// <summary>0 as the splinters of light appear, 1 as they meet. -1 when there are none.</summary>
        public readonly float Gather;

        /// <summary>The star, as a share of its usual size: the time to press. 0 before.</summary>
        public readonly float Star;

        /// <summary>1 white, as it flashes, to 0 gold.</summary>
        public readonly float White;

        public ParryPose(float gather, float star, float white)
        {
            Gather = gather;
            Star = star;
            White = white;
        }

        public bool Shows => Gather >= 0f || Star > 0f;
    }

    /// <summary>
    /// When to parry, one sign for the whole game, foes, bosses and the lesson alike: four splinters of light run together on
    /// the weapon, always at the same speed, and where they meet a star flashes. That is the moment to press, and the star
    /// stays for as long as pressing still helps. A blow that is too heavy for any blade has the opposite (<see cref="ShowHeavy"/>): red
    /// splinters burst apart, and no star comes (N306). Everything else that can't be parried has no sign.
    /// </summary>
    public static class ParryCue
    {
        /// <summary>The star flashes this long before the blow lands (s). Well inside the parry window, so that a press on the flash holds.</summary>
        public const float StarLead = 0.18f;

        /// <summary>The splinters take this long to meet (s), however long the wind-up is: an eye can only learn one speed.</summary>
        public const float GatherTime = 0.35f;

        /// <summary>The whole sign, from the first light to the blow (s).</summary>
        public const float Lead = StarLead + GatherTime;

        const float OpenTime = 0.03f;
        const float SettleTime = 0.09f;
        const float FlashSize = 1.4f;
        const float HeldSize = 0.9f;

        /// <summary>With less than this left until the star, the rising sound can't end on it: the star gets a short one.</summary>
        const float SoundNeeds = 0.27f;

        // The blows that were on their way last, wherever from. Every boss and every blade reports them to Show.
        static readonly (Vector3 from, float time)[] Coming = new (Vector3, float)[8];
        static int _told;

        /// <summary>The star, centre to tip (m), near by; further away it keeps its size on the screen.</summary>
        public const float FullSize = 0.8f;

        /// <summary>The same as a share of the camera's distance: about a fourteenth of the picture's height at the game's lens (40 degrees).</summary>
        public const float SizeByDistance = 0.05f;

        /// <summary>How large the star is for a camera this far away (m, centre to tip).</summary>
        public static float SizeAt(float distance) => Mathf.Max(FullSize, distance * SizeByDistance);

        /// <param name="timeToHit">Seconds until the blow lands; 0 for none.</param>
        public static ParryPose At(float timeToHit)
        {
            if (timeToHit <= 0f || timeToHit > Lead)
            {
                return new ParryPose(-1f, 0f, 0f);
            }

            if (timeToHit > StarLead)
            {
                return new ParryPose((Lead - timeToHit) / GatherTime, 0f, 0f);
            }

            float since = StarLead - timeToHit;
            float settled = Mathf.Clamp01((since - OpenTime) / SettleTime);
            float star = since < OpenTime ? Mathf.Lerp(0.6f, FlashSize, since / OpenTime) : Mathf.Lerp(FlashSize, HeldSize, settled);
            return new ParryPose(-1f, star, 1f - settled);
        }

        /// <summary>The sign of a blow that no parry holds: the splinters start together and fly apart until it lands.</summary>
        /// <param name="timeToHit">Seconds until the blow lands; 0 for none.</param>
        public static ParryPose HeavyAt(float timeToHit) =>
            timeToHit <= 0f || timeToHit > Lead ? new ParryPose(-1f, 0f, 0f) : new ParryPose(timeToHit / Lead, 0f, 0f);

        /// <summary>True while a blow is on its way from within this distance (m), long before it glints: a roll is a dodge then.</summary>
        public static bool IsComing(Vector3 at, float within)
        {
            foreach ((Vector3 from, float time) in Coming)
            {
                float since = Time.time - time;
                if (time > 0f && since >= 0f && since < 0.1f && (from - at).sqrMagnitude < within * within)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Like <see cref="Show"/>, for a charge, a stomp, a falling body: what has to be dodged. Call it every frame, with a star made in <see cref="StarHue.Ember"/>.
        /// </summary>
        /// <param name="at">What will strike.</param>
        /// <param name="timeToHit">Seconds until it meets whom it is meant for; 0 when nothing of the kind is coming.</param>
        public static void ShowHeavy(StarFlash sign, Vector3 at, float timeToHit)
        {
            if (timeToHit > 0f)
            {
                Coming[_told++ & 7] = (at, Time.time);
            }

            ParryPose pose = HeavyAt(timeToHit);
            if (!pose.Shows)
            {
                sign.Hide();
                return;
            }

            if (!sign.gameObject.activeSelf || timeToHit > sign.Left + 0.05f)
            {
                SoundPlayer.PlayCue(lib => lib.HollowTell, volume: 0.7f, pitchJitter: 0f, cooldown: 0.1f, worldPos: at, rank: SoundRank.Warning);
            }

            sign.Left = timeToHit;
            sign.ShowParry(at, pose);
        }

        /// <summary>Call every frame with whatever is left until the blow; it shows the sign when it is time, and hides it.</summary>
        /// <param name="tip">What will strike: the tip of the blade, the fist, the horn.</param>
        /// <param name="timeToHit">Seconds until it meets whom it is meant for; 0 when no blow that can be parried is coming.</param>
        /// <param name="lead">0: this one can't be parried, no sign. Anything else: the usual sign (its times are the same everywhere).</param>
        /// <param name="from">The other end of the weapon: the light runs along it to the tip. Left out, it gathers at the tip.</param>
        public static void Show(StarFlash glint, Vector3 tip, float timeToHit, float lead = Lead, Vector3? from = null)
        {
            if (timeToHit > 0f)
            {
                Coming[_told++ & 7] = (tip, Time.time);
            }

            ParryPose pose = At(lead > 0f ? timeToHit : 0f);
            if (!pose.Shows)
            {
                glint.Hide();
                return;
            }

            bool begins = !glint.gameObject.activeSelf || timeToHit > glint.Left + 0.05f;
            if (begins)
            {
                glint.Rises = timeToHit - StarLead >= SoundNeeds;
                if (glint.Rises)
                {
                    SoundPlayer.PlayCue(lib => lib.ParryStar, volume: 0.6f, pitchJitter: 0f, cooldown: 0.06f, worldPos: tip, rank: SoundRank.Warning);
                }
            }

            if (pose.Star > 0f && !glint.Rises && (begins || glint.Left > StarLead))
            {
                SoundPlayer.PlayCue(lib => lib.Gleam, volume: 0.55f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: tip, rank: SoundRank.Warning);
            }

            glint.Left = timeToHit;
            glint.ShowParry(from.HasValue && pose.Gather >= 0f ? Vector3.Lerp(from.Value, tip, pose.Gather) : tip, pose);
        }
    }
}
