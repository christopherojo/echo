using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The machine whirls its shield all the way round, and only the shield strikes (N407): it starts behind its hip, comes past its front
    /// and then round its other side and its back. Meanwhile it wheels a step toward the nearest of those behind it, whom it is for.
    /// </summary>
    public sealed partial class CustomsMachineBrain
    {
        /// <summary>Where the middle of the shield is at every tenth of the spin, as the model shows it (degrees clockwise from its front, seen from above).</summary>
        static readonly float[] SpinTurns = { -126f, -46f, 40f, 80f, 116f, 150f, 185f, 221f, 258f, 290f, 321f };

        /// <summary>How far the shield spans to either side of its middle (degrees), and how broad a player is (m).</summary>
        const float SpinSpan = 38f, PlayerHalf = 0.4f;

        /// <summary>Nearer than this it doesn't step up to anybody (m).</summary>
        const float SpinClose = 1.3f;

        Vector2 _spinWay;

        /// <summary>Where the shield is, as far into the spin as this (0 to 1): degrees clockwise from its front, more than 180 behind it and on.</summary>
        public static float SpinAngle(float progress)
        {
            float at = Mathf.Clamp01(progress) * (SpinTurns.Length - 1);
            int from = Mathf.Min((int)at, SpinTurns.Length - 2);
            return Mathf.Lerp(SpinTurns[from], SpinTurns[from + 1], at - from);
        }

        /// <summary>Whether the shield goes over somebody who stands here, between two moments of the spin (0 to 1).</summary>
        public bool SpinMeets(Vector3 position, float before, float now)
        {
            if (!InSpin(position))
            {
                return false;
            }

            Vector2 offset = Flat(position) - Position;
            float half = SpinSpan + Mathf.Asin(Mathf.Min(1f, PlayerHalf / Mathf.Max(PlayerHalf, offset.magnitude))) * Mathf.Rad2Deg;
            float at = -Vector2.SignedAngle(Facing, offset), from = SpinAngle(before) - half;
            return at + 360f * Mathf.Ceil((from - at) / 360f) <= SpinAngle(now) + half;
        }

        void BeginSpin(IReadOnlyList<BossTarget> players)
        {
            _struckThisAttack.Clear();
            _spinWay = Vector2.zero;
            float nearest = _config.SpinTriggerRange + 1f;
            foreach (BossTarget player in players)
            {
                Vector2 offset = Flat(player.Position) - Position;
                if (player.Alive && player.Id < EchoIdOffset && offset.magnitude < nearest && Vector2.Angle(Facing, offset) > 90f)
                {
                    nearest = offset.magnitude;
                    _spinWay = offset;
                }
            }

            Enter(MachinePhase.Spinning);
        }

        void TickSpin(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            float length = Mathf.Max(0.01f, _config.SpinDuration), now = SpinProgress, before = Mathf.Clamp01((PhaseTime - deltaTime) / length);
            if (_config.MoveSpeed > 0f && deltaTime > 1e-6f)
            {
                float step = Mathf.Min(_config.SpinStep, Mathf.Max(0f, _spinWay.magnitude - SpinClose)) * (now - before);
                Vector2 next = ClampToYard(Position + _spinWay.normalized * step, out _);
                MoveVelocity = (next - Position) / deltaTime;
                Position = next;
            }

            foreach (BossTarget player in players)
            {
                if (player.Alive && !_struckThisAttack.Contains(player.Id) && SpinMeets(player.Position, before, now))
                {
                    _struckThisAttack.Add(player.Id);
                    _struck.Add(player.Id);
                    LastHitKind = MachineAttackKind.Spin;
                }
            }
        }
    }
}
