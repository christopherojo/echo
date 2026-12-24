using System;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>A hand wheel off the way: staying at it for a moment turns it, once and for all, and makes something ahead easier.</summary>
    public sealed class HandWheel : MonoBehaviour
    {
        /// <summary>Left alone it runs back at this share of the speed.</summary>
        const float Slack = 0.5f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AshforgeConfig _config;
        [SerializeField] Transform _wheel;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] StageNotes _notes;

        [Tooltip("Said once it is open.")]
        [SerializeField] string _words = "";

        [Tooltip("Optional world point to briefly pan the camera toward when turned (~1.3 s).")]
        [SerializeField] bool _hasFocusTarget;
        [SerializeField] Vector3 _focusTarget;
        [SerializeField, Min(0.3f)] float _focusDuration = 1.3f;

        public Transform Wheel => _wheel;

        /// <summary>0 to 1.</summary>
        public float Turned { get; private set; }
        public bool IsDone { get; private set; }

        /// <summary>Raised once.</summary>
        public event Action Opened;

        void Update()
        {
            if (GamePause.IsPaused || IsDone)
            {
                return;
            }

            bool held = PartyFight.Anyone(_joinManager.Players, at => (at - transform.position).sqrMagnitude < _config.ValveReach * _config.ValveReach);
            Turned = Mathf.Clamp01(Turned + Time.deltaTime / _config.WheelTime * (held ? 1f : -Slack));
            _wheel.localRotation = Quaternion.Euler(0f, Turned * 800f, 0f);
            if (Turned >= 1f)
            {
                IsDone = true;
                CameraShake.Add(0.25f);
                ShardBurst.Spawn(_debrisMaterial, _wheel.position, Vector3.up, new Color(0.62f, 0.9f, 1f), Color.white, 24, 5f, 0.14f);
                _notes.Say(_words, 5f);
                if (_hasFocusTarget)
                {
                    MechanismCameraFocus.Play(this, _focusTarget, _focusDuration, focusWeight: 8.5f, initialShake: 0.25f);
                }

                Opened?.Invoke();
            }
        }
    }
}
