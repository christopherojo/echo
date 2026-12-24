using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.World;
using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>What has rooted in the yard holds the lift's wheel. With the last of it gone the vines wither and the lift goes, its wheel turning with it.</summary>
    public sealed class LiftSnag : MonoBehaviour
    {
        const float WitherTime = 1.4f;

        /// <summary>Degrees the wheel turns for a metre of rope.</summary>
        const float Winding = 92f;

        static readonly Color Vine = new Color(0.55f, 0.25f, 0.22f), Thorn = new Color(0.85f, 0.55f, 0.38f);

        [SerializeField] GuardPost _holders;
        [SerializeField] PartyLift _lift;
        [SerializeField] Transform _vines;
        [SerializeField] Transform _wheel;
        [SerializeField] StageNotes _notes;
        [SerializeField] string _words = "";
        [SerializeField] Material _debrisMaterial;

        Quaternion _rest;
        float _withered;

        public bool IsFree => _lift.enabled;

        void Awake()
        {
            _rest = _wheel.localRotation;
            _lift.enabled = false;
        }

        void Update()
        {
            if (Session.GamePause.IsPaused)
            {
                return;
            }

            if (!IsFree)
            {
                // It strains, and doesn't move.
                _wheel.localRotation = _rest * Quaternion.Euler(0f, 0f, 1.6f * Mathf.Sin(Time.time * 7f) * Mathf.Max(0f, Mathf.Sin(Time.time * 1.3f)));
                if (!_holders.Cleared)
                {
                    return;
                }

                _lift.enabled = true;
                _notes.Say(_words, 5f);
                _notes.Done(transform.position);
                CameraShake.Add(0.3f);
                ShardBurst.Spawn(_debrisMaterial, _vines.position, Vector3.up, Vine, Thorn, 34, 6f, 0.2f);
            }

            _wheel.localRotation = _rest * Quaternion.Euler(0f, 0f, -Winding * _lift.Ride.Height);
            if (_withered < 1f)
            {
                _withered = Mathf.Min(1f, _withered + Time.deltaTime / WitherTime);
                _vines.localScale = new Vector3(1f - 0.4f * _withered, 1f - _withered, 1f - 0.4f * _withered);
                _vines.gameObject.SetActive(_withered < 1f);
            }
        }
    }
}
