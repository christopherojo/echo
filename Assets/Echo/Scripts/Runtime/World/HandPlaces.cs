using System;
using System.Collections.Generic;
using Echo.Player;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Several places of which each wants one pair of hands, engine-free: who has which. Whoever has one keeps it until they step
    /// away, and nobody has two of them.
    /// </summary>
    public sealed class HandPlaces
    {
        public const int Nobody = -1;

        readonly int[] _holders;

        public HandPlaces(int most)
        {
            _holders = new int[most];
            Clear();
        }

        public int Most => _holders.Length;

        /// <summary>How many of them want somebody at the moment.</summary>
        public int Wanted { get; private set; }
        public int Held { get; private set; }

        /// <summary>Everybody who is wanted is there. Where nobody is wanted that is always so.</summary>
        public bool AreAllHeld => Held >= Wanted;

        /// <summary>Who has it, or <see cref="Nobody"/>.</summary>
        public int HolderOf(int place) => _holders[place];

        /// <param name="wanted">The first so many places want somebody.</param>
        /// <param name="people">How many might come. Whoever lies on the ground is at no place.</param>
        /// <param name="isAt">Whether somebody (first) is at a place (second).</param>
        public void Tick(int wanted, int people, Func<int, int, bool> isAt)
        {
            Wanted = Mathf.Clamp(wanted, 0, _holders.Length);
            Held = 0;
            for (int place = 0; place < _holders.Length; place++)
            {
                int holder = _holders[place];
                if (holder != Nobody && (place >= Wanted || holder >= people || !isAt(holder, place)))
                {
                    _holders[place] = Nobody;
                }
            }

            for (int place = 0; place < Wanted; place++)
            {
                for (int one = 0; one < people && _holders[place] == Nobody; one++)
                {
                    if (Array.IndexOf(_holders, one) < 0 && isAt(one, place))
                    {
                        _holders[place] = one;
                    }
                }

                Held += _holders[place] == Nobody ? 0 : 1;
            }
        }

        public void Clear()
        {
            Wanted = Held = 0;
            for (int i = 0; i < _holders.Length; i++)
            {
                _holders[i] = Nobody;
            }
        }

        /// <summary>How many of the party stand on their feet. What needs more hands than two asks this, so that nothing waits for somebody who can't come.</summary>
        public static int Standing(IReadOnlyList<PlayerController> players)
        {
            int standing = 0;
            foreach (PlayerController player in players)
            {
                standing += player != null && !player.IsDead ? 1 : 0;
            }

            return standing;
        }

        /// <summary>
        /// What is left for the others once so many have their hands full. One and two are never asked: for them everything goes as it
        /// always did.
        /// </summary>
        public static int LeftOver(int standing, int busy) => standing > 2 ? Mathf.Max(0, standing - busy) : 0;
    }
}
