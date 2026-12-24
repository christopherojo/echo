using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    public enum GoldenHareState
    {
        Idle,
        Fleeing,
        Caught,
    }

    /// <summary>
    /// Engine-free flee, cornering and catch logic for a tiny golden hare (D63).
    /// Flees away from the inverse-distance weighted sum of nearby players on XZ so two opposing players genuinely
    /// pinch and slow it, while curving along its <see cref="GoldenHareConfig.RoamRadius"/> tether so a single chasing
    /// player can cut it off and catch it.
    /// </summary>
    public sealed class GoldenHareBrain
    {
        const float MaxCatchVerticalDelta = 2f;
        const float PinchCoherenceThreshold = 0.65f;
        const float SharpTurnDotThreshold = 0.4f;
        const float SoftEdgeStartFraction = 0.65f;

        readonly GoldenHareConfig _config;

        public GoldenHareState State { get; private set; } = GoldenHareState.Idle;
        public int CaughtByPlayerIndex { get; private set; } = -1;
        public Vector3 Home { get; }
        public Vector3 Facing { get; private set; } = Vector3.forward;
        public bool IsCornered { get; private set; }
        public float HopPhase { get; private set; }

        /// <summary>Current vertical hop offset for the visual mesh (m).</summary>
        public float HopOffset => State == GoldenHareState.Fleeing ? Mathf.Abs(Mathf.Sin(HopPhase)) * _config.HopHeight : 0f;

        public GoldenHareBrain(GoldenHareConfig config, Vector3 home)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            Home = home;
        }

        /// <summary>Catches the hare immediately (e.g. from a sword tap), crediting <paramref name="playerIndex"/>.</summary>
        public bool CatchBy(int playerIndex)
        {
            if (State == GoldenHareState.Caught)
            {
                return false;
            }

            State = GoldenHareState.Caught;
            CaughtByPlayerIndex = playerIndex;
            IsCornered = false;
            return true;
        }

        /// <summary>Advances state and computes horizontal flee velocity, assuming index i corresponds to player i.</summary>
        public void Tick(float dt, Vector3 currentPos, IReadOnlyList<Vector3> livingPlayerPositions, out Vector3 desiredVelocity)
        {
            Tick(dt, currentPos, livingPlayerPositions, null, out desiredVelocity);
        }

        /// <summary>Advances state and computes horizontal flee velocity using explicit player indices.</summary>
        public void Tick(float dt, Vector3 currentPos, IReadOnlyList<Vector3> livingPlayerPositions,
            IReadOnlyList<int> playerIndices, out Vector3 desiredVelocity)
        {
            desiredVelocity = Vector3.zero;
            if (State == GoldenHareState.Caught)
            {
                return;
            }

            int count = livingPlayerPositions != null ? livingPlayerPositions.Count : 0;
            if (count == 0)
            {
                if (State == GoldenHareState.Fleeing)
                {
                    State = GoldenHareState.Idle;
                }

                IsCornered = false;
                return;
            }

            float nearestDist = float.PositiveInfinity;
            int nearestCatcher = -1;
            float nearestCatchDist = float.PositiveInfinity;

            for (int i = 0; i < count; i++)
            {
                Vector3 playerPos = livingPlayerPositions[i];
                float dx = currentPos.x - playerPos.x;
                float dz = currentPos.z - playerPos.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                }

                if (dist <= _config.CatchRadius && Mathf.Abs(currentPos.y - playerPos.y) <= MaxCatchVerticalDelta && dist < nearestCatchDist)
                {
                    nearestCatchDist = dist;
                    nearestCatcher = playerIndices != null && i < playerIndices.Count ? playerIndices[i] : i;
                }
            }

            if (nearestCatcher >= 0)
            {
                CatchBy(nearestCatcher);
                return;
            }

            bool wasFleeing = State == GoldenHareState.Fleeing;
            if (!wasFleeing)
            {
                if (nearestDist > _config.SightRadius)
                {
                    IsCornered = false;
                    return;
                }

                State = GoldenHareState.Fleeing;
            }
            else if (nearestDist > _config.CalmRadius)
            {
                State = GoldenHareState.Idle;
                IsCornered = false;
                return;
            }

            // Inverse-distance weighted sum of directions away from all nearby players on XZ.
            Vector3 weightedSum = Vector3.zero;
            float totalWeight = 0f;
            Vector3 primaryAway = Vector3.zero;
            float closestWeight = -1f;

            for (int i = 0; i < count; i++)
            {
                Vector3 playerPos = livingPlayerPositions[i];
                Vector3 away = new Vector3(currentPos.x - playerPos.x, 0f, currentPos.z - playerPos.z);
                float dist = away.magnitude;
                if (dist > _config.CalmRadius)
                {
                    continue;
                }

                Vector3 dir = dist > 1e-4f ? away / dist : Facing;
                float weight = 1f / Mathf.Max(dist, 0.5f);
                weightedSum += dir * weight;
                totalWeight += weight;
                if (weight > closestWeight)
                {
                    closestWeight = weight;
                    primaryAway = dir;
                }
            }

            float coherence = totalWeight > 1e-5f ? weightedSum.magnitude / totalWeight : 1f;
            bool cornered = false;
            float speedFactor = 1f;

            Vector3 fleeDir;
            if (weightedSum.sqrMagnitude > 1e-4f * totalWeight * totalWeight)
            {
                fleeDir = weightedSum.normalized;
            }
            else
            {
                // Exact opposing pinch: dart sideways toward whichever perpendicular stays closer to home (or current facing).
                Vector3 reference = primaryAway.sqrMagnitude > 1e-4f ? primaryAway : Facing;
                Vector3 sideA = new Vector3(-reference.z, 0f, reference.x);
                Vector3 sideB = -sideA;
                Vector3 toHome = new Vector3(Home.x - currentPos.x, 0f, Home.z - currentPos.z);
                Vector3 tieBreak = toHome.sqrMagnitude > 0.25f ? toHome : Facing;
                fleeDir = Vector3.Dot(sideA, tieBreak) >= Vector3.Dot(sideB, tieBreak) ? sideA : sideB;
            }

            if (coherence < PinchCoherenceThreshold)
            {
                cornered = true;
                float pinchScale = Mathf.Lerp(0.65f, 1f, Mathf.Clamp01(coherence / PinchCoherenceThreshold));
                speedFactor = Mathf.Min(speedFactor, _config.CornerSpeedFactor * pinchScale);
            }

            // Soft tangential tether near RoamRadius so the hare curves inside its territory and can be cut off.
            Vector3 fromHome = new Vector3(currentPos.x - Home.x, 0f, currentPos.z - Home.z);
            float distFromHome = fromHome.magnitude;
            float softStart = _config.RoamRadius * SoftEdgeStartFraction;
            if (distFromHome > softStart && _config.RoamRadius > 1e-3f)
            {
                Vector3 outward = fromHome / distFromHome;
                float outwardDot = Vector3.Dot(fleeDir, outward);
                if (outwardDot > 0f)
                {
                    float edgeT = Mathf.Clamp01((distFromHome - softStart) / Mathf.Max(0.01f, _config.RoamRadius - softStart));
                    Vector3 tangentA = new Vector3(-outward.z, 0f, outward.x);
                    Vector3 tangentB = -tangentA;
                    float dotA = Vector3.Dot(fleeDir, tangentA);
                    float dotB = Vector3.Dot(fleeDir, tangentB);
                    Vector3 tangent;
                    if (Mathf.Abs(dotA - dotB) > 0.05f)
                    {
                        tangent = dotA > dotB ? tangentA : tangentB;
                    }
                    else
                    {
                        tangent = Vector3.Dot(Facing, tangentA) >= Vector3.Dot(Facing, tangentB) ? tangentA : tangentB;
                    }

                    Vector3 steered = Vector3.Lerp(fleeDir, tangent, edgeT);
                    if (distFromHome >= _config.RoamRadius * 0.92f)
                    {
                        float pullIn = Mathf.Clamp01((distFromHome - _config.RoamRadius * 0.92f) / (_config.RoamRadius * 0.08f));
                        steered -= outward * (pullIn * 0.7f);
                    }

                    if (distFromHome >= _config.RoamRadius)
                    {
                        float residualOutward = Vector3.Dot(steered, outward);
                        if (residualOutward > 0f)
                        {
                            steered -= outward * residualOutward;
                        }
                    }

                    fleeDir = steered.sqrMagnitude > 1e-5f ? steered.normalized : tangent;
                    if (edgeT > 0.35f)
                    {
                        cornered = true;
                        speedFactor = Mathf.Min(speedFactor, _config.CornerSpeedFactor);
                    }
                }
            }

            if (fleeDir.sqrMagnitude < 1e-5f)
            {
                fleeDir = Facing.sqrMagnitude > 1e-5f ? Facing : Vector3.forward;
            }
            else
            {
                fleeDir.Normalize();
            }

            if (!wasFleeing)
            {
                Facing = fleeDir;
            }
            else
            {
                if (Vector3.Dot(Facing, fleeDir) < SharpTurnDotThreshold)
                {
                    cornered = true;
                    speedFactor = Mathf.Min(speedFactor, _config.CornerSpeedFactor);
                }

                float maxRadians = _config.TurnSpeed * Mathf.Deg2Rad * Mathf.Max(0f, dt);
                Facing = maxRadians > 0f
                    ? Vector3.RotateTowards(Facing, fleeDir, maxRadians, 0f).normalized
                    : fleeDir;
            }

            IsCornered = cornered;
            HopPhase += Mathf.Max(0f, dt) * _config.HopFrequency;
            desiredVelocity = fleeDir * (_config.FleeSpeed * speedFactor);
        }
    }
}
