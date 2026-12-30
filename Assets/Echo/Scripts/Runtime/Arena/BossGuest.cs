using Echo.Audio;
using Echo.Bosses;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>
    /// A boss away from its own stage. It stands ready as a rig that is switched off, and each time it is called a copy of that comes: so
    /// it is always whole, and with the copy everything goes that belongs to it. How it fights is its own affair, as at home.
    /// </summary>
    public sealed class BossGuest : MonoBehaviour, IBossGuest
    {
        static readonly Color Glow = new Color(0.62f, 0.4f, 1f);

        [SerializeField] string _title = "";
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("The boss with all that belongs to it, switched off.")]
        [SerializeField] GameObject _rig;

        [Tooltip("Its bar in the HUD; none if that is part of the rig.")]
        [SerializeField] GameObject _bar;

        [Tooltip("Is always where it is, for whoever leads a camera there.")]
        [SerializeField] Transform _body;

        [Tooltip("From the light it comes out of to its first step (s).")]
        [Min(0f)] [SerializeField] float _arrives = 0.8f;

        [Tooltip("How long it is still seen after the last blow (s).")]
        [Min(0f)] [SerializeField] float _falls = 3f;
        [SerializeField] Material _shards;
        [SerializeField] Material _glint;

        GuestVisit _visit;
        GameObject _here;
        GuestFight _fight;

        GuestVisit Visit => _visit ??= new GuestVisit(_arrives, _falls);

        public string Title => _title;
        public GuestStage Stage => Visit.Stage;
        public bool IsHere => Visit.IsHere;
        public bool IsBeaten => Visit.IsBeaten;
        public Transform Body => _body;

        /// <summary>The copy that is here, or null.</summary>
        public GameObject Rig => _here;

        /// <summary>It comes, whole. One that is still falling makes way for itself; one that fights fights on.</summary>
        public void Come()
        {
            if (Visit.Stage == GuestStage.Falling)
            {
                Leave();
            }

            if (!Visit.Come())
            {
                return;
            }

            _here = Instantiate(_rig, transform);
            _here.name = _rig.name;
            _here.SetActive(true);
            _fight = GuestFight.Of(_here, _joinManager);
            _fight.Arrive();
            Follow();
            foreach (Transform one in _fight.Bodies)
            {
                Burst(one.position, 44);
            }

            SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.9f, pitchJitter: 0f, cooldown: 0.5f, worldPos: _body.position, duckAmbience: true);
            BossGround.NotifyFightStarted();
        }

        public void Leave()
        {
            GuestStage was = Visit.Stage;
            if (!Visit.Leave())
            {
                return;
            }

            if (was != GuestStage.Falling)
            {
                _fight.Reset();
            }

            Clear();
            if (was != GuestStage.Falling)
            {
                BossGround.NotifyFightCalledOff();
            }
        }

        void Update()
        {
            if (!IsHere || GamePause.IsPaused)
            {
                return;
            }

            bool fights = Stage == GuestStage.Fighting;
            if (Visit.Tick(Time.deltaTime, fights && _fight.IsBeaten()))
            {
                switch (Stage)
                {
                    case GuestStage.Fighting:
                        _fight.Begin();
                        break;
                    case GuestStage.Falling:
                        BossGround.NotifyFightEnded();
                        break;
                    case GuestStage.Away:
                        if (!_fight.IsGone())
                        {
                            foreach (Transform one in _fight.Bodies)
                            {
                                Burst(one.position, 30);
                            }
                        }

                        Clear();
                        break;
                }
            }
            else if (fights)
            {
                _fight.GoOn();
            }
        }

        void LateUpdate()
        {
            if (IsHere)
            {
                Follow();
            }
        }

        /// <summary>Between them, if there are two. What has burst was last where it was.</summary>
        void Follow()
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (Transform one in _fight.Bodies)
            {
                if (one != null)
                {
                    sum += one.position;
                    count++;
                }
            }

            if (count > 0)
            {
                _body.position = sum / count;
            }
        }

        void Clear()
        {
            if (_here.TryGetComponent(out GuestHerd herd))
            {
                herd.Dismiss();
            }

            if (_here.TryGetComponent(out GuestBulwark bulwark))
            {
                bulwark.SendAway();
            }

            _here.SetActive(false);
            Destroy(_here);
            _here = null;
            _fight = null;
            if (_bar != null)
            {
                _bar.SetActive(false);
            }
        }

        void Burst(Vector3 at, int count)
        {
            ShardBurst.Spawn(_shards, at + Vector3.up * 1.2f, Vector3.up, Glow, Color.white, count, 6.5f, 0.24f);
            StarFlash.Spawn(_glint, at + Vector3.up * 1.6f, 1.8f, 0.4f);
        }
    }
}
