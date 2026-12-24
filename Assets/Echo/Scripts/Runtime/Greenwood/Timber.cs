using System;
using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>
    /// Wood too hard for a sword: only a woodcutter's stroke goes into it, one cut per stroke, wherever his blade passes one of its
    /// points. The party has to stand so that he swings through it. What was cut stays cut, also after a wipe.
    /// </summary>
    public sealed class Timber : MonoBehaviour
    {
        static readonly Color Pale = new Color(0.98f, 0.9f, 0.74f), Heart = new Color(0.86f, 0.62f, 0.4f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] GreenwoodConfig _config;

        [Tooltip("The banded cedar rather than the gate's bar.")]
        [SerializeField] bool _isTree;

        [Tooltip("Where a stroke counts, at the height of the cut (world space).")]
        [SerializeField] Vector3[] _points = Array.Empty<Vector3>();
        [SerializeField] Material _debrisMaterial;
        [SerializeField] StageNotes _notes;

        [Tooltip("Said at the first cut, and once it is through.")]
        [SerializeField] string _cutWords = "";
        [SerializeField] string _felledWords = "";

        readonly Dictionary<Woodcutter, int> _met = new Dictionary<Woodcutter, int>();

        public int Cuts { get; private set; }
        public bool IsFelled { get; private set; }

        /// <summary>Strokes it takes, for as many as play now.</summary>
        public int Needed => !_isTree ? _config.BarStrokes : _joinManager.Players.Count > 1 ? _config.TreeStrokes : _config.TreeStrokesAlone;

        /// <summary>A stroke went into it. The last one raises <see cref="Felled"/> instead.</summary>
        public event Action Cut;
        public event Action Felled;

        /// <summary>His blade is going round. Counts once per stroke, as it passes.</summary>
        public void Meet(Woodcutter cutter)
        {
            if (IsFelled || _met.TryGetValue(cutter, out int swing) && swing == cutter.Swings)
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

        /// <summary>One cut, struck from somewhere.</summary>
        public void Chop(Vector3 at, Vector3 from)
        {
            if (IsFelled)
            {
                return;
            }

            Cuts++;
            Vector3 toward = from - at;
            toward.y = 0f;
            ShardBurst.Spawn(_debrisMaterial, at + toward.normalized * 0.3f, toward.normalized + Vector3.up * 0.8f, Heart, Pale, 22, 6f, 0.19f);
            CameraShake.Add(0.35f);
            if (Cuts >= Needed)
            {
                IsFelled = true;
                _notes.Say(_felledWords, 5f);
                _notes.Done(transform.position);
                Felled?.Invoke();
                return;
            }

            if (Cuts == 1)
            {
                _notes.Say(_cutWords, 4f);
            }

            Cut?.Invoke();
        }
    }
}
