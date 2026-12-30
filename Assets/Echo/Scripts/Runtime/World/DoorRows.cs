using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// How a party stands once it has come through a doorway: two beside each other, and from three on in rows of two, the second one
    /// behind the first on the side of the door they came by. A third stands alone behind the gap between them. Plain logic.
    /// </summary>
    public static class DoorRows
    {
        /// <summary>So far one row stands behind the other (m).</summary>
        const float RowApart = 1.25f;

        /// <param name="first">Where the first one stands.</param>
        /// <param name="apart">From there to the second.</param>
        /// <param name="door">The middle of the doorway they came through, on either side of it.</param>
        public static Vector3 PlaceOf(int index, int party, Vector3 first, Vector3 apart, Vector3 door)
        {
            if (party <= 2)
            {
                return first + apart * index;
            }

            Vector3 back = Vector3.Cross(Vector3.up, new Vector3(apart.x, 0f, apart.z)).normalized;
            if (Vector3.Dot(door - first, back) < 0f)
            {
                back = -back;
            }

            int row = index / 2;
            bool isAlone = index == party - 1 && index % 2 == 0;
            return first + apart * (isAlone ? 0.5f : index % 2) + back * (row * RowApart);
        }
    }
}
