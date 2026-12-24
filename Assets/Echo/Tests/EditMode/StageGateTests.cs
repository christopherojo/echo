using System.Collections.Generic;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The way out of a stage (003-stage-flow): together or not at all, and nobody is pulled along.</summary>
    public class StageGateTests
    {
        static readonly Vector3 In = new Vector3(13f, 0f, 226f);
        static readonly Vector3 Out = new Vector3(13f, 0f, 220f);

        StageGate _gate;

        [SetUp]
        public void SetUp() => _gate = new StageGate(Rect.MinMaxRect(9f, 224f, 17f, 230f), 0.4f);

        static List<Traveller> Party(params Traveller[] party) => new List<Traveller>(party);

        bool TickFor(float seconds, List<Traveller> party)
        {
            bool left = false;
            for (float t = 0f; t < seconds; t += 0.1f)
            {
                left |= _gate.Tick(party, 0.1f);
            }

            return left;
        }

        [Test]
        public void Alone_LeavesAfterStandingInItAMoment_AndOnlyOnce()
        {
            Assert.That(_gate.Tick(Party(new Traveller(In)), 0.1f), Is.False, "Running through the edge of it is not leaving.");
            Assert.That(TickFor(0.4f, Party(new Traveller(In))), Is.True);
            Assert.That(_gate.Phase, Is.EqualTo(GatePhase.Left));
            Assert.That(TickFor(1f, Party(new Traveller(In))), Is.False, "Once.");
        }

        [Test]
        public void OneMissing_Waits_AndSaysWho()
        {
            Assert.That(TickFor(3f, Party(new Traveller(In), new Traveller(Out))), Is.False);
            Assert.That(_gate.Phase, Is.EqualTo(GatePhase.Waiting));
            Assert.That(_gate.Missing, Is.EqualTo(new[] { 1 }));

            Assert.That(TickFor(3f, Party(new Traveller(Out), new Traveller(In))), Is.False);
            Assert.That(_gate.Missing, Is.EqualTo(new[] { 0 }));

            Assert.That(TickFor(0.5f, Party(new Traveller(In), new Traveller(In))), Is.True, "Both there.");
        }

        [Test]
        public void SteppingBack_StartsTheMomentAgain()
        {
            _gate.Tick(Party(new Traveller(In), new Traveller(In)), 0.3f);
            Assert.That(_gate.Tick(Party(new Traveller(In), new Traveller(Out)), 0.3f), Is.False);
            Assert.That(_gate.Tick(Party(new Traveller(In), new Traveller(In)), 0.3f), Is.False);
            Assert.That(_gate.Tick(Party(new Traveller(In), new Traveller(In)), 0.3f), Is.True);
        }

        [Test]
        public void ADownedPartner_IsWaitedFor()
        {
            Assert.That(TickFor(2f, Party(new Traveller(In), new Traveller(In, alive: false))), Is.False);
            Assert.That(_gate.Missing, Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void APartnerWithoutAController_HoldsNobodyUp_ButCannotLeaveAlone()
        {
            Assert.That(TickFor(2f, Party(new Traveller(Out), new Traveller(In, connected: false))), Is.False);
            Assert.That(_gate.Phase, Is.EqualTo(GatePhase.Empty));
            Assert.That(TickFor(0.6f, Party(new Traveller(In), new Traveller(Out, connected: false))), Is.True);
        }

        [Test]
        public void NobodyThere_IsEmpty()
        {
            Assert.That(TickFor(2f, Party(new Traveller(Out), new Traveller(Out))), Is.False);
            Assert.That(_gate.Phase, Is.EqualTo(GatePhase.Empty));
            Assert.That(_gate.Missing, Is.Empty);
        }

        [Test]
        public void AfterAFailure_OpensAgainOnceEveryoneHasSteppedOut()
        {
            TickFor(0.6f, Party(new Traveller(In)));
            _gate.Rearm();
            Assert.That(TickFor(3f, Party(new Traveller(In))), Is.False, "No endless retrying under their feet.");
            _gate.Tick(Party(new Traveller(Out)), 0.1f);
            Assert.That(TickFor(0.6f, Party(new Traveller(In))), Is.True);
        }

        [Test]
        public void TheRoad_IsWalkedByDistance()
        {
            var config = ScriptableObject.CreateInstance<StageTravelConfig>();
            Assert.That(config.At(0.5f), Is.EqualTo(Vector3.zero), "No road: nothing to walk.");
            config.Path = new[] { new Vector3(0f, 0f, 0.1f), new Vector3(0.1f, 0f, 0.1f), new Vector3(0.4f, 0f, 0.4f) };
            Assert.That(config.At(-1f).x, Is.EqualTo(0f).Within(1e-4f), "The second runner waits at the start.");
            Assert.That(config.At(0.25f).x, Is.EqualTo(0.1f).Within(1e-4f));
            Assert.That(config.At(0.625f).x, Is.EqualTo(0.25f).Within(1e-4f));
            Assert.That(config.At(0.625f).z, Is.EqualTo(0.25f).Within(1e-4f), "And grows with the road.");
            Assert.That(config.At(2f).x, Is.EqualTo(0.4f).Within(1e-4f));
            Object.DestroyImmediate(config);
        }

        [Test]
        public void TheRun_IsShortAndNoFasterOnALongRoad_AndTheyEndBesideEachOther()
        {
            var config = ScriptableObject.CreateInstance<StageTravelConfig>();
            config.Path = new[] { new Vector3(0f, 0.2f, 0.1f), new Vector3(3f, 0.2f, 0.1f) };
            Assert.That(config.RunAt(0f, 0, 1).x, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(config.RunAt(config.CardTime, 0, 1).x, Is.EqualTo(config.RunDistance).Within(1e-4f), "However long the road is.");
            Assert.That(config.RunAt(100f, 0, 1).x, Is.EqualTo(config.RunDistance).Within(1e-4f), "And there they stay.");
            Assert.That(config.RunAt(1f, 0, 2).x - config.RunAt(1f, 1, 2).x, Is.EqualTo(config.RunnerGap).Within(1e-4f));

            config.Path = new[] { new Vector3(0.4f, 0.2f, 0.1f), new Vector3(0.5f, 0.2f, 0.1f) };
            Assert.That(config.RunAt(100f, 0, 1).x, Is.EqualTo(0.5f).Within(1e-4f), "A short road is run to its end.");
            Object.DestroyImmediate(config);
        }
    }
}
