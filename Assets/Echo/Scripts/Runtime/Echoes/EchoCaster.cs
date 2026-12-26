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
    public sealed class EchoCaster : MonoBehaviour
    {
        [SerializeField] EchoConfig _config;
        [SerializeField] EchoGhost _ghostPrefab;

        [Tooltip("The player's visual; every part under it is recorded.")]
        [SerializeField] Transform _visual;

        PlayerController _player;
        PlayerCombat _combat;
        EchoRecorder _recorder;
        EchoRecording _recording;
        EchoGhost _ghost;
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
        public EchoRecording Recording => _recording;
        public EchoGhost Ghost => _ghost;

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
            _recording = new EchoRecording(_parts.Length);
            _ghost = Instantiate(_ghostPrefab);
            _ghost.Initialize(_config, _recording, _parts);
        }

        void OnDestroy()
        {
            if (_ghost != null)
            {
                Destroy(_ghost.gameObject);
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
            bool pressed = _player.InputSource.EchoPressedThisFrame;
            if (pressed && _recorder.Phase == EchoPhase.Idle && Charges.Ready == 0)
            {
                pressed = false;
                // Nothing left to make one of: it sputters.
                var grey = new Color(0.62f, 0.62f, 0.66f);
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, transform.position + Vector3.up * 1.1f, Vector3.down, grey, grey, 4, 1.6f, 0.07f);
            }

            bool interrupted = _player.IsDead || _player.IsStunned || _player.TeleportCount != _teleports;
            _teleports = _player.TeleportCount;
            bool quiet = _combat.BlowsLanded > _blowsBefore && !IsBusy();
            _recorder.Tick(deltaTime, pressed, IsActing(), _player.IsAttacking, interrupted, quiet);

            if (_recorder.BeganThisTick)
            {
                // Paid for on the first move, so changing your mind before that is free.
                Charges.TrySpend();
                _recording.Clear();
                _blowsBefore = _combat.BlowsLanded;
                SoundPlayer.PlayCue(lib => lib.Record, volume: 0.8f, pitchJitter: 0f, cooldown: 0.04f, worldPos: transform.position);
            }

            if (_recorder.CaptureThisTick)
            {
                Capture(_recorder.Time);
            }

            if (_recorder.FinishedThisTick)
            {
                _ghost.Replay(_player.Color);
                MoveLedger.Current.CountEcho(_player.PlayerIndex);
                SoundPlayer.PlayCue(lib => lib.Replay, volume: 0.85f, pitchJitter: 0f, cooldown: 0.04f, worldPos: transform.position);
            }
            else if (_recorder.Phase == EchoPhase.Recording)
            {
                _ghost.ShowMarker(_player.Color, _recorder.Progress);
            }
            else if (pressed && _recorder.Phase == EchoPhase.Armed)
            {
                // A new echo replaces the old one at once.
                _ghost.Dismiss();
            }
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

        bool IsActing()
        {
            Vector3 velocity = _player.Velocity;
            velocity.y = 0f;
            return IsBusy() || velocity.magnitude > _config.MoveStartSpeed;
        }

        bool IsBusy() => _player.IsAttacking || _player.IsRolling || !_player.IsGrounded || _player.Parry.IsBusy;

        void Capture(float time)
        {
            _positions[0] = transform.position;
            _rotations[0] = transform.rotation;
            for (int i = 1; i < _parts.Length; i++)
            {
                _positions[i] = _parts[i].localPosition;
                _rotations[i] = _parts[i].localRotation;
            }

            _recording.AddFrame(time, _positions, _rotations);
            if (_combat.TryGetLiveHitbox(out SwingHitbox hitbox))
            {
                _recording.AddHit(time, hitbox);
            }
        }
    }
}
