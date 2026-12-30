using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.World;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// A thing one player carries in both hands: taken up by standing still beside it, set down by Attack or by anything that takes
    /// their hands. Left lying for a while, or where nobody could get it back, it returns to where it was found (<see cref="WayBack"/>).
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

        [Tooltip("What nobody comes back from: it doesn't either (optional).")]
        [SerializeField] ValleyDeep _deep;

        [Tooltip("The light it goes back as.")]
        [SerializeField] Material _moteMaterial;

        [Tooltip("The ring where somebody has to stand still.")]
        [SerializeField] Material _ringMaterial;

        /// <summary>Of its ring (m).</summary>
        const float RingRadius = 1f;

        static readonly RaycastHit[] Under = new RaycastHit[8];

        readonly FreeHands _hands = new FreeHands();
        Vector3 _first;
        Quaternion _firstTurn;
        WayBack _back;
        StandRing _ring;
        readonly StandWork _taking = new StandWork();

        public PlayerController Bearer { get; private set; }
        public Vector3 Position => _model.position;
        public Transform Model => _model;

        /// <summary>It is where it belongs, and nobody takes it up any more.</summary>
        public bool IsHome { get; private set; }

        /// <summary>Something lies on it: nobody gets hold of it like this.</summary>
        public bool IsStuck { get; set; }

        /// <summary>It was left somewhere and is on its way back to where it was found.</summary>
        public bool GoesBack => _back.IsUnderWay;

        /// <summary>Where it was found.</summary>
        public Vector3 First => _first;

        /// <summary>Somebody has taken it up for the first time.</summary>
        public event Action Found;
        bool _found;

        public float SpeedShare => _config.CrankSpeed;

        void Awake()
        {
            _first = _model.position;
            _firstTurn = _model.rotation;
            _back = new WayBack(_config, transform, _model, _glint, _moteMaterial);
            _ring = new StandRing(transform, _ringMaterial, RingRadius);
        }

        public void Tick(float dt, IReadOnlyList<PlayerController> players)
        {
            _back.Tick(dt);
            _ring.Tick(dt, Bearer == null && !IsHome && !_back.IsUnderWay && !IsStuck, _model.position, _taking.Share);
            if (IsHome)
            {
                return;
            }

            if (Bearer != null)
            {
                _back.Rest();
                if (Bearer.IsDead || !ReferenceEquals(Bearer.Load, this))
                {
                    Drop();
                }

                return;
            }

            Vector3 at = _model.position;
            if (_back.IsDue(dt, at, _first, Stray.Nearest(players, at), IsLost(at)))
            {
                GoBack(at);
            }

            PlayerController near = _back.IsUnderWay || IsStuck ? null : _hands.Nearest(players, _model.position, _config.TakeReach);
            if (!_taking.Tick(dt, near != null, _config.TakeTime))
            {
                return;
            }

            _ring.Burst(_model.position);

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
                GoBack(from);
            }
        }

        void GoBack(Vector3 from)
        {
            _model.SetPositionAndRotation(_first, _firstTurn);
            _back.Go(from, _first);
        }

        /// <summary>In the deep, or what it lay on has gone from under it (a seat of the wheel).</summary>
        bool IsLost(Vector3 at)
        {
            if (at.y < _lost || _deep != null && _deep.IsDeep(at))
            {
                return true;
            }

            int count = Physics.RaycastNonAlloc(at + Vector3.up * 0.3f, Vector3.down, Under, 0.8f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!(Under[i].collider is CharacterController))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
