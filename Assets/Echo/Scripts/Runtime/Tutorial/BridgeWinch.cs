using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// The stone bridge over the brook has lost its floor in one place, and the winch beside it has a single lever that glows yellow.
    /// Every blow on it brings a third of the planks: they run out under the road along two chains and slap into place. So one
    /// learns, long before the winch in the mountain, that what glows yellow is struck and that something moves then
    /// (<see cref="StrikeGlow"/>). Anybody's blow will do. It stands at the near end and looks along the bridge.
    /// </summary>
    public sealed class BridgeWinch : MonoBehaviour, IStageWork, IRiddle
    {
        [SerializeField] TutorialConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] WinchLever _lever;

        [Tooltip("Turns about its local X with the planks.")]
        [SerializeField] Transform _drum;

        [Tooltip("Row by row from the near end, so many beside each other. In the scene each lies where it belongs.")]
        [SerializeField] Transform[] _planks = new Transform[0];
        [SerializeField, Min(1)] int _abreast = 2;

        [Tooltip("Holds everybody back from what isn't there yet. It shrinks with every row.")]
        [SerializeField] BoxCollider _block;

        [Tooltip("From the near end to the far one (m).")]
        [SerializeField, Min(0.1f)] float _length = 3.5f;
        [SerializeField] Material _debrisMaterial;

        /// <summary>A plank runs so far under the road's level, starts so far behind the edge, and is on its way under the others for this part of its time.</summary>
        const float Under = 0.34f, Behind = 0.7f, Running = 0.68f;

        /// <summary>It comes up nose first (degrees), a little too high (m), and those beside each other come one after the other by this part of their time.</summary>
        const float Nose = 30f, Hop = 0.34f, Later = 0.22f;

        static readonly Color Dust = new Color(0.78f, 0.7f, 0.58f), DustShade = new Color(0.5f, 0.42f, 0.34f);
        static readonly Color Chips = new Color(0.62f, 0.44f, 0.3f), ChipsShade = new Color(0.36f, 0.23f, 0.15f);

        BridgeHaul _haul;
        DustCloud _dust;
        Vector3[] _places;
        Quaternion[] _turns;
        Quaternion _drumRest;
        Vector3 _blockCentre, _blockSize;
        int _lying;
        bool _wasOut;

        /// <summary>Somebody can walk over it from end to end.</summary>
        public bool IsOut => _haul.IsOut;

        /// <summary>0: none of it is there. 1: all of it.</summary>
        public float Out => _haul.Out;

        public WinchLever Lever => _lever;

        public bool IsSolved => _haul.IsHauled;
        public Vector3 Place => _lever.transform.position;

        /// <summary>The blows that counted.</summary>
        public int Done => _haul.Strokes;

        int Rows => _planks.Length / _abreast;

        void Awake()
        {
            _haul = new BridgeHaul(_config.BridgeStrokes, _config.BridgeHaulTime);
            _dust = new DustCloud(transform, _debrisMaterial, Dust, DustShade, 220);
            _places = System.Array.ConvertAll(_planks, plank => plank.localPosition);
            _turns = System.Array.ConvertAll(_planks, plank => plank.localRotation);
            _drumRest = _drum.localRotation;
            _blockCentre = _block.center;
            _blockSize = _block.size;
            _lever.Struck += OnStruck;
            Show();
        }

        void OnDestroy()
        {
            if (_lever != null)
            {
                _lever.Struck -= OnStruck;
            }
        }

        public void SetDone(int done)
        {
            _haul.Finish(done);
            _lying = _haul.RowsLying(Rows);
            _wasOut = _haul.IsOut;
            Show();
        }

        public void Solve()
        {
            if (_haul.IsHauled)
            {
                return;
            }

            _haul.HaulAll();
            Haul();
        }

        void OnStruck(WinchLever lever)
        {
            if (_haul.Strike())
            {
                Haul();
            }
            else if (!_haul.IsHauled)
            {
                // The planks are still on their way: a dead knock.
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.25f, pitchJitter: 0.05f, cooldown: 0.12f, worldPos: lever.transform.position);
            }
        }

        void Haul()
        {
            if (_lever.Glows)
            {
                _lever.PutOut(null);
            }

            Vector3 edge = transform.position;
            SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: _drum.position);
            SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.55f, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: edge);
            CameraShake.Add(0.14f);
            float half = _blockSize.x * 0.45f;
            _dust.Line(edge - transform.right * half, edge + transform.right * half, 0.3f, 16, 0.34f);
            Show();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (!_haul.IsHauled && SomebodyIsAcross())
            {
                // They came to themselves again over there, from a save that knows nothing of it.
                SetDone(_haul.Needed);
                return;
            }

            _haul.Tick(Time.deltaTime);
            while (_lying < _haul.RowsLying(Rows))
            {
                Slap(_lying++);
            }

            if (_haul.IsOut && !_wasOut)
            {
                _wasOut = true;
                Catch();
            }

            Show();
        }

        /// <summary>A row lies: wood on wood, dust all along it.</summary>
        void Slap(int row)
        {
            Vector3 left = transform.TransformPoint(_places[row * _abreast]), right = transform.TransformPoint(_places[(row + 1) * _abreast - 1]);
            Vector3 middle = (left + right) * 0.5f;
            SoundPlayer.PlayCue(lib => lib.WoodLash, volume: 0.75f, pitchJitter: 0.04f, cooldown: 0.04f, worldPos: middle, pitch: 0.85f + 0.06f * row);
            CameraShake.Add(0.1f);
            Vector3 aside = transform.right * (_blockSize.x * 0.42f);
            _dust.Line(middle, middle - aside, 0.28f, 9, 0.3f);
            _dust.Line(middle, middle + aside, 0.28f, 9, 0.3f);
            ShardBurst.Spawn(_debrisMaterial, middle + Vector3.up * 0.1f, Vector3.up, Chips, ChipsShade, 7, 3.6f, 0.1f);
        }

        /// <summary>The last row meets the far side, and all of it holds.</summary>
        void Catch()
        {
            Vector3 far = transform.TransformPoint(new Vector3(0f, 0f, _length));
            SoundPlayer.PlayCue(lib => lib.BridgeUp, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: far);
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.7f, pitchJitter: 0f, cooldown: 0.08f, worldPos: _drum.position);
            CameraShake.Add(0.32f);
            for (int side = -1; side <= 1; side++)
            {
                Vector3 at = far + transform.right * (side * _blockSize.x * 0.3f);
                _dust.Ring(at, 1.3f, 14, 0.42f);
                ShardBurst.Spawn(_debrisMaterial, at, Vector3.up, Dust, DustShade, 6, 4f, 0.12f);
            }
        }

        /// <summary>On the road beyond it, which nobody reaches any other way. Down at the brook doesn't count.</summary>
        bool SomebodyIsAcross()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 at = transform.InverseTransformPoint(player.transform.position);
                if (at.z > _length + 2f && at.y > -1f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Everything stands as far as it has come. Also at the very moment of a blow, so that the lever's light is never late.</summary>
        void Show()
        {
            _lever.IsDown = !_haul.CanStrike;
            _lever.Glows = _haul.CanStrike;
            _drum.localRotation = _drumRest * Quaternion.Euler(360f * _config.BridgeDrumTurns * _haul.Out, 0f, 0f);
            for (int i = 0; i < _planks.Length; i++)
            {
                float beside = _abreast > 1 ? (float)(i % _abreast) / (_abreast - 1) : 0f;
                Lay(i, Mathf.Clamp01(_haul.Row(i / _abreast, Rows) * (1f + Later) - Later * beside));
            }

            float free = _length * _haul.RowsLying(Rows) / Rows;
            _block.enabled = free < _length - 0.01f;
            _block.center = new Vector3(_blockCentre.x, _blockCentre.y, (free + _length) * 0.5f);
            _block.size = new Vector3(_blockSize.x, _blockSize.y, Mathf.Max(0.01f, _length - free));
        }

        /// <summary>One plank on its way: along under the others, then up through the gap before them, and down flat.</summary>
        void Lay(int index, float way)
        {
            Transform plank = _planks[index];
            bool comes = way > 0.002f;
            plank.gameObject.SetActive(comes);
            if (!comes)
            {
                return;
            }

            float run = Mathf.SmoothStep(0f, 1f, way / Running), rise = Mathf.Clamp01((way - Running) / (1f - Running));
            Vector3 place = _places[index];
            place.y += Mathf.Lerp(-Under, 0f, Mathf.SmoothStep(0f, 1f, rise * 1.6f)) + Hop * Mathf.Sin(rise * Mathf.PI);
            place.z = Mathf.Lerp(-Behind, place.z, run);
            plank.localPosition = place;
            plank.localRotation = Quaternion.Euler(-Nose * Mathf.Sin(rise * Mathf.PI), 0f, 0f) * _turns[index];
        }
    }
}
