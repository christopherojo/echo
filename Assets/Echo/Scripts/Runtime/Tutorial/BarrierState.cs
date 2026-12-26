using System;
using System.Collections.Generic;
using Echo.Combat;

namespace Echo.Tutorial
{
    /// <summary>The least a blow has to be to do anything to a thing in the way.</summary>
    public enum BlowNeeded
    {
        Any,
        Heavy,
        ChargedHeavy,
    }

    public enum BlowAnswer
    {
        /// <summary>It is broken already.</summary>
        Nothing,

        /// <summary>Too weak: the blade rings off it.</summary>
        Bounced,

        /// <summary>Strong enough, but this player has done their part; what is left is their partner's.</summary>
        NotYours,
        Cracked,
        Broken,
    }

    /// <summary>
    /// How a thing in the way answers the blows it gets. Each player owes it blows of their own; until it is told who plays, it
    /// takes them from anybody.
    /// </summary>
    public sealed class BarrierState
    {
        readonly BlowNeeded _needs;
        readonly int _each;
        readonly PupilParts _parts = new PupilParts();

        /// <param name="blows">How many good blows it takes from each player.</param>
        public BarrierState(BlowNeeded needs, int blows)
        {
            _needs = needs;
            _each = Math.Max(1, blows);
        }

        public int Blows => _each * _parts.Pupils;

        /// <summary>How many good ones it has had.</summary>
        public int Taken => _parts.Sum;

        public bool IsBroken { get; private set; }

        public bool HasDone(int player) => IsBroken || _parts.Of(player) >= _each;

        /// <summary>Who plays now. True when that was all that was missing: the one who still owed a blow has left.</summary>
        public bool SetPupils(IReadOnlyList<int> players)
        {
            if (IsBroken || !_parts.SetPupils(players) || Taken == 0 || !_parts.AllAt(_each))
            {
                return false;
            }

            IsBroken = true;
            return true;
        }

        /// <summary>It was broken long ago.</summary>
        public void Finish() => IsBroken = true;

        public BlowAnswer Strike(in HitInfo hit)
        {
            if (IsBroken)
            {
                return BlowAnswer.Nothing;
            }

            if (!IsEnough(_needs, hit))
            {
                return BlowAnswer.Bounced;
            }

            if (!_parts.Add(hit.AttackerIndex, _each))
            {
                return BlowAnswer.NotYours;
            }

            IsBroken = _parts.AllAt(_each);
            return IsBroken ? BlowAnswer.Broken : BlowAnswer.Cracked;
        }

        public static bool IsEnough(BlowNeeded needs, in HitInfo hit)
        {
            switch (needs)
            {
                case BlowNeeded.Heavy:
                    return hit.IsHeavy;
                case BlowNeeded.ChargedHeavy:
                    return hit.Kind == AttackKind.Heavy && hit.ChargeLevel >= 1;
                default:
                    return true;
            }
        }
    }
}
