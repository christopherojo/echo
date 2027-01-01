using System;
using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using Echo.Story;
using Echo.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Capital
{
    /// <summary>
    /// A few seconds in which the stage tells something: a camera of its own goes from picture to picture while everybody stands still. It is
    /// left early only when everybody holds their button, as on the story pages; somebody who still hammers away misses nothing.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public sealed class ToldScene : MonoBehaviour
    {
        /// <summary>One picture: from when on the camera goes there (s), where it stands, what it looks at, and how wide.</summary>
        [Serializable]
        public struct Shot
        {
            public float At;
            public Vector3 From;
            public Vector3 Aim;
            public float Wide;

            public Shot(float at, Vector3 from, Vector3 aim, float wide)
            {
                At = at;
                From = from;
                Aim = aim;
                Wide = wide;
            }
        }

        const int Above = 60, Below = -60, Order = 88;

        /// <summary>To the first picture, from one to the next, and back to the players (s).</summary>
        const float Goes = 1f, Turns = 1.1f, Home = 1f;

        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Everybody has to hold their button for so long to leave it (s).")]
        [SerializeField, Min(0.1f)] float _skipHold = 0.6f;

        readonly List<ConfirmButton> _buttons = new List<ConfirmButton>();
        readonly List<ReadyMark> _marks = new List<ReadyMark>();
        readonly List<PlayerController> _held = new List<PlayerController>();
        Shot[] _shots = Array.Empty<Shot>();
        SkipTogether _skip;
        CinemachineCamera _camera;
        CinemachineBrain _brain;
        CinemachineBlendDefinition _usual;
        GameObject _screen;
        float _length;
        float _back;
        bool _shortened;
        bool _waits;

        /// <summary>It is being told.</summary>
        public bool IsOn { get; private set; }

        /// <summary>The players stand still until the camera is with them again.</summary>
        public bool Holds => IsOn || _back > 0f;

        /// <summary>Everybody wanted to go on.</summary>
        public bool WasSkipped { get; private set; }

        /// <summary>Since it began (s).</summary>
        public float Now { get; private set; }

        /// <summary>One that is made while the game runs, for a stage that was built without it.</summary>
        public static ToldScene Create(string name, Transform parent, PlayerJoinManager party)
        {
            var eye = new GameObject(name);
            eye.transform.SetParent(parent, false);
            var camera = eye.AddComponent<CinemachineCamera>();
            LensSettings lens = camera.Lens;
            lens.FarClipPlane = 1500f; // as far as the game's own camera
            camera.Lens = lens;
            var scene = eye.AddComponent<ToldScene>();
            scene._joinManager = party;
            return scene;
        }

        void Awake()
        {
            _camera = GetComponent<CinemachineCamera>();
            _camera.Priority = Below;
        }

        void OnDisable()
        {
            IsOn = false;
            _back = 0f;
            Release();
            Lengthen();
            TakeMarks();
        }

        void OnDestroy()
        {
            foreach (ConfirmButton button in _buttons)
            {
                button.Dispose();
            }
        }

        /// <param name="length">With the way to the first picture, without the way back (s).</param>
        public void Begin(float length, params Shot[] shots)
        {
            _shots = shots;
            _length = length;
            _back = 0f;
            Now = 0f;
            IsOn = true;
            WasSkipped = _waits = false;
            Put(shots[0].From, Quaternion.LookRotation(shots[0].Aim - shots[0].From), shots[0].Wide);
            _camera.PreviousStateIsValid = false;
            Blend(Goes);
            _camera.Priority = Above;
            Seats();
            Hold();
        }

        /// <summary>The picture stays as it is while something else is told, until <see cref="GoOn"/>.</summary>
        public void Wait() => _waits = true;

        public void GoOn()
        {
            _waits = false;
            if (Holds)
            {
                // At once: whoever told it has let go of the players, and the press that ended it is no blow.
                Hold();
            }
        }

        /// <summary>That was it: back to the players.</summary>
        public void End()
        {
            if (!IsOn)
            {
                return;
            }

            IsOn = false;
            _back = Home;
            Blend(Home);
            _camera.Priority = Below;
            TakeMarks();
        }

        void Update()
        {
            if (GamePause.IsPaused || !Holds)
            {
                return;
            }

            float dt = Time.deltaTime;
            Hold();
            if (!IsOn)
            {
                // Free the frame after it is back, so that the press which ended it isn't a blow as well.
                _back -= dt;
                if (_back <= 0f)
                {
                    Lengthen();
                    Release();
                }

                return;
            }

            Now += _waits ? 0f : dt;
            Look();
            if (_waits)
            {
                return;
            }

            if (_skip.Seats != Mathf.Max(1, _joinManager.Players.Count))
            {
                Seats();
            }

            Listen(dt);
            if (Now >= _length || WasSkipped)
            {
                End();
            }
        }

        // ---- The camera -----------------------------------------------------------------------------------------------------

        void Look()
        {
            int i = 0;
            while (i + 1 < _shots.Length && Now >= _shots[i + 1].At)
            {
                i++;
            }

            Shot shot = _shots[i];
            Quaternion faces = Quaternion.LookRotation(shot.Aim - shot.From);
            if (i == 0)
            {
                Put(shot.From, faces, shot.Wide);
                return;
            }

            Shot before = _shots[i - 1];
            float t = Mathf.SmoothStep(0f, 1f, (Now - shot.At) / Turns);
            Put(Vector3.Lerp(before.From, shot.From, t), Quaternion.Slerp(Quaternion.LookRotation(before.Aim - before.From), faces, t), Mathf.Lerp(before.Wide, shot.Wide, t));
        }

        void Put(Vector3 at, Quaternion faces, float wide)
        {
            transform.SetPositionAndRotation(at, faces);
            LensSettings lens = _camera.Lens;
            lens.FieldOfView = wide;
            _camera.Lens = lens;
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

        void Lengthen()
        {
            if (_shortened && _brain != null)
            {
                _brain.DefaultBlend = _usual;
            }

            _shortened = false;
        }

        // ---- The players meanwhile ------------------------------------------------------------------------------------------

        void Seats()
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            _skip = new SkipTogether(Mathf.Max(1, players.Count), _skipHold);
            while (_buttons.Count < players.Count)
            {
                _buttons.Add(new ConfirmButton());
            }

            TakeMarks();
            _screen = new GameObject("Buttons");
            _screen.transform.SetParent(transform, false);
            InkUi.Screen(_screen, Order);
            RectTransform corner = InkUi.Place(InkUi.Child<RectTransform>("Corner", _screen.transform), 0f, 0f, 1920f, 1080f);
            for (int i = 0; i < players.Count; i++)
            {
                _marks.Add(ReadyMark.Create(corner, players[i].Color, 804f - (players.Count - 1 - i) * 90f, -485f, 70f));
            }
        }

        void TakeMarks()
        {
            _marks.Clear();
            if (_screen != null)
            {
                Destroy(_screen);
                _screen = null;
            }
        }

        void Listen(float dt)
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = 0; i < players.Count; i++)
            {
                ConfirmButton button = _buttons[i];
                button.Follow(players[i].InputSource != null ? players[i].InputSource.Devices : Array.Empty<InputDevice>());
                _skip.Tick(i, button.PressedThisFrame, button.Held, dt);
                _marks[i].Show(dt, InkUi.Part(Now, 0.6f, 0.5f) * (0.55f + 0.45f * _skip.Share(i)), false, button.HasDevice, button.OnPad, _skip.Share(i));
            }

            WasSkipped = _skip.Agreed(IsHere);
        }

        bool IsHere(int seat) => seat < _joinManager.Players.Count && _buttons[seat].HasDevice;

        void Hold()
        {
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
            foreach (PlayerController player in _held)
            {
                if (player != null && player.InputSource != null)
                {
                    player.InputSource.Scripted = null;
                }
            }

            _held.Clear();
        }
    }
}
