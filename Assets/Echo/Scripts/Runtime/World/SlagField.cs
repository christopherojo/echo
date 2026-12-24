using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The lake of slag and the stations in it (<see cref="SlagWork"/>). Water from a valve turns the channels beside it to a crust
    /// that bears, as long as somebody holds it and a little longer. Lava mains animate rising and sinking slowly from the molten
    /// pool, and permanently locking the bottom main reveals a hidden Easter Egg reward.
    /// </summary>
    public sealed class SlagField : MonoBehaviour
    {
        const float EnemyCheck = 0.25f;

        /// <summary>A crust sinks this far as it gives (m).</summary>
        const float Sag = 0.22f;

        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly Color Heat = new Color(1f, 0.42f, 0.08f);
        static readonly Color Gold = new Color(1f, 0.84f, 0.3f);
        static readonly Color Steam = new Color(0.93f, 0.93f, 0.97f), SteamShade = new Color(0.76f, 0.74f, 0.84f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AshforgeConfig _config;
        [SerializeField] StageNotes _notes;

        [Tooltip("Each station's valve: its hand wheel.")]
        [SerializeField] Transform[] _wheels = new Transform[0];

        [Tooltip("The two stations each channel joins, and its crust, with a collider along its z.")]
        [SerializeField] Vector2Int[] _channels = new Vector2Int[0];
        [SerializeField] BoxCollider[] _crusts = new BoxCollider[0];

        [Tooltip("Animated molten main pillars rising and sinking slowly out of the lava lake.")]
        [SerializeField] Transform[] _lavaMains = new Transform[0];

        [Tooltip("Hidden Easter Egg reward revealed when the bottom main is permanently locked.")]
        [SerializeField] GameObject _bottomMainReward;

        [Tooltip("The quay's main: the channels stay cold longer.")]
        [SerializeField] HandWheel _pressure;

        [Tooltip("The field's own main: they stay cold for good.")]
        [SerializeField] HandWheel _main;

        [Tooltip("The lake (x, z), and how high the metal stands.")]
        [SerializeField] Rect _area;
        [SerializeField] float _surface;
        [SerializeField] Material _debrisMaterial;

        readonly Dictionary<PlayerController, Vector3> _firm = new Dictionary<PlayerController, Vector3>();
        bool[] _held;
        bool[] _focusedStation;
        Renderer[][] _shown;
        Vector3[] _rest;
        Vector3[] _lavaMainBase;
        MaterialPropertyBlock _block;
        DustCloud _steam;
        float _sinceCheck;
        bool _rewardRevealed;

        public SlagWork Work { get; private set; }
        public bool BottomMainRewardRevealed => _rewardRevealed;

        /// <summary>How many it has taken, players and enemies.</summary>
        public int Falls { get; private set; }
        public int Burnt { get; private set; }
        public bool IsHeld(int station) => _held[station];
        public Vector3 Valve(int station) => _wheels[station].position;

        void Awake()
        {
            Work = new SlagWork(_channels, _config.ThawTime);
            _held = new bool[_wheels.Length];
            _focusedStation = new bool[_wheels.Length];
            _block = new MaterialPropertyBlock();
            _shown = new Renderer[_crusts.Length][];
            _rest = new Vector3[_crusts.Length];
            _lavaMainBase = new Vector3[_lavaMains.Length];
            _steam = new DustCloud(transform, _debrisMaterial, Steam, SteamShade, 700);
            for (int i = 0; i < _crusts.Length; i++)
            {
                _shown[i] = _crusts[i].GetComponentsInChildren<Renderer>();
                _rest[i] = _crusts[i].transform.localPosition;
                _crusts[i].gameObject.SetActive(false);
            }

            for (int i = 0; i < _lavaMains.Length; i++)
            {
                if (_lavaMains[i] != null)
                {
                    _lavaMainBase[i] = _lavaMains[i].localPosition;
                }
            }

            if (_bottomMainReward != null)
            {
                _bottomMainReward.SetActive(false);
            }

            _main.Opened += OnMainOpened;
        }

        void OnDestroy()
        {
            if (_main != null)
            {
                _main.Opened -= OnMainOpened;
            }
        }

        void OnMainOpened()
        {
            Work.Seal();
            if (_rewardRevealed)
            {
                return;
            }

            _rewardRevealed = true;
            if (_bottomMainReward != null)
            {
                _bottomMainReward.SetActive(true);
                SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _bottomMainReward.transform.position);
                ShardBurst.Spawn(_debrisMaterial, _bottomMainReward.transform.position + Vector3.up * 0.8f, Vector3.up, Gold, Color.white, 30, 6.5f, 0.22f);
            }

            if (_notes != null)
            {
                _notes.Say("Secret revealed: The Bottom Main's Golden Hare!", 5f);
            }

            foreach (PlayerController p in _joinManager.Players)
            {
                if (p != null && !p.IsDead)
                {
                    p.ReceiveHeal(30f);
                }
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Work.Hold = (players.Count > 1 ? _config.HoldTogether : _config.HoldAlone) * (_pressure.IsDone ? _config.PressureShare : 1f);
            for (int i = 0; i < _wheels.Length; i++)
            {
                _held[i] = false;
                foreach (PlayerController player in players)
                {
                    Vector3 off = player.transform.position - _wheels[i].position;
                    float up = off.y;
                    off.y = 0f;
                    _held[i] |= !player.IsDead && Mathf.Abs(up) < 2.4f && off.magnitude < _config.ValveReach;
                }

                if (_held[i] && !Work.Sealed && _wheels[i] != _main.Wheel)
                {
                    _wheels[i].Rotate(Vector3.up, 220f * dt, Space.Self);
                }
            }

            Work.Tick(dt, _held);
            foreach (int channel in Work.Cooled)
            {
                Cover(channel, true);
                Vector2Int pair = _channels[channel];
                int focusOwner = _held[pair.x] ? pair.x : pair.y;
                if (!_focusedStation[focusOwner] && !Work.Sealed && _wheels[focusOwner] != _main.Wheel)
                {
                    _focusedStation[focusOwner] = true;
                    Vector3 mid = _crusts[channel].transform.TransformPoint(_crusts[channel].center);
                    MechanismCameraFocus.Play(this, mid, duration: 1.25f, focusWeight: 6.5f, initialShake: 0.16f);
                }
            }

            foreach (int channel in Work.Melted)
            {
                Cover(channel, false);
            }

            AnimateLavaMains();
            Show();
            Take(players);
            Burn(dt);
        }

        void AnimateLavaMains()
        {
            for (int i = 0; i < _lavaMains.Length; i++)
            {
                Transform main = _lavaMains[i];
                if (main == null)
                {
                    continue;
                }

                if (Work.Sealed)
                {
                    // Lock mains triumphantly upright once permanently activated.
                    main.localPosition = Vector3.Lerp(main.localPosition, _lavaMainBase[i] + Vector3.up * 0.9f, Time.deltaTime * 2f);
                }
                else
                {
                    float wave = Mathf.Sin(Time.time * 0.85f + i * 1.4f);
                    main.localPosition = _lavaMainBase[i] + Vector3.up * (wave * 0.85f);
                }
            }
        }

        /// <summary>The crust comes, or goes, in a line of steam.</summary>
        void Cover(int channel, bool cold)
        {
            BoxCollider crust = _crusts[channel];
            crust.gameObject.SetActive(cold);
            Vector3 middle = crust.transform.TransformPoint(crust.center);
            Vector3 along = crust.transform.forward * (crust.size.z * 0.5f);
            _steam.Line(middle - along, middle + along, 1.6f, cold ? 34 : 16, cold ? 0.9f : 0.5f);
            if (!cold)
            {
                ShardBurst.Spawn(_debrisMaterial, middle, Vector3.up, Heat, new Color(0.3f, 0.22f, 0.27f), 14, 4f, 0.2f);
            }

            CameraShake.Add(0.08f);
        }

        void Show()
        {
            for (int i = 0; i < _crusts.Length; i++)
            {
                if (!Work.IsSolid(i))
                {
                    continue;
                }

                float glow = Work.Glow(i);
                _crusts[i].transform.localPosition = _rest[i] + Vector3.down * (glow * glow * Sag);
                Color heat = Heat;
                heat.a = glow * 0.92f;
                _block.SetColor(FlashColorId, heat);
                foreach (Renderer renderer in _shown[i])
                {
                    renderer.SetPropertyBlock(_block);
                }
            }
        }

        bool IsIn(Vector3 at) => at.y < _surface - 0.25f && _area.Contains(new Vector2(at.x, at.z));

        void Take(IReadOnlyList<PlayerController> players)
        {
            foreach (PlayerController player in players)
            {
                if (player.IsDead)
                {
                    continue;
                }

                Vector3 at = player.transform.position;
                if (IsIn(at))
                {
                    Falls++;
                    CameraShake.Add(0.4f);
                    ShardBurst.Spawn(_debrisMaterial, new Vector3(at.x, _surface, at.z), Vector3.up, Heat, Color.white, 26, 6f, 0.2f);
                    player.CarryTo(_firm.TryGetValue(player, out Vector3 last) ? last : _wheels[0].position + new Vector3(-1f, -1.2f, -2f),
                        _config.SlagDamage * (players.Count > 1 ? 1f : _config.AloneDamage));
                }
                else if (player.IsGrounded && _area.Contains(new Vector2(at.x, at.z)) && IsFirm(at))
                {
                    _firm[player] = at;
                }
            }
        }

        void Burn(float dt)
        {
            _sinceCheck += dt;
            if (_sinceCheck < EnemyCheck)
            {
                return;
            }

            _sinceCheck = 0f;
            foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (!enemy.IsDead && IsIn(enemy.transform.position))
                {
                    Burnt++;
                    ShardBurst.Spawn(_debrisMaterial, enemy.transform.position + Vector3.up, Vector3.up, Heat, Color.white, 20, 6f, 0.2f);
                    enemy.Drown();
                }
            }
        }

        /// <summary>Stone all round, and none of it a crust.</summary>
        bool IsFirm(Vector3 at)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 aside = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward * _config.FirmReach;
                if (!Physics.Raycast(at + aside + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 1.1f, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                    || System.Array.IndexOf(_crusts, hit.collider) >= 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
