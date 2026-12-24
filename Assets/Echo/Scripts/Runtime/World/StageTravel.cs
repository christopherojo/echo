using System;
using System.Collections;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.World
{
    /// <summary>
    /// Takes the party from one stage to the next: fades out, records the party (<see cref="PartyHandoff"/>), shows the road
    /// with the party running along it while the next scene loads, then lets them run in and hands control back. A fresh
    /// press skips the picture; the result is the same. If the scene can't be loaded, the old stage simply comes back.
    /// Lives outside both scenes and removes itself when it is done.
    /// </summary>
    public sealed class StageTravel : MonoBehaviour
    {
        static StageTravel _current;

        StageTravelConfig _config;
        string _scene;
        Action _failed;
        CanvasGroup _group;
        CanvasGroup _picture;
        readonly List<RawImage> _runners = new List<RawImage>();
        bool _skip;

        /// <summary>From leaving one stage until control returns in the next: no pausing, joining or hazards.</summary>
        public static bool IsTravelling => _current != null;

        /// <summary>True while the picture is up.</summary>
        public static bool ShowingCard => _current != null && _current._picture.alpha > 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            _current = null;
        }

        public static bool Begin(StageTravelConfig config, PlayerJoinManager joinManager, string scene, int shards, Action failed = null)
        {
            if (IsTravelling)
            {
                return false;
            }

            var root = new GameObject("Stage Travel");
            DontDestroyOnLoad(root);
            _current = root.AddComponent<StageTravel>();
            _current._config = config;
            _current._scene = scene;
            _current._failed = failed;
            StageStatsSnapshot summary = joinManager != null && joinManager.Stats != null
                ? joinManager.Stats.Snapshot(joinManager.PartyConfig)
                : null;
            _current.BuildCard(joinManager.Players, summary);
            SoundPlayer.PlayCue(lib => lib.Travel, volume: 0.85f, pitchJitter: 0f, cooldown: 0.1f);
            _current.StartCoroutine(_current.Travel(joinManager, shards));
            return true;
        }

        void OnDestroy()
        {
            if (_current == this)
            {
                _current = null;
            }
        }

        IEnumerator Travel(PlayerJoinManager joinManager, int shards)
        {
            Script(joinManager, Vector2.zero);
            yield return Fade(_group, 0f, 1f, _config.FadeTime);

            // Recorded once the screen is dark, so nothing seen is lost.
            PartyState before = PartyHandoff.Current;
            PartyHandoff.Set(PartyHandoff.Capture(_scene, joinManager.Players, shards));
            AsyncOperation load = Application.CanStreamedLevelBeLoaded(_scene) ? SceneManager.LoadSceneAsync(_scene, LoadSceneMode.Single) : null;
            if (load == null)
            {
                PartyHandoff.Set(before);
                yield return Fade(_group, 1f, 0f, _config.FadeTime);
                Script(joinManager, null);
                _failed?.Invoke();
                Destroy(gameObject);
                yield break;
            }

            load.allowSceneActivation = false;
            float shown = 0f;
            while (load.progress < 0.9f || (shown < _config.CardTime && !_skip))
            {
                shown += Time.unscaledDeltaTime;
                _picture.alpha = Mathf.Clamp01(shown / 0.25f);
                Run(shown);
                _skip |= FreshPress();
                yield return null;
            }

            load.allowSceneActivation = true;
            while (!load.isDone)
            {
                yield return null;
            }

            // One frame for the new stage to wake up behind the picture; then in they come.
            yield return null;
            joinManager = FindAnyObjectByType<PlayerJoinManager>();
            float reveal = 0f;
            while (reveal < Mathf.Max(_config.RevealTime, _config.RunInTime))
            {
                Script(joinManager, reveal < _config.RunInTime ? Vector2.up : (Vector2?)null);
                _group.alpha = 1f - Mathf.Clamp01(reveal / Mathf.Max(0.01f, _config.RevealTime));
                // The clock that moves the players, from the next frame on: a slow first frame must not use up the run in.
                yield return null;
                reveal += Time.deltaTime;
            }

            Script(joinManager, null);
            Destroy(gameObject);
        }

        /// <summary>Holds every player's stick here and drops their presses; null gives control back.</summary>
        static void Script(PlayerJoinManager joinManager, Vector2? stick)
        {
            if (joinManager == null)
            {
                return;
            }

            foreach (PlayerController player in joinManager.Players)
            {
                if (player != null && player.InputSource != null)
                {
                    player.InputSource.Scripted = stick;
                }
            }
        }

        static IEnumerator Fade(CanvasGroup group, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }

            group.alpha = to;
        }

        /// <summary>A button going down this frame on any pad, keyboard or mouse. One held since before doesn't count.</summary>
        static bool FreshPress()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Keyboard keyboard && keyboard.anyKey.wasPressedThisFrame || device is Mouse mouse && mouse.leftButton.wasPressedThisFrame)
                {
                    return true;
                }

                if (device is Gamepad pad)
                {
                    foreach (ButtonControl button in new[] { pad.buttonSouth, pad.buttonEast, pad.buttonWest, pad.buttonNorth, pad.startButton })
                    {
                        if (button.wasPressedThisFrame)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        void BuildCard(IReadOnlyList<PlayerController> players, StageStatsSnapshot summary)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            Stretch(Child<Image>("Dark", transform)).GetComponent<Image>().color = new Color(0.07f, 0.05f, 0.09f);

            RectTransform card = Stretch(Child<CanvasGroup>("Picture", transform));
            _picture = card.GetComponent<CanvasGroup>();
            _picture.alpha = 0f;
            if (_config.Picture != null)
            {
                RawImage road = Child<RawImage>("Road", card);
                road.texture = _config.Picture;
                road.raycastTarget = false;
                var fit = road.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = (float)_config.Picture.width / _config.Picture.height;
                if (_config.Runner.Length > 0 && _config.Path.Length > 1)
                {
                    foreach (PlayerController player in players)
                    {
                        RawImage runner = Child<RawImage>("Runner", road.transform);
                        runner.texture = _config.Runner[0];
                        runner.raycastTarget = false;
                        runner.color = Color.Lerp(new Color(0.12f, 0.08f, 0.14f), player.Color, 0.3f);
                        _runners.Add(runner);
                    }
                }
            }

            if (summary != null)
            {
                StageSummaryPanel.Build(card, summary);
            }

            Text title = Label("Title", card, _config.Title, 54, new Vector2(0f, 0f), new Vector2(90f, 74f), TextAnchor.LowerLeft);
            title.fontStyle = FontStyle.Bold;
            Label("Skip", card, "Any button: go on", 26, new Vector2(1f, 0f), new Vector2(-90f, 80f), TextAnchor.LowerRight);
        }

        /// <summary>Moves the silhouettes along the road, one a step behind the other, easing to a stop at the end.</summary>
        void Run(float shown)
        {
            float t = Mathf.Clamp01(shown / Mathf.Max(0.01f, _config.CardTime));
            for (int i = 0; i < _runners.Count; i++)
            {
                Vector3 at = _config.At(Mathf.Sin(t * Mathf.PI * 0.5f) - i * 0.1f);
                var rect = (RectTransform)_runners[i].transform;
                Texture2D frame = _config.Runner[(int)(shown * _config.RunnerFrameRate + i * 3) % _config.Runner.Length];
                _runners[i].texture = frame;
                float height = ((RectTransform)rect.parent).rect.height * at.z;
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchorMin = rect.anchorMax = new Vector2(at.x, at.y);
                rect.sizeDelta = new Vector2(height * frame.width / frame.height, height);
            }
        }

        static T Child<T>(string name, Transform parent) where T : Component
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child.AddComponent<T>();
        }

        static RectTransform Stretch(Component part)
        {
            var rect = (RectTransform)part.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static Text Label(string name, Transform parent, string text, int size, Vector2 corner, Vector2 offset, TextAnchor anchor)
        {
            Text label = Child<Text>(name, parent);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = text;
            label.fontSize = size;
            label.alignment = anchor;
            label.color = new Color(1f, 0.96f, 0.88f);
            label.raycastTarget = false;
            Outline edge = label.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.1f, 0.06f, 0.12f, 0.75f);
            edge.effectDistance = new Vector2(2f, -2f);
            RectTransform rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(1000f, 90f);
            return label;
        }
    }
}
