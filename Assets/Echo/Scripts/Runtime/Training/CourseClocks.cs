using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Training
{
    /// <summary>
    /// The clocks of the obstacle course, each in its player's own corner. In the gate their best stands there, pale; on the way the
    /// time runs; after the bell it stays a while, golden if it is their best.
    /// </summary>
    public sealed class CourseClocks : MonoBehaviour
    {
        const float Inwards = 190f, Down = 176f, Height = 46f, FadeSpeed = 5f, SwellTime = 0.5f;

        sealed class Clock
        {
            public CanvasGroup Group;
            public TimeNumerals Numbers;
            public Image Blot;
        }

        readonly Clock[] _clocks = new Clock[PlayerDeviceRoster.MaxPlayers];

        /// <summary>Whether this player's clock is to be seen.</summary>
        public bool IsShown(int player) => _clocks[player] != null && _clocks[player].Group.alpha > 0.5f;

        /// <param name="staysFor">After the bell (s).</param>
        public void Show(PlayerController player, CourseRun run, float best, bool isBest, float staysFor)
        {
            Clock clock = _clocks[player.PlayerIndex] ??= Make(player.PlayerIndex);
            bool ready = run.Phase == CoursePhase.Ready && best > 0f, done = run.Phase == CoursePhase.Done && run.SinceDone < staysFor;
            bool shows = ready || done || run.Phase == CoursePhase.Running;
            clock.Group.alpha = Mathf.MoveTowards(clock.Group.alpha, shows ? 1f : 0f, Time.deltaTime * FadeSpeed);
            if (!shows)
            {
                return;
            }

            Color color = Color.Lerp(PracticeCheer.ColourOf(player.PlayerIndex), InkUi.Cream, 0.45f);
            color.a = ready ? 0.55f : 1f;
            clock.Numbers.ShowTime(ready ? best : run.Time, done && isBest ? InkUi.Gold : color);
            float swell = done ? Mathf.Sin(Mathf.Clamp01(run.SinceDone / SwellTime) * Mathf.PI) * (isBest ? 0.4f : 0.2f) : 0f;
            clock.Numbers.Root.localScale = Vector3.one * (1f + swell);
        }

        Clock Make(int player)
        {
            var corner = new HudCorner(transform, player, $"Course Clock {player + 1}");
            var clock = new Clock { Group = corner.Root.gameObject.AddComponent<CanvasGroup>() };
            clock.Group.alpha = 0f;
            Vector2 at = corner.At(Inwards, Down);
            Color night = InkUi.Night;
            night.a = 0.6f;
            clock.Blot = InkUi.Picture("Blot", corner.Root, EchoGlyphs.Load().Blot, night, at.x, at.y, 190f, 84f);
            clock.Numbers = new TimeNumerals(corner.Root, "Time", Height);
            clock.Numbers.Root.anchoredPosition = at;
            return clock;
        }
    }
}
