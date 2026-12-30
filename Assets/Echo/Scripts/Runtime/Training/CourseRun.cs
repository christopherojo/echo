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

    /// <summary>
    /// One player's way over the obstacle course: their own clock from the gate to the bell, and the last place they reached, which is
    /// where they come back to when they fall. The places come one after the other; none can be left out.
    /// </summary>
    public sealed class CourseRun
    {
        /// <summary>So far above or below a place one still stands at it (m).</summary>
        const float Storey = 1.6f;

        readonly IReadOnlyList<Vector3> _places;
        readonly float _reach;
        readonly float _strayFrom;
        readonly float _strayTime;
        float _strayed;

        /// <param name="places">From the gate, which is the first, to the bell's ground, which is the last.</param>
        public CourseRun(IReadOnlyList<Vector3> places, float reach, float strayFrom, float strayTime)
        {
            _places = places != null && places.Count > 1 ? places : throw new ArgumentException("A course has a beginning and an end.", nameof(places));
            _reach = reach;
            _strayFrom = strayFrom;
            _strayTime = strayTime;
        }

        public CoursePhase Phase { get; private set; }

        /// <summary>Since they left the gate (s).</summary>
        public float Time { get; private set; }

        /// <summary>Since the bell rang for them (s).</summary>
        public float SinceDone { get; private set; }

        /// <summary>Which place they reached last; 0 is the gate.</summary>
        public int Reached { get; private set; }

        /// <summary>Where they are put when they fall.</summary>
        public Vector3 Back => _places[Reached];

        /// <summary>Only the bell is left.</summary>
        public bool IsAtBell => Reached == _places.Count - 1;

        /// <summary>The place that comes next; the last one once they are there.</summary>
        public Vector3 Next => _places[Mathf.Min(Reached + 1, _places.Count - 1)];

        /// <param name="inGate">They stand in the start gate.</param>
        /// <param name="beyond">They are on the course's side of it.</param>
        /// <returns>True when they reached another place on this step.</returns>
        public bool Tick(float deltaTime, Vector3 at, bool grounded, bool inGate, bool beyond)
        {
            if (inGate)
            {
                Phase = CoursePhase.Ready;
                Time = 0f;
                Reached = 0;
                _strayed = 0f;
                return false;
            }

            switch (Phase)
            {
                case CoursePhase.Ready:
                    Phase = beyond ? CoursePhase.Running : CoursePhase.Off;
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
            if (!IsAtBell && grounded && Flat(at - Next).magnitude <= _reach && Mathf.Abs(at.y - Next.y) <= Storey)
            {
                Reached++;
                _strayed = 0f;
                return true;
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
        }

        /// <summary>How far they are from the way between the last place and the next (m).</summary>
        float FromWay(Vector3 at)
        {
            Vector3 along = Flat(Next - Back), offset = Flat(at - Back);
            float share = along.sqrMagnitude > 0.01f ? Mathf.Clamp01(Vector3.Dot(offset, along) / along.sqrMagnitude) : 0f;
            return (offset - along * share).magnitude;
        }

        static Vector3 Flat(Vector3 way) => new Vector3(way.x, 0f, way.z);
    }
}
