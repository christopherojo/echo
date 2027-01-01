using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What the camera shows while a boss notices the party.</summary>
    public enum NoticeShot
    {
        Close,
        Over,
        Fight,
    }

    /// <summary>
    /// The clock of the scene in which a boss notices the party: its three pictures, the moments that come once, and how much is seen of the
    /// bars, of the name and of the camera's lean toward the boss. Leaving it early goes straight to the fight's view.
    /// </summary>
    public sealed class BossNoticeState
    {
        /// <summary>From the fight's view until the players can move (s): as long as a <see cref="Capital.ToldScene"/> takes to come home.</summary>
        public const float Returns = 1f;

        /// <summary>The name stays for so long (s), as it does without the scene; for the rest of it they fight already.</summary>
        public const float Names = 1.7f;

        /// <summary>A boss may name its own moment, but not one before the camera is there, and not one that makes the scene drag (s).</summary>
        const float Soonest = 0.9f, Latest = 1.8f;

        float _before = -1f;
        float _leanLeft = 1f;

        /// <param name="noticesAt">The boss's own moment (s), or 0.</param>
        public BossNoticeState(BossNotice notice, float noticesAt = 0f)
        {
            float later = noticesAt > 0f && notice.Notices > 0f ? Mathf.Clamp(noticesAt, Soonest, Latest) - notice.Notices : 0f;
            Notices = notice.Notices + later;
            Wakes = notice.Wakes > 0f ? Mathf.Max(0f, notice.Wakes + later) : 0f;
            Over = notice.Over > 0f ? notice.Over + later : 0f;
            Back = notice.Back + later;
        }

        /// <summary>When each comes (s after it begins).</summary>
        public float Notices { get; }
        public float Wakes { get; }
        public float Over { get; }
        public float Back { get; }

        /// <summary>With the name (s).</summary>
        public float Duration => Back + Names;

        public float Elapsed { get; private set; }
        public bool WasSkipped { get; private set; }
        public bool IsOver => Elapsed >= Duration;

        /// <summary>The players can move again.</summary>
        public bool IsFree => Elapsed >= Back + Returns;

        public NoticeShot Shot => Elapsed >= Back ? NoticeShot.Fight : Elapsed >= Over ? NoticeShot.Over : NoticeShot.Close;

        /// <summary>How far the picture has come (0 to 1).</summary>
        public float Share => Shot switch
        {
            NoticeShot.Close => Elapsed / Over,
            NoticeShot.Over => (Elapsed - Over) / (Back - Over),
            _ => Mathf.Clamp01((Elapsed - Back) / Names),
        };

        public void Tick(float dt)
        {
            _before = Elapsed;
            Elapsed += dt;
        }

        /// <summary>That moment lies in this frame. All that a skip leaves out lies in the frame of the skip.</summary>
        public bool Passes(float at) => _before < at && Elapsed >= at;

        /// <summary>They have seen enough: on to the fight's view.</summary>
        public void Skip()
        {
            if (Elapsed >= Back)
            {
                return;
            }

            // The fight's view is in the picture at once now, so the camera must not start to lean only then.
            _leanLeft = Lean;
            WasSkipped = true;
            Elapsed = Back;
        }

        /// <summary>Somebody fights already.</summary>
        public void Finish() => Elapsed = Mathf.Max(Elapsed, Duration);

        /// <summary>The bars above and below (0 to 1).</summary>
        public float Bars => Mathf.Min(Ease(Elapsed / 0.25f), Ease((Duration - Elapsed) / 0.35f));

        /// <summary>The name (0 to 1): only in the fight's view, so that nothing is read off a face.</summary>
        public float Name => Mathf.Min(Ease((Elapsed - Back - 0.12f) / 0.28f), Ease((Duration - Elapsed) / 0.35f));

        /// <summary>The fight's view leans toward the boss (0 to 1), from before it is seen until the name goes.</summary>
        public float Lean => Mathf.Min(_leanLeft, Mathf.Min(Ease((Elapsed - Over) / 0.5f), Ease((Duration - Elapsed) / 0.55f)));

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
    }
}
