using System;
using System.Collections.Generic;
using Echo.Enemies;
using Echo.Player;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>Every small foe that can fight on open ground, for the endless arena and for whoever practises.</summary>
    [CreateAssetMenu(menuName = "Echo/Foe List", fileName = "Foes")]
    public sealed class FoeList : ScriptableObject
    {
        [Serializable]
        public sealed class Foe
        {
            [Tooltip("What it is called where foes are chosen.")]
            public string Name;

            public Enemy Prefab;

            [Tooltip("How much of a wave it is worth: 1 a Lunger, up to 4.")]
            [Range(1, 4)] public int Weight = 1;

            [Tooltip("The first wave of the endless arena it can come in.")]
            [Min(1)] public int FromWave = 1;

            [Tooltip("It strikes from afar: never more than two of these at a time.")]
            public bool Shoots;

            [Tooltip("So many of it at a time (0: any number).")]
            [Min(0)] public int Most;
        }

        [SerializeField] Foe[] _foes = Array.Empty<Foe>();

        /// <summary>One that has no legs comes up so far from whoever is nearest (m); a trap, so far ahead of them.</summary>
        const float RootedAway = 7f, TrapAway = 5f;

        /// <summary>It needs so much room (m, a half), and ground no steeper than this (the y of its normal).</summary>
        const float Room = 0.8f, Level = 0.94f;

        /// <summary>Where it looks for a place: toward where it was called to, then further and further round them (degrees).</summary>
        static readonly float[] Ways = { 0f, 30f, -30f, 60f, -60f, 95f, -95f, 135f, -135f, 180f };

        public IReadOnlyList<Foe> Foes => _foes;

        /// <summary>
        /// Brings one of them: out of the ground in a puff of light, looking at whoever is nearest and after them from the start. What
        /// stands rooted would never reach anybody from <paramref name="at"/>; it comes up on that side of them instead, where it can.
        /// </summary>
        public static Enemy Call(Foe foe, Vector3 at, IReadOnlyList<PlayerController> players)
        {
            PlayerController near = Nearest(at, players);
            if (near != null && IsRooted(foe.Prefab))
            {
                at = Planted(foe.Prefab.Config is SnarebloomConfig ? TrapAway : RootedAway, at, near.transform.position);
            }

            Vector3 way = near != null ? near.transform.position - at : Vector3.back;
            way.y = 0f;
            Enemy one = Instantiate(foe.Prefab, at, way.sqrMagnitude > 0.01f ? Quaternion.LookRotation(way) : Quaternion.identity);
            one.name = foe.Prefab.name;
            one.Initialize(players, alert: true, pendingArrival: true);
            one.BeginArrival();
            return one;
        }

        public static bool IsRooted(Enemy prefab) => prefab.Config.MoveSpeed <= 0f;

        static PlayerController Nearest(Vector3 at, IReadOnlyList<PlayerController> players)
        {
            PlayerController nearest = null;
            foreach (PlayerController player in players)
            {
                if (player != null && !player.IsDead
                    && (nearest == null || (player.transform.position - at).sqrMagnitude < (nearest.transform.position - at).sqrMagnitude))
                {
                    nearest = player;
                }
            }

            return nearest;
        }

        static Vector3 Planted(float away, Vector3 called, Vector3 player)
        {
            Vector3 way = called - player;
            way.y = 0f;
            way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward;
            foreach (float angle in Ways)
            {
                Vector3 there = player + Quaternion.Euler(0f, angle, 0f) * way * away;
                if (Physics.Raycast(there + Vector3.up * 2.5f, Vector3.down, out RaycastHit ground, 5f, ~0, QueryTriggerInteraction.Ignore)
                    && ground.normal.y > Level && Mathf.Abs(ground.point.y - player.y) < 1.2f
                    && !Physics.CheckCapsule(ground.point + Vector3.up * (Room + 0.25f), ground.point + Vector3.up * (Room + 1f), Room, ~0, QueryTriggerInteraction.Ignore))
                {
                    return ground.point;
                }
            }

            return called;
        }
    }
}
