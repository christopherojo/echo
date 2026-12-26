using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.World;
using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>The banded cedar on the brink of the gorge. The woodcutters' strokes fell it; it comes down across the gorge and is the way over.</summary>
    public sealed class RingedTree : MonoBehaviour, IStageWork
    {
        static readonly Color Dust = new Color(0.72f, 0.62f, 0.5f), Leaf = new Color(0.55f, 0.64f, 0.3f), Pale = new Color(0.98f, 0.9f, 0.74f);

        [SerializeField] GreenwoodConfig _config;
        [SerializeField] Timber _timber;

        [Tooltip("The trunk, its foot at its origin.")]
        [SerializeField] Transform _trunk;

        [Tooltip("Where its foot is once it lies.")]
        [SerializeField] Vector3 _lies;

        [Tooltip("There while it stands: its own girth, and what keeps people from walking off the brink.")]
        [SerializeField] Collider[] _whileStanding = new Collider[0];

        [Tooltip("There once it lies: what people walk on.")]
        [SerializeField] Collider[] _onceDown = new Collider[0];
        [SerializeField] Material _debrisMaterial;

        [Tooltip("From end to end where it lands, for the dust.")]
        [SerializeField] Vector3 _from;
        [SerializeField] Vector3 _to;

        Vector3 _stands;
        DustCloud _dust;
        float _shiver;
        float _fallen;

        public bool IsDown { get; private set; }

        public int Done => IsDown || _timber.IsFelled ? 1 : 0;

        public void SetDone(int done)
        {
            _shiver = 0f;
            _fallen = 1f;
            IsDown = true;
            _trunk.SetPositionAndRotation(_lies, Quaternion.Euler(0f, 0f, 90f));
            Hold(standing: false);
        }

        void Awake()
        {
            _stands = _trunk.position;
            _dust = new DustCloud(transform, _debrisMaterial, Dust, Leaf, 300);
            _timber.Cut += Shiver;
            Hold(standing: true);
        }

        void OnDestroy() => _timber.Cut -= Shiver;

        void Shiver() => _shiver = 1f;

        void Hold(bool standing)
        {
            foreach (Collider part in _whileStanding)
            {
                part.enabled = standing;
            }

            foreach (Collider part in _onceDown)
            {
                part.enabled = !standing;
            }
        }

        void Update()
        {
            if (Session.GamePause.IsPaused || IsDown)
            {
                return;
            }

            _shiver = Mathf.MoveTowards(_shiver, 0f, Time.deltaTime / 0.8f);

            // Every cut leaves it leaning a little further.
            float lean = 1.1f * _timber.Cuts + 0.7f * _shiver * Mathf.Sin(_shiver * 26f);
            if (_timber.IsFelled)
            {
                _fallen = Mathf.Min(1f, _fallen + Time.deltaTime / _config.FallTime);
                lean = Mathf.Lerp(lean, 90f, _fallen * _fallen * _fallen);
            }

            // And toward the side they have cut more on, until it goes.
            float aside = 1.2f * Mathf.Clamp(_timber.CutsOn(1) - _timber.CutsOn(0), -2, 2) * (1f - _fallen);
            _trunk.SetPositionAndRotation(Vector3.Lerp(_stands, _lies, Mathf.InverseLerp(0.55f, 1f, _fallen)), Quaternion.Euler(aside, 0f, lean));
            if (_fallen < 1f)
            {
                return;
            }

            IsDown = true;
            Hold(standing: false);
            Physics.SyncTransforms();
            CameraShake.Add(1f);
            _dust.Line(_from, _to, 1.6f, 90, 0.9f);
            foreach (Vector3 end in new[] { _from, _to })
            {
                ShardBurst.Spawn(_debrisMaterial, end + Vector3.up * 0.4f, Vector3.up, Pale, Dust, 26, 7f, 0.2f);
            }
        }
    }
}
