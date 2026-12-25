using Echo.Bosses;
using Echo.CameraRig;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The hall on the crown's isle: first the players' own double, then the Lantern Keeper, then the choice. While somebody fights here
    /// nobody walks out, and a fight that is won stays won. The camera looks at whoever comes, and stays nearer than outside.
    /// </summary>
    public sealed class CapitalHall : MonoBehaviour
    {
        /// <summary>The bars need so long to rise or sink, the camera so long to come nearer, and its look so long back to the players (s).</summary>
        const float Rising = 0.6f, Nearing = 1.6f, LooksBack = 2f;

        /// <summary>The Keeper's crown beside the one on the stand.</summary>
        const float SmallCrown = 0.4f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalConfig _config;
        [SerializeField] DoubleFight _double;
        [SerializeField] KeeperFight _keeper;
        [SerializeField] CapitalChoice _choice;
        [SerializeField] SharedCameraRig _rig;
        [SerializeField] CapitalLook _look;

        [Tooltip("Golden bars out of the floor. Up while a fight goes on: the way back over the lake.")]
        [SerializeField] Transform _back;

        [Tooltip("Up until the Keeper has let go: the way to the throne and the tree.")]
        [SerializeField] Transform _ahead;

        [Tooltip("The hall's own flames: the Keeper's lamps burn in their places as soon as he is there.")]
        [SerializeField] GameObject[] _flames = System.Array.Empty<GameObject>();

        [Tooltip("The crown on its stand. The stand is empty until the Keeper has let go of it.")]
        [SerializeField] Transform _crown;

        [Header("Where the camera looks at them when they come, seen from the middle of the hall")]
        [SerializeField] Vector3 _doubleFrom = new Vector3(0f, 6f, -24f);
        [SerializeField] Vector3 _doubleAt = new Vector3(0f, 0.4f, -0.5f);
        [SerializeField] Vector3 _keeperFrom = new Vector3(4.6f, 2f, 5f);
        [SerializeField] Vector3 _keeperAt = new Vector3(11.4f, 1.5f, 12.4f);

        float _until = -1f, _near, _usual, _gives = -1f;
        bool _fighting, _open, _doubleSeen, _keeperSeen;
        Vector3 _stands, _lay;
        Quaternion _stood;

        public DoubleFight Double => _double;
        public KeeperFight Keeper => _keeper;
        public bool IsFighting => _fighting;

        /// <summary>The bars stand across the way back.</summary>
        public bool IsShut => _back.gameObject.activeSelf;

        /// <summary>The Keeper has let go: the way up is free.</summary>
        public bool IsOpen => _open;

        void Awake()
        {
            _double.Started += DoubleStarted;
            _double.Beaten += DoubleBeaten;
            _keeper.Started += KeeperStarted;
            _keeper.Lost += Over;
            _keeper.Beaten += KeeperBeaten;
            _keeper.gameObject.SetActive(false);
            _crown.gameObject.SetActive(false);
            Raise(_back, 0f, 1f);
        }

        void Start() => _usual = _rig.Closest;

        void Update()
        {
            Raise(_back, _fighting ? 1f : 0f, Time.deltaTime / Rising);
            Raise(_ahead, _open ? 0f : 1f, Time.deltaTime / Rising);
            Near();
            Give();
            if (_until > 0f)
            {
                _until -= Time.deltaTime;
                if (_until <= 0f)
                {
                    _keeper.gameObject.SetActive(true);
                    foreach (GameObject flame in _flames)
                    {
                        flame.SetActive(false);
                    }
                }
            }

            // Everybody is down: they come back from the lake's side and have to get in again.
            bool anybody = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                anybody |= !player.IsDead;
            }

            Fight(_fighting && anybody);
        }

        void Near()
        {
            float before = _near;
            _near = Mathf.MoveTowards(_near, _fighting || _choice.IsDuel ? 1f : 0f, Time.deltaTime / Nearing);
            if (_near != before)
            {
                float near = _keeper.gameObject.activeSelf ? _config.KeeperNear : _config.DoubleNear;
                _rig.SetSceneFraming(Mathf.Lerp(_usual, near, Mathf.SmoothStep(0f, 1f, _near)), Vector2.zero);
            }
        }

        /// <summary>The crown rises from where he laid it down and settles on its stand; only then can they choose.</summary>
        void Give()
        {
            if (_gives < 0f)
            {
                return;
            }

            _gives += Time.deltaTime;
            float t = Mathf.Clamp01((_gives - _config.CrownLies) / _config.CrownFlies);
            if (t <= 0f)
            {
                return;
            }

            _keeper.Keeper.Crown.IsGiven = true;
            _crown.gameObject.SetActive(true);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            _crown.position = Vector3.Lerp(_lay, _stands, eased) + Vector3.up * (3f * Mathf.Sin(eased * Mathf.PI));
            _crown.rotation = Quaternion.AngleAxis(eased * 360f, Vector3.up) * _stood;
            _crown.localScale = Vector3.one * Mathf.Lerp(SmallCrown, 1f, eased);
            if (t >= 1f)
            {
                _gives = -1f;
                _choice.Open();
            }
        }

        void DoubleStarted()
        {
            Fight(true);
            if (!_doubleSeen)
            {
                _doubleSeen = true;
                _look.Show(transform.position + _doubleFrom, transform.position + _doubleAt, 30f, _double.Story.EntranceTime - LooksBack);
            }
        }

        void KeeperStarted()
        {
            Fight(true);
            if (!_keeperSeen)
            {
                _keeperSeen = true;
                _look.Show(transform.position + _keeperFrom, transform.position + _keeperAt, 28f, KeeperMoves.Entrance - LooksBack);
            }
        }

        void Over() => Fight(false);

        /// <summary>The music and the hints follow every boss fight, these two as well.</summary>
        void Fight(bool on)
        {
            if (_fighting == on)
            {
                return;
            }

            _fighting = on;
            if (on)
            {
                BossGround.NotifyFightStarted();
            }
            else
            {
                BossGround.NotifyFightEnded();
            }
        }

        void DoubleBeaten()
        {
            Over();
            _until = _config.Breath;
        }

        void KeeperBeaten(Vector3 crown)
        {
            Over();
            _open = true;
            _stands = _crown.position;
            _stood = _crown.rotation;
            _lay = crown;
            _gives = 0f;
        }

        static void Raise(Transform bars, float to, float step)
        {
            float high = Mathf.MoveTowards(bars.localScale.y, to, step);
            bars.localScale = new Vector3(bars.localScale.x, Mathf.Max(0.01f, high), bars.localScale.z);
            bars.gameObject.SetActive(high > 0.01f);
        }
    }
}
