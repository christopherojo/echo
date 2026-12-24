using Echo.Audio;
using Echo.Bosses;
using Echo.Enemies;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A winch with two levers that are struck in turn until gates somewhere else open. Two players take a lever each, keep the
    /// wheel from running back, and hold off the guards its noise calls in. One player gets by with a few strokes and no such
    /// guards. Once wound it stays wound, also after a wipe.
    /// </summary>
    public sealed class Winch : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] HighmarchConfig _config;

        [Tooltip("Left, right.")]
        [SerializeField] WinchLever[] _levers = new WinchLever[WinchWork.Levers];

        [Tooltip("The wheel: turns about its local Z.")]
        [SerializeField] Transform _wheel;

        [Tooltip("What it opens.")]
        [SerializeField] LiftGate[] _gates = new LiftGate[0];

        [Tooltip("With two players, each of these comes running once the wheel is this far round: the first at the first stroke, the rest spread over the work.")]
        [SerializeField] GuardPost[] _relief = new GuardPost[0];

        [Tooltip("Tells the party what to do and what happened.")]
        [SerializeField] Caption _message;
        [SerializeField] string _words = "";

        WinchWork _work;
        Quaternion _wheelRest;
        CaptionVoice _voice;
        float _shown;
        float _sinceDone;

        public bool IsTurned => _work.IsDone;

        /// <summary>0 at rest, 1 when it is wound up.</summary>
        public float Share => _work.Share(Together);

        bool Together => _joinManager.Players.Count > 1;

        void Awake()
        {
            _work = new WinchWork(_config);
            _voice = new CaptionVoice(_message);
            _wheelRest = _wheel.localRotation;
            foreach (WinchLever lever in _levers)
            {
                lever.Struck += OnStruck;
            }
        }

        void OnDestroy()
        {
            foreach (WinchLever lever in _levers)
            {
                if (lever != null)
                {
                    lever.Struck -= OnStruck;
                }
            }
        }

        void OnStruck(WinchLever lever)
        {
            if (!_work.Strike(System.Array.IndexOf(_levers, lever), Together))
            {
                return;
            }

            Vector3 soundPos = _wheel != null ? _wheel.position : transform.position;
            SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: soundPos);
            if (IsTurned)
            {
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, pitchJitter: 0f, cooldown: 0.08f, worldPos: soundPos);
                foreach (LiftGate gate in _gates)
                {
                    gate.Open();
                }
            }
            else if (Together)
            {
                for (int i = 0; i < _relief.Length; i++)
                {
                    if (_relief[i] != null && Share * _relief.Length >= i)
                    {
                        _relief[i].Call();
                    }
                }
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _work.Tick(Time.deltaTime, Together);
            for (int i = 0; i < _levers.Length; i++)
            {
                _levers[i].IsDown = !_work.IsUp(i);
            }

            _shown = Mathf.MoveTowards(_shown, Share, Time.deltaTime / _config.WinchTurnTime);
            _wheel.localRotation = _wheelRest * Quaternion.Euler(0f, 0f, 360f * _config.WinchTurns * _shown);
            _sinceDone = IsTurned ? _sinceDone + Time.deltaTime : 0f;
            string line = Line();
            _voice.Say(line, news: line == _words);
        }

        string Line()
        {
            if (IsTurned)
            {
                return _sinceDone < _config.MessageTime ? _words : "";
            }

            bool near = PartyFight.Anyone(_joinManager.Players, at => (at - transform.position).sqrMagnitude < _config.WinchHintRange * _config.WinchHintRange);
            return !near ? "" : Together ? "Take a lever each and strike in turn" : "Strike the levers in turn";
        }
    }
}
