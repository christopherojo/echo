using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>One picture of a memory seen close: where the camera stands and what it looks at, from the memory's place in the land's directions.</summary>
    [Serializable]
    public struct CloseShot
    {
        public Vector3 From;
        public Vector3 Aim;
        [Range(10f, 80f)] public float FieldOfView;

        public CloseShot(float fromX, float fromY, float fromZ, float aimX, float aimY, float aimZ, float fieldOfView)
        {
            From = new Vector3(fromX, fromY, fromZ);
            Aim = new Vector3(aimX, aimY, aimZ);
            FieldOfView = fieldOfView;
        }

        /// <summary>Somebody this near to the camera's own place hides everything (m).</summary>
        const float Beside = 0.8f;

        /// <summary>Half as wide as a person, and how much wider the middle of the picture gets with every metre.</summary>
        const float Body = 0.45f, Opens = 0.3f;

        /// <summary>True if this person would stand between the camera and what it looks at.</summary>
        public bool IsHiddenBy(Vector3 person, Vector3 memory)
        {
            Vector2 from = Level(memory + From), way = Level(memory + Aim) - from, there = Level(person) - from;
            float far = way.magnitude;
            way /= far;
            float along = Vector2.Dot(there, way);
            float aside = Mathf.Abs(there.x * way.y - there.y * way.x);
            return there.magnitude < Beside || along > 0f && along < far - Body && aside < Body + along * Opens;
        }

        /// <summary>The first of them that nobody stands before and nothing else blocks; -1 if there is none.</summary>
        public static int FirstClear(IReadOnlyList<CloseShot> shots, Vector3 memory, IReadOnlyList<Vector3> people, Func<Vector3, Vector3, bool> blocked)
        {
            for (int i = 0; i < shots.Count; i++)
            {
                bool hidden = blocked(memory + shots[i].From, memory + shots[i].Aim);
                for (int one = 0; one < people.Count && !hidden; one++)
                {
                    hidden = shots[i].IsHiddenBy(people[one], memory);
                }

                if (!hidden)
                {
                    return i;
                }
            }

            return -1;
        }

        static Vector2 Level(Vector3 at) => new Vector2(at.x, at.z);
    }
}
