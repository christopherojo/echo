using System;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Training
{
    public enum PracticeFall
    {
        /// <summary>It flies apart; something may be left lying.</summary>
        Bursts,

        /// <summary>It is driven into the ground.</summary>
        Sinks,

        /// <summary>It swings, and stays where it is.</summary>
        Swings,
    }

    /// <summary>
    /// Something in the training ground that answers to one kind of blow and to no other: a barricade, a wall, a lantern hung
    /// too high for whoever stands, a stake. Any other blow makes it sway. A while later it is whole again.
    /// </summary>
    public sealed class PracticeTarget : MonoBehaviour, IHittable
    {
        const float GrowTime = 0.45f, RiseTime = 1f, DriveTime = 0.12f, NudgeAngle = 7f, SwingAngle = 48f, SwingRate = 1.3f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;

        [Tooltip("The moves it answers to; none for every blow.")]
        [SerializeField] GuardMove[] _takes = new GuardMove[0];
        [SerializeField] PracticeFall _fall;

        [Tooltip("What sways, sinks or flies apart. It turns about its own origin.")]
        [SerializeField] Transform _body;

        [Tooltip("What lies there while it is broken. May be left out.")]
        [SerializeField] GameObject _rest;

        [Tooltip("What a blade meets. If it flies apart, this is gone until it is whole again; if it sinks, this belongs on the body.")]
        [SerializeField] Collider _solid;
        [SerializeField] Color _chips = Color.grey;
        [SerializeField] Color _chipsLight = Color.white;

        [Tooltip("Where it is struck, seen from here (m).")]
        [SerializeField] Vector3 _heart = Vector3.up;

        [Tooltip("How deep it is driven (m).")]
        [SerializeField] float _depth = 0.8f;

        Vector3 _restAt;
        Vector3 _restSize;
        Quaternion _restTurn;

        /// <summary>The right blow; whose it was (-1 for nobody's).</summary>
        public event Action<PracticeTarget, int> Done;

        public MendState State { get; private set; }

        /// <summary>It earns no echo.</summary>
        public bool IsFoe => false;

        /// <summary>What of it is struck, without what it hangs from.</summary>
        public Transform Body => _body;

        public Vector3 Heart => transform.TransformPoint(_heart);

        void Awake()
        {
            State = new MendState(_config.MendAfter);
            _restAt = _body.localPosition;
            _restSize = _body.localScale;
            _restTurn = _body.localRotation;
            if (_rest != null)
            {
                _rest.SetActive(false);
            }
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!State.IsWhole)
            {
                return false;
            }

            if (!PracticeBlows.Takes(_takes, hit))
            {
                State.Refuse();
                PracticeCheer.Refuse(Heart, hit, _chips);
                return false;
            }

            State.Break();
            Break(hit.Direction);
            PracticeCheer.Show(Heart, hit.AttackerIndex);
            Done?.Invoke(this, hit.AttackerIndex);
            return false;
        }

        void Break(Vector3 along)
        {
            CameraShake.Add(0.22f);
            if (_fall == PracticeFall.Bursts)
            {
                SoundPlayer.PlayCue(lib => lib.WoodLash, volume: 0.9f, worldPos: Heart);
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, Heart, along + Vector3.up * 0.7f, _chips, _chipsLight, 26, 6.5f, 0.24f, settle: true);
                _solid.enabled = false;
                _body.gameObject.SetActive(false);
                if (_rest != null)
                {
                    _rest.SetActive(true);
                }
            }
            else if (_fall == PracticeFall.Sinks)
            {
                SoundPlayer.PlayCue(lib => lib.StoneSlam, volume: 0.7f, worldPos: Heart);
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, transform.position, Vector3.up, _chips, _chipsLight, 18, 5f, 0.16f);
            }
            else
            {
                SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.6f, pitchJitter: 0f, worldPos: Heart, pitch: 1.4f);
            }
        }

        void Update()
        {
            bool solid = _fall == PracticeFall.Bursts;
            if (State.Tick(Time.deltaTime, solid && !State.IsWhole && PracticeNear.Anybody(_joinManager, transform.position, _config.MendRoom)) && solid)
            {
                _solid.enabled = true;
                _body.gameObject.SetActive(true);
                if (_rest != null)
                {
                    _rest.SetActive(false);
                }

                SoundPlayer.PlayCue(lib => lib.BudRustle, volume: 0.4f, worldPos: Heart);
            }

            float sway = State.Nudge * NudgeAngle;
            if (_fall == PracticeFall.Sinks)
            {
                float down = State.IsWhole ? State.Times > 0 ? 1f - InkUi.InOut(State.Since / RiseTime) : 0f : InkUi.Out(State.Since / DriveTime);
                _body.localPosition = _restAt + Vector3.down * (_depth * down);
            }
            else if (_fall == PracticeFall.Swings && !State.IsWhole)
            {
                float left = Mathf.Clamp01(1f - State.Since / _config.MendAfter);
                sway += SwingAngle * left * left * Mathf.Sin(State.Since * SwingRate * Mathf.PI * 2f);
            }
            else if (_fall == PracticeFall.Bursts && State.IsWhole)
            {
                _body.localScale = _restSize * (State.Times > 0 && State.Since < GrowTime ? Mathf.Max(0.01f, InkUi.OutBack(State.Since / GrowTime)) : 1f);
            }

            // What hangs swings across, as the camera sees it; what stands gives way to the back.
            _body.localRotation = _restTurn * (_fall == PracticeFall.Swings ? Quaternion.Euler(0f, 0f, sway) : Quaternion.Euler(sway, 0f, 0f));
        }
    }
}
