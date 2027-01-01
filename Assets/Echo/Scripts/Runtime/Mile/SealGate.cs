using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Training;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// The gate on to Ashforge with its three seals. A medal lights its seal and those under it, with a mark in the winner's colour; with the
    /// first of them the gate sinks, for everybody and for good.
    /// </summary>
    public sealed class SealGate : MonoBehaviour, IStageWork, IRiddle
    {
        const float SinkTime = 1.8f, FlareTime = 1.1f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color[] Metals = { new Color(1f, 0.58f, 0.3f), new Color(0.86f, 0.93f, 1f), new Color(1f, 0.82f, 0.32f) };

        [SerializeField] Transform _leaf;
        [SerializeField] Collider _solid;
        [SerializeField] float _sinks = 3.6f;

        [Tooltip("Bronze, silver, gold: the light behind each seal and the mark under it.")]
        [SerializeField] Renderer[] _lights = new Renderer[3];
        [SerializeField] Renderer[] _marks = new Renderer[3];

        readonly SealBoard _board = new SealBoard();
        readonly float[] _since = { 3600f, 3600f, 3600f };
        MaterialPropertyBlock _block;
        Vector3 _rest;
        float _down;

        public SealBoard Board => _board;
        public bool IsOpen => _board.IsOpen;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _rest = _leaf.localPosition;
        }

        /// <summary>Somebody has won this one.</summary>
        public void Win(CourseMedal medal, int player)
        {
            bool opens = !_board.IsOpen && medal != CourseMedal.None;
            int before = (int)_board.Best;
            if (_board.Win(medal, player) == 0)
            {
                return;
            }

            for (int i = before; i < (int)medal; i++)
            {
                _since[i] = -0.35f * (i - before);
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, _lights[i].transform.position, Vector3.down, Metals[i], Color.white, 24, 5f, 0.16f);
            }

            SoundPlayer.PlayCue(lib => lib.MileLamp((int)medal), volume: 0.8f, pitchJitter: 0f);
            if (opens)
            {
                Opens();
            }
        }

        void Opens()
        {
            SoundPlayer.PlayCue(lib => lib.StoneGrind, volume: 0.8f, worldPos: _leaf.position);
            MechanismCameraFocus.Play(this, _leaf.position + Vector3.up * 2.4f, 1.9f);
            CameraShake.Add(0.2f);
            PartyReturn.Here?.WriteDownSoon();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (IsOpen && _down < 1f)
            {
                Sink(_down + dt / SinkTime);
            }

            for (int i = 0; i < _lights.Length; i++)
            {
                _since[i] += dt;
                var medal = (CourseMedal)(i + 1);
                bool burns = _board.Burns(medal) && _since[i] >= 0f;
                float flare = Mathf.Clamp01(1f - _since[i] / FlareTime);
                Paint(_lights[i], Metals[i], burns ? 0.5f + 0.5f * flare : 0f);
                Paint(_marks[i], PracticeCheer.ColourOf(_board.WinnerOf(medal)), burns ? 1f : 0f);
            }
        }

        void Paint(Renderer part, Color color, float alpha)
        {
            part.enabled = alpha > 0.01f;
            _block.SetColor(ColorId, color);
            _block.SetFloat(AlphaId, alpha);
            part.SetPropertyBlock(_block);
        }

        void Sink(float share)
        {
            _down = Mathf.Clamp01(share);
            _leaf.localPosition = _rest + Vector3.down * (_sinks * InkUi.InOut(_down));
            _solid.enabled = _down < 0.75f;
        }

        public int Done => _board.Done;

        public void SetDone(int done)
        {
            _board.PutAt(done);
            if (IsOpen)
            {
                Sink(1f);
            }
        }

        public bool IsSolved => IsOpen;
        public Vector3 Place => transform.position;

        public void Solve()
        {
            if (!IsOpen)
            {
                _board.Open();
                Opens();
            }
        }
    }
}
