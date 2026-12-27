using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Makes a floor look as if it leaned, though for everybody on it it stays flat and still: everything that isn't on it is
    /// turned the other way about its middle, and the camera with it. On screen water and horizon stay level, and the floor
    /// leans with all that stands on it. It can also carry the world past, for a floor that travels.
    /// </summary>
    [DefaultExecutionOrder(900)] // after the shared camera has moved, before shakes and signs that look through it
    public sealed class LeaningWorld : MonoBehaviour
    {
        [Tooltip("Everything that isn't on the floor: water, shores, sky and sun. Nothing in it may be static.")]
        [SerializeField] Transform _world;

        [Tooltip("The floor leans about this point.")]
        [SerializeField] Transform _pivot;

        [Tooltip("These hang freely: they always point straight down as the world sees it.")]
        [SerializeField] Transform[] _hanging = new Transform[0];

        [Tooltip("These lie level with the world but stay beside the floor when it travels: the foam round a hull.")]
        [SerializeField] Transform[] _beside = new Transform[0];

        [Tooltip("What hangs swings to and fro in this long (s), and comes to rest this soon.")]
        [Min(0.1f)] [SerializeField] float _swing = 1.5f;
        [Range(0f, 1f)] [SerializeField] float _swingDamping = 0.22f;

        Vector3 _home;
        Quaternion _homeTurn;
        Quaternion[] _rest = new Quaternion[0];
        Pose[] _restBeside = new Pose[0];
        Vector2 _hang, _hangSpeed;
        Vector3 _levelFrom, _seenFrom;
        Quaternion _levelTurn, _seenTurn;
        Camera _camera;
        bool _ready;

        /// <summary>How far the floor leans (degrees): x above nought, its eastern side (+X) is down; y above nought, its northern one (+Z).</summary>
        public Vector2 Lean { get; set; }

        /// <summary>How far the floor has travelled through the world (m).</summary>
        public Vector3 Travelled { get; set; }

        /// <summary>From the leaning floor to how the world sees it.</summary>
        public Quaternion Tilt => TiltOf(Lean);

        static Quaternion TiltOf(Vector2 lean)
        {
            // About the level line across the way down.
            float degrees = lean.magnitude;
            return degrees < 0.0001f ? Quaternion.identity : Quaternion.AngleAxis(degrees, new Vector3(lean.y, 0f, -lean.x) / degrees);
        }

        void Awake() => Prepare();

        void Prepare()
        {
            if (_ready || _world == null || _pivot == null)
            {
                return;
            }

            _ready = true;
            _home = _world.position;
            _homeTurn = _world.rotation;
            _rest = new Quaternion[_hanging.Length];
            for (int i = 0; i < _hanging.Length; i++)
            {
                _rest[i] = _hanging[i].rotation;
            }

            _restBeside = new Pose[_beside.Length];
            for (int i = 0; i < _beside.Length; i++)
            {
                _restBeside[i] = new Pose(_beside[i].position, _beside[i].rotation);
            }
        }

        /// <summary>For scenes put together by hand and for tests.</summary>
        public void Set(Transform world, Transform pivot)
        {
            _world = world;
            _pivot = pivot;
            _ready = false;
            Prepare();
        }

        void LateUpdate()
        {
            Prepare();
            if (!_ready)
            {
                return;
            }

            Vector3 about = _pivot.position;
            Quaternion back = Quaternion.Inverse(Tilt);
            _world.SetPositionAndRotation(about + back * (_home - Travelled - about), back * _homeTurn);
            for (int i = 0; i < _beside.Length; i++)
            {
                _beside[i].SetPositionAndRotation(about + back * (_restBeside[i].position - about), back * _restBeside[i].rotation);
            }

            Hang(Time.deltaTime);
            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_camera == null)
            {
                return;
            }

            // The shared camera is placed anew each frame. If ever it wasn't, this must not add up.
            Transform view = _camera.transform;
            if (view.position != _seenFrom || view.rotation != _seenTurn)
            {
                _levelFrom = view.position;
                _levelTurn = view.rotation;
            }

            view.SetPositionAndRotation(about + back * (_levelFrom - about), back * _levelTurn);
            _seenFrom = view.position;
            _seenTurn = view.rotation;
        }

        void Hang(float dt)
        {
            float pull = 2f * Mathf.PI / _swing;
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.01f)
            {
                float step = Mathf.Min(left, 0.01f);
                _hangSpeed += ((Lean - _hang) * (pull * pull) - _hangSpeed * (2f * _swingDamping * pull)) * step;
                _hang += _hangSpeed * step;
            }

            Quaternion hangs = Quaternion.Inverse(TiltOf(_hang));
            for (int i = 0; i < _hanging.Length; i++)
            {
                if (_hanging[i] != null)
                {
                    _hanging[i].rotation = hangs * _rest[i];
                }
            }
        }
    }
}
