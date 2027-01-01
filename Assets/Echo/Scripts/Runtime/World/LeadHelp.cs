using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The Buried Pass: he goes ahead through the snow with his lamp, up to where the wind begins. Drifts on the way melt before it, and
    /// there is some healing in each. He waits for the last of the party, and where guards still stand.
    /// </summary>
    public sealed class LeadHelp : FriendHelp
    {
        static readonly Color Water = new Color(0.72f, 0.86f, 1f);

        [SerializeField] Vector3[] _way = new Vector3[0];

        [Tooltip("Heaps of snow on his way.")]
        [SerializeField] Transform[] _drifts = new Transform[0];

        float[] _melts;
        Vector3[] _sizes;
        readonly List<Vector3> _party = new List<Vector3>(4);
        int _next;

        /// <summary>So many drifts are gone.</summary>
        public int Melted { get; private set; }

        void Awake()
        {
            _melts = new float[_drifts.Length];
            _sizes = Array.ConvertAll(_drifts, drift => drift.localScale);
        }

        public override bool Help(float time, float dt)
        {
            Vector3 here = Friend.transform.position, player = By.Nearest(here, out float behind);
            if (_next >= _way.Length)
            {
                IsGiven = true;
                return behind > 30f || Friend.TurnTo(player, dt, 12f);
            }

            Vector3 ahead = Vector3.MoveTowards(here, _way[_next], 3f);
            float last = LastBehind(here, _way[_way.Length - 1]);
            if (Mathf.Max(behind, last) > By.Config.LeadAhead || Lamplighter.AnyFoe(ahead, By.Config.LeadFoes, onlyAwake: false))
            {
                Friend.Play("LampUp", fade: 0.35f);
            }
            else if (Friend.GoTo(_way[_next], LanternFriend.StrideSpeed, dt, Physics.DefaultRaycastLayers))
            {
                _next++;
            }

            return false;
        }

        float LastBehind(Vector3 here, Vector3 end)
        {
            _party.Clear();
            foreach (PlayerController player in By.Players)
            {
                if (player != null && !player.IsDead)
                {
                    _party.Add(player.transform.position);
                }
            }

            return LastBehind(here, end, _party, By.Config.LeadLast);
        }

        /// <summary>
        /// How far behind him the last of them is, on the ground (m); 0 when nobody is. Whoever is nearer to the end of his way than he
        /// is, or farther off than <paramref name="within"/>, doesn't count.
        /// </summary>
        public static float LastBehind(Vector3 here, Vector3 end, IReadOnlyList<Vector3> party, float within)
        {
            float last = 0f, left = Level(end - here);
            for (int i = 0; i < party.Count; i++)
            {
                float off = Level(party[i] - here);
                if (off > last && off <= within && Level(end - party[i]) > left)
                {
                    last = off;
                }
            }

            return last;
        }

        static float Level(Vector3 way) => new Vector2(way.x, way.z).magnitude;

        /// <summary>He stands where he led them, and the snow on the way there is gone.</summary>
        public override void Restore()
        {
            base.Restore();
            _next = _way.Length;
            if (_way.Length > 0)
            {
                Vector3 end = _way[_way.Length - 1];
                bool onGround = Physics.Raycast(end + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                Friend.transform.position = onGround ? hit.point : end;
            }

            Melted = _drifts.Length;
            for (int i = 0; i < _drifts.Length; i++)
            {
                _melts[i] = 1f;
                _drifts[i].gameObject.SetActive(false);
            }
        }

        public override void Go(float dt)
        {
            for (int i = 0; i < _drifts.Length; i++)
            {
                Vector3 off = _drifts[i].position - Friend.transform.position;
                bool isNear = By.Phase == VisitPhase.Helps && new Vector2(off.x, off.z).magnitude < By.Config.MeltReach;
                if (_melts[i] < 1f && (_melts[i] > 0f || isNear))
                {
                    Melt(i, dt);
                }
            }
        }

        void Melt(int i, float dt)
        {
            Transform drift = _drifts[i];
            if (_melts[i] <= 0f)
            {
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, drift.position + Vector3.up * 0.5f, Vector3.up, Water, Color.white, 20, 3.4f, 0.12f);
                SoundPlayer.PlayCue(lib => lib.HealthMote, volume: 0.6f, worldPos: drift.position);
                Gift(drift.position, health: true, flask: false);
            }

            _melts[i] = Mathf.Min(1f, _melts[i] + dt / By.Config.MeltTime);
            float left = 1f - _melts[i] * _melts[i];
            drift.localScale = Vector3.Scale(_sizes[i], new Vector3(0.7f + 0.3f * left, 0.02f + 0.98f * left, 0.7f + 0.3f * left));
            if (_melts[i] >= 1f)
            {
                Melted++;
                drift.gameObject.SetActive(false);
            }
        }
    }
}
