using System;
using System.Collections.Generic;
using Echo.Session;
using UnityEngine;

namespace Echo.Progression
{
    /// <summary>One thing of a stage that was done, and how far (<see cref="Echo.Level.IStageWork"/>).</summary>
    [Serializable]
    public sealed class SavedWork
    {
        public string Id;
        public int Done;
    }

    /// <summary>What one of them had when the party rested: health as a share, echo in parts, flasks. A new try gives it back.</summary>
    [Serializable]
    public sealed class SavedRest
    {
        public float Health;
        public int Echo;
        public int Flasks;

        /// <summary>The same, but no less than this: nobody begins a new try with next to nothing (N393).</summary>
        public SavedRest AtLeast(float health, int flasks) => OrBetter(new SavedRest { Health = health, Flasks = flasks });

        /// <summary>The more of each.</summary>
        public SavedRest OrBetter(SavedRest other) => new SavedRest
        {
            Health = Math.Max(Health, other.Health),
            Echo = Math.Max(Echo, other.Echo),
            Flasks = Math.Max(Flasks, other.Flasks),
        };
    }

    /// <summary>
    /// The last checkpoint of the journey, in the stage the journey stands at: where the party comes back to and what of the
    /// stage was done by then. Plain data, so that it can lie in the save.
    /// </summary>
    [Serializable]
    public sealed class SavedCheckpoint
    {
        /// <summary>False: none was lit yet, the stage begins at its beginning.</summary>
        public bool Lit;

        public int Order;
        public Vector3 Position;

        /// <summary>The way whoever lit it was going (degrees round the upright axis).</summary>
        public float Yaw;

        public List<SavedWork> Works = new List<SavedWork>();

        /// <summary>What each of them had done in this stage, for the page at its end.</summary>
        public List<PlayerTally> Players = new List<PlayerTally>();

        /// <summary>What each of them had there. Older saves have none: they begin with everything.</summary>
        public List<SavedRest> Rests = new List<SavedRest>();

        /// <summary>Not from a save, but the beginning of this boss fight: the party stands exactly there, and what is done is written there.</summary>
        [NonSerialized] public BossStart Boss;

        /// <summary>Whether it can be used: a file somebody broke must not put anybody into nowhere.</summary>
        public bool IsWhole => Lit && Order >= 0 && IsNumber(Position.x) && IsNumber(Position.y) && IsNumber(Position.z) && IsNumber(Yaw);

        public void Sanitize()
        {
            Works ??= new List<SavedWork>();
            Players ??= new List<PlayerTally>();
            Rests ??= new List<SavedRest>();
            foreach (SavedRest rest in Rests)
            {
                // Nobody begins with nothing, whatever the file says.
                rest.Health = IsNumber(rest.Health) ? Math.Max(0.01f, Math.Min(1f, rest.Health)) : 1f;
            }

            Works.RemoveAll(work => work == null || string.IsNullOrEmpty(work.Id) || work.Done == 0);
            if (!IsWhole)
            {
                Lit = false;
                Works.Clear();
                Players.Clear();
                Rests.Clear();
            }
        }

        public SavedCheckpoint Copy()
        {
            var copy = new SavedCheckpoint { Lit = Lit, Order = Order, Position = Position, Yaw = Yaw, Boss = Boss };
            foreach (SavedWork work in Works)
            {
                copy.Works.Add(new SavedWork { Id = work.Id, Done = work.Done });
            }

            foreach (PlayerTally player in Players)
            {
                copy.Players.Add(player.Copy());
            }

            foreach (SavedRest rest in Rests)
            {
                copy.Rests.Add(rest.OrBetter(rest));
            }

            return copy;
        }

        static bool IsNumber(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
