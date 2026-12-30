using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    public enum LadleEvent
    {
        None,
        Filled,

        /// <summary>It begins to pour into the mould it hangs over.</summary>
        Tips,

        /// <summary>The right mould took a ladle.</summary>
        Poured,

        /// <summary>A mould with the wrong shape took it.</summary>
        Spoiled,

        /// <summary>The right mould is full.</summary>
        Cast,
    }

    /// <summary>
    /// The casting ladle on its ring, engine-free: blows send it round, it slows by itself, fills where it settles under the tap,
    /// and pours into the mould it hangs still over. Bearings are in degrees, 0 east and 90 north, growing anticlockwise from above.
    /// </summary>
    public sealed class LadleRing
    {
        /// <summary>Even a blow that lands badly gives it this share of its push.</summary>
        const float LeastShare = 0.45f;

        readonly AshforgeConfig _config;
        readonly float _tap;
        readonly float[] _moulds;
        readonly int _right;
        float _still;

        /// <param name="right">Which mould has the shape that is wanted.</param>
        public LadleRing(AshforgeConfig config, float tap, IReadOnlyList<float> moulds, int right)
        {
            _config = config;
            _tap = tap;
            _right = right;
            _moulds = new float[moulds.Count];
            for (int i = 0; i < moulds.Count; i++)
            {
                _moulds[i] = moulds[i];
            }

            Bearing = Mathf.Repeat(tap + 40f, 360f);
        }

        public float Bearing { get; private set; }

        /// <summary>Degrees a second, anticlockwise.</summary>
        public float Spin { get; private set; }

        /// <summary>0 to 1.</summary>
        public float Metal { get; private set; }

        /// <summary>Metal is running into it.</summary>
        public bool IsFilling { get; private set; }

        /// <summary>The mould it is pouring into; -1 for none.</summary>
        public int PouringInto { get; private set; } = -1;

        /// <summary>How many ladles the right mould has taken.</summary>
        public int Poured { get; private set; }
        public bool IsCast { get; private set; }

        /// <summary>Set by the owner: two play.</summary>
        public bool Together { get; set; }

        /// <summary>Set by the owner: the tap is held open, or the right mould held still. Without that no metal runs. One and two hold nothing.</summary>
        public bool IsHeld { get; set; } = true;

        public int Needed => Together ? _config.Pours : _config.PoursAlone;
        public int RightIndex => _right;
        public float RightBearing => _moulds[_right];

        /// <summary>The right mould was filled long ago.</summary>
        public void Restore()
        {
            Metal = 0f;
            PouringInto = -1;
            Poured = Needed;
            IsCast = true;
        }

        /// <summary>A blow sends it on.</summary>
        /// <param name="along">How much of the blow goes along the ring: 1 anticlockwise, -1 clockwise.</param>
        /// <returns>False while it pours.</returns>
        public bool Strike(float along, bool heavy)
        {
            if (PouringInto >= 0)
            {
                return false;
            }

            float share = Mathf.Sign(along) * Mathf.Lerp(LeastShare, 1f, Mathf.Abs(along));
            Spin = Mathf.Clamp(Spin + share * (heavy ? _config.HeavyPush : _config.LightPush), -_config.FastestSpin, _config.FastestSpin);
            _still = 0f;
            return true;
        }

        public LadleEvent Tick(float deltaTime)
        {
            IsFilling = false;
            if (PouringInto >= 0)
            {
                // A mould of the wrong shape needs nobody to be spoiled.
                if (!IsHeld && PouringInto == _right)
                {
                    return LadleEvent.None;
                }

                Metal = Mathf.Max(0f, Metal - deltaTime / _config.PourTime);
                return Metal > 0f ? LadleEvent.None : Finish();
            }

            float brake = Together ? 1f : _config.AloneBrake;
            Spin *= Mathf.Exp(-_config.Friction * brake * deltaTime);
            Spin = Mathf.MoveTowards(Spin, 0f, _config.Drag * brake * deltaTime);
            Bearing = Mathf.Repeat(Bearing + Spin * deltaTime, 360f);
            if (IsCast || Mathf.Abs(Spin) > _config.SettleSpeed || !IsWanted(out float place, out int mould))
            {
                _still = 0f;
                return LadleEvent.None;
            }

            Spin = Mathf.MoveTowards(Spin, 0f, _config.SettleSpeed * 2f * deltaTime);
            Bearing = Mathf.Repeat(Mathf.MoveTowardsAngle(Bearing, place, _config.SettlePull * deltaTime), 360f);
            if (Spin != 0f || Mathf.Abs(Mathf.DeltaAngle(Bearing, place)) > 0.5f)
            {
                return LadleEvent.None;
            }

            if (!IsHeld && (mould < 0 || mould == _right))
            {
                return LadleEvent.None;
            }

            if (mould < 0)
            {
                IsFilling = true;
                Metal = Mathf.Min(1f, Metal + deltaTime / _config.FillTime);
                return Metal < 1f ? LadleEvent.None : LadleEvent.Filled;
            }

            _still += deltaTime;
            if (_still < _config.PourDelay)
            {
                return LadleEvent.None;
            }

            _still = 0f;
            PouringInto = mould;
            return LadleEvent.Tips;
        }

        /// <summary>Whether something beside it wants it: the tap until it is full, then any of the moulds.</summary>
        bool IsWanted(out float place, out int mould)
        {
            mould = -1;
            place = _tap;
            if (Metal < 1f)
            {
                return Mathf.Abs(Mathf.DeltaAngle(Bearing, _tap)) <= _config.SettleAngle;
            }

            for (int i = 0; i < _moulds.Length; i++)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(Bearing, _moulds[i])) <= (i == _right ? _config.SettleAngle : _config.WrongAngle))
                {
                    mould = i;
                    place = _moulds[i];
                    return true;
                }
            }

            return false;
        }

        LadleEvent Finish()
        {
            bool right = PouringInto == _right;
            PouringInto = -1;
            if (!right)
            {
                return LadleEvent.Spoiled;
            }

            Poured++;
            IsCast = Poured >= Needed;
            return IsCast ? LadleEvent.Cast : LadleEvent.Poured;
        }
    }
}
