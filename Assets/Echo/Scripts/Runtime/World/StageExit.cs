using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The way out of a stage: once every player stands in it, the party travels on (<see cref="StageTravel"/>). While
    /// someone is missing it says who, and while the shard is still behind them it stays shut. With no next scene it is the
    /// end of this build, and only says so.
    /// </summary>
    public sealed class StageExit : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] StageTravelConfig _config;

        [Tooltip("Footprint: x min, z min, width, depth.")]
        [SerializeField] Rect _area;

        [Tooltip("Scene to travel to. Empty: the end of this build.")]
        [SerializeField] string _nextScene = "";

        [SerializeField] Caption _message;
        [SerializeField] string _endText = "";

        const string ShardText = "The crown shard is still in the mill.";

        [Tooltip("Where the party earns the shard it carries on. Shut until they have it (optional).")]
        [SerializeField] Echo.Bosses.MillHareArena _arena;

        readonly List<Traveller> _party = new List<Traveller>();
        StageGate _gate;
        GameObject _endSummary;

        public StageGate Gate => _gate;
        public string NextScene { get => _nextScene; set => _nextScene = value; }
        public string Message => _message != null ? _message.Shown : "";
        public bool ShowingSummary => _endSummary != null && _endSummary.activeSelf;

        void Awake()
        {
            _gate = new StageGate(_area, _config != null ? _config.GatherTime : 0f);
            Say("");
        }

        void Update()
        {
            if (GamePause.IsPaused || StageTravel.IsTravelling)
            {
                return;
            }

            _party.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                _party.Add(new Traveller(player.transform.position, !player.IsDead, player.InputSource.Devices.Count > 0));
            }

            if (_nextScene.Length == 0)
            {
                bool here = AnyoneHere();
                Say(here ? _endText : "");
                ShowEndSummary(here);
                return;
            }

            // The mill's north gate already stands in the way. This holds even if someone gets past it.
            if (_arena != null && _arena.ShardsTaken == 0)
            {
                Say(AnyoneHere() ? ShardText : "");
                return;
            }

            bool leave = _gate.Tick(_party, Time.deltaTime);
            Say(_gate.Phase == GatePhase.Waiting ? $"Waiting for Player {_gate.Missing[0] + 1}" : "");
            if (leave)
            {
                int shards = (PartyHandoff.Current?.Shards ?? 0) + (_arena != null ? _arena.ShardsTaken : 0);
                StageTravel.Begin(_config, _joinManager, _nextScene, shards, Failed);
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

        void Say(string text)
        {
            if (_message != null && text != _message.Shown)
            {
                _message.Show(text);
            }
        }

        void ShowEndSummary(bool show)
        {
            if (!show)
            {
                if (_endSummary != null)
                {
                    Destroy(_endSummary);
                    _endSummary = null;
                }

                return;
            }

            if (_endSummary != null || _joinManager == null || _joinManager.Stats == null)
            {
                return;
            }

            _endSummary = new GameObject("End Summary Canvas");
            var canvas = _endSummary.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var scaler = _endSummary.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            int liveCollectibles = GoldenHareTracker.TotalInStage;
            StageSummaryPanel.Build(
                _endSummary.transform,
                _joinManager.Stats.Snapshot(_joinManager.PartyConfig, activeScene, liveCollectibles),
                activeScene,
                liveCollectibles);
        }
    }
}
