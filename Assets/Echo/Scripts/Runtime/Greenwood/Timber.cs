using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>
    /// Wood too hard for a sword: only a woodcutter's stroke goes into it, one cut per stroke, wherever his blade passes one of its
    /// points while he is after somebody. The party has to stand so that he swings through it, and two of them have to bring him, or
    /// both of him, to either side of it (<see cref="TimberCuts"/>). What was cut stays cut, also after a wipe.
    /// </summary>
    public sealed class Timber : MonoBehaviour, IStageWork, IRiddle
    {
        static readonly Color Pale = new Color(0.98f, 0.9f, 0.74f), Heart = new Color(0.86f, 0.62f, 0.4f), Brass = new Color(1f, 0.8f, 0.36f);

        /// <summary>He stands before its middle rather than to one side of it (m).</summary>
        const float Middle = 0.3f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] GreenwoodConfig _config;

        [Tooltip("The banded cedar rather than the gate's bar.")]
        [SerializeField] bool _isTree;

        [Tooltip("Where a stroke counts, at the height of the cut (world space).")]
        [SerializeField] Vector3[] _points = Array.Empty<Vector3>();
        [SerializeField] Material _debrisMaterial;

        [Tooltip("From its first half to its second.")]
        [SerializeField] Vector3 _across = Vector3.right;

        [Tooltip("The notches: the first cut of the first half, the first of the second, the second of the first ... Switched off until then.")]
        [SerializeField] GameObject[] _notches = Array.Empty<GameObject>();

        readonly Dictionary<Woodcutter, int> _met = new Dictionary<Woodcutter, int>();

        readonly TimberCuts _cuts = new TimberCuts();

        public int Cuts => _cuts.Total;
        public bool IsFelled { get; private set; }

        /// <summary>Strokes it takes, for as many as play now.</summary>
        public int Needed => !_isTree ? _config.BarStrokes : _joinManager.Players.Count > 1 ? _config.TreeStrokes : _config.TreeStrokesAlone;

        /// <summary>Strokes that have gone into its first (0) or second (1) half.</summary>
        public int CutsOn(int side) => _cuts.On(side);

        bool BothSides => _joinManager.Players.Count > 1;

        /// <summary>A stroke went into it. The last one raises <see cref="Felled"/> instead.</summary>
        public event Action Cut;
        public event Action Felled;

        /// <summary>Somebody tried it with a sword.</summary>
        public event Action Rang;

        const int CutBit = 1 << 8, FelledBit = 1 << 9;

        /// <summary>The strokes in its first half and in its second (four bits each), and whether it is through.</summary>
        public int Done => !IsFelled && _cuts.Total == 0 ? 0 : CutBit | (IsFelled ? FelledBit : 0) | Mathf.Min(15, _cuts.On(0)) | Mathf.Min(15, _cuts.On(1)) << 4;

        public void SetDone(int done)
        {
            _cuts.Restore(done & 15, done >> 4 & 15);
            IsFelled = (done & FelledBit) != 0;
            for (int side = 0; side < 2; side++)
            {
                for (int cut = 0; cut < _cuts.On(side) && side + 2 * cut < _notches.Length; cut++)
                {
                    _notches[side + 2 * cut].SetActive(true);
                }
            }
        }

        public bool IsSolved => IsFelled;
        public Vector3 Place => transform.position;

        /// <summary>Every cut it still wants goes in at once, on whichever half it is missing.</summary>
        public void Solve()
        {
            if (IsFelled)
            {
                return;
            }

            while (!_cuts.IsThrough(Needed, BothSides))
            {
                Notch(_cuts.Take(_cuts.On(0) <= _cuts.On(1) ? -1f : 1f, Needed, BothSides));
            }

            foreach (Vector3 point in _points)
            {
                ShardBurst.Spawn(_debrisMaterial, point, Vector3.up, Heart, Pale, 22, 6f, 0.19f);
            }

            CameraShake.Add(0.35f);
            Fell(transform.position);
        }

        void Awake()
        {
            foreach (GameObject notch in _notches)
            {
                notch.SetActive(false);
            }
        }

        /// <summary>His blade is going round. Counts once per stroke, as it passes; what he only does for work leaves it as it is.</summary>
        public void Meet(Woodcutter cutter)
        {
            if (IsFelled || !cutter.Brain.Hunting || _met.TryGetValue(cutter, out int swing) && swing == cutter.Swings)
            {
                return;
            }

            foreach (Vector3 point in _points)
            {
                if (cutter.Brain.Passes(point, _config.Bite))
                {
                    _met[cutter] = cutter.Swings;
                    Chop(point, cutter.transform.position);
                    return;
                }
            }
        }

        /// <summary>One cut, struck from somewhere. One into a half that has had its share only knocks.</summary>
        public void Chop(Vector3 at, Vector3 from)
        {
            if (IsFelled)
            {
                return;
            }

            float where = Vector3.Dot(from - transform.position, _across);
            int side = _cuts.Take(Mathf.Abs(where) < Middle ? 0f : where, Needed, BothSides);
            Vector3 toward = from - at;
            toward.y = 0f;
            toward = toward.normalized;
            ShardBurst.Spawn(_debrisMaterial, at + toward * 0.3f, toward + Vector3.up * 0.8f, Heart, Pale, side < 0 ? 6 : 22, 6f, side < 0 ? 0.12f : 0.19f);
            SoundPlayer.PlayCue(lib => lib.Heavy, volume: side < 0 ? 0.4f : 0.9f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: at);
            if (side < 0)
            {
                return;
            }

            Notch(side);
            CameraShake.Add(0.35f);
            if (_cuts.IsThrough(Needed, BothSides))
            {
                Fell(at);
                return;
            }

            Cut?.Invoke();
        }

        /// <summary>The cut that has just gone into this half shows.</summary>
        void Notch(int side)
        {
            int notch = side + 2 * (_cuts.On(side) - 1);
            if (notch < _notches.Length)
            {
                _notches[notch].SetActive(true);
            }
        }

        void Fell(Vector3 at)
        {
            IsFelled = true;
            SoundPlayer.PlayCue(lib => lib.RootTear, volume: 1f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: at);
            GreenCore.Spill(_debrisMaterial, at, Vector3.up, 5, 6f, 0.17f);
            Felled?.Invoke();
        }

        /// <summary>A sword on it: it rings, sparks fly off its bands, and somewhere an axe answers.</summary>
        public void Ring(in HitInfo hit)
        {
            Vector3 at = transform.position;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Vector3 from = hit.AttackerIndex >= 0 && hit.AttackerIndex < players.Count ? players[hit.AttackerIndex].transform.position : at;
            float nearest = float.MaxValue;
            foreach (Vector3 point in _points)
            {
                float away = (point - from).sqrMagnitude;
                if (away < nearest)
                {
                    nearest = away;
                    at = point;
                }
            }

            SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: at);
            ShardBurst.Spawn(_debrisMaterial, at - hit.Direction * 0.3f, Vector3.up * 0.7f - hit.Direction, Brass, Color.white, 9, 5.5f, 0.11f);
            Rang?.Invoke();
        }
    }
}
