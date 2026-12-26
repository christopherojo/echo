using System;
using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Player;
using Echo.Session;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.World
{
    /// <summary>
    /// Brief non-blocking camera pan/focus cutscene over a mechanism (Highmarch gate opening, Ashforge valve turning)
    /// using CinemachineTargetGroup framing so solo and 2P co-op cameras pan smoothly to show what changed and return
    /// cleanly to the players: early, once one of them moves or strikes (<see cref="CameraLook"/>).
    /// </summary>
    public sealed class MechanismCameraFocus : MonoBehaviour
    {
        /// <summary>How far a stick has to be pushed to mean it.</summary>
        const float Pushed = 0.6f;

        // What has been looked at since the game was started: the same place, from the same place, as long.
        static readonly HashSet<string> Seen = new HashSet<string>();

        PlayerJoinManager _joinManager;
        CameraLook _look;
        CinemachineTargetGroup _group;
        Transform _anchor;
        RectTransform _topBar;
        RectTransform _bottomBar;
        GameObject _barsRoot;
        Action _onComplete;
        float _peakWeight;
        float _continuousShake;
        bool _useLetterbox;
        bool _added;

        public static MechanismCameraFocus Play(
            MonoBehaviour host,
            Vector3 targetWorldPos,
            float duration = 1.3f,
            float focusWeight = 9f,
            float initialShake = 0f,
            float continuousShake = 0f,
            bool letterbox = false,
            Action onComplete = null)
        {
            if (initialShake > 0f)
            {
                CameraShake.Add(initialShake);
            }

            CinemachineTargetGroup group = FindAnyObjectByType<CinemachineTargetGroup>();
            if (host == null || group == null || duration <= 0f)
            {
                onComplete?.Invoke();
                return null;
            }

            var focus = new GameObject("Mechanism Camera Focus").AddComponent<MechanismCameraFocus>();
            focus.transform.position = targetWorldPos;
            focus._group = group;
            focus._anchor = focus.transform;
            focus._joinManager = FindAnyObjectByType<PlayerJoinManager>();
            focus._look = new CameraLook(duration, seen: !Seen.Add($"{SceneManager.GetActiveScene().name} {host.name} {Vector3Int.RoundToInt(targetWorldPos)} {duration:0.0}"));
            focus._peakWeight = Mathf.Max(1f, focusWeight);
            focus._continuousShake = continuousShake;
            focus._useLetterbox = letterbox;
            focus._onComplete = onComplete;
            focus._group.AddMember(focus._anchor, 0f, 3.5f);
            focus._added = true;

            if (letterbox)
            {
                focus.BuildBars();
            }

            return focus;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => Seen.Clear();

        void BuildBars()
        {
            _barsRoot = new GameObject("Focus Letterbox");
            var canvas = _barsRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 75;
            var scaler = _barsRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            var cg = _barsRoot.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            _topBar = CreateBar("Top Bar", _barsRoot.transform, top: true);
            _bottomBar = CreateBar("Bottom Bar", _barsRoot.transform, top: false);
        }

        static RectTransform CreateBar(string name, Transform parent, bool top)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.03f, 0.02f, 0.06f, 0.86f);
            img.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            bool moves = false, acts = false;
            if (_joinManager != null)
            {
                foreach (PlayerController player in _joinManager.Players)
                {
                    if (player != null && !player.IsDead)
                    {
                        moves |= player.InputSource != null && player.InputSource.Move.sqrMagnitude > Pushed * Pushed;
                        acts |= player.IsAttacking || player.IsRolling;
                    }
                }
            }

            _look.Tick(Time.deltaTime, moves, acts);
            float blend = _look.Share;

            if (_continuousShake > 0f && blend > 0f)
            {
                CameraShake.Add(_continuousShake * Time.deltaTime);
            }

            if (_added && _group != null && _anchor != null)
            {
                int idx = _group.FindMember(_anchor);
                if (idx >= 0 && idx < _group.Targets.Count)
                {
                    CinemachineTargetGroup.Target target = _group.Targets[idx];
                    target.Weight = _peakWeight * blend;
                    _group.Targets[idx] = target;
                }
            }

            if (_useLetterbox && _topBar != null && _bottomBar != null)
            {
                float h = 64f * blend;
                _topBar.sizeDelta = new Vector2(0f, h);
                _bottomBar.sizeDelta = new Vector2(0f, h);
            }

            if (_look.IsOver)
            {
                Finish();
            }
        }

        void Finish()
        {
            Action callback = _onComplete;
            _onComplete = null;
            Cleanup();
            callback?.Invoke();
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            Cleanup();
        }

        void Cleanup()
        {
            if (_added && _group != null && _anchor != null)
            {
                _group.RemoveMember(_anchor);
            }

            _added = false;
            if (_barsRoot != null)
            {
                Destroy(_barsRoot);
                _barsRoot = null;
            }
        }
    }
}
