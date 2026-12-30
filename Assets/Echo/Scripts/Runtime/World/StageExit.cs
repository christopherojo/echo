using System.Collections.Generic;
using Echo.Bosses;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The way out of a stage: once every player stands in it, the party travels on (<see cref="StageTravel"/>). While
    /// someone is missing it shows their mask and where they are, and soon leads them there (<see cref="LeadingLights"/>); while the shard is still behind them it stays shut and
    /// shows that. With no next scene it is the end of the journey so far, and leads back to the title screen.
    /// </summary>
    public sealed class StageExit : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] StageTravelConfig _config;

        [Tooltip("Footprint: x min, z min, width, depth.")]
        [SerializeField] Rect _area;

        [Tooltip("Scene to travel to. Empty: the end of the journey so far.")]
        [SerializeField] string _nextScene = "";

        [Tooltip("Where the party earns the shard it carries on. Shut until they have it (optional).")]
        [SerializeField] MillHareArena _arena;

        [Tooltip("Whoever keeps the way here. It leads nowhere before they are beaten (optional).")]
        [SerializeField] BossGround _guard;

        [Tooltip("Where they walk on by themselves while the picture goes dark (x, z; length 0 to 1). Zero: they stand still.")]
        [SerializeField] Vector2 _onward;

        [Tooltip("How long the picture takes to go dark (s). 0: as long as everywhere.")]
        [Min(0f)] [SerializeField] float _fade;

        readonly List<Traveller> _party = new List<Traveller>();
        readonly Trail[] _trails = new Trail[PlayerDeviceRoster.MaxPlayers];
        LeadingLights _lights;
        float _waited;
        StageGate _gate;
        GlyphSign _sign;

        public StageGate Gate => _gate;

        /// <summary>What leads whoever is missing; null until somebody had to be.</summary>
        public LeadingLights Lights => _lights;
        public string NextScene { get => _nextScene; set => _nextScene = value; }

        /// <summary>Nobody keeps it, or whoever did is beaten and the way is clear: over the ferry's ramp only once it has landed.</summary>
        public bool IsOpen => _guard == null || _guard.State == CourtState.Won && _guard.WayOnOpen && (!(_guard is FerryArena ferry) || ferry.HasLanded);

        /// <summary>The picture that stands at the top of the screen, or null: a missing player's mask or the shard.</summary>
        public Sprite Sign => _sign != null ? _sign.Shown : null;

        void Awake()
        {
            _gate = new StageGate(_area, _config != null ? _config.GatherTime : 0f);
        }

        void Update()
        {
            if (GamePause.IsPaused || StageTravel.IsTravelling || !IsOpen)
            {
                return;
            }

            _party.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                Trail trail = _trails[player.PlayerIndex] ??= new Trail();
                trail.Walk(player.transform.position);
                _party.Add(new Traveller(player.transform.position, !player.IsDead, player.InputSource.Devices.Count > 0));
            }

            // The mill's north gate already stands in the way. This holds even if someone gets past it.
            if (_arena != null && _arena.ShardsTaken == 0)
            {
                Point(AnyoneHere(), EchoGlyphs.Load().Shard, InkUi.Gold, _arena.transform.position);
                return;
            }

            bool leave = _gate.Tick(_party, Time.deltaTime);
            bool waiting = _gate.Phase == GatePhase.Waiting;
            PlayerController missing = waiting ? _joinManager.Players[_gate.Missing[0]] : null;
            Point(waiting, EchoGlyphs.Load().Guard, waiting ? missing.Color : Color.white, waiting ? missing.transform.position : Vector3.zero);
            _waited = waiting ? _waited + Time.deltaTime : 0f;
            Lead(waiting && _config != null && _waited >= _config.LeadAfter && !missing.IsDead ? missing : null);
            if (leave)
            {
                int shards = (PartyHandoff.Current?.Shards ?? 0) + (_arena != null ? _arena.ShardsTaken : 0);
                StageTravel.Begin(_config, _joinManager, _nextScene.Length > 0 ? _nextScene : SceneNames.MainMenu, shards, Failed, onward: _onward, fade: _fade);
            }
        }

        /// <summary>Shows them the way their partner went. Null: nobody has to be led.</summary>
        void Lead(PlayerController missing)
        {
            _joinManager.Favoured = missing;
            if (missing == null)
            {
                _lights?.Stop();
                return;
            }

            _lights ??= LeadingLights.Create(transform, _config);
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != missing && _gate.Contains(player.transform.position))
                {
                    _lights.Lead(missing, _trails[player.PlayerIndex], player.transform.position);
                    return;
                }
            }
        }

        bool AnyoneHere()
        {
            foreach (Traveller traveller in _party)
            {
                if (traveller.Alive && _gate.Contains(traveller.Position))
                {
                    return true;
                }
            }

            return false;
        }

        void Failed()
        {
            _gate.Rearm();
            Debug.LogError($"[Echo] {_nextScene} could not be loaded; staying here.");
        }

        /// <summary>Shows a picture with an arrow from here to where it is, or nothing.</summary>
        void Point(bool show, Sprite picture, Color color, Vector3 where)
        {
            if (!show)
            {
                _sign?.Hide();
                return;
            }

            if (_sign == null)
            {
                _sign = GlyphSign.Create(transform, "Exit Sign", GlyphSign.UnderTheLevel);
            }

            _sign.Show(picture, color, GlyphSign.Angle(Camera.main, transform.position, where));
        }
    }
}
