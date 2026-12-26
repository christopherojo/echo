using System.Collections.Generic;
using Echo.Audio;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace Echo.Awakening
{
    /// <summary>
    /// The first moments of a journey: the waking garden lies in thick violet fog, the fog gathers into the players' figures, they
    /// get up from their knees and the fog draws back while they walk off (<see cref="WakingClock"/>). Any button ends it. Only
    /// when a journey begins: never after a death or a restart, nor when a journey that has got further goes on.
    /// </summary>
    public sealed class Waking : MonoBehaviour
    {
        static readonly int EchoFadeId = Shader.PropertyToID("_EchoFade");
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly Color Violet = new Color(0.62f, 0.44f, 1f);

        /// <summary>A slow frame while the scene comes up must not swallow what should be seen.</summary>
        const float LongestStep = 0.1f;

        /// <summary>How long the kneeling pose takes to give way once they are free (s).</summary>
        const float LetGo = 0.25f;

        static string _sceneBefore;
        static string _sceneNow;
        static bool _fromTitle;

        [SerializeField] AwakeningConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("On their knees over the sword (a loop), and up from there into their stance.")]
        [SerializeField] AnimationClip _kneel;
        [SerializeField] AnimationClip _rise;

        [Tooltip("Motes that fly in from all around a figure. Copied for every player.")]
        [SerializeField] ParticleSystem _motes;

        sealed class Sleeper
        {
            public PlayerController Player;
            public int Teleports;
            public Renderer[] Renderers = new Renderer[0];
            public bool Settled;
            public ParticleSystem Motes;
            public PlayableGraph Graph;
            public AnimationPlayableOutput Output;
            public AnimationMixerPlayable Mixer;
            public AnimationClipPlayable Rise;
        }

        readonly List<Sleeper> _sleepers = new List<Sleeper>();
        WakingClock _clock;
        MaterialPropertyBlock _block;
        CameraHaze _haze;
        Color _openFog;
        float _poseWeight = 1f;
        bool _rising;
        bool _justSkipped;
        bool _free;

        /// <summary>The journey has just begun: the last scene was the title screen, or the game was started in this one.</summary>
        public static bool Due => IsDue(_sceneBefore, _fromTitle, JourneyProgression.Current.Level, JourneyProgression.Current.Memory);

        /// <summary>A journey that has already grown is one that goes on, whatever scene it came from.</summary>
        public static bool IsDue(string sceneBefore, bool fromTitle, int level, int memory) => (sceneBefore == null || fromTitle) && level <= 1 && memory == 0;

        /// <summary>From the first fog until it is gone.</summary>
        public bool IsPlaying => _clock != null;

        /// <summary>The players are not on their feet yet.</summary>
        public bool Holding => _clock != null && _clock.Holding;

        /// <summary>1 while the camera should stand close to them, 0 where it belongs.</summary>
        public float Closeness => _clock != null ? Mathf.SmoothStep(0f, 1f, _clock.Fog) : 0f;

        /// <summary>How much of the figures is there, 0 to 1.</summary>
        public float Gathered => _clock != null ? _clock.Gathered : 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void WatchScenes()
        {
            _sceneBefore = _sceneNow = null;
            _fromTitle = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // The Editor calls the scene one pressed Play in neither single nor additive.
            if (mode == LoadSceneMode.Additive)
            {
                return;
            }

            _sceneBefore = _sceneNow;
            _sceneNow = scene.name;
            // On its way through the story's pages, not merely the scene after the title.
            _fromTitle = _sceneBefore == SceneNames.MainMenu && StageTravel.IsTravelling;
        }

        void Start()
        {
            // Whoever comes back to a checkpoint has been awake for long.
            if (Due && _clock == null && (_joinManager == null || _joinManager.CheckpointOrder < 0))
            {
                Begin();
            }
        }

        /// <summary>Lays the fog and puts everybody on their knees in it.</summary>
        public void Begin()
        {
            _block ??= new MaterialPropertyBlock();
            _clock = new WakingClock(_config.WakingGather, _config.WakingRise, _config.WakingClear, _config.WakingHurry);
            _poseWeight = 1f;
            _rising = _justSkipped = _free = false;
            Camera view = Camera.main;
            _haze = view != null ? view.GetComponent<CameraHaze>() : null;
            _openFog = RenderSettings.fogColor;
            SoundPlayer.PlayCue(lib => lib.WakingGather, volume: 0.8f, pitchJitter: 0f);
            TakeIn();
            Show();
        }

        /// <summary>They stand at once, and the fog hurries off.</summary>
        public void Skip()
        {
            if (_clock != null && _clock.Holding)
            {
                _clock.Skip();
                _justSkipped = true;
                Stand();
            }
        }

        void Update()
        {
            if (_clock == null)
            {
                return;
            }

            float deltaTime = Mathf.Min(Time.deltaTime, LongestStep);
            if (deltaTime <= 0f)
            {
                return;
            }

            if (_clock.Holding)
            {
                TakeIn();
                if (AnyoneInAHurry() || AnyoneMoved())
                {
                    Skip();
                }
            }

            _clock.Tick(deltaTime);
            if (_clock.StoodThisTick)
            {
                Stand();
            }

            if (_clock.Holding)
            {
                // Whoever brought them here lets go of their sticks in the meantime.
                foreach (Sleeper sleeper in _sleepers)
                {
                    if (sleeper.Player != null)
                    {
                        sleeper.Player.InputSource.Scripted = Vector2.zero;
                    }
                }
            }
            else
            {
                if (!_clock.StoodThisTick && !_justSkipped)
                {
                    LetThemGo();
                }

                _justSkipped = false;
                _poseWeight = Mathf.MoveTowards(_poseWeight, 0f, deltaTime / LetGo);
            }

            Pose();
            if (_clock.Over && _poseWeight <= 0f)
            {
                End();
            }
        }

        void LateUpdate()
        {
            if (_clock != null)
            {
                Show();
            }
        }

        void OnDisable()
        {
            if (_clock != null)
            {
                Skip();
                End();
            }
        }

        // ---- The players ------------------------------------------------------------------------------------------

        /// <summary>Everybody who is there and doesn't kneel yet.</summary>
        void TakeIn()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || _sleepers.Exists(sleeper => sleeper.Player == player))
                {
                    continue;
                }

                var made = new Sleeper
                {
                    Player = player,
                    Teleports = player.TeleportCount,
                };
                if (_motes != null)
                {
                    made.Motes = Instantiate(_motes, player.transform.position + Vector3.up, Quaternion.identity, transform);
                    made.Motes.gameObject.SetActive(true);
                    made.Motes.Play();
                }

                Kneel(made);
                player.InputSource.Scripted = Vector2.zero;
                _sleepers.Add(made);
            }
        }

        /// <summary>The two clips lie over whatever the player's own animator does, and go away again by their weight.</summary>
        void Kneel(Sleeper sleeper)
        {
            Animator animator = sleeper.Player.GetComponentInChildren<Animator>();
            if (animator == null || _kneel == null || _rise == null)
            {
                return;
            }

            sleeper.Graph = PlayableGraph.Create("Waking");
            sleeper.Graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            sleeper.Mixer = AnimationMixerPlayable.Create(sleeper.Graph, 2);
            AnimationClipPlayable kneel = AnimationClipPlayable.Create(sleeper.Graph, _kneel);
            sleeper.Rise = AnimationClipPlayable.Create(sleeper.Graph, _rise);
            sleeper.Rise.SetSpeed(0f);
            sleeper.Graph.Connect(kneel, 0, sleeper.Mixer, 0);
            sleeper.Graph.Connect(sleeper.Rise, 0, sleeper.Mixer, 1);
            sleeper.Mixer.SetInputWeight(0, 1f);
            sleeper.Mixer.SetInputWeight(1, 0f);
            sleeper.Output = AnimationPlayableOutput.Create(sleeper.Graph, "Waking", animator);
            sleeper.Output.SetSourcePlayable(sleeper.Mixer);
            sleeper.Output.SetWeight(1f);
            sleeper.Graph.Play();
        }

        void Pose()
        {
            bool getUp = _clock.Rising && !_rising;
            _rising |= getUp;
            foreach (Sleeper sleeper in _sleepers)
            {
                if (!sleeper.Graph.IsValid())
                {
                    continue;
                }

                if (sleeper.Player == null)
                {
                    sleeper.Graph.Destroy();
                    continue;
                }

                if (getUp)
                {
                    sleeper.Rise.SetTime(0d);
                    sleeper.Rise.SetSpeed(_rise.length / Mathf.Max(0.01f, _config.WakingRise));
                }

                // The loop breathes: a short blend, wherever in its breath it is.
                float up = _rising ? Mathf.Clamp01(_clock.Risen / 0.15f) : 0f;
                sleeper.Mixer.SetInputWeight(0, 1f - up);
                sleeper.Mixer.SetInputWeight(1, up);
                sleeper.Output.SetWeight(_poseWeight);
            }
        }

        bool AnyoneMoved()
        {
            foreach (Sleeper sleeper in _sleepers)
            {
                if (sleeper.Player != null && sleeper.Player.TeleportCount != sleeper.Teleports)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Any key or button of any device, pressed now. What was already held on the way in doesn't count.</summary>
        static bool AnyoneInAHurry()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Keyboard keyboard)
                {
                    if (keyboard.anyKey.wasPressedThisFrame)
                    {
                        return true;
                    }
                }
                else if (device is Gamepad || device is Mouse)
                {
                    foreach (InputControl control in device.allControls)
                    {
                        // Sticks have buttons for their directions; pushing one in good time is no wish to skip.
                        if (control is ButtonControl button && !(control.parent is StickControl) && button.wasPressedThisFrame)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        void Stand()
        {
            SoundPlayer.EndWaking();
            foreach (Sleeper sleeper in _sleepers)
            {
                if (sleeper.Motes != null)
                {
                    sleeper.Motes.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }

        /// <summary>A frame after they stand: the press that woke them must not swing the sword as well.</summary>
        void LetThemGo()
        {
            if (_free)
            {
                return;
            }

            _free = true;
            foreach (Sleeper sleeper in _sleepers)
            {
                if (sleeper.Player != null)
                {
                    sleeper.Player.InputSource.Scripted = null;
                }
            }
        }

        // ---- What one sees ----------------------------------------------------------------------------------------

        void Show()
        {
            if (_haze != null)
            {
                _haze.Storm = (0f, _config.WakingSight, _clock.Fog);
            }

            RenderSettings.fogColor = Color.Lerp(_openFog, _config.WakingFog, _clock.Fog);

            float there = _clock.Gathered;
            Color light = Violet;
            light.a = 0.85f * (1f - _clock.Risen);
            foreach (Sleeper sleeper in _sleepers)
            {
                Tint(sleeper, there, light);
                if (sleeper.Motes != null && there >= 1f && sleeper.Motes.isEmitting)
                {
                    sleeper.Motes.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }

        void Tint(Sleeper sleeper, float there, Color light)
        {
            if (sleeper.Settled || sleeper.Player == null)
            {
                return;
            }

            // Parts of them (the cloak) may come a frame later than they do.
            sleeper.Renderers = sleeper.Player.GetComponentsInChildren<Renderer>();
            // On their feet: from the next frame on a hit may flash as it likes.
            sleeper.Settled = !_clock.Holding;
            foreach (Renderer renderer in sleeper.Renderers)
            {
                renderer.forceRenderingOff = there <= 0.01f;
                renderer.GetPropertyBlock(_block);
                _block.SetFloat(EchoFadeId, there);
                _block.SetColor(FlashColorId, light);
                renderer.SetPropertyBlock(_block);
            }
        }

        void End()
        {
            LetThemGo();
            foreach (Sleeper sleeper in _sleepers)
            {
                foreach (Renderer renderer in sleeper.Renderers)
                {
                    if (renderer != null)
                    {
                        renderer.forceRenderingOff = false;
                    }
                }

                if (sleeper.Graph.IsValid())
                {
                    sleeper.Graph.Destroy();
                }

                if (sleeper.Motes != null)
                {
                    Destroy(sleeper.Motes.gameObject, 2f);
                }
            }

            _sleepers.Clear();
            if (_haze != null)
            {
                _haze.Storm = default;
            }

            RenderSettings.fogColor = _openFog;
            _clock = null;
        }
    }
}
