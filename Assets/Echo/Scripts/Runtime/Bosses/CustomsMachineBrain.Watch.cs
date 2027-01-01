using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>How the machine was opened. The same way again and again gives less each time.</summary>
    public enum MachineOpening
    {
        None,
        Bell,
        EchoBell,
        Parry,
        Relay,
        Break,
        Topple,
        Lure,

        /// <summary>Echoes have worn it down.</summary>
        Strain,
    }

    /// <summary>What the machine knows about the players: who waits with a raised sword, who holds its eye, and which way in they always take.</summary>
    public sealed partial class CustomsMachineBrain
    {
        sealed class Stance
        {
            public bool Charging;

            /// <summary>How long it has watched them hold a heavy blow (s).</summary>
            public float Seen;
            public float SinceCharge;
            public Vector2 At;
            public float Still;
            public float Beside;

            /// <summary>How long none of its attacks has been for them (s).</summary>
            public float LeftAlone;
            public bool Drinks;
        }

        const float WatchAngle = 80f;

        readonly Dictionary<int, Stance> _stances = new Dictionary<int, Stance>();
        int _eyeId;
        float _eye;
        int _living;
        MachineOpening _lastOpening;
        int _repeats;

        /// <summary>Against two it fights another way: see <see cref="CustomsMachineBrain"/>'s party half.</summary>
        public bool HasPair => _living >= 2;

        /// <summary>Whoever struck its shield last and still has its eye; -1 for nobody.</summary>
        public int EyeId => _eye > 0f ? _eyeId : -1;

        /// <summary>How it was opened last, and how often in a row that way.</summary>
        public MachineOpening LastOpening => _lastOpening;
        public int Repeats => _repeats;

        /// <summary>It has seen its target wait with a raised sword, and sets its shield for it.</summary>
        public bool IsWary => Phase == MachinePhase.Guarding && HoldsCharge(_targetId);

        /// <summary>Before each tick: is this player holding a heavy blow back?</summary>
        public void Watch(int id, bool charging) => StanceOf(id).Charging = charging;

        /// <summary>They stand there with a charged sword, and it knows.</summary>
        public bool HoldsCharge(int id) => _stances.TryGetValue(id, out Stance stance) && stance.Charging && stance.Seen >= _config.NoticeCharge;

        /// <summary>They have been standing in one place for long.</summary>
        public bool StandsAbout(int id) => _stances.TryGetValue(id, out Stance stance) && stance.Still >= _config.NoticeStill;

        /// <summary>
        /// Whether its shield is set for this player's blow, which then leaves no crack: one it has watched being charged, or a smash
        /// out of the air. It can only watch whom it faces, so a partner or an echo that has its eye makes room for either.
        /// </summary>
        public bool Reads(int id, bool plunging)
        {
            if (id != _targetId || Phase != MachinePhase.Guarding && Phase != MachinePhase.Jabbing)
            {
                return false;
            }

            return plunging || _stances.TryGetValue(id, out Stance stance) && stance.Seen >= _config.NoticeCharge;
        }

        /// <summary>A blow rang on its shield. It keeps facing whoever that was, player or echo.</summary>
        public void Provoke(int id)
        {
            _eyeId = id;
            _eye = _config.EyeTime;
        }

        /// <summary>Opens it. Won the same way as last time, the opening is shorter.</summary>
        /// <returns>False if it can't be opened now.</returns>
        public bool Open(MachineOpening how, float seconds)
        {
            if (Phase == MachinePhase.Asleep || Phase == MachinePhase.Down)
            {
                return false;
            }

            Expose(seconds * Remember(how));
            GiveRoom(how);
            return true;
        }

        /// <summary>Notes the way in and says how much it still gives (0 to 1).</summary>
        float Remember(MachineOpening how)
        {
            _repeats = how == _lastOpening ? _repeats + 1 : 0;
            _lastOpening = how;
            float[] shares = _config.RepeatShare;
            return shares == null || shares.Length == 0 ? 1f : Mathf.Clamp01(shares[Mathf.Min(_repeats, shares.Length - 1)]);
        }

        Stance StanceOf(int id)
        {
            if (!_stances.TryGetValue(id, out Stance stance))
            {
                stance = new Stance();
                _stances.Add(id, stance);
            }

            return stance;
        }

        /// <summary>The attack it makes now is for this player.</summary>
        bool Means(int id)
        {
            switch (Phase)
            {
                case MachinePhase.SideBlow:
                    return id == SideTargetId;
                case MachinePhase.ThrowWindup:
                case MachinePhase.Thrown:
                    return id == _throwAt || id == _passTo;
                case MachinePhase.Bashing:
                case MachinePhase.Jabbing:
                case MachinePhase.Slamming:
                case MachinePhase.Furrow:
                case MachinePhase.ChargeWindup:
                case MachinePhase.Charging:
                    return id == _targetId;
                default:
                    return false;
            }
        }

        /// <summary>Against three or four it goes by who has had the least of it; one of two is simply the other one.</summary>
        bool LeftLonger(int id, int than) => _living > 2 && StanceOf(id).LeftAlone > StanceOf(than).LeftAlone;

        void ForgetPlayers()
        {
            _stances.Clear();
            _eyeId = -1;
            _eye = 0f;
            _living = 0;
            _lastOpening = MachineOpening.None;
            _repeats = 0;
        }

        void TickWatch(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _eye = Mathf.Max(0f, _eye - deltaTime);
            _living = 0;
            bool watches = Phase == MachinePhase.Guarding || Phase == MachinePhase.Jabbing;
            foreach (BossTarget player in players)
            {
                if (player.Id >= EchoIdOffset)
                {
                    continue;
                }

                Stance stance = StanceOf(player.Id);
                if (!player.Alive)
                {
                    stance.Charging = false;
                    stance.Seen = stance.Still = stance.Beside = stance.LeftAlone = 0f;
                    continue;
                }

                _living++;
                if (player.Drinking && !stance.Drinks && _dice.NextDouble() < _config.DrinkAnswer)
                {
                    // It turns to them, and rushes them if they are not at arm's length (N416).
                    Provoke(player.Id);
                    _chargeCooldown = 0f;
                }

                stance.Drinks = player.Drinking;
                stance.LeftAlone = Means(player.Id) ? 0f : stance.LeftAlone + deltaTime;
                Vector2 at = Flat(player.Position);
                Vector2 offset = at - Position;
                bool inSight = offset.sqrMagnitude < 0.01f || Vector2.Angle(Facing, offset) <= WatchAngle;
                if (stance.Charging)
                {
                    stance.Seen += watches && inSight ? deltaTime : 0f;
                    stance.SinceCharge = 0f;
                }
                else
                {
                    stance.SinceCharge += deltaTime;
                    if (stance.SinceCharge > _config.RemembersCharge)
                    {
                        stance.Seen = 0f;
                    }
                }

                if ((at - stance.At).magnitude > _config.StillRadius)
                {
                    stance.At = at;
                    stance.Still = 0f;
                }
                else if (Phase == MachinePhase.Guarding)
                {
                    stance.Still += deltaTime;
                }

                bool beside = offset.magnitude <= _config.SideReach && Vector2.Angle(Facing, offset) >= _config.SideFrom;
                stance.Beside = beside ? stance.Beside + deltaTime : 0f;
            }
        }
    }
}
