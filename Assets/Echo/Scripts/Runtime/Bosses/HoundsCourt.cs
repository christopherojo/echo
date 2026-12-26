using Echo.Valley;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The court under the ring tower, where the two Hounds wait. When they howl its light turns: a blue night in which only the lights
    /// in their ribs still shine, and a golden morning. Once both rest under the pear tree the haze goes from the whole valley.
    /// </summary>
    public sealed class HoundsCourt : BossGround
    {
        const int Lamps = 24; // as many as Echo/Toon holds

        static readonly int GloomId = Shader.PropertyToID("_EchoGloom"), CountId = Shader.PropertyToID("_EchoLampCount");
        static readonly int LampsId = Shader.PropertyToID("_EchoLamps"), LightId = Shader.PropertyToID("_EchoLampLight");
        static readonly int HazeId = Shader.PropertyToID("_EchoTangle"); // the valley's own, set anew by ValleyMorning in every Update

        [SerializeField] ValleyHounds _hounds;

        [Tooltip("Told when both rest (optional).")]
        [SerializeField] ValleyMorning _morning;
        [SerializeField] Light _sun;
        [SerializeField] Camera _camera;

        [Header("Night")]
        [Tooltip("What is left of the light, and how much of the night there is.")]
        [SerializeField] Color _gloom = new Color(0.36f, 0.42f, 0.8f);
        [SerializeField, Range(0f, 1f)] float _share = 0.88f;
        [SerializeField] Color _nightAir = new Color(0.16f, 0.17f, 0.42f);

        [Tooltip("The colour of the haze, and how much of the land's own it takes (alpha).")]
        [SerializeField] Color _nightHaze = new Color(0.3f, 0.32f, 0.82f, 0.84f);
        [SerializeField, Min(0f)] float _lampReach = 6.5f;
        [SerializeField, Min(0f)] float _lampStrength = 1.3f;

        [Header("The golden morning")]
        [SerializeField] Color _morningHaze = new Color(1f, 0.7f, 0.36f, 0.52f);
        [SerializeField] Color _morningAir = new Color(1f, 0.8f, 0.62f);
        [SerializeField] Color _morningSun = new Color(1f, 0.84f, 0.56f);
        [SerializeField, Min(0f)] float _morningStrength = 1.3f;
        [SerializeField] Color _morningAmbient = new Color(1.25f, 1.04f, 0.84f);

        readonly Vector4[] _places = new Vector4[Lamps], _lights = new Vector4[Lamps];
        Vector4 _haze;
        Color _air, _sunlight, _sky, _equator, _ground;
        float _strength;
        bool _known;
        bool _turned;
        bool _rests;
        bool _pieceTaken;
        BossCrownDrop _piece;

        public ValleyHounds Hounds => _hounds;

        protected override Vector3 Middle => _hounds.Middle;
        protected override bool IsBeaten => _hounds.Brain.IsWon;

        /// <summary>Their piece of the crown lies in the middle once both rest; the way on waits until somebody has it.</summary>
        protected override bool WaitForCrownPickup => !_pieceTaken && (_piece == null || !_piece.IsCollected);
        public BossCrownDrop Piece => _piece;
        protected override bool IsInside(Vector3 position)
        {
            Vector3 off = position - _hounds.Middle;
            return Mathf.Abs(off.y) < 6f && new Vector2(off.x, off.z).magnitude < _hounds.Radius - 0.1f;
        }

        protected override Vector3 Watched => _hounds.Brain.IsWon ? Vector3.Lerp(Middle, _hounds.Home, 0.6f) : Middle;
        protected override void StartFight() => _hounds.Begin(again: Wipes > 0);
        protected override void ResetFight() => _hounds.ResetFight();

        protected override void LieBeaten(bool pieceTaken)
        {
            _hounds.RestAtHome();
            _rests = true;
            _pieceTaken = pieceTaken;
            if (!pieceTaken)
            {
                _piece = BossCrownDrop.Left(Middle, Party.Players, "Valley Hounds", shardNumber: 8);
            }
        }

        void LateUpdate()
        {
            HoundsBrain brain = _hounds.Brain;
            if (brain.IsHome && !_rests)
            {
                _rests = true;
                _piece = BossCrownDrop.Spawn(Middle, Party.Players, "Valley Hounds", shardNumber: 8);
                if (_morning != null)
                {
                    _morning.Dawn(_hounds.Home);
                }
            }

            bool turned = brain.Night > 0f || brain.Morning > 0f;
            if (turned || _turned)
            {
                Turn(Mathf.SmoothStep(0f, 1f, brain.Night), Mathf.SmoothStep(0f, 1f, brain.Morning));
                _turned = turned;
            }
        }

        void OnDisable()
        {
            if (_known)
            {
                Turn(0f, 0f);
            }
        }

        void Turn(float night, float morning)
        {
            if (!_known)
            {
                _known = true;
                _air = RenderSettings.fogColor;
                _haze = Shader.GetGlobalVector(HazeId);
                (_sky, _equator, _ground) = (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor);
                (_sunlight, _strength) = (_sun.color, _sun.intensity);
            }

            Color air = Color.Lerp(Color.Lerp(_air, _nightAir, night), _morningAir, morning);
            RenderSettings.fogColor = air;
            if (_camera != null)
            {
                _camera.backgroundColor = air;
            }

            if (_sun != null)
            {
                _sun.color = Color.Lerp(_sunlight, _morningSun, morning);
                _sun.intensity = _strength * Mathf.Lerp(1f, _morningStrength, morning);
            }

            if (_morning != null && isActiveAndEnabled)
            {
                Shader.SetGlobalVector(HazeId, Vector4.Lerp(Vector4.Lerp(_haze, _nightHaze, night), _morningHaze, morning));
            }

            Color warm = Color.Lerp(Color.white, _morningAmbient, morning);
            RenderSettings.ambientSkyColor = _sky * warm;
            RenderSettings.ambientEquatorColor = _equator * warm;
            RenderSettings.ambientGroundColor = _ground * warm;

            Color gloom = _gloom.linear;
            Shader.SetGlobalVector(GloomId, new Vector4(gloom.r, gloom.g, gloom.b, _share * night));
            for (int i = 0; i < 2; i++)
            {
                ValleyHound hound = _hounds[i];
                Vector3 heart = hound.Heart;
                Color light = hound.Light.linear * (_lampStrength * night * (hound.Dog.Solid ? 1f : 0.3f));
                _places[i] = new Vector4(heart.x, heart.y, heart.z, _lampReach);
                _lights[i] = light;
            }

            Shader.SetGlobalFloat(CountId, night > 0f ? 2f : 0f);
            Shader.SetGlobalVectorArray(LampsId, _places);
            Shader.SetGlobalVectorArray(LightId, _lights);
        }
    }
}
