using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    /// <summary>One player as the way out sees them.</summary>
    public readonly struct Traveller
    {
        public Traveller(Vector3 position, bool alive = true, bool connected = true)
        {
            Position = position;
            Alive = alive;
            Connected = connected;
        }

        public Vector3 Position { get; }
        public bool Alive { get; }

        /// <summary>False when their controller is gone: nobody waits for a player who can't walk.</summary>
        public bool Connected { get; }
    }

    public enum GatePhase
    {
        /// <summary>Nobody is at the way out.</summary>
        Empty,

        /// <summary>Someone is here and someone is missing (<see cref="StageGate.Missing"/>).</summary>
        Waiting,

        /// <summary>Everyone is here; leaving in a moment unless someone steps back.</summary>
        Gathered,

        /// <summary>Gone. Stays so until <see cref="StageGate.Rearm"/>.</summary>
        Left,
    }

    /// <summary>
    /// The way out of a stage: leaves once every player has stood in it together for a moment. Stepping back out is always
    /// allowed until then, and nobody is pulled along: a missing partner is named, not moved. Engine-free for tests.
    /// </summary>
    public sealed class StageGate
    {
        readonly Rect _area;
        readonly float _hold;
        readonly List<int> _missing = new List<int>();
        float _held;
        bool _mustClear;

        /// <param name="area">Footprint, (x, z).</param>
        /// <param name="hold">Seconds everyone stays inside before it leaves.</param>
        public StageGate(Rect area, float hold)
        {
            _area = area;
            _hold = hold;
        }

        public GatePhase Phase { get; private set; }

        /// <summary>Who everyone is waiting for (player indices).</summary>
        public IReadOnlyList<int> Missing => _missing;

        public bool Contains(Vector3 position) => _area.Contains(new Vector2(position.x, position.z));

        /// <summary>Advances the gate. True on the one tick the party leaves.</summary>
        public bool Tick(IReadOnlyList<Traveller> party, float deltaTime)
        {
            if (Phase == GatePhase.Left)
            {
                return false;
            }

            _missing.Clear();
            bool anyone = false;
            for (int i = 0; i < party.Count; i++)
            {
                bool here = party[i].Alive && Contains(party[i].Position);
                anyone |= here && party[i].Connected;
                if (!here && party[i].Connected)
                {
                    _missing.Add(i);
                }
            }

            if (_mustClear)
            {
                _mustClear = anyone;
            }

            if (!anyone || _mustClear)
            {
                _held = 0f;
                _missing.Clear();
                Phase = GatePhase.Empty;
                return false;
            }

            if (_missing.Count > 0)
            {
                _held = 0f;
                Phase = GatePhase.Waiting;
                return false;
            }

            Phase = GatePhase.Gathered;
            _held += deltaTime;
            if (_held < _hold)
            {
                return false;
            }

            Phase = GatePhase.Left;
            return true;
        }

        /// <summary>The way on failed: opens again, once everyone has stepped out of it.</summary>
        public void Rearm()
        {
            Phase = GatePhase.Empty;
            _held = 0f;
            _mustClear = true;
        }
    }
}
