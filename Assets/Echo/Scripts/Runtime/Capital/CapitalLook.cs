using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Echo.Capital
{
    /// <summary>
    /// A look of the camera's own, away from the players for a few seconds and back to them. While it watches something (<see cref="Watch"/>)
    /// the players stand still until it is all the way back: they walk the way the camera looks, and nobody should walk where they don't
    /// see themselves. A press of any button ends it, and where it is set, walking on does too. From one thing to the next it glides (N251).
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public sealed class CapitalLook : MonoBehaviour
    {
        const int Above = 50, Below = -50;

        /// <summary>So long there, back to the players, and back if somebody was in a hurry (s).</summary>
        const float There = 1.3f, Home = 1.1f, Hurry = 0.45f;

        /// <summary>From one thing it looks at to the next (s).</summary>
        public const float Glides = 1.9f;

        /// <summary>Whoever still hammers away at what they have just cut through doesn't want to skip what comes of it (s).</summary>
        const float NoHurryBefore = 1.1f;

        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Somebody who pushes to walk on for this long ends it as well (s). 0: only a button does.")]
        [SerializeField, Min(0f)] float _walkEnds;

        readonly Queue<(Vector3 from, Vector3 aim, float wide, float hold)> _next = new Queue<(Vector3, Vector3, float, float)>();
        readonly List<PlayerController> _held = new List<PlayerController>();
        CinemachineCamera _camera;
        CinemachineBrain _brain;
        CinemachineBlendDefinition _usual;
        float _left, _back, _since, _pushed, _glided = 1f;
        (Vector3 at, Quaternion faces, float wide) _from, _to;
        bool _watches, _shortened;

        public bool IsLooking => _left > 0f;

        /// <summary>The players stand still until the camera is with them again.</summary>
        public bool Holds => _watches;

        void Awake()
        {
            _camera = GetComponent<CinemachineCamera>();
            _camera.Priority = Below;
        }

        void OnDisable()
        {
            Release();
            Lengthen();
        }

        /// <summary>At once, and whatever was waiting is forgotten. The players stay free.</summary>
        /// <param name="hold">With the way there, but without the way back (s).</param>
        public void Show(Vector3 from, Vector3 aim, float fieldOfView, float hold)
        {
            _next.Clear();
            Release();
            Lengthen();
            Take(from, aim, fieldOfView, hold);
        }

        /// <summary>The same, and everybody stands still until the camera is back.</summary>
        public void Watch(Vector3 from, Vector3 aim, float fieldOfView, float hold)
        {
            _next.Clear();
            Blend(There);
            Take(from, aim, fieldOfView, hold);
            _watches = true;
            _since = _pushed = 0f;
            Hold();
        }

        void Take(Vector3 from, Vector3 aim, float fieldOfView, float hold)
        {
            _glided = 1f;
            Put(from, Quaternion.LookRotation(aim - from), fieldOfView);
            _camera.PreviousStateIsValid = false;
            _camera.Priority = Above;
            _left = hold;
            _back = 0f;
        }

        void Put(Vector3 at, Quaternion faces, float wide)
        {
            transform.SetPositionAndRotation(at, faces);
            LensSettings lens = _camera.Lens;
            lens.FieldOfView = wide;
            _camera.Lens = lens;
        }

        /// <summary>Away from what it looks at now and over to the next, in one movement.</summary>
        void Glide(Vector3 from, Vector3 aim, float fieldOfView, float hold)
        {
            _from = (transform.position, transform.rotation, _camera.Lens.FieldOfView);
            _to = (from, Quaternion.LookRotation(aim - from), fieldOfView);
            _glided = 0f;
            _left = Mathf.Max(hold, Glides);
        }

        void Move(float dt)
        {
            if (_glided >= 1f)
            {
                return;
            }

            _glided = Mathf.Min(1f, _glided + dt / Glides);
            float t = Mathf.SmoothStep(0f, 1f, _glided);
            Put(Vector3.Lerp(_from.at, _to.at, t), Quaternion.Slerp(_from.faces, _to.faces, t), Mathf.Lerp(_from.wide, _to.wide, t));
        }

        /// <summary>After what it looks at now, which it then glides away from; at once if it looks at nothing. Everybody stands still for this one as well.</summary>
        /// <param name="hold">With the way there, but without the way back (s).</param>
        public void Then(Vector3 from, Vector3 aim, float fieldOfView, float hold)
        {
            if (IsLooking)
            {
                _next.Enqueue((from, aim, fieldOfView, hold));
                return;
            }

            Watch(from, aim, fieldOfView, hold);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_watches)
            {
                Hold();
                _since += Time.deltaTime;
            }

            if (_back > 0f)
            {
                // Free the frame after it is back, so that the press which ended it isn't a blow as well.
                _back -= Time.deltaTime;
                if (_back <= 0f)
                {
                    Lengthen();
                    Release();
                }

                return;
            }

            if (_left <= 0f)
            {
                return;
            }

            _left -= Time.deltaTime;
            Move(Time.deltaTime);
            _pushed = _watches && _walkEnds > 0f && SomebodyWalks() ? _pushed + Time.deltaTime : 0f;
            if (_watches && _since > NoHurryBefore && (SomebodyPresses() || _walkEnds > 0f && _pushed >= _walkEnds))
            {
                _next.Clear();
                _left = 0f;
                Return(Hurry);
            }
            else if (_left <= 0f && _next.Count > 0)
            {
                (Vector3 from, Vector3 aim, float wide, float hold) = _next.Dequeue();
                Glide(from, aim, wide, hold);
            }
            else if (_left <= 0f)
            {
                Return(Home);
            }
        }

        void Return(float time)
        {
            if (_watches)
            {
                _back = time;
                Blend(time);
            }

            _camera.Priority = Below;
        }

        void Blend(float time)
        {
            if (!_shortened)
            {
                _brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
                if (_brain == null)
                {
                    return;
                }

                _usual = _brain.DefaultBlend;
                _shortened = true;
            }

            _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, time);
        }

        /// <summary>Other cameras go back to their players as slowly as ever.</summary>
        void Lengthen()
        {
            if (_shortened && _brain != null)
            {
                _brain.DefaultBlend = _usual;
            }

            _shortened = false;
        }

        // ---- The players meanwhile --------------------------------------------------------------------------------------

        void Hold()
        {
            if (_joinManager == null)
            {
                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                // Somebody else may be leading them by the hand already; then that is theirs to end.
                if (player.InputSource != null && player.InputSource.Scripted == null)
                {
                    player.InputSource.Scripted = Vector2.zero;
                    if (!_held.Contains(player))
                    {
                        _held.Add(player);
                    }
                }
            }
        }

        void Release()
        {
            _watches = false;
            _back = 0f;
            foreach (PlayerController player in _held)
            {
                if (player != null && player.InputSource != null)
                {
                    player.InputSource.Scripted = null;
                }
            }

            _held.Clear();
        }

        /// <summary>A key or a button of any player's. Pushing the stick is no wish to skip anything, or not at once (<see cref="_walkEnds"/>).</summary>
        bool SomebodyPresses() => AnyButton(button => !IsStep(button) && button.wasPressedThisFrame);

        bool SomebodyWalks() => AnyButton(button => IsStep(button) && button.parent.name != "rightStick" && button.isPressed);

        bool AnyButton(System.Func<ButtonControl, bool> counts)
        {
            foreach (PlayerController player in _held)
            {
                if (player == null || player.InputSource == null)
                {
                    continue;
                }

                foreach (InputDevice device in player.InputSource.Devices)
                {
                    foreach (InputControl control in device.allControls)
                    {
                        if (control is ButtonControl button && (!control.synthetic || IsStep(control)) && counts(button))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>What one walks with: a stick, the cross, or their keys.</summary>
        static bool IsStep(InputControl control) => control.parent is StickControl || control.parent is DpadControl
            || control is KeyControl { keyCode: Key.W or Key.A or Key.S or Key.D or Key.UpArrow or Key.DownArrow or Key.LeftArrow or Key.RightArrow };
    }
}
