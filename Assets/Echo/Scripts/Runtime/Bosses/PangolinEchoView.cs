using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Shows the Kiln Pangolin's echoes in violet light: the balls that roll its old ways, the two of itself that step out of it, and the blades
    /// of its last throw. The brain says where they are; an echo of a player that meets one breaks it (<see cref="BossMemory"/>), and here
    /// the brain hears of it.
    /// </summary>
    public sealed class PangolinEchoView
    {
        /// <summary>Where the waking clip rears up (s), and how long its echoes are still inside it (s).</summary>
        const float RearsFrom = 46 / 30f, Inside = 0.3f;

        /// <summary>While a ball gathers it already turns as fast as at this speed (m/s).</summary>
        const float GatherTurn = 9f;

        /// <summary>There are never more violet blades than this.</summary>
        const int MostBlades = 8;

        static readonly Color Light = new Color(0.93f, 0.8f, 1f), Violet = new Color(0.7f, 0.36f, 1f);

        readonly BossMemory _balls, _bodies, _blades;
        readonly Transform _ball;
        readonly Vector3 _size;
        readonly float _radius;
        readonly AnimationClip _wakes, _curls;
        readonly float[] _turned = new float[PangolinEchoes.Most];

        /// <param name="ball">The ball as it is in the scene; it has to be active, or nobody can tell how large it is.</param>
        public PangolinEchoView(Transform parent, GameObject body, Transform ball, GameObject blade, float radius, Material glint, AnimationClip wakes, AnimationClip curls, BossStrain strain)
        {
            _ball = ball;
            _size = ball.lossyScale;
            _radius = radius;
            _wakes = wakes;
            _curls = curls;
            _balls = new BossMemory(parent, ball.gameObject, PangolinEchoes.Most, glint) { Strain = strain };
            _bodies = new BossMemory(parent, body, PangolinEchoes.Most) { Strain = strain };
            _blades = new BossMemory(parent, blade, MostBlades);
        }

        /// <summary>How many violet balls and bodies can be seen now, for tests.</summary>
        public int Shown => _balls.Shown + _bodies.Shown;

        public bool IsBallBroken(int index) => _balls.IsBroken(index);
        public bool IsBladeBroken(int index) => _blades.IsBroken(index);

        /// <summary>A ball was parried, or its boss was opened.</summary>
        public void Break(int index) => _balls.Break(index);

        /// <summary>It is beaten: whatever of it can still be seen goes to pieces with it.</summary>
        public void Break()
        {
            for (int i = 0; i < PangolinEchoes.Most; i++)
            {
                _balls.Break(i);
                _bodies.Break(i);
            }
        }

        /// <summary>All of them gone at once: a new try.</summary>
        public void Clear()
        {
            _balls.Clear();
            _bodies.Clear();
            _blades.Clear();
        }

        public void Destroy()
        {
            _balls.Destroy();
            _bodies.Destroy();
            _blades.Destroy();
        }

        /// <param name="dt">The time that passed for the boss (s).</param>
        /// <param name="lead">How long before the blow the parry sign shows (s).</param>
        public void Show(PangolinBrain brain, IReadOnlyList<BossTarget> targets, float floor, float dt, float lead)
        {
            for (int i = 0; i < PangolinEchoes.Most; i++)
            {
                ShowBall(brain, i, targets, floor, dt, lead);
                ShowBody(brain, i, floor, dt);
            }

            ShowBlades(brain, floor);
            if (brain.PiecesFly && dt > 0f)
            {
                Vector2 at = brain.PiecesAt, to = brain.Position - at;
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, new Vector3(at.x, floor + 1.6f, at.y), new Vector3(to.x, 0f, to.y).normalized, Light, Violet, 4, 5f, 0.16f);
            }

            float passed = Time.deltaTime;
            _balls.Tick(passed);
            _bodies.Tick(passed);
            _blades.Tick(passed);
        }

        void ShowBall(PangolinBrain brain, int index, IReadOnlyList<BossTarget> targets, float floor, float dt, float lead)
        {
            PangolinEchoes echoes = brain.Echoes;
            if (echoes.IsSeen(index) && _balls.IsBroken(index))
            {
                brain.BreakEcho(index);
            }

            if (!echoes.IsSeen(index))
            {
                _balls.Hide(index);
                return;
            }

            Vector2 at = echoes.At(index), way = echoes.Way(index);
            float gathered = echoes.Gathered(index);
            bool rolls = echoes.State(index) == PangolinEchoState.Rolls;
            _turned[index] = Mathf.Repeat(_turned[index] + (rolls ? echoes.Speed(index) : GatherTurn) / _radius * Mathf.Rad2Deg * dt, 360f);
            var ground = new Vector3(at.x, floor, at.y);
            var ahead = new Vector3(way.x, 0f, way.y);
            _balls.Show(index, ground, Quaternion.LookRotation(ahead), null, 0f, rolls ? 1f : Mathf.Lerp(0.25f, 0.8f, gathered));
            Transform ball = _balls.Part(index, _ball);
            ball.SetLocalPositionAndRotation(Vector3.up * _radius, Quaternion.Euler(_turned[index], 0f, 0f));
            ball.localScale = _size * Mathf.Lerp(0.5f, 1f, rolls ? 1f : gathered);

            float soonest = 0f;
            foreach (BossTarget target in targets)
            {
                float time = target.Alive ? brain.TimeToEcho(target.Position, index) : -1f;
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }
            }

            _balls.ShowParry(index, ground + ahead * _radius + Vector3.up * (_radius * 1.2f), BossNumbers.RealTime(soonest), lead);
        }

        void ShowBody(PangolinBrain brain, int index, float floor, float dt)
        {
            if (index >= brain.Doubles)
            {
                _bodies.Hide(index);
                return;
            }

            bool curls = brain.Phase == PangolinPhase.Curl;
            Vector2 at = brain.DoubleAt(index);
            _bodies.Show(index, new Vector3(at.x, floor, at.y), Quaternion.Euler(0f, brain.DoublesHeading, 0f), curls ? _curls : _wakes, curls ? brain.PhaseTime : RearsFrom + brain.PhaseTime,
                curls || brain.PhaseTime > Inside ? 0.9f : 0f, 0.08f, dt);
        }

        void ShowBlades(PangolinBrain brain, float floor)
        {
            PangolinBlades blades = brain.EchoBlades;
            for (int i = 0; i < _blades.Count; i++)
            {
                BladeState state = i < blades.Count ? blades.State(i) : BladeState.Gone;
                if (state != BladeState.Gone && _blades.IsBroken(i))
                {
                    brain.BreakEchoBlade(i);
                }
                else if (state == BladeState.Gone)
                {
                    _blades.Hide(i);
                }
                else
                {
                    Vector2 at = blades.At(i);
                    PangolinBlade.Pose(state, new Vector3(at.x, floor, at.y), blades.Way(i), blades.Share(i), blades.Time(i), 0f, out Vector3 place, out Quaternion facing);
                    _blades.Show(i, place, facing, null, 0f, 1f);
                }
            }
        }
    }
}
