using Echo.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Level
{
    /// <summary>
    /// The sign of a checkpoint: a stand made of what its stage is made of, and on it a flame. Small and violet until the party
    /// reaches it, then tall and gold.
    /// </summary>
    public sealed class CheckpointMark : MonoBehaviour
    {
        const float WakeTime = 0.7f;
        const float SleepSize = 0.42f;
        const float Radius = 0.42f;

        static readonly int AlbedoId = Shader.PropertyToID("_Albedo");

        // Behind first, so that it stands in the picture's back and never between the camera and the players.
        static readonly Vector3[] Sides =
        {
            new Vector3(-0.7f, 0f, 0.7f), new Vector3(0.7f, 0f, 0.7f), Vector3.left, Vector3.right, Vector3.forward,
            new Vector3(-0.7f, 0f, -0.7f), new Vector3(0.7f, 0f, -0.7f), Vector3.back,
        };

        CheckpointMarks _marks;
        Transform _flame;
        Renderer[] _fire;
        SmallLight _light;
        MaterialPropertyBlock _block;
        float _size;
        float _awake;
        float _flare;
        float _seed;

        public bool IsLit { get; private set; }

        /// <summary>The middle of its flame.</summary>
        public Vector3 Heart => _flame.position + Vector3.up * (0.3f * _size);

        /// <summary>
        /// Puts this stage's mark beside <paramref name="at"/>, where there is room for it. Null for a stage that has none.
        /// </summary>
        public static CheckpointMark Put(Vector3 at, Scene scene)
        {
            CheckpointMarks marks = CheckpointMarks.Load();
            CheckpointMarks.Stand stand = marks != null && marks.Flame != null ? marks.For(scene.name) : null;
            if (stand == null)
            {
                return null;
            }

            GameObject made = Instantiate(stand.Model, Spot(at, marks.Beside), Quaternion.Euler(0f, Mathf.Repeat(at.x * 37f + at.z * 53f, 30f) - 15f, 0f));
            made.name = "Checkpoint Mark";
            SceneManager.MoveGameObjectToScene(made, scene);
            var mark = made.AddComponent<CheckpointMark>();
            mark.Build(marks, stand);
            return mark;
        }

        static Vector3 Spot(Vector3 at, float beside)
        {
            foreach (Vector3 side in Sides)
            {
                Vector3 spot = at + side * beside;
                bool ground = Physics.Raycast(spot + Vector3.up, Vector3.down, out RaycastHit hit, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && hit.normal.y > 0.86f && Mathf.Abs(hit.point.y - at.y) < 0.45f;
                if (ground && !Physics.CheckCapsule(hit.point + Vector3.up * (Radius + 0.25f), hit.point + Vector3.up * 1.6f, Radius,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    return hit.point;
                }
            }

            return at + Sides[0] * beside;
        }

        void Build(CheckpointMarks marks, CheckpointMarks.Stand stand)
        {
            _marks = marks;
            _size = stand.Size;
            _seed = Mathf.Repeat(transform.position.x * 0.37f + transform.position.z * 0.53f, 6.28f);
            _block = new MaterialPropertyBlock();
            var body = gameObject.AddComponent<CapsuleCollider>();
            body.radius = Radius * 0.8f;
            body.height = 1.8f;
            body.center = Vector3.up * 0.9f;

            _flame = Instantiate(marks.Flame, transform).transform;
            _flame.name = "Flame";
            _flame.localPosition = stand.Flame;
            _fire = _flame.GetComponentsInChildren<Renderer>();
            foreach (Renderer fire in _fire)
            {
                fire.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            _light = _flame.gameObject.AddComponent<SmallLight>();
            Show();
        }

        public void SetLit(bool lit, bool flare)
        {
            IsLit = lit;
            if (flare)
            {
                _flare = 1f;
            }
        }

        void Update()
        {
            _awake = Mathf.MoveTowards(_awake, IsLit ? 1f : 0f, Time.deltaTime / WakeTime);
            _flare = Mathf.MoveTowards(_flare, 0f, Time.deltaTime * 1.3f);
            Show();
        }

        void Show()
        {
            float awake = Mathf.SmoothStep(0f, 1f, _awake);
            Color color = Color.Lerp(_marks.Asleep, _marks.Awake, awake) * (1f + 0.5f * _flare);
            _block.SetColor(AlbedoId, color);
            foreach (Renderer fire in _fire)
            {
                fire.SetPropertyBlock(_block);
            }

            _light.SetColor(color);
            _light.SetReach(Mathf.Lerp(3f, 9f, awake));
            float size = _size * Mathf.Lerp(SleepSize, 1f, awake) * (1f + 0.45f * _flare);
            FireSpot.Dance(_flame, Vector3.one * size, _seed);
        }
    }
}
