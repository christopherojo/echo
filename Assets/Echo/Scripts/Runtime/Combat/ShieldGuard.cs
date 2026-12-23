using System;
using UnityEngine;

namespace Echo.Combat
{
    public enum GuardResult
    {
        /// <summary>The blow lands on whoever holds the shield.</summary>
        Through,

        Blocked,

        /// <summary>A heavy blow it stopped, but that cracked it.</summary>
        Cracked,

        /// <summary>The heavy blow that broke it. The next one gets through.</summary>
        Broken,
    }

    /// <summary>
    /// One shield, engine-free: it stops blows from the side it faces, breaks after enough heavy ones, and is whole again a
    /// while later.
    /// </summary>
    public sealed class ShieldGuard
    {
        readonly ShieldConfig _config;
        float _brokenFor;

        public ShieldGuard(ShieldConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
        }

        /// <summary>Heavy blows taken since it was last whole.</summary>
        public int Cracks { get; private set; }

        public bool IsBroken => _brokenFor > 0f;

        /// <summary>0 when whole, 1 when broken.</summary>
        public float Damage => IsBroken ? 1f : (float)Cracks / _config.HeaviesToBreak;

        /// <param name="facing">Horizontal direction the shield faces (x, z).</param>
        /// <param name="blow">Horizontal direction the blow travels (x, z).</param>
        public GuardResult Take(Vector2 facing, Vector2 blow, bool heavy)
        {
            if (IsBroken || !FacingGuard.Stops(facing, blow, _config.Cover))
            {
                return GuardResult.Through;
            }

            if (!heavy)
            {
                return GuardResult.Blocked;
            }

            Cracks++;
            if (Cracks < _config.HeaviesToBreak)
            {
                return GuardResult.Cracked;
            }

            Break();
            return GuardResult.Broken;
        }

        /// <summary>Drops it at once, however many blows it had taken.</summary>
        public void Break()
        {
            Cracks = 0;
            _brokenFor = _config.BrokenTime;
        }

        public void Tick(float deltaTime)
        {
            _brokenFor = Mathf.Max(0f, _brokenFor - deltaTime);
        }
    }
}
