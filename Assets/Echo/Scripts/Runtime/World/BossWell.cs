using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Vfx;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.World
{
    /// <summary>
    /// A stone bowl a few steps before every boss, with the green light of life over it and flasks circling round (N392). As soon as
    /// somebody comes to it, the whole party is whole again and has its flasks filled up, and that is what a new try gives back.
    /// Each of them gets it once in a try, and whoever needs nothing keeps it for later. Their echoes it fills whenever they come, so
    /// that every boss fight begins with some to use (N427). It stands where <see cref="BossStart"/> says
    /// the fight begins, beside the way; no stage has to be built again for it. With Impossible, or if the players want it so, it
    /// stands dry and gives nothing (<see cref="Difficulty.WellsHeal"/>, N401).
    /// </summary>
    public sealed class BossWell : MonoBehaviour
    {
        const string Prefab = "BossWell";

        /// <summary>Two boss fights that begin at the same place share one.</summary>
        const float SamePlace = 4f;
        const float Tall = 1.7f, Wide = 0.62f, Level = 0.45f;

        /// <summary>Where a fight is said to begin may lie so much deeper or higher than the ground there (m).</summary>
        const float Off = 1.2f;

        static readonly float[] Aside = { 2.9f, 3.6f, 4.4f, 5.2f };

        /// <summary>Beside the way first, then behind (degrees from the way on). Never on the way.</summary>
        static readonly float[] Turns = { 75f, -75f, 100f, -100f, 130f, -130f, 160f, -160f, 180f };

        /// <summary>Where there is only a ledge or a bridge behind them: ahead, but still at the side.</summary>
        static readonly float[] Ahead = { 50f, -50f, 35f, -35f, 25f, -25f };

        [Tooltip("The light over the bowl; gone while there is nothing in it.")]
        [SerializeField] Transform _orb;

        [Tooltip("The flasks that circle round it.")]
        [SerializeField] Transform _flasks;
        [SerializeField] SmallLight _light;

        [Tooltip("Lies over the water while the well gives nothing at all (Impossible, or the players want it so).")]
        [SerializeField] GameObject _dry;

        readonly HashSet<int> _had = new HashSet<int>();
        PlayerJoinManager _party;
        EchoFlaskConfig _config;
        Vector3 _rest;
        float _given;
        bool _fights;

        /// <summary>Somebody can still get something from it. Nobody can while a boss fights: it is for before.</summary>
        public bool IsFull
        {
            get
            {
                if (_fights || !Difficulty.WellsHeal)
                {
                    return false;
                }

                foreach (PlayerController player in _party.Players)
                {
                    if (player != null && !_had.Contains(player.PlayerIndex))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>One before every boss of this stage.</summary>
        public static void PutAll(PlayerJoinManager party)
        {
            var places = new List<Vector3>();
            foreach (BossStart boss in BossStart.All)
            {
                if (boss.Scene == party.gameObject.scene.name && !places.Exists(place => Vector3.Distance(place, boss.Place) < SamePlace))
                {
                    places.Add(boss.Place);
                    Put(party, boss.Place, boss.Yaw);
                }
            }
        }

        /// <summary>The one that stands nearest to there; null in a stage without any.</summary>
        public static BossWell Nearest(Vector3 to)
        {
            BossWell nearest = null;
            foreach (BossWell one in FindObjectsByType<BossWell>(FindObjectsSortMode.None))
            {
                if (nearest == null || (one.transform.position - to).sqrMagnitude < (nearest.transform.position - to).sqrMagnitude)
                {
                    nearest = one;
                }
            }

            return nearest;
        }

        /// <summary>Beside the way that leads on from there. Null, if there is no room for it.</summary>
        public static BossWell Put(PlayerJoinManager party, Vector3 place, float yaw)
        {
            var prefab = Resources.Load<BossWell>(Prefab);
            Physics.SyncTransforms();
            if (prefab == null || !Spot(place, yaw, out Vector3 at))
            {
                Debug.LogWarning($"[Echo] No room for a well at {place} in {party.gameObject.scene.name}.");
                return null;
            }

            BossWell well = Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f));
            well.name = Prefab;
            SceneManager.MoveGameObjectToScene(well.gameObject, party.gameObject.scene);
            well._party = party;
            return well;
        }

        /// <summary>Level ground with nothing on it that somebody at the place can see and walk to.</summary>
        static bool Spot(Vector3 place, float yaw, out Vector3 spot)
        {
            if (Ground(place, place.y, Off, out Vector3 stands) && (Spot(stands, yaw, Turns, out spot) || Spot(stands, yaw, Ahead, out spot)))
            {
                return true;
            }

            // Where a lift arrives there is no ground yet, or only what lies far below it: the place itself is right.
            return Spot(place, yaw, Turns, out spot) || Spot(place, yaw, Ahead, out spot);
        }

        static bool Spot(Vector3 place, float yaw, float[] turns, out Vector3 spot)
        {
            foreach (float aside in Aside)
            {
                foreach (float turn in turns)
                {
                    Vector3 to = place + Quaternion.Euler(0f, yaw + turn, 0f) * Vector3.forward * aside;
                    if (Ground(to, place.y, Level, out spot) && Free(spot) && IsLevelRound(spot) && Sees(place + Vector3.up, spot + Vector3.up))
                    {
                        return true;
                    }
                }
            }

            spot = place;
            return false;
        }

        /// <summary>The players may already stand there; they are neither ground nor in the way.</summary>
        static bool Ground(Vector3 at, float height, float within, out Vector3 ground)
        {
            float nearest = float.PositiveInfinity;
            ground = at;
            bool level = false;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(at.x, height + 1.2f, at.z), Vector3.down, 1.2f + within, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance < nearest && !IsPlayer(hit.collider))
                {
                    nearest = hit.distance;
                    ground = hit.point;
                    level = hit.normal.y > 0.9f;
                }
            }

            return level && Mathf.Abs(ground.y - height) < within;
        }

        static bool Free(Vector3 at) => System.Array.TrueForAll(
            Physics.OverlapCapsule(at + Vector3.up * (Wide + 0.2f), at + Vector3.up * Tall, Wide, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), IsPlayer);

        static bool Sees(Vector3 from, Vector3 to) => System.Array.TrueForAll(
            Physics.RaycastAll(from, to - from, Vector3.Distance(from, to), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), hit => IsPlayer(hit.collider));

        static bool IsPlayer(Collider one) => one.GetComponentInParent<PlayerController>() != null;

        /// <summary>It neither stands over an edge nor half in a slope.</summary>
        static bool IsLevelRound(Vector3 at)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 side = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 0.8f;
                if (!Ground(at + side, at.y, Level, out Vector3 ground) || Mathf.Abs(ground.y - at.y) > 0.22f)
                {
                    return false;
                }
            }

            return true;
        }

        void Awake()
        {
            _config = EchoFlaskLink.Load();
            _rest = _orb.localPosition;
        }

        void OnEnable()
        {
            PartyReturn.WentBack += Refill;
            BossGround.FightStarted += Shut;
            BossGround.FightEnded += Open;
        }

        void OnDisable()
        {
            PartyReturn.WentBack -= Refill;
            BossGround.FightStarted -= Shut;
            BossGround.FightEnded -= Open;
        }

        void Shut() => _fights = true;

        void Open() => _fights = false;

        /// <summary>A new try: everybody can have it again.</summary>
        void Refill()
        {
            _fights = false;
            _had.Clear();
        }

        void Update()
        {
            float delta = Time.deltaTime;
            if (_dry.activeSelf == Difficulty.WellsHeal)
            {
                _dry.SetActive(!Difficulty.WellsHeal);
            }

            float size = Mathf.MoveTowards(_orb.localScale.x, IsFull ? 1f : 0f, delta * (IsFull ? 1.2f : 5f));
            _given = Mathf.MoveTowards(_given, 0f, delta);
            _orb.localScale = Vector3.one * Mathf.Max(0.001f, size);
            _orb.localPosition = _rest + Vector3.up * (0.07f * Mathf.Sin(Time.time * 2.3f));
            _orb.localRotation = Quaternion.Euler(0f, Time.time * 40f, 0f);
            _flasks.localRotation = Quaternion.Euler(0f, Time.time * -95f, 0f);
            _light.Glow = Mathf.Max(size, _given);
            for (int i = 0; !_fights && i < _party.Players.Count; i++)
            {
                if (IsHere(_party.Players[i]))
                {
                    Give();
                    return;
                }
            }
        }

        bool IsHere(PlayerController player)
        {
            if (player == null || player.IsDead)
            {
                return false;
            }

            Vector3 offset = player.transform.position - transform.position;
            return Mathf.Abs(offset.y) < 2f && new Vector2(offset.x, offset.z).sqrMagnitude <= _config.WellRadius * _config.WellRadius;
        }

        /// <summary>It comes to them, wherever they are, even if they have had it in this try: the next fight begins without a way out.</summary>
        public void ComeToThem()
        {
            Refill();
            Give();
        }

        void Give()
        {
            if (!Difficulty.WellsHeal)
            {
                return;
            }

            bool any = false;
            foreach (PlayerController player in _party.Players)
            {
                if (player == null)
                {
                    continue;
                }

                if (!_had.Contains(player.PlayerIndex) && player.NeedsRefreshing(_config.BossFlasks))
                {
                    player.Refresh(_config.BossFlasks);
                    _had.Add(player.PlayerIndex);
                    CheckpointRefugeVfx.SpawnFlaskRefill(player.transform.position);
                    any = true;
                }

                any |= player.FillEchoes();
            }

            if (!any)
            {
                return;
            }

            _given = 1f;
            CheckpointRefugeVfx.SpawnRefuge(transform.position, flaskRefilled: true);
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.75f, pitchJitter: 0f, cooldown: 0.1f, worldPos: transform.position);
            SoundPlayer.PlayCue(lib => lib.FlaskRefill, volume: 0.7f, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: transform.position);
            if (PartyReturn.Here != null && PartyReturn.Here.Party == _party)
            {
                // This is what a new try gives back.
                PartyReturn.Here.Save();
            }
        }
    }
}
