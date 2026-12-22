using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.World
{
    /// <summary>
    /// The way out of a stage: once every player stands in it, the party travels on (<see cref="StageTravel"/>). While
    /// someone is missing it says who. With no next scene it is the end of this build, and only says so.
    /// </summary>
    public sealed class StageExit : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] StageTravelConfig _config;

        [Tooltip("Footprint: x min, z min, width, depth.")]
        [SerializeField] Rect _area;

        [Tooltip("Scene to travel to. Empty: the end of this build.")]
        [SerializeField] string _nextScene = "";

        [SerializeField] Text _message;
        [SerializeField] string _endText = "";

        [Tooltip("Counts the shard the party carries on (optional).")]
        [SerializeField] Echo.Bosses.MillHareArena _arena;

        readonly List<Traveller> _party = new List<Traveller>();
        StageGate _gate;

        public StageGate Gate => _gate;
        public string NextScene { get => _nextScene; set => _nextScene = value; }
        public string Message => _message != null && _message.gameObject.activeSelf ? _message.text : "";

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
                bool anyone = false;
                foreach (Traveller traveller in _party)
                {
                    anyone |= traveller.Alive && _gate.Contains(traveller.Position);
                }

                Say(anyone ? _endText : "");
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

        void Failed()
        {
            _gate.Rearm();
            Debug.LogError($"[Echo] {_nextScene} could not be loaded; staying here.");
        }

        void Say(string text)
        {
            if (_message == null)
            {
                return;
            }

            _message.text = text;
            _message.gameObject.SetActive(text.Length > 0);
        }
    }
}
