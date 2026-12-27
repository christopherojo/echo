using System.Collections.Generic;
using Echo.World;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// The dark remembered attacker during harmless dodge and parry practice, so a player always sees who strikes:
    /// posed from the assassin's clip of the same take the memory showed, at a frame the drill sets (wind-up, then
    /// thrust or contact), its body placed where the drill needs it and its strike turned toward the player. It comes and goes
    /// softly. One per practising player. Never solid; what its blows cost is the director's business.
    /// </summary>
    public sealed class PracticeAttacker : MonoBehaviour
    {
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];

        [Tooltip("The blade's tip, relative to the hand that holds it.")]
        [SerializeField] Vector3 _bladeTip;

        /// <summary>From nothing to all there, or back (s).</summary>
        const float FadeTime = 0.18f;
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        sealed class Calibration
        {
            public float Yaw;
        }

        ClipPoser _poser;
        Transform _hips;
        Transform _hand;
        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        float _fade;
        readonly Dictionary<AnimationClip, Calibration> _calibrations = new Dictionary<AnimationClip, Calibration>();

        public bool Visible { get; private set; }
        public string ClipName { get; private set; }
        public float Frame { get; private set; }

        /// <summary>Where the body stands (hips, on the ground).</summary>
        public Vector3 Body => _hips != null ? new Vector3(_hips.position.x, transform.position.y, _hips.position.z) : transform.position;

        /// <summary>The blade's tip in the world, as posed.</summary>
        public Vector3 BladeTip => _hand != null ? _hand.TransformPoint(_bladeTip) : transform.position + Vector3.up * 1.5f;

        /// <summary>The same of anybody else who holds this blade in this hand: the one in the memory.</summary>
        public Vector3 BladeTipIn(Transform hand) => hand.TransformPoint(_bladeTip);

        void Awake()
        {
            if (_animator == null)
            {
                return;
            }

            _poser = new ClipPoser(_animator, name);
            _renderers = GetComponentsInChildren<Renderer>(true);
            foreach (Transform bone in _animator.GetComponentsInChildren<Transform>(true))
            {
                // The OpeningCast rig (65 bones): pelvis, hand_r holds the blade.
                if (bone.name == "pelvis")
                {
                    _hips = bone;
                }
                else if (bone.name == "hand_r")
                {
                    _hand = bone;
                }
            }

            Hide();
            Fade();
        }

        void LateUpdate()
        {
            float wanted = Visible ? 1f : 0f;
            if (_fade != wanted)
            {
                _fade = Mathf.MoveTowards(_fade, wanted, Time.deltaTime / FadeTime);
                Fade();
            }
        }

        void OnDestroy() => _poser?.Destroy();

        public AnimationClip Clip(string name)
        {
            foreach (AnimationClip clip in _clips)
            {
                if (clip != null && clip.name == name)
                {
                    return clip;
                }
            }

            return null;
        }

        /// <summary>
        /// Poses <paramref name="clip"/> at <paramref name="frame"/> (30 fps) with the hips over <paramref name="body"/>
        /// and the strike (hand from hips at <paramref name="strikeFrame"/>) along <paramref name="strike"/>.
        /// </summary>
        public void Show(AnimationClip clip, float frame, int strikeFrame, Vector3 body, Vector3 strike)
        {
            if (_poser == null || clip == null)
            {
                return;
            }

            Calibration calibration = Calibrate(clip, strikeFrame);
            strike.y = 0f;
            float yaw = strike.sqrMagnitude > 0.001f ? Mathf.Atan2(strike.x, strike.z) * Mathf.Rad2Deg : transform.eulerAngles.y;
            transform.rotation = Quaternion.Euler(0f, yaw - calibration.Yaw, 0f);
            _poser.Pose(clip, frame / 30f);
            if (_hips != null)
            {
                Vector3 offset = body - _hips.position;
                transform.position += new Vector3(offset.x, 0f, offset.z);
                transform.position = new Vector3(transform.position.x, body.y, transform.position.z);
            }
            else
            {
                transform.position = body;
            }

            ClipName = clip.name;
            Frame = frame;
            Visible = true;
        }

        /// <summary>It fades where it stands.</summary>
        public void Hide() => Visible = false;

        void Fade()
        {
            if (_renderers == null)
            {
                return;
            }

            _block ??= new MaterialPropertyBlock();
            _block.SetFloat(FadeId, _fade);
            foreach (Renderer renderer in _renderers)
            {
                renderer.enabled = _fade > 0f;
                renderer.SetPropertyBlock(_block);
            }
        }

        /// <summary>The strike's direction in the clip, measured once: hand from hips at the strike frame, wrapper unturned.</summary>
        Calibration Calibrate(AnimationClip clip, int strikeFrame)
        {
            if (_calibrations.TryGetValue(clip, out Calibration found))
            {
                return found;
            }

            var calibration = new Calibration();
            if (_hips != null && _hand != null)
            {
                Quaternion keep = transform.rotation;
                transform.rotation = Quaternion.identity;
                _poser.Pose(clip, strikeFrame / 30f);
                Vector3 local = transform.InverseTransformDirection(_hand.position - _hips.position);
                calibration.Yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                transform.rotation = keep;
            }

            _calibrations[clip] = calibration;
            return calibration;
        }
    }
}
