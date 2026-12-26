using Echo.Audio;
using Echo.Bosses;
using Echo.Combat;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A second lantern on a hook, off the straight way. Whoever stands still under it (<see cref="StandRing"/>) hangs it round the party's
    /// own, where it is seen: once, water won't put the light out.
    /// </summary>
    public sealed class SpareLantern : MonoBehaviour, IStageWork
    {
        /// <summary>Its ring (m).</summary>
        const float RingRadius = 1f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Flame _flame;
        [SerializeField] Transform _model;
        [SerializeField] Material _debrisMaterial;
        [SerializeField, Min(0.1f)] float _reach = 1.8f;

        StandRing _ring;
        float _taking;
        Vector3 _size;

        public bool IsTaken { get; private set; }

        /// <summary>How long somebody has stood there, 0 to 1.</summary>
        public float Taking => _taking;

        const int Hangs = 1, Broken = 2;

        /// <summary>1: it hangs round the party's light. 2: it was taken, and is gone.</summary>
        public int Done => !IsTaken ? 0 : _model != null && _flame.Wears(_model) ? Hangs : Broken;

        void Awake() => _size = _model.localScale;

        public void SetDone(int done)
        {
            IsTaken = true;
            if (done == Hangs)
            {
                _flame.Shield(_model);
            }
            else
            {
                _model.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _ring ??= new StandRing(transform, _flame.RingMaterial, RingRadius);
            float dt = Time.deltaTime;
            Vector3 here = transform.position;
            if (IsTaken)
            {
                _ring.Tick(dt, false, here, 0f);
                return;
            }

            _model.localRotation = Quaternion.Euler(4f * Mathf.Sin(Time.time * 1.7f), Time.time * 24f, 0f);
            bool there = PartyFight.Anyone(_joinManager.Players, at => Mathf.Abs(at.y - here.y) < 2f && new Vector2(at.x - here.x, at.z - here.z).magnitude < _reach);
            _taking = Mathf.MoveTowards(_taking, there ? 1f : 0f, dt / Mathf.Max(0.01f, _flame.SpareTime));
            _model.localScale = _size * (1f + 0.18f * _taking);
            _ring.Tick(dt, true, here, _taking);
            if (_taking >= 1f)
            {
                IsTaken = true;
                _model.localScale = _size;
                _ring.Burst(here);
                ShardBurst.Spawn(_debrisMaterial, _model.position, Vector3.up, new Color(1f, 0.8f, 0.4f), Color.white, 20, 4f, 0.12f);
                SoundPlayer.PlayCue(lib => lib.HealthMote, volume: 0.55f, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: here);
                _flame.Shield(_model);
            }
        }
    }
}
