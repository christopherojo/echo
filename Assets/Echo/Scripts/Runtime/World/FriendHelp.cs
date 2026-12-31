using System.Collections.Generic;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.World
{
    /// <summary>What the friend does for the party in one stage. <see cref="Lamplighter"/> says when.</summary>
    public abstract class FriendHelp : MonoBehaviour
    {
        static readonly Color Spark = new Color(1f, 0.78f, 0.36f);

        protected Lamplighter By { get; private set; }
        protected LanternFriend Friend => By.Friend;

        /// <summary>What he helps with is there.</summary>
        public bool IsGiven { get; protected set; }

        /// <summary>The clip he stays in when all is done.</summary>
        public virtual string Rest => "LampUp";

        public void Take(Lamplighter by) => By = by;

        /// <summary>He helps, every frame until it returns true.</summary>
        /// <param name="time">Since he began (s), 0 in the first frame.</param>
        public abstract bool Help(float time, float dt);

        /// <summary>He helped long ago: what came of it is there, without him doing it again.</summary>
        public virtual void Restore() => IsGiven = true;

        /// <summary>What goes on by itself, from the beginning of the stage to its end.</summary>
        public virtual void Go(float dt)
        {
        }

        /// <summary>Something for every living player, out of here: healing, and a drink for the flask if they lack one.</summary>
        protected void Gift(Vector3 from, bool health, bool flask)
        {
            IReadOnlyList<PlayerController> players = By.Players;
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                if (health)
                {
                    HealthOrb.SpawnSingle(from, EchoFlaskLink.Load().HealthOrbHeal, players);
                }

                if (flask)
                {
                    FlaskPickup.Spawn(from, players, once: true);
                }
            }
        }

        protected static void Sparks(Vector3 at, int count = 22) => ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, Vector3.up, Spark, Color.white, count, 4.4f, 0.12f);
    }
}
