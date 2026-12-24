using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// A thing one player carries in both hands: taken up by standing still beside it, set down by Attack or by anything that takes
    /// their hands. Where nobody could get it back it returns to where it lay.
    /// </summary>
    public sealed class MissingThing : MonoBehaviour, ILoad
    {
        static readonly Vector3 InHand = new Vector3(0f, 1.02f, 0.5f);

        [SerializeField] ValleyConfig _config;

        [Tooltip("The thing itself, its underside at its origin.")]
        [SerializeField] Transform _model;

        [Tooltip("Shines on it while it waits to be found (optional).")]
        [SerializeField] GameObject _glint;

        [Tooltip("Lower than this nobody finds it again (height).")]
        [SerializeField] float _lost = -5.6f;

        readonly FreeHands _hands = new FreeHands();
        Vector3 _first;
        Quaternion _firstTurn;

        public PlayerController Bearer { get; private set; }
        public Vector3 Position => _model.position;
        public Transform Model => _model;

        /// <summary>It is where it belongs, and nobody takes it up any more.</summary>
        public bool IsHome { get; private set; }

        /// <summary>Somebody has taken it up for the first time.</summary>
        public event Action Found;
        bool _found;

        public float SpeedShare => _config.CrankSpeed;

        void Awake()
        {
            _first = _model.position;
            _firstTurn = _model.rotation;
        }

        public void Tick(IReadOnlyList<PlayerController> players)
        {
            if (IsHome)
            {
                return;
            }

            if (Bearer != null)
            {
                if (Bearer.IsDead || !ReferenceEquals(Bearer.Load, this))
                {
                    Drop();
                }

                return;
            }

            PlayerController near = _hands.Nearest(players, _model.position, _config.TakeReach);
            if (near == null)
            {
                return;
            }

            Bearer = near;
            near.Take(this);
            SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.5f, worldPos: _model.position);
            if (!_found)
            {
                _found = true;
                Found?.Invoke();
            }
        }

        void LateUpdate()
        {
            if (Bearer != null)
            {
                Transform body = Bearer.transform;
                _model.SetPositionAndRotation(body.TransformPoint(InHand), body.rotation);
            }

            if (_glint != null && _glint.activeSelf == (Bearer != null || IsHome))
            {
                _glint.SetActive(Bearer == null && !IsHome);
            }
        }

        /// <summary>Attack: down with it.</summary>
        public void Use(PlayerController player, Vector2 way)
        {
            if (player == Bearer)
            {
                Drop();
            }
        }

        /// <summary>It is in its place.</summary>
        public void Settle(Vector3 at, Quaternion turn)
        {
            Bearer?.LetGo(this);
            Bearer = null;
            IsHome = true;
            _model.SetPositionAndRotation(at, turn);
        }

        void Drop()
        {
            PlayerController player = Bearer;
            Bearer = null;
            player.LetGo(this);
            _hands.PutDown(player);
            Vector3 from = player.transform.position + player.transform.forward * 0.6f + Vector3.up;
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 4f, Physics.AllLayers, QueryTriggerInteraction.Ignore) && hit.point.y > _lost
                && hit.collider.attachedRigidbody == null && hit.collider.GetComponentInParent<PlayerController>() == null)
            {
                _model.SetPositionAndRotation(hit.point, Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f));
            }
            else
            {
                _model.SetPositionAndRotation(_first, _firstTurn);
            }
        }
    }
}
