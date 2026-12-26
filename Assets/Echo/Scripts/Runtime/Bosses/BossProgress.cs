using System;
using System.Collections.Generic;
using Echo.Menus;

namespace Echo.Bosses
{
    /// <summary>
    /// Where a boss fight goes on after everybody fell: at its beginning. Only with the testing switch
    /// (<see cref="TestingCheats.KeepBossProgress"/>) at the last saved point of the health bar that was passed: the start of the
    /// form it was in, or for a boss without forms the last quarter.
    /// </summary>
    public sealed class BossProgress
    {
        static readonly float[] Quarters = { 0.75f, 0.5f, 0.25f };

        /// <summary>The blow that begins a form can stop the bar a hair above its mark.</summary>
        const float Hair = 0.0005f;

        readonly IReadOnlyList<float> _forms;
        float _left = 1f;

        /// <param name="forms">Where on the bar its later forms begin (0 to 1), in any order; without any, every quarter is a saved point.</param>
        public BossProgress(IReadOnlyList<float> forms = null) => _forms = forms;

        /// <summary>How much of its bar it begins with (0 to 1).</summary>
        public float Start => TestingCheats.KeepBossProgress ? LastPassed(_left, _forms) : 1f;

        /// <summary>Everybody fell, and so much of its bar was left (0 to 1).</summary>
        public void Lost(float left) => _left = left;

        /// <summary>The last saved point the bar has passed; 1 as long as there is none, and once nothing is left.</summary>
        public static float LastPassed(float left, IReadOnlyList<float> forms = null)
        {
            float point = 1f;
            if (left <= 0f)
            {
                return point;
            }

            foreach (float form in forms != null && forms.Count > 0 ? forms : Quarters)
            {
                if (form > 0f && left <= form + Hair)
                {
                    point = Math.Min(point, form);
                }
            }

            return point;
        }
    }
}
