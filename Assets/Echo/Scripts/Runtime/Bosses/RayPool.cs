using Echo.CameraRig;
using Echo.Session;
using Echo.UI;
using Echo.World;
using Unity.Cinemachine;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The still pool the Mirror Ray lives in: walking out onto it starts the fight, brings a partner along and shuts both
    /// ways off it, while the shared camera takes in the whole pool. A wipe opens the way back and starts it over; once the
    /// Ray has settled the way on is open.
    /// </summary>
    public sealed class RayPool : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] MirrorRay _ray;

        [Tooltip("The fight starts once a living player on the pool is past this Z.")]
        [SerializeField] float _startZ;

        [Tooltip("Nobody nearer the way in than this Z counts as on the pool.")]
        [SerializeField] float _nearZ;

        [Tooltip("Shut while the fight runs.")]
        [SerializeField] GameObject _wayBack;

        [Tooltip("Shut until the Ray has settled.")]
        [SerializeField] GameObject _wayOn;

        [Tooltip("The camera's view of the pool, used only while the fight runs.")]
        [SerializeField] CameraOverlook _view;

        [Tooltip("The view just outside, which would fight with it over the camera.")]
        [SerializeField] CameraOverlook _entryView;
        [SerializeField] CinemachineTargetGroup _group;

        [Tooltip("The middle of the pool counts this much as a player for the camera's aim.")]
        [Min(0f)] [SerializeField] float _middleWeight = 1f;

        [SerializeField] Caption _words;
        [SerializeField] string _hint = "Its shell turns every blade. Strike a relay on its flank while the lid is up.";
        [Min(0f)] [SerializeField] float _hintTime = 7f;

        [Tooltip("Once it has settled, the way on opens after this long (s).")]
        [Min(0f)] [SerializeField] float _endTime = 2.4f;

        float _stateTime;
        Transform _centre;

        public CourtState State { get; private set; }
        public MirrorRay Ray => _ray;
        public bool Closed => _wayBack.activeSelf;
        public bool WayOnOpen => !_wayOn.activeSelf;
        public int Wipes { get; private set; }

        void Awake()
        {
            _wayBack.SetActive(false);
            _wayOn.SetActive(true);
            _view.On = false;
            _centre = new GameObject("Middle").transform;
            _centre.SetParent(transform, false);
            _centre.position = Middle;
        }

        Vector3 Middle => new Vector3(_ray.Pool.Centre.x, _ray.transform.position.y, _ray.Pool.Centre.y);

        bool IsInside(Vector3 position) => position.z >= _nearZ && _ray.Pool.Share(new Vector2(position.x, position.z)) < 1.08f;

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _stateTime += Time.deltaTime;
            switch (State)
            {
                case CourtState.Waiting:
                    if (PartyFight.Anyone(_joinManager.Players, position => IsInside(position) && position.z >= _startZ))
                    {
                        Enter(CourtState.Fighting);
                        _wayBack.SetActive(true);
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, Middle);
                        _ray.Begin();
                        See(true);
                    }

                    break;

                case CourtState.Fighting:
                    if (_ray.IsSettled)
                    {
                        Enter(CourtState.Won);
                        _wayBack.SetActive(false);
                        _words.Show("");
                        See(false);
                    }
                    else if (PartyFight.EveryoneDown(_joinManager.Players))
                    {
                        Wipes++;
                        _ray.ResetFight();
                        _wayBack.SetActive(false);
                        _words.Show("");
                        Enter(CourtState.Waiting);
                        See(false);
                        _view.Stop();
                    }
                    else
                    {
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, Middle);
                        string wanted = _stateTime < _hintTime ? _hint : "";
                        if (_words.Shown != wanted)
                        {
                            _words.Show(wanted);
                        }
                    }

                    break;

                case CourtState.Won:
                    if (_stateTime >= _endTime)
                    {
                        _wayOn.SetActive(false);
                    }

                    break;
            }
        }

        /// <summary>The camera draws back over the pool and keeps its middle in view, so that the Ray is seen coming.</summary>
        void See(bool pool)
        {
            _view.On = pool;
            _entryView.On = !pool;
            if (pool)
            {
                _group.AddMember(_centre, _middleWeight, 2f);
            }
            else
            {
                _group.RemoveMember(_centre);
            }
        }

        void Enter(CourtState state)
        {
            State = state;
            _stateTime = 0f;
        }
    }
}
