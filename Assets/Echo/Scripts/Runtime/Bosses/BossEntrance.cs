using System;
using Echo.CameraRig;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Echo.Bosses
{
    /// <summary>
    /// How a boss is met: sleek letterbox bars and a minimal bold boss name card (zero prose), once per boss, so retries after a wipe jump
    /// straight into combat. If its ground leaves the beginning of the fight to it, this is the short scene in which the boss notices the
    /// party (<see cref="BossNoticeScene"/>), left early by everybody holding their button. Otherwise the camera only leans toward the boss
    /// and back in 1.8 s while they fight already (skippable after 0.25 s with a blow).
    /// </summary>
    public sealed class BossEntrance : MonoBehaviour
    {
        const float MaxBarHeight = 88f;
        const float FocusWeightPeak = 1.45f;
        const float FocusRadius = 2.6f;

        /// <summary>So much more than anybody in the party, that where they stand makes no difference to the picture.</summary>
        const float GroundWeightPeak = 18f;

        readonly BossEntranceState _state = new BossEntranceState();

        PlayerJoinManager _joinManager;
        string _title = "";
        Transform _focus;
        CinemachineTargetGroup _targetGroup;
        Transform _focusAnchor;
        bool _memberAdded;
        Vector3? _ground;
        float _groundRadius;

        GameObject _overlayRoot;
        RectTransform _topBar;
        RectTransform _bottomBar;
        CanvasGroup _titleGroup;
        MillHare _millHare;
        BossNoticeScene _told;

        /// <summary>For tests that count from a fight's first moment: no boss takes its time to notice them.</summary>
        public static bool Brief { get; set; }

        public BossEntranceState State => _state;
        public bool IsPlaying => _state.IsActive || _told != null;

        /// <summary>
        /// This boss is met for the first time, and will notice the party in a scene of its own: whoever asks leaves the beginning of the
        /// fight to <see cref="Play"/>. Tests in which each blow comes singly count from the first moment too.
        /// </summary>
        public bool IsToldInFull => !_state.HasPlayed && !Brief && !BossChain.Singly && Time.timeScale > 0f && _joinManager != null && _focus != null
            && BossNoticeLink.Load().Of(_title) != null;

        public string Title => _title;

        /// <summary>Attaches or retrieves a <see cref="BossEntrance"/> on a boss arena host without needing a scene rebuild.</summary>
        public static BossEntrance Ensure(GameObject host, PlayerJoinManager joinManager, string title, Transform focus)
        {
            BossEntrance entrance = host.GetComponent<BossEntrance>();
            if (entrance == null)
            {
                entrance = host.AddComponent<BossEntrance>();
            }

            entrance.Configure(joinManager, title, focus);
            return entrance;
        }

        public void Configure(PlayerJoinManager joinManager, string title, Transform focus)
        {
            _joinManager = joinManager;
            if (!string.IsNullOrEmpty(title))
            {
                _title = title;
            }

            if (focus != null)
            {
                _focus = focus;
            }

            HookMillHareVictory();
        }

        void Start()
        {
            HookMillHareVictory();
        }

        /// <summary>The picture is of this much of the ground (m around a place), wherever the party comes from, instead of leaning towards the boss.</summary>
        public void Frame(Vector3 middle, float radius)
        {
            _ground = middle;
            _groundRadius = radius;
        }

        /// <summary>Plays the entrance reveal if this boss has not been introduced yet.</summary>
        /// <param name="begin">Begins the fight. With it the boss notices the party first (<see cref="IsToldInFull"/>), and it is called as the boss
        /// wakes; if there is no such scene, at once.</param>
        public bool Play(string title = null, Transform focus = null, Action begin = null)
        {
            if (!string.IsNullOrEmpty(title))
            {
                _title = title;
            }

            if (focus != null)
            {
                _focus = focus;
            }

            bool full = begin != null && IsToldInFull;
            if (!full)
            {
                begin?.Invoke();
            }

            if (string.IsNullOrEmpty(_title) || !(full ? _state.TryTell() : _state.TryBegin()))
            {
                return false;
            }

            BossBar bossBar = Object.FindAnyObjectByType<BossBar>(FindObjectsInactive.Include);
            if (bossBar != null)
            {
                bossBar.SetTitle(_title);
            }

            if (Time.timeScale <= 0f)
            {
                _state.Tick(_state.Duration);
                return false;
            }

            if (full)
            {
                _told = new BossNoticeScene(transform, _joinManager, _focus, BossNoticeLink.Load().Of(_title), begin);
            }

            SharedCameraRig rig = FindAnyObjectByType<SharedCameraRig>();
            if (rig != null)
            {
                OverlookMixer.For(rig).Hurry(full ? _told.State.Duration : _state.Duration);
            }

            AttachCameraFocus();
            BuildOverlay();
            ApplyVisuals();
            return true;
        }

        /// <summary>The fight is off before it began: a scene that still runs ends, and nothing begins any more.</summary>
        public void Stop()
        {
            if (_told != null)
            {
                _told.Stop();
                Cleanup();
            }
        }

        void Update()
        {
            if (!IsPlaying || GamePause.IsPaused)
            {
                return;
            }

            bool skip = AnyPlayerActionPressed();
            if (_told != null)
            {
                _told.Tick(Time.deltaTime, skip);
            }
            else
            {
                _state.Tick(Time.deltaTime, skip);
            }

            if (_told != null ? !_told.State.IsOver : _state.IsActive)
            {
                ApplyVisuals();
            }
            else
            {
                Cleanup();
            }
        }

        void OnDestroy()
        {
            if (_millHare != null)
            {
                _millHare.Defeated -= OnMillHareDefeated;
                _millHare = null;
            }

            Cleanup();
        }

        void HookMillHareVictory()
        {
            if (_millHare != null)
            {
                return;
            }

            // Mill Hare uses its own HUD RectTransform rather than BossBar, so listen directly to its defeat event.
            MillHareArena arena = GetComponent<MillHareArena>();
            if (arena != null && arena.Hare != null)
            {
                _millHare = arena.Hare;
                _millHare.Defeated += OnMillHareDefeated;
            }
        }

        void OnMillHareDefeated()
        {
            BossVictoryOverlay.Trigger(string.IsNullOrEmpty(_title) ? "MILL HARE" : _title, gameObject);
        }

        bool AnyPlayerActionPressed()
        {
            if (_joinManager == null || _joinManager.Players == null)
            {
                return false;
            }

            for (int i = 0; i < _joinManager.Players.Count; i++)
            {
                PlayerController player = _joinManager.Players[i];
                if (player == null || player.InputSource == null)
                {
                    continue;
                }

                // Not a jump or a dodge: a party that comes running in presses those anyway, and would never see the picture.
                PlayerInputSource input = player.InputSource;
                if (input.AttackPressedThisFrame || input.HeavyAttackPressedThisFrame || input.ParryPressedThisFrame || input.EchoPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        void AttachCameraFocus()
        {
            if (_focus == null && _ground == null)
            {
                return;
            }

            if (_targetGroup == null)
            {
                _targetGroup = FindAnyObjectByType<CinemachineTargetGroup>();
            }

            if (_targetGroup == null)
            {
                return;
            }

            if (_focusAnchor == null)
            {
                _focusAnchor = new GameObject("Boss Reveal Focus").transform;
                _focusAnchor.SetParent(transform, false);
            }

            _focusAnchor.position = _ground ?? _focus.position;
            _targetGroup.AddMember(_focusAnchor, 0f, _ground != null ? _groundRadius : FocusRadius);
            _memberAdded = true;
        }

        void BuildOverlay()
        {
            if (_overlayRoot != null)
            {
                Destroy(_overlayRoot);
            }

            _overlayRoot = new GameObject("Boss Entrance Overlay");
            var canvas = _overlayRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            var scaler = _overlayRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var group = _overlayRoot.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            _topBar = CreateBar("Top Letterbox", _overlayRoot.transform, top: true);
            _bottomBar = CreateBar("Bottom Letterbox", _overlayRoot.transform, top: false);

            // Minimal bold boss title ONLY — zero prose explanation.
            var titleObj = new GameObject("Boss Title Card", typeof(RectTransform));
            titleObj.transform.SetParent(_overlayRoot.transform, false);
            var titleRect = (RectTransform)titleObj.transform;
            titleRect.anchorMin = titleRect.anchorMax = titleRect.pivot = new Vector2(0.5f, 0.14f);
            titleRect.anchoredPosition = Vector2.zero;
            titleRect.sizeDelta = new Vector2(1200f, 110f);
            _titleGroup = titleObj.AddComponent<CanvasGroup>();
            _titleGroup.blocksRaycasts = false;

            Text label = PenText.Create("Boss Name", titleObj.transform, _title, 76, TextAnchor.MiddleCenter, new Color(0.99f, 0.96f, 0.89f, 1f));
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;

            Outline outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.06f, 0.04f, 0.09f, 0.92f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);

            // Thin warm-gold hairline rule beneath the boss name (no chunky background box).
            var ruleObj = new GameObject("Title Rule", typeof(RectTransform));
            ruleObj.transform.SetParent(titleObj.transform, false);
            Image rule = ruleObj.AddComponent<Image>();
            rule.color = new Color(0.95f, 0.78f, 0.38f, 0.92f);
            rule.raycastTarget = false;
            RectTransform ruleRect = rule.rectTransform;
            ruleRect.anchorMin = ruleRect.anchorMax = ruleRect.pivot = new Vector2(0.5f, 0f);
            ruleRect.anchoredPosition = new Vector2(0f, 10f);
            ruleRect.sizeDelta = new Vector2(420f, 2.5f);

            // Subtle gold diamond crest centered on the hairline.
            var crestObj = new GameObject("Title Crest", typeof(RectTransform));
            crestObj.transform.SetParent(ruleObj.transform, false);
            Image crest = crestObj.AddComponent<Image>();
            crest.color = new Color(1f, 0.9f, 0.58f, 0.96f);
            crest.raycastTarget = false;
            RectTransform crestRect = crest.rectTransform;
            crestRect.anchorMin = crestRect.anchorMax = crestRect.pivot = new Vector2(0.5f, 0.5f);
            crestRect.anchoredPosition = Vector2.zero;
            crestRect.sizeDelta = new Vector2(10f, 10f);
            crestRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        static RectTransform CreateBar(string barName, Transform parent, bool top)
        {
            var barObj = new GameObject(barName, typeof(RectTransform));
            barObj.transform.SetParent(parent, false);
            Image img = barObj.AddComponent<Image>();
            img.color = new Color(0.04f, 0.03f, 0.06f, 0.92f);
            img.raycastTarget = false;
            RectTransform rect = img.rectTransform;
            rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 0f);
            return rect;
        }

        void ApplyVisuals()
        {
            float barHeight = MaxBarHeight * (_told != null ? _told.State.Bars : _state.LetterboxAlpha);
            if (_topBar != null)
            {
                _topBar.sizeDelta = new Vector2(0f, barHeight);
            }

            if (_bottomBar != null)
            {
                _bottomBar.sizeDelta = new Vector2(0f, barHeight);
            }

            if (_titleGroup != null)
            {
                _titleGroup.alpha = _told != null ? _told.State.Name : _state.TitleAlpha;
            }

            if (_memberAdded && _targetGroup != null && _focusAnchor != null)
            {
                if (_focus != null && _ground == null)
                {
                    _focusAnchor.position = _focus.position;
                }

                int index = _targetGroup.FindMember(_focusAnchor);
                if (index >= 0 && index < _targetGroup.Targets.Count)
                {
                    CinemachineTargetGroup.Target target = _targetGroup.Targets[index];
                    float focus = _told != null ? _told.State.Lean : _state.CameraFocusWeight;
                    target.Weight = _ground != null ? focus * focus * GroundWeightPeak : focus * FocusWeightPeak;
                    _targetGroup.Targets[index] = target;
                }
            }
        }

        void Cleanup()
        {
            if (_told != null)
            {
                _told.Leave();
                _told = null;
            }

            if (_memberAdded && _targetGroup != null && _focusAnchor != null)
            {
                _targetGroup.RemoveMember(_focusAnchor);
            }

            _memberAdded = false;

            if (_focusAnchor != null)
            {
                Destroy(_focusAnchor.gameObject);
                _focusAnchor = null;
            }

            if (_overlayRoot != null)
            {
                Destroy(_overlayRoot);
                _overlayRoot = null;
            }
        }
    }
}
