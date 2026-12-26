using Echo.Combat;
using Echo.Tutorial;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>For tests of a stage that are about something else: what opens to a combined move there has been opened already.</summary>
    static class MoveDoorsInTheWay
    {
        public static void Open()
        {
            foreach (MoveDoor door in Object.FindObjectsByType<MoveDoor>(FindObjectsSortMode.None))
            {
                door.ReceiveHit(new HitInfo(1f, Blow(door.State.Needs), -1, door.transform.forward, 0f));
            }
        }

        public static AttackKind Blow(GuardMove move)
        {
            return move switch
            {
                GuardMove.Aerial => AttackKind.Aerial,
                GuardMove.JumpingHeavy => AttackKind.AerialHeavy,
                GuardMove.DashSlash => AttackKind.Dash,
                _ => AttackKind.DashHeavy,
            };
        }
    }
}
