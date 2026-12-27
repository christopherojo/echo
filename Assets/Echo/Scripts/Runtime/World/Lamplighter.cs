using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The friend in one kingdom (<see cref="LanternFriend"/>): waits near the way, greets whoever comes, helps once
    /// (<see cref="FriendHelp"/>), and stays there from then on. In some kingdoms his lamp heals whoever is hurt (<see cref="LampGift"/>). Nobody can bump into him, strike him or be held up by him.
    /// </summary>
    public sealed class Lamplighter : MonoBehaviour, IStageWork
    {
        static readonly Collider[] Found = new Collider[48];

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] LamplighterConfig _config;
        [SerializeField] LanternFriend _friend;
        [SerializeField] FriendHelp _help;

        [Tooltip("His clip until somebody comes: Idle, Sit or Mourn.")]
        [SerializeField] string _waits = "Idle";

        [Tooltip("Somebody near to this is near to him.")]
        [SerializeField] Vector3 _middle;
        [SerializeField] bool _helpsFirst;

        static readonly Color LampGold = new Color(1f, 0.82f, 0.42f);

        FriendVisit _visit;
        LampGift _gift;
        EchoMotes _motes;
        float _flare;
        float _near;
        float _veryNear;
        float _looked;
        bool _fight;

        public LanternFriend Friend => _friend;
        public FriendHelp Aid => _help;
        public LamplighterConfig Config => _config;
        public IReadOnlyList<PlayerController> Players => _joinManager.Players;
        public VisitPhase Phase => _visit.Phase;
        public bool HasHelped => _visit.HasHelped;
        public Vector3 Middle => _middle;

        /// <summary>What his lamp has for each player in this kingdom; 0 for nothing.</summary>
        public float GiftHere => _config.GiftIn(gameObject.scene.name);

        void Awake()
        {
            _visit = new FriendVisit(_helpsFirst);
            _near = _helpsFirst ? _config.NearGate : _waits == "Mourn" ? _config.NearHome : _config.Near;
            _veryNear = _helpsFirst ? _config.VeryNearGate : _config.VeryNear;
            _gift = new LampGift(PlayerDeviceRoster.MaxPlayers, GiftHere);
            _help.Take(this);
        }

        /// <summary>Whoever has met him doesn't meet him again, not even if they left in the middle of it.</summary>
        public int Done => _visit != null && _visit.Phase != VisitPhase.Waits ? 1 : 0;

        public void SetDone(int done)
        {
            _visit.Finish();
            _gift.Finish();
            _help.Restore();
        }

        void Start() => _friend.Play(_waits, fade: 0f);

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            Vector3 nearest = Nearest(_middle, out float far);
            _looked -= dt;
            if (_visit.Phase == VisitPhase.Waits && _looked <= 0f)
            {
                _looked = 0.25f;
                _fight = far < _near + 2f && AnyFoe(_friend.transform.position, _config.FightReach, onlyAwake: true);
            }

            if (_visit.Tick(dt, far, _near, _veryNear, _fight, IsDone(nearest, dt)))
            {
                Begin();
            }

            _help.Go(dt);
            if (_visit.Phase != VisitPhase.Waits && _visit.Phase != VisitPhase.Rises)
            {
                Heal();
            }

            _flare = Mathf.MoveTowards(_flare, 0f, dt * 0.8f);
            // It burns high before them only as long as it still has something for one of them.
            float shine = _visit.Phase == VisitPhase.Helps ? 1f : _visit.Phase == VisitPhase.Stays ? far < _near + 3f && HasMore() ? 0.8f : 0.35f : 0f;
            _friend.Brighter = Mathf.MoveTowards(_friend.Brighter, Mathf.Max(shine, _flare), dt * (_flare > shine ? 5f : 1.5f));
        }

        bool HasMore()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && _gift.LeftFor(player.PlayerIndex) > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Light runs from his lamp into everybody near who is hurt, and heals them.</summary>
        void Heal()
        {
            const int Drops = 14;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead || !IsNear(player.transform.position))
                {
                    continue;
                }

                float given = _gift.Take(player.PlayerIndex, player.Life.Health.Max - player.Life.Health.Current);
                if (given <= 0f)
                {
                    continue;
                }

                if (_motes == null)
                {
                    _motes = new GameObject("Lamp Motes").AddComponent<EchoMotes>();
                    _motes.transform.SetParent(transform, false);
                }

                _flare = 1f;
                SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.7f, pitchJitter: 0f, cooldown: 0.08f, worldPos: _friend.Lamp);
                Vector3 last = player.transform.position + Vector3.up * 1.15f;
                Vector3 Chest() => player != null ? last = player.transform.position + Vector3.up * 1.15f : last;
                for (int i = 0; i < Drops; i++)
                {
                    Action arrives = i == Drops / 2 ? () => Reach(player, given) : (Action)null;
                    _motes.Send(_friend.Lamp, Chest, 0.05f * i, 0.8f, 0.7f + 0.3f * (i % 3), 0.5f * Mathf.Sin(i * 2.4f), 0.17f, LampGold, PlayerController.HealColor, arrives: arrives);
                }
            }
        }

        void Reach(PlayerController player, float given)
        {
            if (player == null)
            {
                return;
            }

            float healed = player.ReceiveHeal(given);
            if (healed < given)
            {
                _gift.Return(player.PlayerIndex, given - healed);
            }
        }

        bool IsNear(Vector3 at) => Within(at, _middle, _near) || Within(at, _friend.transform.position, _config.GiftReach);

        static bool Within(Vector3 at, Vector3 of, float reach) =>
            new Vector2(at.x - of.x, at.z - of.z).sqrMagnitude <= reach * reach && Mathf.Abs(at.y - of.y) < 6f;

        void Begin()
        {
            switch (_visit.Phase)
            {
                case VisitPhase.Rises when _waits == "Sit":
                    _friend.Play("GetUp", loops: false);
                    break;
                case VisitPhase.Greets:
                    _friend.Greet();
                    break;
                case VisitPhase.Stays when _help.Rest == "Sit":
                    _friend.Play("SitDown", loops: false);
                    break;
            }
        }

        /// <summary>Goes on with what he is at. True once he is through with it.</summary>
        bool IsDone(Vector3 nearest, float dt)
        {
            switch (_visit.Phase)
            {
                case VisitPhase.Rises:
                    return _waits == "Sit" ? _friend.IsOver : _waits != "Mourn" || _friend.TurnTo(nearest, dt, 25f) || _visit.Time > 2.5f;
                case VisitPhase.Greets:
                    return _friend.Greeting.IsDone;
                case VisitPhase.Helps:
                    return _help.Help(_visit.Time, dt);
                case VisitPhase.Stays:
                    if (_help.Rest != "Sit" || _friend.Now != "SitDown" || _friend.IsOver)
                    {
                        _friend.Play(_help.Rest, fade: 0.4f);
                    }

                    return false;
                default:
                    return false;
            }
        }

        /// <summary>Where the living player nearest to here is, and how far (level). Very far, if nobody lives.</summary>
        public Vector3 Nearest(Vector3 here, out float far)
        {
            Vector3 best = here;
            far = float.MaxValue;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 at = player.transform.position;
                float off = new Vector2(at.x - here.x, at.z - here.z).magnitude;
                if (off < far && Mathf.Abs(at.y - here.y) < 6f)
                {
                    far = off;
                    best = at;
                }
            }

            return best;
        }

        public bool Anyone(Func<Vector3, bool> here) => PartyFight.Anyone(_joinManager.Players, here);

        /// <summary>A living enemy is this near.</summary>
        public static bool AnyFoe(Vector3 here, float reach, bool onlyAwake)
        {
            int count = Physics.OverlapSphereNonAlloc(here, reach, Found, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (Found[i].TryGetComponent(out Enemy enemy) && !enemy.IsDead && (!onlyAwake || enemy.IsRoused))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
