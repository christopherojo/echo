using System;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What of the party a boss hears first.</summary>
    public enum PartySound
    {
        None,
        StepsOnStone,
        StepsOnWood,
        StepsInWater,
        RollingStone,
    }

    /// <summary>
    /// How one boss notices the party: when, and what the camera sees of it. First a picture close to what stands for its face, then one
    /// from behind it with the party small in front of it, and then the fight's own view.
    /// </summary>
    [Serializable]
    public sealed class BossNotice
    {
        [Tooltip("The boss's name, exactly as its ground gives it.")]
        public string Title = "";

        [Header("Where its face is")]
        [Tooltip("The bone of its head. Empty: the place below counts all the time.")]
        public string Bone = "";

        [Tooltip("What stands for its face as long as the bone doesn't: so far to its right, above the party's ground, and in front of it (m).")]
        public Vector3 Place;

        [Tooltip("In the first picture its head can't be seen yet: there the place counts.")]
        public bool Hidden;

        [Header("When")]
        [Tooltip("So long after the scene begins something of the party reaches it (s). The camera takes the first second to get there.")]
        [Min(0f)] public float Notices = 1.2f;

        [Tooltip("Then its fight begins (s), with whatever it does first of all. Together with that it must last until the players can move again.")]
        [Min(0f)] public float Wakes = 1.2f;

        [Tooltip("Then the picture from behind it (s). 0: there is no other before it.")]
        [Min(0f)] public float Over = 2.1f;

        [Tooltip("Then the fight's own view, with its name (s). A second later the players can move.")]
        [Min(0f)] public float Back = 3.3f;

        [Header("What reaches it")]
        public PartySound Hears = PartySound.StepsOnStone;

        [Tooltip("The party's lights in its eye are so big (radius, m). Only for a boss that says where its eye is; 0: none.")]
        [Min(0f)] public float Glint = 0.05f;

        [Header("The first picture, close to its face")]
        [Tooltip("The angle below is counted from the way to the party instead of from where the boss faces.")]
        public bool ByParty;

        [Tooltip("The camera stands so far round it (degrees; 0: before its face, 90: at its right).")]
        [Range(-180f, 180f)] public float Round = 30f;

        [Tooltip("So far away from it (m).")]
        [Min(0.5f)] public float Away = 4f;

        [Tooltip("So much higher than its face (m).")]
        public float Up = 0.3f;

        [Tooltip("Field of view (degrees).")]
        [Range(15f, 70f)] public float Wide = 34f;

        [Header("The second, from behind it at the party")]
        [Tooltip("The camera stands so far behind its face, seen from the party (m). Below 0: in front of it.")]
        public float Behind = 4f;

        [Tooltip("So far to the right of it, as it looks at the party (m). Below 0: to the left.")]
        public float Side = 2f;

        [Tooltip("So much higher than its face (m).")]
        public float Above = 0.8f;

        [Tooltip("Field of view (degrees). It gets wider if somebody would be outside the picture.")]
        [Range(15f, 70f)] public float WideBehind = 40f;
    }
}
