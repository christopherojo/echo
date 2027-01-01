using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Training
{
    public enum CoursePhase
    {
        Off,

        /// <summary>In the start gate: the clock stands at nothing.</summary>
        Ready,
        Running,

        /// <summary>The bell has rung; the time stands.</summary>
        Done,
    }

    /// <summary>A place on one branch of a fork: whoever was there comes back to it, as long as they haven't got to the next place of all.</summary>
    [Serializable]
    public struct CourseRest
    {
        [Tooltip("The number of the last place before the fork.")]
        public int After;
        public Vector3 At;
    }

    /// <summary>
    /// One player's way over the obstacle course: their own clock from the gate to the bell, and the last place they reached, which is
    /// where they come back to when they fall. The places come one after the other; none can be left out, unless the course allows it.
    /// Where the way forks, each branch may have places of its own to come back to, which nobody has to touch.
    /// </summary>
    public sealed class CourseRun
    {
        /// <summary>So far above or below a place one still stands at it (m).</summary>
        const float Storey = 1.6f;

        readonly IReadOnlyList<Vector3> _places;
        readonly float _reach;
        readonly float _strayFrom;
        readonly float _strayTime;
        readonly bool _startsTogether;
        readonly int _mayMiss;
        readonly IReadOnlyList<CourseRest> _rests;
        float _strayed;
        bool _leftGate;
        Vector3? _rest;

        /// <param name="places">From the gate, which is the first, to the bell's ground, which is the last.</param>
        /// <param name="startsTogether">The clock starts with <see cref="Begin"/>, for all at once, and not as they step out of the gate.</param>
        /// <param name="mayMiss">So many places in a row may be jumped over.</param>
        /// <param name="rests">Places on the branches of a fork.</param>
        public CourseRun(IReadOnlyList<Vector3> places, float reach, float strayFrom, float strayTime, bool startsTogether = false, int mayMiss = 0,
            IReadOnlyList<CourseRest> rests = null)
        {
            _places = places != null && places.Count > 1 ? places : throw new ArgumentException("A course has a beginning and an end.", nameof(places));
            _reach = reach;
            _strayFrom = strayFrom;
            _strayTime = strayTime;
            _startsTogether = startsTogether;
            _mayMiss = Mathf.Max(0, mayMiss);
            _rests = rests ?? Array.Empty<CourseRest>();
        }

        public CoursePhase Phase { get; private set; }

        /// <summary>Since they left the gate (s).</summary>
        public float Time { get; private set; }

        /// <summary>Since the bell rang for them (s).</summary>
        public float SinceDone { get; private set; }

        /// <summary>Which place they reached last; 0 is the gate.</summary>
        public int Reached { get; private set; }

        /// <summary>Where they are put when they fall.</summary>
        public Vector3 Back => _rest ?? _places[Reached];

        /// <summary>Only the bell is left.</summary>
        public bool IsAtBell => Reached == _places.Count - 1;

        /// <summary>The place that comes next; the last one once they are there.</summary>
        public Vector3 Next => _places[Mathf.Min(Reached + 1, _places.Count - 1)];

        /// <summary>The gate has dropped for everybody who stands in it. False for whoever isn't ready.</summary>
        public bool Begin()
        {
            if (!_startsTogether || Phase != CoursePhase.Ready)
            {
                return false;
            }

            Phase = CoursePhase.Running;
            _leftGate = false;
            return true;
        }

        /// <param name="inGate">They stand in the start gate.</param>
        /// <param name="beyond">They are on the course's side of it.</param>
        /// <returns>True when they reached another place on this step.</returns>
        public bool Tick(float deltaTime, Vector3 at, bool grounded, bool inGate, bool beyond)
        {
            _leftGate |= !inGate;
            if (inGate && (Phase != CoursePhase.Running || _leftGate))
            {
                Phase = CoursePhase.Ready;
                Time = 0f;
                Reached = 0;
                _strayed = 0f;
                _rest = null;
                return false;
            }

            switch (Phase)
            {
                case CoursePhase.Ready:
                    Phase = beyond && !_startsTogether ? CoursePhase.Running : CoursePhase.Off;
                    return false;
                case CoursePhase.Done:
                    SinceDone += deltaTime;
                    return false;
                case CoursePhase.Running:
                    Time += deltaTime;
                    return Go(deltaTime, at, grounded);
                default:
                    return false;
            }
        }

        bool Go(float deltaTime, Vector3 at, bool grounded)
        {
            if (grounded)
            {
                int last = Mathf.Min(Reached + 1 + _mayMiss, _places.Count - 1);
                for (int i = Reached + 1; i <= last; i++)
                {
                    if (IsAt(at, _places[i]))
                    {
                        Reached = i;
                        _rest = null;
                        _strayed = 0f;
                        return true;
                    }
                }

                foreach (CourseRest rest in _rests)
                {
                    if (rest.After == Reached && IsAt(at, rest.At))
                    {
                        _rest = rest.At;
                    }
                }
            }

            _strayed = FromWay(at) > _strayFrom ? _strayed + deltaTime : 0f;
            if (_strayed > _strayTime)
            {
                GiveUp();
            }

            return false;
        }

        /// <summary>The bell rang from their blow. True if they came all the way for it: then their time stands.</summary>
        public bool Finish()
        {
            if (Phase != CoursePhase.Running || !IsAtBell)
            {
                return false;
            }

            Phase = CoursePhase.Done;
            SinceDone = 0f;
            return true;
        }

        public void GiveUp()
        {
            Phase = CoursePhase.Off;
            Reached = 0;
            _strayed = 0f;
            _rest = null;
        }

        bool IsAt(Vector3 at, Vector3 place) => Flat(at - place).magnitude <= _reach && Mathf.Abs(at.y - place.y) <= Storey;

        /// <summary>How far they are from the way between the last place and the next (m).</summary>
        float FromWay(Vector3 at)
        {
            Vector3 along = Flat(Next - _places[Reached]), offset = Flat(at - _places[Reached]);
            float share = along.sqrMagnitude > 0.01f ? Mathf.Clamp01(Vector3.Dot(offset, along) / along.sqrMagnitude) : 0f;
            return (offset - along * share).magnitude;
        }

        static Vector3 Flat(Vector3 way) => new Vector3(way.x, 0f, way.z);
    }
}
