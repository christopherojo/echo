using Echo.Combat;
using Echo.Player;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class AnimationCuesTests
    {
        [Test]
        public void NoSwingYet_NoAttackCue()
        {
            var cues = new AnimationCues();

            cues.Tick(0, false);

            Assert.That(cues.AttackStarted, Is.False);
        }

        [Test]
        public void NewSwing_CuesOnceThenStops()
        {
            var cues = new AnimationCues();

            cues.Tick(1, false);
            bool first = cues.AttackStarted;
            cues.Tick(1, false);

            Assert.That(first, Is.True);
            Assert.That(cues.AttackStarted, Is.False);
        }

        [Test]
        public void ChainedSwing_CuesAgain()
        {
            var cues = new AnimationCues();
            cues.Tick(1, false);

            cues.Tick(2, false);

            Assert.That(cues.AttackStarted, Is.True);
        }

        [Test]
        public void Stun_CuesHitOnlyWhenItBegins()
        {
            var cues = new AnimationCues();

            cues.Tick(0, true);
            bool first = cues.HitTaken;
            cues.Tick(0, true);

            Assert.That(first, Is.True);
            Assert.That(cues.HitTaken, Is.False);
        }

        [Test]
        public void SpeedToFit_StretchesClipToGameplayDuration()
        {
            Assert.That(AnimationCues.SpeedToFit(1.5f, 0.5f), Is.EqualTo(3f).Within(1e-5f));
        }

        [Test]
        public void SpeedToFit_MissingClipOrDuration_PlaysAtNormalSpeed()
        {
            Assert.That(AnimationCues.SpeedToFit(0f, 0.5f), Is.EqualTo(1f));
            Assert.That(AnimationCues.SpeedToFit(1.5f, 0f), Is.EqualTo(1f));
        }
    

        [TestCase(0, "Slash1")]
        [TestCase(1, "Slash2")]
        [TestCase(2, "Finisher")]
        public void LightCombo_PlaysRightLeftOverhead(int step, string clip)
        {
            Assert.That(AnimationCues.SwingClips[AnimationCues.ClipFor(AttackKind.Light, step)], Is.EqualTo(clip));
        }

        [Test]
        public void Heavy_ChargesThenSwings()
        {
            Assert.That(AnimationCues.SwingClips[AnimationCues.ClipFor(AttackKind.Heavy, -1, true)], Is.EqualTo("Heavy_Charge"));
            Assert.That(AnimationCues.SwingClips[AnimationCues.ClipFor(AttackKind.Heavy, -1, false)], Is.EqualTo("Heavy"));
        }

        [Test]
        public void EveryAttackKind_HasItsOwnFirstClip()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            foreach (AttackKind kind in new[] { AttackKind.Heavy, AttackKind.Aerial, AttackKind.Dash, AttackKind.AerialHeavy, AttackKind.DashHeavy })
            {
                Assert.That(seen.Add(AnimationCues.ClipFor(kind, -1, kind == AttackKind.Heavy)), Is.True, kind.ToString());
            }

            for (int step = 0; step < 3; step++)
            {
                Assert.That(seen.Add(AnimationCues.ClipFor(AttackKind.Light, step)), Is.True, $"Light {step}");
            }
        }

        [Test]
        public void ReleasingACharge_CuesTheSwing()
        {
            var cues = new AnimationCues();
            cues.Tick(1, false, true, true);

            cues.Tick(1, false, true, false);

            Assert.That(cues.ChargeReleased, Is.True);
            Assert.That(cues.AttackStarted, Is.False);
        }

        [Test]
        public void ChargeLostToAHit_DoesNotSwing()
        {
            var cues = new AnimationCues();
            cues.Tick(1, false, true, true);

            cues.Tick(1, true, false, false);

            Assert.That(cues.ChargeReleased, Is.False);
            Assert.That(cues.HitTaken, Is.True);
        }

        [Test]
        public void PlungeHittingGround_CuesTheLanding()
        {
            var cues = new AnimationCues();
            cues.Tick(1, false, true, false, true);

            cues.Tick(1, false, true, false, false);

            Assert.That(cues.PlungeLanded, Is.True);
        }

        [Test]
        public void ChargeAndPlungeRise_PlayAtTheirOwnSpeed()
        {
            var step = new AttackStep { Startup = 0.2f, Active = 0.1f, Recovery = 0.4f };

            Assert.That(AnimationCues.DurationFor(AnimationCues.HeavyCharge, step), Is.EqualTo(0f));
            Assert.That(AnimationCues.DurationFor(AnimationCues.HeavyRelease, step), Is.EqualTo(0.7f).Within(1e-5f));
            Assert.That(AnimationCues.DurationFor(AnimationCues.PlungeLand, step), Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void EveryAttackKind_HasASwingClip()
        {
            foreach (AttackKind kind in System.Enum.GetValues(typeof(AttackKind)))
            {
                int clip = AnimationCues.ClipFor(kind, 0);
                Assert.That(clip, Is.InRange(0, AnimationCues.SwingClips.Length - 1), kind.ToString());
            }
        }

        [Test]
        public void ThrownDown_CuesTheFallOnce_AndAgainForTheNextBlow()
        {
            var cues = new AnimationCues();
            cues.TickThrown(true, 1);
            Assert.That(cues.ThrownDown, Is.True);
            cues.TickThrown(true, 1);
            Assert.That(cues.ThrownDown, Is.False, "Lying there, also after they hit a wall.");

            cues.TickThrown(true, 2);
            Assert.That(cues.ThrownDown, Is.True, "Struck off the ground once more.");

            cues.TickThrown(false, 3);
            Assert.That(cues.ThrownDown, Is.False, "An ordinary hit throws nobody.");
        }

        [Test]
        public void TheSprint_HurriesOnlyBeyondItsOwnSpeed()
        {
            Assert.That(PlayerAnimator.PaceFor(0f), Is.EqualTo(1f));
            Assert.That(PlayerAnimator.PaceFor(7f), Is.EqualTo(1f));
            Assert.That(PlayerAnimator.PaceFor(PlayerAnimator.SprintSpeed * 1.2f), Is.EqualTo(1.2f).Within(1e-4f));
        }

        [Test]
        public void Parry_CuesItsGuardOnceThenTheDeflect()
        {
            var cues = new AnimationCues();
            cues.TickParry(false, false);
            Assert.That(cues.ParryStarted, Is.False);

            cues.TickParry(true, false);
            Assert.That(cues.ParryStarted, Is.True);
            cues.TickParry(true, false);
            Assert.That(cues.ParryStarted, Is.False, "Only on the press.");
            Assert.That(cues.ParryLanded, Is.False);

            cues.TickParry(true, true);
            Assert.That(cues.ParryLanded, Is.True);
            cues.TickParry(true, true);
            Assert.That(cues.ParryLanded, Is.False, "Only once per deflect.");

            cues.TickParry(false, true);
            cues.TickParry(true, false);
            Assert.That(cues.ParryStarted, Is.True, "The next parry cues again.");
        }
    }
}
