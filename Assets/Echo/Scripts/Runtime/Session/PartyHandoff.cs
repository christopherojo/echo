using System.Collections.Generic;
using Echo.Echoes;
using Echo.Player;
using Echo.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Session
{
    /// <summary>One player as they arrive in a stage.</summary>
    public sealed class PartyMember
    {
        /// <summary>Null: start fresh (a player who joined after arriving, or came through dead).</summary>
        public float? Health;

        /// <summary>Echo charge parts; null: start fresh.</summary>
        public int? EchoParts;

        public List<InputDevice> Devices = new List<InputDevice>();
    }

    /// <summary>The party as it entered a stage: who plays on which devices, their health and echoes, and the shards they carry.</summary>
    public sealed class PartyState
    {
        public PartyState(string stage, int shards)
        {
            Stage = stage;
            Shards = shards;
        }

        public string Stage { get; }

        /// <summary>Crown shards carried in.</summary>
        public int Shards { get; }

        public List<PartyMember> Members { get; } = new List<PartyMember>();

        /// <summary>Keeps the record's players and devices as they are now, so a restart brings back today's party.</summary>
        public void Follow(PlayerDeviceRoster roster)
        {
            while (Members.Count > roster.PlayerCount)
            {
                Members.RemoveAt(Members.Count - 1);
            }

            for (int i = 0; i < roster.PlayerCount; i++)
            {
                if (i >= Members.Count)
                {
                    Members.Add(new PartyMember());
                }

                Members[i].Devices = new List<InputDevice>(roster.DevicesFor(i));
            }
        }
    }

    /// <summary>
    /// Carries the party from one stage's scene to the next. The record stays after arriving: restarting that stage starts
    /// from it again, without replaying the way there. Kept in memory only; the title screen forgets it.
    /// </summary>
    public static class PartyHandoff
    {
        public static PartyState Current { get; private set; }

        public static void Set(PartyState state)
        {
            Current = state;
            if (state != null)
            {
                JourneySave.OnPartyHandoff(state.Stage);
            }
        }

        /// <summary>
        /// Whoever is to start this stage, by the devices of each of them: two begin it together. One alone needs no record,
        /// for they start with everything that is plugged in.
        /// </summary>
        public static void SetOut(string stage, IReadOnlyList<IReadOnlyList<InputDevice>> seats)
        {
            if (seats == null || seats.Count < 2)
            {
                Clear();
                return;
            }

            var state = new PartyState(stage, 0);
            foreach (IReadOnlyList<InputDevice> devices in seats)
            {
                state.Members.Add(new PartyMember { Devices = new List<InputDevice>(devices) });
            }

            Set(state);
        }

        /// <summary>The party that entered this stage, or null when it was started some other way.</summary>
        public static PartyState For(string stage) => Current != null && Current.Stage == stage ? Current : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Current = null;
        }

        public static PartyState Capture(string stage, IReadOnlyList<PlayerController> players, int shards)
        {
            var state = new PartyState(stage, shards);
            foreach (PlayerController player in players)
            {
                var member = new PartyMember { Devices = new List<InputDevice>(player.InputSource.Devices) };
                if (!player.IsDead)
                {
                    member.Health = player.Life.Health.Current;
                }

                if (player.TryGetComponent(out EchoCaster caster))
                {
                    member.EchoParts = caster.Charges.Parts;
                }

                state.Members.Add(member);
            }

            return state;
        }
    }
}
