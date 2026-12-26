using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The friend comes into the hall, before their eyes (<see cref="RevealBeats"/>): the figure they have met in every kingdom, with the same
    /// greeting. On the same spot and in the same model the Keeper's own body takes over, changes, and goes on into the fight.
    /// </summary>
    public sealed class CapitalReveal : MonoBehaviour
    {
        /// <summary>The players are put before him while the camera looks past them (s).</summary>
        const float Unseen = 1.6f;

        /// <summary>His size of the crown, next to the one on the stand, and how high it hangs over his feet (m).</summary>
        const float SmallCrown = 0.4f, OverHim = 2.35f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] ToldScene _scene;
        [SerializeField] KeeperFight _keeper;
        [SerializeField] LanternFriend _friend;

        [Tooltip("The hall's own flames: the Keeper's lamps burn in their places as soon as he is there.")]
        [SerializeField] GameObject[] _flames = System.Array.Empty<GameObject>();

        [Tooltip("The crown as it looks on its stand; here it is a picture of it.")]
        [SerializeField] Transform _crown;

        [Tooltip("Their sword. It hangs from its grip, the point straight down, so far (m).")]
        [SerializeField] Transform _sword;
        [SerializeField, Min(0.1f)] float _swordLong = 1.2f;
        [SerializeField] Material _debrisMaterial;

        [Header("In the hall (world)")]
        [SerializeField] Vector3 _comesFrom;
        [SerializeField] Vector3 _stands;
        [SerializeField] Vector3 _crownHangs;
        [SerializeField] Vector3[] _players = System.Array.Empty<Vector3>();
        [SerializeField] ToldScene.Shot[] _shots = System.Array.Empty<ToldScene.Shot>();

        float _time = -1f;
        bool _walks, _greeted, _placed, _changed, _stuck, _dropped;
        Vector3 _let;

        /// <summary>It plays right now.</summary>
        public bool IsOn { get; private set; }

        /// <summary>It has played, or was skipped: it doesn't come again.</summary>
        public bool IsDone { get; private set; }
        public float Now => _time;
        public LanternFriend Friend => _friend;

        void Awake()
        {
            _friend.gameObject.SetActive(false);
            _crown.gameObject.SetActive(false);
            _sword.gameObject.SetActive(false);
        }

        /// <summary>His lamp comes on at the edge of the hall, and he sets out. Nobody is held yet.</summary>
        public void Come()
        {
            if (_walks || IsDone)
            {
                return;
            }

            _walks = true;
            _friend.transform.SetPositionAndRotation(_comesFrom, Quaternion.LookRotation(Flat(_stands - _comesFrom)));
            _friend.gameObject.SetActive(true);
            _friend.Burns = 0f;
        }

        /// <summary>Where he changed, and the way he looked (degrees).</summary>
        public Vector3 Stands => _stands;
        public float Looks => Quaternion.LookRotation(Flat(Before - _stands)).eulerAngles.y;

        /// <summary>They saw it before they left the game: it doesn't come again, and the Keeper's own lamps burn in the flames' places.</summary>
        public void StaySeen()
        {
            IsDone = _changed = true;
            foreach (GameObject flame in _flames)
            {
                flame.SetActive(false);
            }
        }

        /// <summary>From here on everybody watches.</summary>
        public void Begin()
        {
            if (IsOn || IsDone)
            {
                return;
            }

            Come();
            IsOn = true;
            _time = 0f;
            _crown.gameObject.SetActive(true);
            _crown.position = _crownHangs;
            _crown.localScale = Vector3.zero;
            _scene.Begin(RevealBeats.Over, _shots);
        }

        void Update()
        {
            if (!_walks || IsDone || GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            _friend.Burns = Mathf.MoveTowards(_friend.Burns, 1f, dt / 0.7f);
            if (!IsOn)
            {
                Walk(dt);
                return;
            }

            _time += dt;
            if (_scene.WasSkipped)
            {
                Finish();
                return;
            }

            Party();
            Lead(dt);
            Crown();
            Sword();
            if (_time >= RevealBeats.Over)
            {
                Finish();
            }
        }

        /// <summary>Side by side before him, on their feet.</summary>
        void Party()
        {
            if (_placed || _time < Unseen)
            {
                return;
            }

            _placed = true;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].IsDead)
                {
                    players[i].GetUp();
                }

                Vector3 at = players.Count == 1 ? Before : _players[i % _players.Length];
                players[i].PlaceAt(at);
                players[i].transform.rotation = Quaternion.LookRotation(Flat(_stands - at));
            }
        }

        /// <summary>The middle between the two.</summary>
        Vector3 Before => (_players[0] + _players[1]) * 0.5f;

        void Walk(float dt)
        {
            if (_friend.GoTo(_stands, LanternFriend.StrideSpeed, dt, Physics.DefaultRaycastLayers) && _friend.TurnTo(Before, dt))
            {
                _friend.Play("Idle");
            }
        }

        /// <summary>What the friend does.</summary>
        void Lead(float dt)
        {
            switch (RevealBeats.StepAt(_time))
            {
                case RevealStep.Comes:
                    Walk(dt);
                    break;
                case RevealStep.Greets:
                    if (!_greeted)
                    {
                        _greeted = true;
                        _friend.transform.SetPositionAndRotation(_stands, Quaternion.LookRotation(Flat(Before - _stands)));
                        _friend.Greet();
                    }

                    break;
                case RevealStep.Sees:
                    if (_friend.TurnTo(_crownHangs, dt))
                    {
                        _friend.Play("Idle");
                    }

                    _friend.Brighter = Mathf.MoveTowards(_friend.Brighter, 1f, dt);
                    break;
                case RevealStep.Draws:
                    // Back to the two while his hand goes under the cloak.
                    _friend.transform.rotation = Quaternion.RotateTowards(_friend.transform.rotation, Quaternion.LookRotation(Flat(Before - _stands)), 90f * dt);
                    if (_time > RevealBeats.SwordStands)
                    {
                        // As the Keeper's own body begins.
                        _friend.Play("Idle", fade: 0.35f);
                    }
                    else if (_friend.Now != "HangLamp")
                    {
                        _friend.Play("HangLamp", loops: false, fade: 0.25f, pace: RevealBeats.DrawPace);
                    }

                    _friend.Brighter = Mathf.MoveTowards(_friend.Brighter, 0f, dt * 0.6f);
                    break;
                case RevealStep.Changes:
                    Change();
                    break;
            }
        }

        /// <summary>From here on it is the Keeper's own body, where the friend stood.</summary>
        void Change()
        {
            if (_changed)
            {
                return;
            }

            _changed = true;
            foreach (GameObject flame in _flames)
            {
                flame.SetActive(false);
            }

            Transform he = _friend.transform;
            _keeper.gameObject.SetActive(true);
            _keeper.Unveil(he.position, he.eulerAngles.y);
            _friend.gameObject.SetActive(false);
        }

        void Crown()
        {
            float comes = Mathf.SmoothStep(0f, 1f, (_time - RevealBeats.CrownRises) / 0.6f), way = RevealBeats.CrownWay(_time);
            Vector3 over = _stands + Vector3.up * OverHim;
            _crown.position = Vector3.Lerp(_crownHangs + Vector3.up * (0.06f * Mathf.Sin(_time * 1.8f)), over, way) + Vector3.up * (0.7f * Mathf.Sin(way * Mathf.PI));
            _crown.rotation = Quaternion.Euler(0f, _time * 28f, 0f);
            _crown.localScale = Vector3.one * SmallCrown * comes;

            // He wears it now: his own takes its place.
            bool shows = _time < RevealBeats.CrownWorn;
            if (_crown.gameObject.activeSelf != shows)
            {
                _crown.gameObject.SetActive(shows);
            }
        }

        void Sword()
        {
            if (_time < RevealBeats.SwordShows)
            {
                return;
            }

            if (!_sword.gameObject.activeSelf)
            {
                _sword.gameObject.SetActive(true);
                SoundPlayer.PlayCue(lib => lib.Record, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _friend.LeftHand);
            }

            if (_time < RevealBeats.SwordFalls)
            {
                Quaternion turned = _friend.transform.rotation * Quaternion.Euler(RevealBeats.SwordTilt(_time), 0f, 0f);
                _sword.SetPositionAndRotation(_friend.LeftHand, turned);
                _let = _sword.position;
                return;
            }

            if (!_dropped)
            {
                _dropped = true;
                _let = _sword.position;
            }

            // Its point a hand's breadth in the floor.
            var stands = new Vector3(_let.x, _stands.y + _swordLong - 0.14f, _let.z);
            _sword.SetPositionAndRotation(Vector3.Lerp(_let, stands, RevealBeats.SwordWay(_time)), _sword.rotation);
            if (_time >= RevealBeats.SwordStands && !_stuck)
            {
                _stuck = true;
                Vector3 at = new Vector3(_let.x, _stands.y + 0.1f, _let.z);
                ShardBurst.Spawn(_debrisMaterial, at, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 22, 5f, 0.13f);
                CameraShake.Add(0.45f);
                SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: at, duckAmbience: true);
            }
        }

        void Finish()
        {
            IsOn = false;
            IsDone = true;
            if (!_changed)
            {
                _friend.transform.SetPositionAndRotation(_stands, Quaternion.LookRotation(Flat(Before - _stands)));
            }

            _time = Mathf.Max(_time, Unseen);
            Party();
            Change();
            _keeper.SkipArrival();
            _friend.gameObject.SetActive(false);
            _crown.gameObject.SetActive(false);
            if (_sword.gameObject.activeSelf)
            {
                ShardBurst.Spawn(_debrisMaterial, _sword.position + Vector3.down * 0.5f, Vector3.up, KeeperLight.Violet, KeeperLight.Pale, 16, 3f, 0.12f);
                _sword.gameObject.SetActive(false);
            }
        }

        static Vector3 Flat(Vector3 way)
        {
            way.y = 0f;
            return way.sqrMagnitude > 0.001f ? way : Vector3.back;
        }
    }
}
