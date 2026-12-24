using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// End-of-Highmarch keep double doors: solid BoxColliders while shut (never clip-through!), sealed with a violet
    /// rune bar while the Yard guards live, and smoothly swinging open outward into the dark Buried Pass tunnel once
    /// the Yard is cleared.
    /// </summary>
    public sealed class HighmarchInnerDoor : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] GuardPost _yardGuard;
        [SerializeField] Transform _leftHinge;
        [SerializeField] Transform _rightHinge;
        [SerializeField] Collider _leftBlock;
        [SerializeField] Collider _rightBlock;
        [SerializeField] GameObject _sealBar;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Caption _message;
        [SerializeField] Rect _noticeArea;
        [SerializeField] float _openAngle = 104f;
        [SerializeField] float _openTime = 1.25f;

        const string LockedText = "Sealed. Defeat the yard's guards to unbar the keep.";

        float _opened;
        bool _unlocked;
        Quaternion _leftClosed;
        Quaternion _rightClosed;

        public bool IsUnlocked => _unlocked;
        public bool IsOpen => _opened >= 0.99f;

        void Awake()
        {
            if (_leftHinge != null)
            {
                _leftClosed = _leftHinge.localRotation;
            }

            if (_rightHinge != null)
            {
                _rightClosed = _rightHinge.localRotation;
            }

            SetBlocking(true);
        }

        void Start()
        {
            if (GuardsCleared())
            {
                Unlock(silent: true);
            }
        }

        bool GuardsCleared() => _yardGuard == null || _yardGuard.Cleared;

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (!_unlocked)
            {
                if (GuardsCleared())
                {
                    Unlock(silent: false);
                }
                else if (_message != null)
                {
                    bool near = PartyFight.Anyone(_joinManager.Players, at => _noticeArea.Contains(new Vector2(at.x, at.z)));
                    if (near && _message.Shown.Length == 0)
                    {
                        _message.Show(LockedText);
                    }
                    else if (!near && _message.Shown == LockedText)
                    {
                        _message.Show("");
                    }
                }
            }

            if (!_unlocked || _opened >= 1f)
            {
                return;
            }

            _opened = Mathf.MoveTowards(_opened, 1f, Time.deltaTime / Mathf.Max(0.05f, _openTime));
            float eased = Mathf.SmoothStep(0f, 1f, _opened);
            if (_leftHinge != null)
            {
                _leftHinge.localRotation = _leftClosed * Quaternion.Euler(0f, -_openAngle * eased, 0f);
            }

            if (_rightHinge != null)
            {
                _rightHinge.localRotation = _rightClosed * Quaternion.Euler(0f, _openAngle * eased, 0f);
            }

            if (_opened >= 0.6f)
            {
                SetBlocking(false);
            }
        }

        void Unlock(bool silent)
        {
            _unlocked = true;
            if (_sealBar != null)
            {
                _sealBar.SetActive(false);
            }

            if (_message != null && _message.Shown == LockedText)
            {
                _message.Show("");
            }

            if (!silent)
            {
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.95f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position);
                CameraShake.Add(0.55f);
                if (_debrisMaterial != null)
                {
                    ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 2.2f, Vector3.back,
                        new Color(1f, 0.84f, 0.36f), new Color(0.68f, 0.42f, 1f), 26, 7f, 0.2f);
                }

                MechanismCameraFocus.Play(this, transform.position + Vector3.up * 2.2f, 1.3f, focusWeight: 8f, initialShake: 0.25f);
            }
        }

        void SetBlocking(bool solid)
        {
            if (_leftBlock != null)
            {
                _leftBlock.enabled = solid;
            }

            if (_rightBlock != null)
            {
                _rightBlock.enabled = solid;
            }
        }
    }
}
