using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What one violet ball is doing.</summary>
    public enum PangolinEchoState
    {
        Gone,

        /// <summary>It is due, but nothing can be seen of it yet.</summary>
        Waits,

        /// <summary>It gathers where the pangolin once set off, and hurts nobody.</summary>
        Forms,
        Rolls,
    }

    /// <summary>
    /// The violet balls: echoes of the Kiln Pangolin that roll a way again which it has really rolled, at one even pace and turning aside for
    /// nobody. Engine-free; never more than two at once.
    /// </summary>
    public sealed class PangolinEchoes
    {
        /// <summary>So many at once at the most.</summary>
        public const int Most = 2;

        const float High = 3f;

        sealed class Ball
        {
            public PangolinEchoState State;
            public PangolinPath Path;
            public float Left, Forms, Along, Speed;
            public readonly HashSet<int> Struck = new HashSet<int>();
        }

        readonly Ball[] _balls = new Ball[Most];
        readonly float _wide;
        readonly List<PangolinHit> _hits = new List<PangolinHit>();
        readonly List<int> _formed = new List<int>(), _setOff = new List<int>();

        /// <param name="wide">How far from its middle a player's middle is still struck (m).</param>
        public PangolinEchoes(float wide)
        {
            _wide = wide;
            for (int i = 0; i < Most; i++)
            {
                _balls[i] = new Ball();
            }
        }

        public PangolinEchoState State(int index) => _balls[index].State;
        public bool IsOut(int index) => _balls[index].State != PangolinEchoState.Gone;
        public bool IsSeen(int index) => _balls[index].State == PangolinEchoState.Forms || _balls[index].State == PangolinEchoState.Rolls;
        public Vector2 At(int index) => _balls[index].Path.At(_balls[index].Along);
        public Vector2 Way(int index) => _balls[index].Path.Way(_balls[index].Along);

        /// <summary>How fast it goes over the ground now (m/s).</summary>
        public float Speed(int index) => _balls[index].State == PangolinEchoState.Rolls ? _balls[index].Speed : 0f;

        /// <summary>How much of it has gathered (0 to 1).</summary>
        public float Gathered(int index) => _balls[index].State == PangolinEchoState.Forms ? 1f - Mathf.Clamp01(_balls[index].Left / _balls[index].Forms) : _balls[index].State == PangolinEchoState.Rolls ? 1f : 0f;

        /// <summary>Which began to gather, and which set off, since the last call of <see cref="Tick"/>.</summary>
        public IReadOnlyList<int> Formed => _formed;
        public IReadOnlyList<int> SetOff => _setOff;

        public int Out
        {
            get
            {
                int count = 0;
                foreach (Ball ball in _balls)
                {
                    count += ball.State != PangolinEchoState.Gone ? 1 : 0;
                }

                return count;
            }
        }

        /// <summary>One of them has this way before it.</summary>
        public bool Has(PangolinPath path)
        {
            foreach (Ball ball in _balls)
            {
                if (ball.State != PangolinEchoState.Gone && ball.Path == path)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>One more, if there is room for it.</summary>
        /// <param name="waits">So long until it begins to gather, and then so long until it rolls (s).</param>
        public bool Send(PangolinPath path, float speed, float waits, float forms)
        {
            foreach (Ball ball in _balls)
            {
                if (ball.State == PangolinEchoState.Gone)
                {
                    ball.State = PangolinEchoState.Waits;
                    ball.Path = path;
                    ball.Left = Mathf.Max(0f, waits);
                    ball.Forms = Mathf.Max(0.01f, forms);
                    ball.Speed = Mathf.Max(0.1f, speed);
                    ball.Along = 0f;
                    ball.Struck.Clear();
                    return true;
                }
            }

            return false;
        }

        public void Break(int index) => _balls[index].State = PangolinEchoState.Gone;

        public void Clear()
        {
            foreach (Ball ball in _balls)
            {
                ball.State = PangolinEchoState.Gone;
            }

            _formed.Clear();
            _setOff.Clear();
        }

        /// <summary>How soon it reaches somebody who stands there (s); -1 for not at all.</summary>
        public float TimeTo(int index, Vector2 place)
        {
            Ball ball = _balls[index];
            if (ball.State == PangolinEchoState.Gone)
            {
                return -1f;
            }

            float touches = ball.Path.Meets(place, _wide, ball.Along);
            if (touches < 0f || ball.State == PangolinEchoState.Rolls && touches <= ball.Along)
            {
                return -1f;
            }

            float before = ball.State == PangolinEchoState.Waits ? ball.Left + ball.Forms : ball.State == PangolinEchoState.Forms ? ball.Left : 0f;
            return Mathf.Max(0.001f, before + (touches - ball.Along) / ball.Speed);
        }

        /// <param name="floor">The height of the court's floor.</param>
        /// <returns>Whom they rolled over; the number of the ball is in <see cref="PangolinHit.Blade"/>.</returns>
        public IReadOnlyList<PangolinHit> Tick(float dt, float floor, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _formed.Clear();
            _setOff.Clear();
            for (int i = 0; i < Most; i++)
            {
                Ball ball = _balls[i];
                switch (ball.State)
                {
                    case PangolinEchoState.Waits:
                        ball.Left -= dt;
                        if (ball.Left <= 0f)
                        {
                            ball.State = PangolinEchoState.Forms;
                            ball.Left += ball.Forms;
                            _formed.Add(i);
                        }

                        break;
                    case PangolinEchoState.Forms:
                        ball.Left -= dt;
                        if (ball.Left <= 0f)
                        {
                            ball.State = PangolinEchoState.Rolls;
                            _setOff.Add(i);
                        }

                        break;
                    case PangolinEchoState.Rolls:
                        float step = ball.Speed * dt;
                        Bowl(i, step, floor, players);
                        ball.Along += step;
                        if (ball.Along >= ball.Path.Length)
                        {
                            ball.State = PangolinEchoState.Gone;
                        }

                        break;
                }
            }

            return _hits;
        }

        void Bowl(int index, float step, float floor, IReadOnlyList<BossTarget> players)
        {
            Ball ball = _balls[index];
            Vector2 at = At(index), ahead = Way(index), right = new Vector2(ahead.y, -ahead.x);
            foreach (BossTarget player in players)
            {
                var place = new Vector2(player.Position.x, player.Position.z);
                float touches = ball.Path.Meets(place, _wide, ball.Along);

                // Whoever is behind its middle has been passed already.
                if (player.Alive && player.Position.y < floor + High && touches >= 0f && touches <= ball.Along + step && Vector2.Dot(place - at, ahead) > 0f && ball.Struck.Add(player.Id))
                {
                    _hits.Add(new PangolinHit(player.Id, PangolinBlow.Echo, (ahead + right * (Mathf.Sign(Vector2.Dot(place - at, right)) * 0.7f)).normalized, index));
                }
            }
        }
    }
}
