using System.Collections.Generic;
using System.Linq;
using Echo.Mile;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>Something a courier does on the way that isn't running: from one metre of it to another, in so many seconds.</summary>
    public readonly struct RouteStep
    {
        public readonly float From, To, Takes;
        public readonly CourierMove Move;

        public RouteStep(float from, float to, CourierMove move, float takes)
        {
            From = from;
            To = to;
            Move = move;
            Takes = takes;
        }
    }

    /// <summary>Makes the key points of a courier's run (<see cref="CourierPath"/>) out of a line to walk along and what has to be done on it.</summary>
    public sealed class CourierRoute
    {
        /// <summary>Points nearer together than this are one (m).</summary>
        const float Same = 0.15f;

        /// <summary>As far as a plain jump goes, and one with a push (m).</summary>
        const float PlainJump = 4.7f, PushedJump = 8f;
        const float AirSpeed = 7f, PushedSpeed = 9f, ShortestJump = 0.5f;

        readonly IReadOnlyList<Vector3> _line;
        readonly float[] _metres;
        readonly List<RouteStep> _steps = new List<RouteStep>();

        public CourierRoute(IReadOnlyList<Vector3> line)
        {
            _line = line;
            _metres = new float[line.Count];
            for (int i = 1; i < line.Count; i++)
            {
                _metres[i] = _metres[i - 1] + Vector3.Distance(line[i - 1], line[i]);
            }
        }

        public float Length => _metres[_metres.Length - 1];
        public float MetresOf(int point) => _metres[point];

        /// <summary>How far along somebody is who stands there (m).</summary>
        public float Along(Vector3 place)
        {
            float best = float.PositiveInfinity, at = 0f;
            for (int i = 1; i < _line.Count; i++)
            {
                Vector3 piece = _line[i] - _line[i - 1];
                float on = piece.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(place - _line[i - 1], piece) / piece.sqrMagnitude) : 0f;
                float away = (_line[i - 1] + piece * on - place).sqrMagnitude;
                if (away < best)
                {
                    best = away;
                    at = Mathf.Lerp(_metres[i - 1], _metres[i], on);
                }
            }

            return at;
        }

        public Vector3 At(float metres)
        {
            int i = 1;
            while (i < _line.Count - 1 && metres > _metres[i])
            {
                i++;
            }

            return Vector3.Lerp(_line[i - 1], _line[i], Mathf.InverseLerp(_metres[i - 1], _metres[i], metres));
        }

        public void Do(float from, float to, CourierMove move, float takes) => _steps.Add(new RouteStep(from, to, move, takes));

        /// <summary>Over a gap: in one jump, in a pushed one, or where that isn't enough in two with a step between them.</summary>
        public void Leap(Vector3 from, Vector3 to)
        {
            float a = Along(from), b = Along(to), wide = b - a;
            int jumps = wide > PushedJump ? 2 : 1;
            for (int i = 0; i < jumps; i++)
            {
                float one = wide / jumps;
                bool pushed = one > PlainJump;
                Do(a + one * i, a + one * (i + 1), pushed ? CourierMove.Pushed : CourierMove.Jump, Mathf.Max(ShortestJump, one / (pushed ? PushedSpeed : AirSpeed)));
            }
        }

        /// <param name="speed">Between all of that (m/s).</param>
        public CourierKey[] Keys(float speed)
        {
            var keys = new List<CourierKey>();
            float time = 0f, metres = 0f;
            void RunTo(float end)
            {
                for (int i = 0; i < _line.Count && end - metres > Same; i++)
                {
                    if (_metres[i] > metres + Same && _metres[i] < end - Same)
                    {
                        Key(metres, CourierMove.Run);
                        time += (_metres[i] - metres) / speed;
                        metres = _metres[i];
                    }
                }

                if (end > metres)
                {
                    Key(metres, CourierMove.Run);
                    time += (end - metres) / speed;
                    metres = end;
                }
            }

            void Key(float at, CourierMove move) => keys.Add(new CourierKey { At = At(at), Time = time, Move = move });

            foreach (RouteStep step in _steps.OrderBy(step => step.From))
            {
                RunTo(step.From);
                Key(metres, step.Move);
                time += step.Takes;
                metres = Mathf.Max(metres, step.To);
            }

            RunTo(Length);
            Key(Length, CourierMove.Stand);
            return keys.ToArray();
        }
    }
}
