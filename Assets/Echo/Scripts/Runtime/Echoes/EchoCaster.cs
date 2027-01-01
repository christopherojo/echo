using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Echoes
{
    /// <summary>
    /// One player's planted echo (D34, test version): press the button, act for two seconds, and an echo repeats it
    /// from where you started. Each echo costs a charge, earned by fighting well. Runs after movement and animation, so it records exactly what was on screen.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed partial class EchoCaster : MonoBehaviour
    {
        [SerializeField] EchoConfig _config;
        [SerializeField] EchoGhost _ghostPrefab;

        [Tooltip("The player's visual; every part under it is recorded.")]
        [SerializeField] Transform _visual;

        PlayerController _player;
        PlayerCombat _combat;
        EchoRecorder _recorder;
        EchoRecording[] _recordings;
        EchoGhost[] _ghosts;
        int _now;
        int _thingsBefore;
        Transform[] _parts;
        Vector3[] _positions;
        Quaternion[] _rotations;
        int _teleports;
        int _parries;
        int _finishers;
        int _attacksStopped;
        int _blowsBefore;

        public EchoCharges Charges { get; private set; }
        public EchoRecorder Recorder => _recorder;
        public EchoPhase Phase => _recorder.Phase;
        public EchoRecording Recording => _recordings[_now];

        /// <summary>The newest: the one that is being planted, or the last one that was.</summary>
        public EchoGhost Ghost => _ghosts?[_now];

        /// <summary>All of them, whether they are out or not (N425).</summary>
        public IReadOnlyList<EchoGhost> Ghosts => _ghosts;

        /// <summary>At least one can be seen.</summary>
        public bool AnyOut
        {
            get
            {
                foreach (EchoGhost ghost in _ghosts)
                {
                    if (ghost != null && ghost.IsVisible)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>All of them go.</summary>
        public void DismissAll()
        {
            foreach (EchoGhost ghost in _ghosts)
            {
                ghost.Dismiss();
            }

            _helper.Dismiss();
        }

        void Awake()
        {
            _player = GetComponent<PlayerController>();
            _combat = GetComponent<PlayerCombat>();
            _recorder = new EchoRecorder(_config);
            Charges = new EchoCharges(_config);

            // Part 0 is the player itself, in the world; then the visual and everything under it.
            var parts = new List<Transform> { transform };
            parts.AddRange(_visual.GetComponentsInChildren<Transform>(true));
            _parts = parts.ToArray();
            _positions = new Vector3[_parts.Length];
            _rotations = new Quaternion[_parts.Length];
            _recordings = new EchoRecording[_config.AtOnce];
            _ghosts = new EchoGhost[_config.AtOnce];
            for (int i = 0; i < _ghosts.Length; i++)
            {
                _recordings[i] = new EchoRecording(_parts.Length);
                _ghosts[i] = Instantiate(_ghostPrefab);
                _ghosts[i].Initialize(_config, _recordings[i], _parts);
            }

            AwakeHelp();
        }

        void OnDestroy()
        {
            foreach (EchoGhost ghost in _ghosts)
            {
                if (ghost != null)
                {
                    Destroy(ghost.gameObject);
                }
            }

            if (_helper != null)
            {
                Destroy(_helper.gameObject);
            }
        }

        void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f || _player.InputSource == null || GamePause.BlocksGameplayInput)
            {
                return;
            }

            if (Echo.Menus.TestingCheats.For(_player.PlayerIndex).EndlessEcho && Charges.Ready < Charges.Max)
            {
                Charges.Fill();
            }

            EarnCharges();
            TickHelp(deltaTime);
            bool pressed = _player.InputSource.EchoPressedThisFrame;
            if (pressed && _recorder.Phase == EchoPhase.Idle)
            {
                if (TryHelp())
                {
                    pressed = false;
                }
                else if (Charges.Ready == 0)
                {
                    pressed = false;
                    Sputter();
                }
            }

            bool interrupted = _player.IsDead || _player.IsStunned || _player.TeleportCount != _teleports;
            _teleports = _player.TeleportCount;
            bool struck = _combat.BlowsLanded > _blowsBefore;
            _recorder.FixedTime = Echo.Menus.TestingCheats.For(_player.PlayerIndex).EchoDelay;
            _recorder.Tick(deltaTime, pressed, _player.IsAttacking, interrupted, struck && !IsBusy(), struck);

            if (_recorder.BeganThisTick)
            {
                Charges.TrySpend();
                MakeRoom();
                Recording.Clear();
                _blowsBefore = _combat.BlowsLanded;
                _thingsBefore = _combat.ThingsStruck;
                SoundPlayer.PlayCue(lib => lib.Record, volume: 0.8f, pitchJitter: 0f, cooldown: 0.04f, worldPos: transform.position);
            }

            if (_recorder.CaptureThisTick)
            {
                Capture(_recorder.Time);
            }

            if (_recorder.FinishedThisTick)
            {
                Recording.StruckThing = _combat.ThingsStruck > _thingsBefore;
                Ghost.Replay(_player.Color);
                MoveLedger.Current.CountEcho(_player.PlayerIndex);
                SoundPlayer.PlayCue(lib => lib.Replay, volume: 0.85f, pitchJitter: 0f, cooldown: 0.04f, worldPos: transform.position);
            }
            else if (_recorder.Phase == EchoPhase.Recording)
            {
                Ghost.ShowMarker(_player.Color, _recorder.Progress);
            }
        }

        /// <summary>The next one is one that isn't out; if all are, the oldest goes.</summary>
        void MakeRoom()
        {
            for (int i = 1; i <= _ghosts.Length; i++)
            {
                int next = (_now + i) % _ghosts.Length;
                if (!_ghosts[next].IsVisible)
                {
                    _now = next;
                    return;
                }
            }

            _now = (_now + 1) % _ghosts.Length;
        }

        void EarnCharges()
        {
            int parts = (_player.ParriesPaid - _parries) * _config.ParryParts
                + (_combat.FinishersLanded - _finishers) * _config.FinisherParts
                + (_combat.AttacksStopped - _attacksStopped) * _config.StopAttackParts;
            _parries = _player.ParriesPaid;
            _finishers = _combat.FinishersLanded;
            _attacksStopped = _combat.AttacksStopped;
            if (parts > 0 && Charges.Earn(parts))
            {
                FloatingText.Spawn(transform.position + Vector3.up * 2.8f, "+1", _player.Color);
            }
        }

        bool IsBusy() => _player.IsAttacking || _player.IsRolling || !_player.IsGrounded || _player.Parry.IsBusy;

        void ReadPose()
        {
            _positions[0] = transform.position;
            _rotations[0] = transform.rotation;
            for (int i = 1; i < _parts.Length; i++)
            {
                _positions[i] = _parts[i].localPosition;
                _rotations[i] = _parts[i].localRotation;
            }
        }

        void Capture(float time)
        {
            ReadPose();
            Recording.AddFrame(time, _positions, _rotations);
            if (_combat.TryGetLiveHitbox(out SwingHitbox hitbox))
            {
                Recording.AddHit(time, hitbox);
            }
        }
    }
}
