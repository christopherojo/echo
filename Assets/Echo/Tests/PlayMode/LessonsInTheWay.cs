using Echo.Combat;
using Echo.Tutorial;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>For tests of the opening that are about something else: what stands in the way there has been passed already.</summary>
    static class LessonsInTheWay
    {
        public static void Clear()
        {
            foreach (WayBarrier barrier in Object.FindObjectsByType<WayBarrier>(FindObjectsSortMode.None))
            {
                while (!barrier.IsBroken)
                {
                    barrier.ReceiveHit(new HitInfo(10f, AttackKind.Heavy, -1, Vector3.forward, 0f, chargeLevel: 2));
                }
            }

            foreach (EchoGate gate in Object.FindObjectsByType<EchoGate>(FindObjectsSortMode.None))
            {
                gate.Strike(EchoGateState.Echoed, byEcho: true);
                gate.Strike(EchoGateState.Living, byEcho: false);
            }

            foreach (FirstUpgrade lesson in Object.FindObjectsByType<FirstUpgrade>(FindObjectsSortMode.None))
            {
                lesson.SetDone(1);
            }

            foreach (BridgeWinch bridge in Object.FindObjectsByType<BridgeWinch>(FindObjectsSortMode.None))
            {
                bridge.SetDone(int.MaxValue);
            }
        }
    }
}
