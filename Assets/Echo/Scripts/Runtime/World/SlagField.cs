using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The lake of slag and the stations in it (<see cref="SlagWork"/>). Water from a valve turns the channels beside it to a crust
    /// that bears, as long as somebody holds it and a little longer. Until the quay's main is turned the valves only spit, and the
    /// lamps on its pipe run back to it. The field's own main makes every channel hold for good and reveals a hidden reward.
    /// Whoever falls in has fallen off the land. The columns that climb out of the lake are <see cref="LavaColumns"/>.
    /// With three or four players the two arms round the middle of the lake want both their valves held at once, so the party goes
    /// round on both sides: over each of the two hangs a light for either of them.
    /// </summary>
    public sealed class SlagField : MonoBehaviour, IStageWork, IRiddle
    {
        const float EnemyCheck = 0.25f;

        /// <summary>A crust sinks this far as it gives (m).</summary>
        const float Sag = 0.22f;

        /// <summary>The lights over two valves that belong together: so high over them, so far apart, and seen from so near one of them (m).</summary>
        const float LightsHigh = 2f, LightsApart = 0.7f, LightsFrom = 9f;

        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly Color Heat = new Color(1f, 0.42f, 0.08f);
        static readonly Color Gold = new Color(1f, 0.84f, 0.3f);
        static readonly Color Steam = new Color(0.93f, 0.93f, 0.97f), SteamShade = new Color(0.76f, 0.74f, 0.84f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AshforgeConfig _config;
        [Tooltip("Each station's valve: its hand wheel.")]
        [SerializeField] Transform[] _wheels = new Transform[0];

        [Tooltip("The two stations each channel joins, and its crust, with a collider along its z.")]
        [SerializeField] Vector2Int[] _channels = new Vector2Int[0];
        [SerializeField] BoxCollider[] _crusts = new BoxCollider[0];

        [Tooltip("Hidden reward (optional), revealed when the field's own main is open.")]
        [SerializeField] GameObject _bottomMainReward;

        [Tooltip("The quay's main: without it no channel stays cold long enough to cross. And the lamps on its pipe up to here.")]
        [SerializeField] HandWheel _pressure;
        [SerializeField] LampRun _pipe;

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
        MaterialPropertyBlock _block;
        DustCloud _steam;
        float _sinceCheck;
        bool _rewardRevealed;
        bool _shownSource;
        bool _isBehind;

        /// <summary>The valves before the station where two channels meet, and over each of them a light for every one of them.</summary>
        readonly List<int> _arms = new List<int>();
        readonly List<HandLight> _hands = new List<HandLight>();
        PlayerController[] _holders;

        public SlagWork Work { get; private set; }
        public bool BottomMainRewardRevealed => _rewardRevealed;

        /// <summary>How many it has taken, players and enemies.</summary>
        public int Falls { get; private set; }
        public int Burnt { get; private set; }
        public bool IsHeld(int station) => _held[station];
        public Vector3 Valve(int station) => _wheels[station].position;

        /// <summary>How high the metal stands, and which way a channel runs.</summary>
        public float Surface => _surface;
        public Vector3 Along(int channel) => _crusts[channel].transform.forward;

        void Awake()
        {
            Work = new SlagWork(_channels, _config.ThawTime) { Pressed = false, Spit = _config.SpitTime, SpitRest = _config.SpitRest };
            _held = new bool[_wheels.Length];
            _holders = new PlayerController[_wheels.Length];
            for (int i = 0; i < _channels.Length; i++)
            {
                if (Work.IsArm(i))
                {
                    _arms.Add(_channels[i].x);
                }
            }

            for (int i = 0; i < _arms.Count * _arms.Count; i++)
            {
                _hands.Add(new HandLight(transform, 0.38f));
            }

            _focusedStation = new bool[_wheels.Length];
            _block = new MaterialPropertyBlock();
            _shown = new Renderer[_crusts.Length][];
            _rest = new Vector3[_crusts.Length];
            _steam = new DustCloud(transform, _debrisMaterial, Steam, SteamShade, 700);
            for (int i = 0; i < _crusts.Length; i++)
            {
                _shown[i] = _crusts[i].GetComponentsInChildren<Renderer>();
                _rest[i] = _crusts[i].transform.localPosition;
                _crusts[i].gameObject.SetActive(false);
            }

            if (_bottomMainReward != null)
            {
                _bottomMainReward.SetActive(false);
            }

            _pressure.IsNeeded = true;
            _main.Opened += OnMainOpened;
            _pressure.Opened += OnPressure;
            EchoHelpLock.Hold(IsOverTheLake);
        }

        /// <summary>Jumps that an echo makes longer would lead from stone to stone and past the wheels: not before the crusts hold.</summary>
        bool IsOverTheLake(Vector3 at)
        {
            if (IsSolved)
            {
                return false;
            }

            const float shore = 4f;
            foreach (BoxCollider crust in _crusts)
            {
                Transform one = crust.transform;
                Vector3 off = one.InverseTransformPoint(at);
                Vector3 size = Vector3.Scale(crust.size, one.lossyScale) * 0.5f;
                off = Vector3.Scale(off - crust.center, one.lossyScale);
                if (Mathf.Abs(off.x) < size.x + 9f && Mathf.Abs(off.z) < size.z + shore && Mathf.Abs(off.y) < 8f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>1: the water has its pressure. 2: every channel holds for good.</summary>
        public int Done => Work.Sealed ? 2 : Work.Pressed ? 1 : 0;

        public void SetDone(int done)
        {
            Work.Pressed = true;
            if (done < 2)
            {
                return;
            }

            Work.Finish();
            foreach (BoxCollider crust in _crusts)
            {
                crust.gameObject.SetActive(true);
            }

            _rewardRevealed = true;
            if (_bottomMainReward != null)
            {
                _bottomMainReward.SetActive(true);
            }
        }

        /// <summary>Every channel holds for good; or everybody has come over without that.</summary>
        public bool IsSolved => Work.Sealed || _isBehind;
        public Vector3 Place => _main.Wheel.position;

        /// <summary>The field's own main opens by itself, and the quay's before it if nobody has turned that.</summary>
        public void Solve()
        {
            _pressure.Solve();
            _main.Solve();
        }

        void OnDestroy()
        {
            if (_main != null)
            {
                _main.Opened -= OnMainOpened;
            }

            if (_pressure != null)
            {
                _pressure.Opened -= OnPressure;
            }

            EchoHelpLock.Free(IsOverTheLake);
        }

        /// <summary>The water arrives: every valve blows off steam and every channel turns hard once, while the camera looks this way.</summary>
        void OnPressure()
        {
            Work.Flush();
            foreach (Transform wheel in _wheels)
            {
                _steam.Ring(wheel.position, 2.2f, 26, 1f);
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
            Work.Hold = players.Count > 1 ? _config.HoldTogether : _config.HoldAlone;
            Work.AreArmsJoined = HandPlaces.Standing(players) > 2;
            for (int i = 0; i < _wheels.Length; i++)
            {
                _held[i] = false;
                _holders[i] = null;
                foreach (PlayerController player in players)
                {
                    Vector3 off = player.transform.position - _wheels[i].position;
                    float up = off.y;
                    off.y = 0f;
                    if (!player.IsDead && Mathf.Abs(up) < 2.4f && off.magnitude < _config.ValveReach)
                    {
                        _held[i] = true;
                        _holders[i] ??= player;
                    }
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
                if (!Work.Pressed && !Work.Sealed)
                {
                    Lack(_wheels[focusOwner].position);
                }
                else if ((_held[pair.x] || _held[pair.y]) && !_focusedStation[focusOwner] && !Work.Sealed && _wheels[focusOwner] != _main.Wheel)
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

            // The lake lies right across the way north: whoever stands beyond it has crossed.
            _isBehind |= PartyFight.Anyone(players, at => at.z > _area.yMax) && !PartyFight.Anyone(players, at => at.z <= _area.yMax);
            Show();
            ShowHands(players, dt);
            Take(players);
            Burn(dt);
        }

        /// <summary>The valve spits and runs dry: the lamps on the pipe go back to where the water is shut off, and the first time the camera does too.</summary>
        void Lack(Vector3 valve)
        {
            ShardBurst.Spawn(_debrisMaterial, valve, Vector3.up, Steam, SteamShade, 9, 3.5f, 0.14f);
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.45f, pitchJitter: 0.08f, cooldown: 0.4f, worldPos: valve);
            _pipe.Wave.Call();
            if (!_shownSource)
            {
                _shownSource = true;
                MechanismCameraFocus.Play(this, _pressure.Wheel.position, duration: 2.6f, focusWeight: 8f);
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

        /// <summary>Whoever holds one of two valves that belong together sees over it that the other one is missing, and there too.</summary>
        void ShowHands(IReadOnlyList<PlayerController> players, float dt)
        {
            bool shows = Work.AreArmsJoined && Work.Pressed && !Work.Sealed
                && _arms.Exists(arm => PartyFight.Anyone(players, at => (at - _wheels[arm].position).sqrMagnitude < LightsFrom * LightsFrom));
            for (int over = 0; over < _arms.Count; over++)
            {
                for (int whose = 0; whose < _arms.Count; whose++)
                {
                    PlayerController holder = _holders[_arms[whose]];
                    _hands[over * _arms.Count + whose].Tick(dt, shows, HandLight.InRow(_wheels[_arms[over]].position + Vector3.up * LightsHigh, whose, _arms.Count, LightsApart),
                        holder != null ? holder.Color : (Color?)null);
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
                    player.FallOff(_firm.TryGetValue(player, out Vector3 last) ? last : _wheels[0].position + new Vector3(-1f, -1.2f, -2f));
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
