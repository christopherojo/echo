using System.Collections.Generic;
using Echo.Player;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The deck of the great ferry. Whoever steps far enough onto it from the ramp is on their way over, and the Warden lets go of the
    /// steering oar. The far shore comes nearer as she tires, and when she is beaten the ferry lands there.
    /// </summary>
    public sealed class FerryArena : BossGround
    {
        [SerializeField] FerryWarden _warden;

        [Tooltip("The fight starts once a living player is this far along the deck (X, from its middle).")]
        [SerializeField] float _startX = -8f;

        [Tooltip("How far the ferry goes in all (m).")]
        [Min(0f)] [SerializeField] float _crossing = 60f;

        [Tooltip("Let down when it has landed and her part of the crown is taken.")]
        [SerializeField] Transform _ramp;
        [SerializeField] float _rampDown = 100f;

        Quaternion _rampUp;
        float _landed;

        public FerryWarden Warden => _warden;

        /// <summary>The ferry is across, and the ramp is down.</summary>
        public bool HasLanded => _landed >= 1f;

        protected override string BossTitle => "THE FERRY WARDEN";
        protected override Transform BossFocus => _warden != null ? _warden.transform : null;
        /// <summary>Between the ramp and the mast: whoever is late is put down there.</summary>
        protected override Vector3 Middle => _warden.Middle + Vector3.left * 4.5f;

        /// <summary>The camera goes a little of the way with her.</summary>
        protected override Vector3 Watched => _warden.gameObject.activeInHierarchy ? Vector3.Lerp(_warden.Middle, _warden.transform.position, 0.3f) : _warden.Middle;
        protected override bool IsBeaten => _warden.IsBeaten;
        protected override bool WaitForCrownPickup => _warden.HasPendingCrownDrop;

        /// <summary>Whoever goes overboard still belongs to it: the ferry itself puts them back.</summary>
        protected override bool IsInside(Vector3 position)
        {
            Vector3 off = position - _warden.Middle;
            return Mathf.Abs(off.x) < 24f && Mathf.Abs(off.z) < 22f && (State != CourtState.Waiting || off.x > _startX);
        }

        protected override void Awake()
        {
            base.Awake();
            _warden.Crossing = _crossing;
            _warden.KeepsCrownPart = true;
            _rampUp = _ramp.localRotation;
        }

        protected override void StartFight() => _warden.Begin();

        protected override void ResetFight()
        {
            _warden.ResetFight();
            Ramp(0f);
        }

        protected override void LieBeaten(bool pieceTaken)
        {
            _warden.BeGone(pieceTaken);
            Ramp(pieceTaken ? 1f : 0f);
        }

        void Ramp(float down)
        {
            _landed = down;
            _ramp.localRotation = _rampUp * Quaternion.AngleAxis(_rampDown * Mathf.SmoothStep(0f, 1f, down), Vector3.forward);
        }

        void LateUpdate()
        {
            // There is water all round, so the ramp is what shuts the way on: it stays up until somebody has her clasp of the crown.
            if (State == CourtState.Won && !HasLanded && !WaitForCrownPickup && _warden.Travelled >= _crossing - 0.5f)
            {
                if (_landed <= 0f)
                {
                    BossSounds.Do(lib => lib.Winch, _ramp.position, 0.9f);
                }

                Ramp(Mathf.MoveTowards(_landed, 1f, Time.deltaTime / 1.4f));
                if (HasLanded)
                {
                    BossSounds.Do(_ => _warden.Config.Thump, _ramp.position, 1f, 0.75f);
                    CameraRig.CameraShake.Add(0.3f);
                }
            }
        }
    }
}
