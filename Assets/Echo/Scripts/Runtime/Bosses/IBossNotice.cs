using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// A boss that has its own part in the scene in which it notices the party (<see cref="BossNoticeScene"/>). It sits on the object the
    /// boss's ground names as its focus. Without it <see cref="BossNoticeConfig"/> says where its face is, and it is seen as it wakes.
    /// </summary>
    public interface IBossNotice
    {
        /// <summary>Its eye, or a point on its face that turns along with it: the camera goes to it and the party's lights are mirrored in it. Null: as the config says.</summary>
        Transform Eye { get; }

        /// <summary>So long after the scene begins something of the party reaches it (s), and all that follows moves along. 0: as the config says.</summary>
        float NoticesAt => 0f;

        /// <summary>That moment. It may stop what it does alone and turn its head there. Its fight begins by itself, at about the same time.</summary>
        void Notice(Vector3 party)
        {
        }
    }
}
