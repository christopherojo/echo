using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Simulated keys and pads that always arrive. The Editor throws away input stamped between leaving Edit mode and
    /// entering Play mode, measured in seconds since it was started, but a test's own clock begins at 0: a test long
    /// enough to pass through those seconds lost a press or a release now and then. The clock starts far behind them.
    /// Once it has been set, the test tools no longer move it on, so that is done here as well.
    /// </summary>
    public abstract class SteadyInput : InputTestFixture
    {
        /// <summary>A month: no Editor has been open that long.</summary>
        const double ClockStart = 30.0 * 24 * 60 * 60;

        /// <summary>What the test tools add for each update of their own.</summary>
        const double Step = 1.0 / 60.0;

        double _clock;

        public override void Setup()
        {
            base.Setup();
            currentTime = _clock = ClockStart;
            InputSystem.onBeforeUpdate += MoveTheClockOn;
            // The title stands there at once, and nobody has begun with a device of their own, unless a test is about that.
            Echo.Menus.StartPage.IsOver = true;
            Echo.Session.PartyHandoff.Began = null;
            // Most tests are about one attack and its answer; what comes in rows is for the simulated fights.
            Echo.Bosses.BossChain.Singly = true;
        }

        public override void TearDown()
        {
            InputSystem.onBeforeUpdate -= MoveTheClockOn;
            Echo.Bosses.BossChain.Singly = false;
            base.TearDown();
        }

        void MoveTheClockOn()
        {
            if (InputState.currentUpdateType == InputUpdateType.Dynamic) currentTime = _clock += Step;
        }
    }
}
