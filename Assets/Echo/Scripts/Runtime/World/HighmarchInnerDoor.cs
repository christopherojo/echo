using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The keep's double door at the end of Highmarch. A beam bars it while the yard is guarded. Then the beam breaks and falls,
    /// the leaves come ajar with a breath of snow, and they swing wide for whoever walks up to them.
    /// </summary>
    public sealed class HighmarchInnerDoor : MonoBehaviour, IStageWork
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] HighmarchConfig _config;
        [SerializeField] GuardPost _yardGuard;
        [SerializeField] Transform _leftHinge;
        [SerializeField] Transform _rightHinge;
        [SerializeField] Collider _leftBlock;
        [SerializeField] Collider _rightBlock;
        [SerializeField] Transform _bar;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] float _openAngle = 104f;

        [Tooltip("The way is free once they have turned this far (degrees).")]
        [SerializeField] float _clearAngle = 50f;

        const float AjarTime = 0.8f, BarHeight = 1.9f, LookTime = 3.2f, LookFrom = 45f;

        static readonly Color Timber = new Color(0.45f, 0.32f, 0.24f);
        static readonly Color Snow = new Color(0.94f, 0.96f, 1f);
        static readonly Color SnowShade = new Color(0.7f, 0.76f, 0.92f);

        Quaternion _leftClosed, _rightClosed;
        Vector3 _barAt;
        DustCloud _dust;
        float _time;
        float _ajar;
        float _wide;
        float _fall;
        bool _barDown;
        bool _openAtCheckpoint;
        Quaternion _barTurn;

        /// <summary>The yard is free.</summary>
        public bool IsUnlocked { get; private set; }

        /// <summary>It stands ajar, or further open.</summary>
        public bool IsAjar => _ajar >= 1f;
        public bool IsOpen => _wide >= 0.99f;

        /// <summary>How far each leaf has turned (degrees).</summary>
        public float Angle { get; private set; }

        /// <summary>1: it stands ajar. 2: wide open.</summary>
        public int Done => IsOpen ? 2 : IsUnlocked ? 1 : 0;

        public void SetDone(int done)
        {
            IsUnlocked = _barDown = _openAtCheckpoint = true;
            _bar.gameObject.SetActive(false);
            _time = _config.KeepBarFalls + 1f;
            _ajar = 1f;
            _wide = done == 2 ? 1f : 0f;
            Turn();
        }

        void Awake()
        {
            _leftClosed = _leftHinge.localRotation;
            _rightClosed = _rightHinge.localRotation;
            _barAt = _bar.localPosition;
            _barTurn = _bar.localRotation;
            _dust = new DustCloud(transform, _debrisMaterial, Snow, SnowShade, 160);
        }

        void OnEnable()
        {
            PartyReturn.Saved += Remember;
            PartyReturn.WentBack += GoBack;
        }

        void OnDisable()
        {
            PartyReturn.Saved -= Remember;
            PartyReturn.WentBack -= GoBack;
        }

        void Remember() => _openAtCheckpoint = IsUnlocked;

        /// <summary>The party tries again: opened since the last checkpoint, it is barred once more until the yard is free.</summary>
        void GoBack()
        {
            if (!IsUnlocked || _openAtCheckpoint)
            {
                return;
            }

            IsUnlocked = _barDown = false;
            _time = _ajar = _wide = _fall = 0f;
            _bar.localPosition = _barAt;
            _bar.localRotation = _barTurn;
            _bar.gameObject.SetActive(true);
            Turn();
        }

        void Update()
        {
            if (GamePause.IsPaused || IsOpen)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (!IsUnlocked)
            {
                if (_yardGuard != null && !_yardGuard.Cleared)
                {
                    return;
                }

                IsUnlocked = true;
                if (PartyFight.Anyone(_joinManager.Players, at => (at - transform.position).sqrMagnitude < LookFrom * LookFrom))
                {
                    MechanismCameraFocus.Play(this, transform.position + Vector3.up * 2.2f, LookTime, focusWeight: 9f);
                }
            }

            _time += dt;
            DropBar(dt);
            if (_time >= _config.KeepBarFalls + 0.5f)
            {
                if (_ajar <= 0f)
                {
                    Burst();
                }

                _ajar = Mathf.MoveTowards(_ajar, 1f, dt / AjarTime);
            }

            if (_wide > 0f || IsAjar && PartyFight.Anyone(_joinManager.Players, IsNear))
            {
                if (_wide <= 0f)
                {
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.7f, pitchJitter: 0.03f, cooldown: 0.1f, worldPos: transform.position);
                }

                _wide = Mathf.MoveTowards(_wide, 1f, dt / _config.KeepSwing);
            }

            Turn();
        }

        void Turn()
        {
            // It gives with a jerk, sticks, and later swings heavily.
            float ajar = _config.KeepAjar * (1f - Mathf.Pow(1f - _ajar, 3f));
            Angle = Mathf.Lerp(ajar, _openAngle, Mathf.SmoothStep(0f, 1f, _wide));
            _leftHinge.localRotation = _leftClosed * Quaternion.Euler(0f, -Angle, 0f);
            _rightHinge.localRotation = _rightClosed * Quaternion.Euler(0f, Angle, 0f);
            _leftBlock.enabled = _rightBlock.enabled = Angle < _clearAngle;
        }

        bool IsNear(Vector3 at) => (at - transform.position).sqrMagnitude < _config.KeepNear * _config.KeepNear;

        /// <summary>The beam cracks in its brackets, tips and drops.</summary>
        void DropBar(float dt)
        {
            if (_barDown || _time < _config.KeepBarFalls)
            {
                if (!_barDown)
                {
                    _bar.localPosition = _barAt + Vector3.up * (0.03f * Mathf.Sin(_time * 55f) * Mathf.Clamp01(_time * 2f));
                }

                return;
            }

            if (_fall <= 0f)
            {
                SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 1f, pitchJitter: 0f, cooldown: 0.05f, worldPos: _bar.position);
                CameraShake.Add(0.35f);
            }

            _fall += dt;
            float drop = 0.5f * 16f * _fall * _fall;
            _bar.localPosition = _barAt + new Vector3(0f, -Mathf.Min(drop, BarHeight), -0.5f * Mathf.Clamp01(_fall * 2f));
            _bar.localRotation = Quaternion.Euler(0f, 0f, 14f * Mathf.Clamp01(_fall * 2.5f));
            if (drop >= BarHeight)
            {
                _barDown = true;
                _bar.gameObject.SetActive(false);
                CameraShake.Add(0.45f);
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.95f, pitchJitter: 0f, cooldown: 0.08f, worldPos: _bar.position);
                for (int i = -2; i <= 2; i++)
                {
                    ShardBurst.Spawn(_debrisMaterial, _bar.position + Vector3.right * (i * 0.8f) + Vector3.up * 0.2f, Vector3.up + Vector3.back * 0.5f, Timber, Timber * 0.6f, 7, 4f, 0.24f);
                }
            }
        }

        /// <summary>The leaves break loose: the cold from behind them blows out through the gap.</summary>
        void Burst()
        {
            SoundPlayer.PlayCue(lib => lib.StoneGrind, volume: 0.85f, pitchJitter: 0f, cooldown: 0.05f, worldPos: transform.position);
            CameraShake.Add(0.4f);
            for (int i = 0; i < 4; i++)
            {
                _dust.Fan(transform.position + Vector3.up * (0.3f + i * 0.9f), Vector3.back, 26f, 4.5f, 12, 0.55f);
            }
        }
    }
}
