using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>A moment of one of the guard's clips.</summary>
    public readonly struct DoublePose
    {
        public readonly string Clip;
        public readonly float Time;

        /// <summary>How long it takes to come to it from another clip (s).</summary>
        public readonly float Fade;

        public DoublePose(string clip, float time, float fade = 0.07f)
        {
            Clip = clip;
            Time = time;
            Fade = fade;
        }
    }

    /// <summary>
    /// How the double moves: the players' own clips on its own clock. Every blow quickly goes to the pose it is known by, holds it,
    /// and then cuts exactly as fast as yours. Its pale picture asks for the same a moment ahead.
    /// </summary>
    public static class DoublePoses
    {
        /// <summary>To the pose a blow is known by (s).</summary>
        const float Coil = 0.17f;

        /// <param name="coil">Where the clip has the blade drawn back, and where it meets (s).</param>
        /// <param name="since">Since this blow's wind-up began, and how long that takes.</param>
        static DoublePose Cut(string clip, float coil, float contact, float since, float whole, float fade = 0.07f)
        {
            float go = whole - (contact - coil);
            if (since >= go)
            {
                return new DoublePose(clip, contact + since - whole, fade);
            }

            float quick = Mathf.Min(Coil, go * 0.6f);
            float at = since < quick ? Mathf.SmoothStep(0f, coil * 0.88f, since / quick) : Mathf.Lerp(coil * 0.88f, coil, (since - quick) / Mathf.Max(0.01f, go - quick));
            return new DoublePose(clip, at, fade);
        }

        /// <summary>An attack at any time of it.</summary>
        public static DoublePose Of(DoubleStroke stroke, float time, DoubleConfig config)
        {
            DoubleBlow[] blows = stroke.AllBlows;
            float at = stroke.Windup;
            time = Mathf.Max(0f, time);
            switch (stroke.Move)
            {
                case GuardMove.LightCombo:
                    float second = blows[1].At, third = blows[2].At;
                    const float follow = 0.13f;
                    if (time < second + follow)
                    {
                        return time < at + follow ? Cut("Slash1", 0.19f, 0.265f, time, at) : Cut("Slash2", 0.17f, 0.235f, time - at - follow, second - at - follow);
                    }

                    if (stroke.Ending == DoubleEnding.Heavy)
                    {
                        // Over its shoulder, deep in its knees, as before a charged one.
                        return Down(time - second - follow, third - second - follow);
                    }

                    return stroke.Ending == DoubleEnding.Fourth && time >= third + follow
                        ? Cut("Slash1", 0.19f, 0.265f, time - third - follow, blows[3].At - third - follow)
                        : Cut("Finisher", 0.135f, 0.29f, time - second - follow, third - second - follow);
                case GuardMove.Heavy:
                    return Cut("Heavy", 0.14f, 0.315f, time, at);
                case GuardMove.ChargedHeavy when stroke.Help == DoubleHelp.Struck:
                    return Down(time + 0.4f, at + 0.4f);
                case GuardMove.ChargedHeavy:
                    return time < at - 0.2f ? new DoublePose("Heavy_Charge", Mathf.Min(0.4f, time * 1.1f)) : Cut("Heavy", 0.14f, 0.315f, time - at + 0.2f, 0.2f);
                case GuardMove.JumpingHeavy:
                    float down = blows[0].At;
                    return time < down - 0.14f ? new DoublePose("Plunge_Air", Mathf.Min(0.18f, time * 0.9f))
                        : time < down ? new DoublePose("Plunge_Air", 0.18f + (time - down + 0.14f) * 2f) : new DoublePose("Plunge_Land", 0.04f + time - down, 0.03f);
                case GuardMove.RollingLunge:
                    float rolled = config.RollingLunge.Windup - 0.14f;
                    return time < rolled ? Rolling(time / rolled) : Cut("Lunge", 0.02f, 0.12f, time - rolled, at - rolled, 0.09f);
                case GuardMove.DashSlash:
                    // Out of the roll with the blade drawn back, and it stays so while one turns round.
                    float round = config.DashRollTime - 0.06f;
                    return time < round ? Rolling(time / round) : Cut("Dash", 0.05f, 0.13f, time - round, at - round, 0.09f);
                default:
                    return Cut("Aerial", 0.14f, 0.205f, time, at);
            }
        }

        /// <summary>The blade held back over its shoulder, and down as fast as yours.</summary>
        static DoublePose Down(float since, float whole) =>
            since < whole - 0.17f ? new DoublePose("Heavy_Charge", Mathf.Min(0.4f, since * 1.1f), 0.09f) : new DoublePose("Heavy", 0.315f + since - whole, 0.03f);

        static DoublePose Rolling(float share) => new DoublePose("Roll", Mathf.Lerp(0.06f, 1f, share), 0.05f);

        /// <summary>Everything else it does. Null while it walks: that depends on its pace.</summary>
        public static DoublePose? Of(DoubleFighter who, DoubleConfig config)
        {
            float t = who.Time;
            switch (who.Act)
            {
                case DoubleAct.Attack:
                    return Of(who.Stroke, who.Stroke.Time, config);
                case DoubleAct.TurnOver:
                    return new DoublePose("Turn", 0.6f * t / config.TurnOverTime, 0.1f);
                case DoubleAct.Open:
                    return who.Knocked && t < 0.26f ? new DoublePose("Hit_Chest", t, 0.04f) : new DoublePose("Open", t % 0.8f, 0.2f);
                case DoubleAct.Stance:
                    return new DoublePose("Stance", t % 1f, 0.1f);
                case DoubleAct.Riposte:
                    return Cut("Slash1", 0.19f, 0.265f, t, who.Lasts, 0.05f);
                case DoubleAct.Snap:
                    return Cut("Slash1", 0.19f, 0.265f, t, config.SnapTime, 0.05f);
                case DoubleAct.Send:
                    // Its sword points at whoever it is meant for.
                    return new DoublePose("Lunge", Mathf.Min(0.13f, t * 0.45f), 0.12f);
                case DoubleAct.Quote:
                    // The sword stands upright before its face, and turns over at last.
                    float turns = who.Lasts - 0.5f;
                    return new DoublePose("Turn", t < turns ? Mathf.Min(0.1f, t) : 0.1f + t - turns, 0.12f);
                case DoubleAct.Called:
                    // The blade over its shoulder, for the echo to strike it; or down on its heels, to be thrown.
                    return who.Helps == DoubleHelp.Struck ? new DoublePose("Heavy_Charge", Mathf.Min(0.4f, t * 1.1f), 0.12f) : new DoublePose("Plunge_Land", 0.1f, 0.16f);
                case DoubleAct.Change:
                    // It points at where it will be.
                    return new DoublePose("Lunge", Mathf.Min(0.13f, t * 0.45f), 0.1f);
                case DoubleAct.Help:
                    return Lends(who, t);
                case DoubleAct.Met:
                    return who.Stroke != null ? Of(who.Stroke, who.Stroke.Time, config) : new DoublePose("Slash1", 0.265f);
                case DoubleAct.Slip:
                    float lean = who.Struck ? 0f : config.LeanTime;
                    return t < lean ? new DoublePose("Roll", 0.06f * t / lean, 0.08f) : Rolling((t - lean) / Mathf.Max(0.05f, who.Lasts - lean));
                case DoubleAct.Break:
                    // It is struck back, sinks onto its knee, and comes up again.
                    return t < 0.3f ? new DoublePose("Hit_Chest", t, 0.04f)
                        : new DoublePose("Death01", t < who.Lasts - 0.35f ? Mathf.Lerp(0.2f, 0.62f, (t - 0.3f) / 0.45f) : Mathf.Lerp(0.62f, 0.15f, (t - who.Lasts + 0.35f) / 0.35f), 0.12f);
                case DoubleAct.Down:
                    return new DoublePose("Death01", Mathf.Min(0.8f, t * 0.8f), 0.08f);
                default:
                    return null;
            }
        }

        /// <summary>An echo that lends it a hand. Null while it is still on its way.</summary>
        static DoublePose? Lends(DoubleFighter who, float t)
        {
            float steps = DoubleBrain.StepOut, left = who.Lasts - steps;
            t = Mathf.Min(t, who.Lasts + 0.1f);
            switch (who.Helps)
            {
                case DoubleHelp.Struck when t > steps:
                    return Cut("Slash1", 0.19f, 0.265f, t - steps, left);
                case DoubleHelp.Thrown when t > steps:
                    return Cut("Lunge", 0.02f, 0.12f, t - steps, left);
                case DoubleHelp.Change:
                    return new DoublePose("Guard_Idle", 0f);
                default:
                    return null;
            }
        }

        /// <summary>Moments of what it did before, for when its picture tears (<see cref="DoubleGlitch"/>).</summary>
        public static readonly DoublePose[] Before =
        {
            new DoublePose("Slash1", 0.19f), new DoublePose("Heavy", 0.14f), new DoublePose("Guard_Idle", 0f), new DoublePose("Stance", 0.3f),
            new DoublePose("Lunge", 0.12f), new DoublePose("Slash2", 0.17f), new DoublePose("Hit_Chest", 0.12f),
        };

        /// <summary>True while a blade cuts, a little before and after the blow: for the ribbon behind it.</summary>
        public static bool Cuts(DoubleFighter who, DoubleConfig config)
        {
            switch (who.Act)
            {
                case DoubleAct.Attack:
                    foreach (DoubleBlow blow in who.Stroke.AllBlows)
                    {
                        if (who.Stroke.Time > blow.At - 0.1f && who.Stroke.Time < blow.At + 0.1f)
                        {
                            return true;
                        }
                    }

                    return false;
                case DoubleAct.Riposte:
                    return who.Time > who.Lasts - 0.09f && who.Time < who.Lasts + 0.1f;
                case DoubleAct.Help:
                    return who.Helps == DoubleHelp.Struck && who.Time > who.Lasts - 0.09f;
                case DoubleAct.Snap:
                    return who.Time > config.SnapTime - 0.09f && who.Time < config.SnapTime + 0.1f;
                default:
                    return false;
            }
        }
    }
}
