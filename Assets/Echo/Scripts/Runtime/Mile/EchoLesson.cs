using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.Training;
using Echo.Tutorial;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// One lesson of the couriers' road (N431). The first who comes to its spring gets the move for everybody: the violet light runs out of
    /// the spring into each of them, a chord sounds, and the move's sign lights up. From then on the sign hangs at the top of the picture for
    /// whoever stands before the way it is about, until that way is open. Whoever begins at a checkpoint beyond it has long learned it.
    /// </summary>
    public sealed class EchoLesson : MonoBehaviour, IStageWork, IRiddleStep
    {
        const int Motes = 12;
        const float MotesFrom = 1.6f, BoardGlows = 1.2f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color Violet = new Color(0.68f, 0.38f, 1f), Pale = new Color(0.95f, 0.84f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TangledMileConfig _config;
        [SerializeField] EchoHelpKind _move;
        [SerializeField] PlayerAbility _sign;
        [SerializeField] EchoSpring _spring;
        [SerializeField] LessonWay _way;

        [Tooltip("More springs that belong to it, for whoever practises further off.")]
        [SerializeField] EchoSpring[] _others = System.Array.Empty<EchoSpring>();

        [Tooltip("The number of the first checkpoint that lies beyond it.")]
        [SerializeField] int _checkpointBeyond = 2;

        [Tooltip("Which of the lessons it is, from 1 on.")]
        [SerializeField] int _step = 1;

        [Tooltip("The light behind the drawn sign beside it.")]
        [SerializeField] Renderer _board;

        readonly LessonState _state = new LessonState();
        MaterialPropertyBlock _block;
        EchoMotes _motes;
        MoveSign _picture;
        bool _isDown;

        public LessonPhase Phase => _state.Phase;
        public EchoHelpKind Move => _move;
        public LessonWay Way => _way;
        public Vector3 SpringAt => _spring.transform.position;

        void Awake() => _block = new MaterialPropertyBlock();

        void Start()
        {
            // Everybody needs an echo here until the way is open, not only where bells are.
            _spring.Needed = player => Phase != LessonPhase.Solved && PracticeNear.Is(player, _spring.transform.position, _config.SignReach * 1.5f);
            foreach (EchoSpring other in _others)
            {
                other.Needed = player => PracticeNear.Is(player, other.transform.position, _config.SignReach);
            }

            Glow(0f);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _state.Tick(Time.deltaTime);
            if (_state.Phase != LessonPhase.Solved && _joinManager.CheckpointOrder >= _checkpointBeyond)
            {
                SetDone((int)LessonPhase.Solved);
            }

            if (_state.Phase == LessonPhase.Closed && PracticeNear.Anybody(_joinManager, _spring.transform.position, _config.SpringOpens))
            {
                Teach();
            }

            if (_way.IsOpen && _state.Solve())
            {
                Learned();
            }

            Show();
            float glow = _state.Phase == LessonPhase.Closed ? 0f : 0.35f + 0.65f * Mathf.Clamp01(1f - _state.Since / BoardGlows);
            Glow(_state.Phase == LessonPhase.Taught ? glow + 0.12f * Mathf.Sin(Time.time * 2.6f) : glow * 0.6f);
        }

        void Teach()
        {
            if (!_state.Teach())
            {
                return;
            }

            EchoHelpLock.Open(_move);
            Vector3 from = _spring.transform.position + Vector3.up * MotesFrom;
            _motes = _motes != null ? _motes : new GameObject("Lesson Motes").AddComponent<EchoMotes>();
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                PlayerController whom = player;
                for (int i = 0; i < Motes; i++)
                {
                    float side = (i % 2 == 0 ? 1f : -1f) * (0.3f + 0.12f * i);
                    _motes.Send(from, () => whom != null ? whom.transform.position + Vector3.up * 1.1f : from, i * 0.05f, 0.75f, 0.5f + 0.1f * i, side, 0.2f, Violet, Pale,
                        arrives: i == Motes - 1 ? () => Arrive(whom) : null);
                }
            }

            ShardBurst.Spawn(ShardBurst.DefaultMaterial, from, Vector3.up, Violet, Pale, 22, 5f, 0.14f);
            // One chord out of three of the bells there are.
            Chord(1f);
            Chord(1.26f);
            Chord(1.5f);
        }

        void Chord(float pitch) => SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.5f, pitchJitter: 0f, cooldown: 0f, worldPos: _spring.transform.position, pitch: pitch);

        static void Arrive(PlayerController player)
        {
            if (player != null)
            {
                PracticeCheer.Show(player.transform.position + Vector3.up * 1.1f, player.PlayerIndex, 2f);
            }
        }

        void Learned()
        {
            EchoHelpLock.Open(_move);
            _picture?.Done();
            _isDown = true;
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.7f, pitchJitter: 0f, worldPos: _way.Place);
            PartyReturn.Here?.WriteDownSoon();
        }

        /// <summary>The drawn move at the top of the picture, with the buttons of whoever stands before the way.</summary>
        void Show()
        {
            if (_state.Phase != LessonPhase.Taught || _isDown)
            {
                return;
            }

            bool reads = false, keyboard = false;
            PadInHand pad = default;
            int padOf = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                bool near = PracticeNear.Is(player, _way.Place, _config.SignReach) || PracticeNear.Is(player, _spring.transform.position, _config.SignReach);
                if (!near || player.InputSource == null || player.InputSource.Scripted != null)
                {
                    continue;
                }

                reads = true;
                PadInHand held = HudCorner.InHand(player.InputSource);
                if (held && !pad)
                {
                    pad = held;
                    padOf = player.PlayerIndex;
                }

                keyboard |= !held;
            }

            if (!reads)
            {
                _picture?.Hide();
                return;
            }

            _picture = _picture != null ? _picture : MoveSign.Create(transform);
            _picture.PadOf = padOf;
            _picture.Show(_sign, keyboard, pad);
        }

        void Glow(float strength)
        {
            if (_board != null)
            {
                _block.SetColor(ColorId, Violet);
                _block.SetFloat(AlphaId, Mathf.Clamp01(strength));
                _board.SetPropertyBlock(_block);
            }
        }

        public int Step => _step;
        public bool IsSolved => _state.Phase == LessonPhase.Solved;
        public Vector3 Place => _way.Place;

        public void Solve()
        {
            Teach();
            _way.Open();
        }

        public int Done => (int)_state.Phase;

        public void SetDone(int done)
        {
            _state.PutAt(done);
            if (_state.Phase == LessonPhase.Closed)
            {
                return;
            }

            EchoHelpLock.Open(_move);
            if (_state.Phase == LessonPhase.Solved)
            {
                _picture?.Hide();
                _way.OpenAtOnce();
            }
        }
    }
}
