using Echo.Bosses;
using Echo.CameraRig;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.Story;
using Echo.World;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The hall on the crown's isle: first the players' own double, then somebody comes in who turns out to be the friend, and the one; then the choice.
    /// While somebody fights here nobody walks out, and a fight that is won stays won. The camera stays nearer than outside.
    /// </summary>
    public sealed class CapitalHall : MonoBehaviour, IStageWork
    {
        /// <summary>The bars need so long to rise or sink, the camera so long to come nearer, and its look so long back to the players (s).</summary>
        const float Rising = 0.6f, Nearing = 1.6f, LooksBack = 1.2f;

        /// <summary>Once they have seen him lying there the crown still hangs for so long; the camera goes with it, and stays so long when it is there (s).</summary>
        const float CrownHangs = 0.6f, LooksOn = 0.3f;

        /// <summary>Somebody who is still down when he is about to come is waited for so long (s).</summary>
        const float WaitsForThem = 8f;

        /// <summary>The Keeper's crown beside the one on the stand.</summary>
        const float SmallCrown = 0.4f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalConfig _config;
        [SerializeField] DoubleFight _double;
        [SerializeField] KeeperFight _keeper;
        [SerializeField] CapitalChoice _choice;
        [SerializeField] SharedCameraRig _rig;
        [SerializeField] CapitalLook _look;
        [SerializeField] CapitalReveal _reveal;

        [Tooltip("Golden bars out of the floor. Up while a fight goes on: the way back over the lake.")]
        [SerializeField] Transform _back;

        [Tooltip("Up until the Keeper is beaten: the way to the throne and the tree.")]
        [SerializeField] Transform _ahead;

        [Tooltip("The crown on its stand. The stand is empty until it is out of the great echo.")]
        [SerializeField] Transform _crown;

        [Header("Where the camera looks at the double when it comes, seen from the middle of the hall")]
        [SerializeField] Vector3 _doubleFrom = new Vector3(0f, 6f, -24f);
        [SerializeField] Vector3 _doubleAt = new Vector3(0f, 0.4f, -0.5f);

        [Header("Where the camera sees the crown fly from, seen from the middle of the hall")]
        [SerializeField] Vector3 _crownFrom = new Vector3(0f, 9f, -15f);

        float _until = -1f, _waited, _near, _far, _usual, _hangs, _gives = -1f, _tells = -1f;
        bool _fighting, _open, _doubleSeen, _told, _duels, _friendWaits;
        Vector3 _stands, _lay;
        Quaternion _stood;

        public DoubleFight Double => _double;
        public KeeperFight Keeper => _keeper;
        public CapitalReveal Reveal => _reveal;
        public bool IsFighting => _fighting;

        /// <summary>The bars stand across the way back.</summary>
        public bool IsShut => _back.gameObject.activeSelf;

        /// <summary>The Keeper is beaten: the way up is free.</summary>
        public bool IsOpen => _open;

        void Awake()
        {
            _double.Started += DoubleStarted;
            _double.Beaten += DoubleBeaten;
            _double.GivesBack = true;
            _keeper.Started += () => Fight(true);
            _keeper.Happened += Tell;
            _keeper.Lost += Over;
            _keeper.CrownFreed += CrownFreed;
            _keeper.StageShowsHim = true;
            _keeper.Beaten += KeeperBeaten;
            _reveal.PageDue += TellWhoHeIs;
            _keeper.gameObject.SetActive(false);
            _crown.gameObject.SetActive(false);
            Raise(_back, 0f, 1f);
        }

        void Start() => _usual = _rig.Closest;

        /// <summary>1: the double is beaten; 2: they have seen the friend change as well; 3: the Keeper is beaten, and the choice is theirs.</summary>
        public int Done => _open ? 3 : _told ? 2 : _double.Stage == DoubleStage.Over ? 1 : 0;

        public void SetDone(int done)
        {
            _doubleSeen = true;
            _double.StayBeaten();
            if (done < 2)
            {
                _friendWaits = true;
                return;
            }

            _told = true;
            _reveal.StaySeen();
            _keeper.gameObject.SetActive(true);
            if (done < 3)
            {
                _keeper.StayChanged(_reveal.Stands, _reveal.Looks);
                return;
            }

            _keeper.StayBeaten(_reveal.Stands, _reveal.Looks);
            _open = true;
            Raise(_ahead, 0f, 1f);
            _crown.gameObject.SetActive(true);
            _choice.StayOpen();
        }

        void Update()
        {
            Raise(_back, _fighting || _duels ? 1f : 0f, Time.deltaTime / Rising);
            Raise(_ahead, _open || _reveal.LetsHimIn ? 0f : 1f, Time.deltaTime / Rising);
            Near();
            Give();
            GoesOn();
            Duel();
            if (_friendWaits && PartyFight.Anyone(_joinManager.Players, _keeper.IsInside))
            {
                // The double fell before they left the game. He comes once they are in here again.
                _friendWaits = false;
                _until = _config.Breath;
                _reveal.Come();
            }

            if (_until > 0f)
            {
                _until -= Time.deltaTime;
                if (_until <= 0f)
                {
                    Come();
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

        /// <summary>It is quiet, and everybody stands again, or somebody at least: he comes in.</summary>
        void Come()
        {
            bool all = true, any = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                all &= !player.IsDead;
                any |= !player.IsDead;
            }

            _waited += Time.deltaTime;
            if (any && (all || _waited > WaitsForThem))
            {
                _reveal.Begin();
                return;
            }

            // Next frame again.
            _until = 0.0001f;
        }

        void Tell(KeeperEvent one)
        {
            if (one.Kind == KeeperEventKind.ShowsHim)
            {
                ShowHim();
            }

            if (one.Kind == KeeperEventKind.FightBegan && !_told)
            {
                // Without having come in: then there is nothing to tell any more.
                KeepTold();
            }
        }

        /// <summary>He stands before them with his lamp: a page tells who he is, and after it he takes the crown.</summary>
        void TellWhoHeIs()
        {
            KeepTold();
            StoryInterlude.Tell(_joinManager, "LastWatch", _reveal.GoOn);
        }

        void KeepTold()
        {
            _told = true;
            if (PartyReturn.Here != null)
            {
                // Whoever leaves the game now doesn't have to watch him come again.
                PartyReturn.Here.Save();
            }
        }

        /// <summary>The music and the shut ways of a boss fight are the two's as well while they fight each other.</summary>
        void Duel()
        {
            if (_duels == _choice.IsDuel)
            {
                return;
            }

            _duels = _choice.IsDuel;
            if (_duels)
            {
                BossGround.NotifyFightStarted();
            }
            else
            {
                BossGround.NotifyFightEnded();
            }
        }

        /// <summary>Once, short and quiet: he lies there, his lantern goes out, and the lamps turn warm. Then the crown flies.</summary>
        void ShowHim()
        {
            (Vector3 from, Vector3 aim) = _keeper.Keeper.Man.View(_keeper.Brain);
            _look.Watch(from, aim, KeeperWayOut.Wide, KeeperMoves.Fall - KeeperMoves.ShowsHim);
            _look.Then(transform.position + _crownFrom, Vector3.Lerp(_lay, _stands, 0.7f), 42f, CrownHangs + _config.CrownFlies + LooksOn);
        }

        void Near()
        {
            float before = _near, far = _far;
            _near = Mathf.MoveTowards(_near, _fighting || _choice.IsDuel ? 1f : 0f, Time.deltaTime / Nearing);

            // The larger he is, the further away it has to stand.
            LanternKeeperConfig his = _keeper.Config;
            bool fights = _keeper.gameObject.activeSelf && !_choice.IsDuel && !_keeper.Brain.HasBurst;
            _far = Mathf.MoveTowards(_far, fights ? Mathf.Clamp01((_keeper.Brain.Size - 1f) / Mathf.Max(0.1f, his.SizeEcho - 1f)) : 0f, Time.deltaTime * 0.5f);
            if (_near != before || _far != far)
            {
                float near = _keeper.gameObject.activeSelf ? Mathf.Lerp(_config.KeeperNear, his.EchoNearest, _far) : _config.DoubleNear, share = Mathf.SmoothStep(0f, 1f, _near);
                _rig.SetSceneFraming(Mathf.Lerp(_usual, near, share), Vector2.down * (his.EchoLower * _far * share));
                _rig.Tighten(his.EchoFrame, his.EchoFarthest, _far * share);
            }
        }

        /// <summary>The crown hangs where the great echo burst until they have seen him, then it flies over to its stand.</summary>
        void Give()
        {
            if (_hangs <= 0f)
            {
                return;
            }

            _hangs += Time.deltaTime;
            _gives += _gives < 0f ? 0f : Time.deltaTime;
            float t = Mathf.Clamp01((_gives - CrownHangs) / _config.CrownFlies);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            _crown.position = Vector3.Lerp(_lay, _stands, eased) + Vector3.up * (3f * Mathf.Sin(eased * Mathf.PI) + 0.12f * Mathf.Sin(_hangs * 1.8f) * (1f - eased));
            _crown.rotation = Quaternion.AngleAxis(eased * 360f + 24f * _hangs * (1f - eased), Vector3.up) * _stood;
            _crown.localScale = Vector3.one * Mathf.Lerp(SmallCrown * _keeper.Config.SizeEcho, 1f, eased);
            if (t >= 1f)
            {
                _hangs = 0f;
                _gives = -1f;
            }
        }

        /// <summary>The crown stands there: first the page, then the choice.</summary>
        void GoesOn()
        {
            if (_tells < 0f)
            {
                return;
            }

            _tells -= Time.deltaTime;
            if (_tells < 0f)
            {
                // First what has happened and what is to be decided, then a look at both, and then it is theirs.
                StoryInterlude.Tell(_joinManager, "LastChoice", () =>
                {
                    if (_choice != null)
                    {
                        _choice.Introduce();
                    }
                });
            }
        }

        void DoubleStarted()
        {
            Fight(true);
            if (!_doubleSeen)
            {
                _doubleSeen = true;
                // They stand still until the camera is back: nobody should run off unseen, or be struck.
                _look.Watch(transform.position + _doubleFrom, transform.position + _doubleAt, 30f, _double.Story.EntranceTime - LooksBack);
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
            // The Keeper comes in here, and nobody gets out to the well before him: its light flies in to them (N392).
            BossWell well = BossWell.Nearest(transform.position);
            if (well != null)
            {
                well.ComeToThem();
            }

            _until = _config.Breath;
            _reveal.Come();
        }

        void CrownFreed(Vector3 at)
        {
            _stands = _crown.position;
            _stood = _crown.rotation;
            _lay = _crown.position = at;
            _hangs = 0.001f;
            _gives = -1f;
            _crown.gameObject.SetActive(true);
        }

        void KeeperBeaten(Vector3 at)
        {
            Over();
            _open = true;
            _gives = 0f;
            _tells = CrownHangs + _config.CrownFlies + _config.CrownLies;
        }

        static void Raise(Transform bars, float to, float step)
        {
            float high = Mathf.MoveTowards(bars.localScale.y, to, step);
            bars.localScale = new Vector3(bars.localScale.x, Mathf.Max(0.01f, high), bars.localScale.z);
            bars.gameObject.SetActive(high > 0.01f);
        }
    }
}
