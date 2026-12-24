using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// A winch with two levers that are struck in turn until gates somewhere else open. Two players take a lever each, keep the
    /// wheel from running back, and hold off the guards its noise calls in. One player gets by with a few strokes and no such
    /// guards. Once wound it stays wound, also after a wipe. Optionally locked while room guards remain alive.
    /// </summary>
    public sealed class Winch : MonoBehaviour
    {
        static readonly Color LockedTint = new Color(0.66f, 0.34f, 1f, 0.72f);
        static readonly Color UnlockedTint = new Color(1f, 0.84f, 0.34f, 0.9f);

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

        [Tooltip("Optional guard post that locks these levers until defeated.")]
        [SerializeField] GuardPost _roomGuard;

        [Tooltip("Optional camera focus target shown when the gate grinds open (1.8 s cutscene).")]
        [SerializeField] Vector3 _gateFocusPosition;
        [SerializeField] bool _playGateCutscene;
        [SerializeField] CavePassage _cavePassage;
        [SerializeField] Material _debrisMaterial;

        [Tooltip("Tells the party what to do and what happened.")]
        [SerializeField] Caption _message;
        [SerializeField] string _words = "";

        WinchWork _work;
        Quaternion _wheelRest;
        CaptionVoice _voice;
        GameObject[] _lockRings;
        Material _lockMat;
        Material _unlockMat;
        bool _wasLocked;
        float _unlockPulse;
        float _shown;
        float _sinceDone;

        public bool IsTurned => _work.IsDone;
        public bool AreLeversLocked => _roomGuard != null && !_roomGuard.Cleared;

        /// <summary>0 at rest, 1 when it is wound up.</summary>
        public float Share => _work.Share(Together);

        bool Together => _joinManager.Players.Count > 1;

        void Awake()
        {
            _work = new WinchWork(_config);
            _voice = new CaptionVoice(_message);
            _wheelRest = _wheel.localRotation;
            _wasLocked = AreLeversLocked;
            BuildLockRings();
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

        void BuildLockRings()
        {
            Shader glow = Shader.Find("Echo/Glow") ?? Shader.Find("Unlit/Color");
            _lockMat = new Material(glow) { name = "WinchLockRing" };
            SetGlow(_lockMat, LockedTint, 1.5f);
            _unlockMat = new Material(glow) { name = "WinchUnlockRing" };
            SetGlow(_unlockMat, UnlockedTint, 2.2f);

            _lockRings = new GameObject[_levers.Length];
            for (int i = 0; i < _levers.Length; i++)
            {
                if (_levers[i] == null)
                {
                    continue;
                }

                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "Lever Lock Ring";
                Destroy(ring.GetComponent<Collider>());
                ring.transform.SetParent(_levers[i].transform, false);
                ring.transform.localPosition = new Vector3(0f, 0.08f, -0.35f);
                ring.transform.localScale = new Vector3(1.25f, 0.03f, 1.25f);
                var r = ring.GetComponent<Renderer>();
                r.sharedMaterial = _lockMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                ring.SetActive(_wasLocked);
                _lockRings[i] = ring;
            }
        }

        static void SetGlow(Material mat, Color color, float strength)
        {
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            else
            {
                mat.color = color;
            }

            if (mat.HasProperty("_Strength"))
            {
                mat.SetFloat("_Strength", strength);
            }

            if (mat.HasProperty("_Alpha"))
            {
                mat.SetFloat("_Alpha", color.a);
            }
        }

        void OnStruck(WinchLever lever)
        {
            if (AreLeversLocked)
            {
                Vector3 pos = lever != null ? lever.transform.position + Vector3.up * 1.4f : transform.position + Vector3.up * 1.4f;
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.7f, pitchJitter: 0.04f, cooldown: 0.1f, worldPos: pos);
                FloatingText.Spawn(pos, "LOCKED", new Color(0.82f, 0.54f, 1f));
                CameraShake.Add(0.15f);
                return;
            }

            if (!_work.Strike(System.Array.IndexOf(_levers, lever), Together))
            {
                return;
            }

            Vector3 soundPos = _wheel != null ? _wheel.position : transform.position;
            SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: soundPos);
            if (IsTurned)
            {
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, pitchJitter: 0f, cooldown: 0.08f, worldPos: soundPos);
                CameraShake.Add(0.95f);
                foreach (LiftGate gate in _gates)
                {
                    gate.Open();
                }

                if (_playGateCutscene)
                {
                    if (_cavePassage != null)
                    {
                        _cavePassage.PeekOutdoors(1.9f);
                    }

                    MechanismCameraFocus.Play(this, _gateFocusPosition, duration: 1.8f, focusWeight: 12f,
                        initialShake: 0.8f, continuousShake: 0.45f, letterbox: true);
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

            bool locked = AreLeversLocked;
            if (_wasLocked && !locked)
            {
                _unlockPulse = 1.6f;
                Vector3 soundPos = _wheel != null ? _wheel.position : transform.position;
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: soundPos);
                CameraShake.Add(0.3f);
                for (int i = 0; i < _levers.Length; i++)
                {
                    if (_levers[i] != null && _debrisMaterial != null)
                    {
                        ShardBurst.Spawn(_debrisMaterial, _levers[i].transform.position + Vector3.up * 0.9f, Vector3.up, UnlockedTint, Color.white, 16, 5f, 0.16f);
                    }
                }
            }

            _wasLocked = locked;
            _unlockPulse = Mathf.Max(0f, _unlockPulse - Time.deltaTime);
            UpdateLockRings(locked);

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

        void UpdateLockRings(bool locked)
        {
            if (_lockRings == null)
            {
                return;
            }

            for (int i = 0; i < _lockRings.Length; i++)
            {
                GameObject ring = _lockRings[i];
                if (ring == null)
                {
                    continue;
                }

                bool show = !IsTurned && (locked || _unlockPulse > 0f);
                if (ring.activeSelf != show)
                {
                    ring.SetActive(show);
                }

                if (!show)
                {
                    continue;
                }

                var r = ring.GetComponent<Renderer>();
                if (r != null)
                {
                    r.sharedMaterial = locked ? _lockMat : _unlockMat;
                }

                float scale = locked
                    ? 1.15f + 0.18f * Mathf.Sin(Time.time * 4f + i)
                    : 1.35f + (1.6f - _unlockPulse) * 0.9f;
                ring.transform.localScale = new Vector3(scale, 0.03f, scale);
            }
        }

        string Line()
        {
            if (IsTurned)
            {
                return _sinceDone < _config.MessageTime ? _words : "";
            }

            bool near = PartyFight.Anyone(_joinManager.Players, at => (at - transform.position).sqrMagnitude < _config.WinchHintRange * _config.WinchHintRange);
            if (!near)
            {
                return "";
            }

            if (AreLeversLocked)
            {
                return "Clear the winch hall to unlock the levers";
            }

            if (_unlockPulse > 0f)
            {
                return "The winch unlocks!";
            }

            return Together ? "Take a lever each and strike in turn" : "Strike the levers in turn";
        }
    }
}
