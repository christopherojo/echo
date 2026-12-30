using System;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>A hand wheel off the way: staying at it for a moment turns it, once and for all, and makes something ahead easier.</summary>
    public sealed class HandWheel : MonoBehaviour, IStageWork, IRiddle
    {
        /// <summary>Left alone it runs back at this share of the speed.</summary>
        const float Slack = 0.5f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AshforgeConfig _config;
        [SerializeField] Transform _wheel;
        [SerializeField] Material _debrisMaterial;

        [Tooltip("The lamps on the pipe or the chain it drives: they run to what it changes once it is open.")]
        [SerializeField] LampRun _run;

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

        public int Done => IsDone ? 1 : 0;

        public void SetDone(int done)
        {
            IsDone = true;
            Turned = 1f;
            _wheel.localRotation = Quaternion.Euler(0f, 800f, 0f);
            if (_run != null)
            {
                _run.LightUp();
            }
        }

        /// <summary>Without it nobody gets on. Most only make something easier.</summary>
        public bool IsNeeded { get; set; }

        public bool IsSolved => IsDone || !IsNeeded;
        public Vector3 Place => _wheel.position;

        /// <summary>It spins open by itself.</summary>
        public void Solve()
        {
            if (!IsDone)
            {
                Turned = 1f;
                _wheel.localRotation = Quaternion.Euler(0f, 800f, 0f);
                Open();
            }
        }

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
                Open();
            }
        }

        void Open()
        {
            IsDone = true;
            CameraShake.Add(0.25f);
            ShardBurst.Spawn(_debrisMaterial, _wheel.position, Vector3.up, new Color(0.62f, 0.9f, 1f), Color.white, 24, 5f, 0.14f);
            if (_run != null)
            {
                _run.Wave.Start();
            }

            if (_hasFocusTarget)
            {
                MechanismCameraFocus.Play(this, _focusTarget, _focusDuration, focusWeight: 8.5f, initialShake: 0.25f);
            }

            Opened?.Invoke();
        }
    }
}
