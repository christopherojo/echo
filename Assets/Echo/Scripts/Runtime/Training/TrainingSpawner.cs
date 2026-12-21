using System.Collections.Generic;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Menus;
using Echo.Session;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echo.Training
{
    /// <summary>
    /// Training-ground tool: pick an enemy on the panel, then left-click the ground to place it (as many as you like);
    /// right-click or pick it again to stop. Clear removes every placed enemy.
    /// This is a mouse-driven test tool, not gameplay, so it reads the mouse directly.
    /// </summary>
    public sealed class TrainingSpawner : MonoBehaviour
    {
        const float MaxPlaceSlope = 0.7f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Enemy _lungerPrefab;
        [SerializeField] Enemy _spitterPrefab;
        [SerializeField] Enemy _bossPrefab;

        [Tooltip("Shown where the enemy will be placed while placing.")]
        [SerializeField] Transform _placementMarker;

        [Tooltip("Its solo camera distance is tuned from the panel.")]
        [SerializeField] PartyConfig _party;

        [Tooltip("Its aim help is switched on and off from the panel.")]
        [SerializeField] EchoConfig _echo;

        readonly List<Enemy> _alive = new List<Enemy>();
        readonly Dictionary<TrainingEnemy, Button> _buttons = new Dictionary<TrainingEnemy, Button>();
        Text _hint;
        Text _count;
        Text _cameraDistance;
        Text _echoAim;

        /// <summary>The enemy being placed; null when not placing.</summary>
        public TrainingEnemy? Placing { get; private set; }

        public IReadOnlyList<Enemy> Alive => _alive;

        void Awake()
        {
            MenuUi.EnsureEventSystem();
            BuildPanel();
            SetPlacing(null);
        }

        void OnDestroy()
        {
            PointerGameplayBlock.Captured = false;
        }

        void Update()
        {
            _alive.RemoveAll(enemy => enemy == null || enemy.IsDead);
            _count.text = $"Enemies: {_alive.Count}";
            if (GamePause.IsPaused)
            {
                ShowMarker(false);
                return;
            }

            if (Placing == null)
            {
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                SetPlacing(null);
                return;
            }

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool onGround = TryGetGroundPoint(mouse.position.ReadValue(), out Vector3 point);
            ShowMarker(!overUi && onGround);
            if (!overUi && onGround)
            {
                _placementMarker.position = point + Vector3.up * 0.03f;
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    Spawn(Placing.Value, point);
                }
            }
        }

        /// <summary>Start placing <paramref name="kind"/>, or stop if it is already being placed.</summary>
        public void TogglePlacing(TrainingEnemy kind)
        {
            SetPlacing(Placing == kind ? (TrainingEnemy?)null : kind);
        }

        public void SetPlacing(TrainingEnemy? kind)
        {
            Placing = kind;
            PointerGameplayBlock.Captured = kind != null;
            ShowMarker(false);
            foreach (KeyValuePair<TrainingEnemy, Button> pair in _buttons)
            {
                ColorBlock colors = pair.Value.colors;
                colors.normalColor = pair.Key == kind ? MenuUi.SelectedColor : MenuUi.ItemColor;
                pair.Value.colors = colors;
            }

            if (_hint != null)
            {
                _hint.text = kind == null
                    ? "Pick an enemy, then click the ground to place it."
                    : $"Left-click the ground to place {Article(kind.Value)}.\nRight-click to stop.";
            }
        }

        public Enemy Spawn(TrainingEnemy kind, Vector3 position)
        {
            Enemy prefab = PrefabFor(kind);
            Vector3 toTarget = Vector3.ProjectOnPlane(FacingTarget(position) - position, Vector3.up);
            Quaternion rotation = Quaternion.LookRotation(toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : Vector3.back);
            Enemy enemy = Instantiate(prefab, position + Vector3.up * 0.05f, rotation);
            enemy.name = prefab.name;
            enemy.Initialize(_joinManager.Players, alert: true);
            if (kind == TrainingEnemy.Bulwark)
            {
                enemy.SummonRequested += OnSummon;
            }

            _alive.Add(enemy);
            return enemy;
        }

        public void ClearAll()
        {
            foreach (Enemy enemy in _alive)
            {
                if (enemy != null)
                {
                    Destroy(enemy.gameObject);
                }
            }

            _alive.Clear();
        }

        void OnSummon(Enemy boss, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 side = boss.transform.right * (i % 2 == 0 ? 3f : -3f);
                Spawn(TrainingEnemy.Lunger, boss.transform.position + side);
            }
        }

        Enemy PrefabFor(TrainingEnemy kind)
        {
            switch (kind)
            {
                case TrainingEnemy.Spitter:
                    return _spitterPrefab;
                case TrainingEnemy.Bulwark:
                    return _bossPrefab;
                default:
                    return _lungerPrefab;
            }
        }

        Vector3 FacingTarget(Vector3 from)
        {
            Vector3 best = from + Vector3.back;
            float bestDistance = float.MaxValue;
            foreach (Player.PlayerController player in _joinManager.Players)
            {
                float distance = (player.transform.position - from).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = player.transform.position;
                }
            }

            return best;
        }

        static bool TryGetGroundPoint(Vector2 screenPosition, out Vector3 point)
        {
            point = default;
            Camera camera = Camera.main;
            if (camera == null)
            {
                return false;
            }

            Ray ray = camera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            // Only flat ground: not walls, players, enemies or dummies.
            if (hit.normal.y < MaxPlaceSlope || hit.collider is CharacterController || hit.collider.GetComponentInParent<IHittable>() != null)
            {
                return false;
            }

            point = hit.point;
            return true;
        }

        void ShowMarker(bool visible)
        {
            if (_placementMarker != null && _placementMarker.gameObject.activeSelf != visible)
            {
                _placementMarker.gameObject.SetActive(visible);
            }
        }

        void BuildPanel()
        {
            Canvas canvas = MenuUi.CreateCanvas("Training Panel", 5);
            canvas.transform.SetParent(transform, false);

            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-24f, -24f);
            rect.sizeDelta = new Vector2(340f, 0f);
            panel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 12, 16);
            layout.spacing = 8f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            panel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            MenuUi.CreateText(panel.transform, "Title", "<b>Training ground</b>", 30, TextAnchor.MiddleLeft, 40f);
            foreach (TrainingEnemy kind in new[] { TrainingEnemy.Lunger, TrainingEnemy.Spitter, TrainingEnemy.Bulwark })
            {
                TrainingEnemy captured = kind;
                _buttons[kind] = PanelButton(panel.transform, $"Place {kind}", () => TogglePlacing(captured));
            }

            PanelButton(panel.transform, "Clear enemies", () =>
            {
                SetPlacing(null);
                ClearAll();
            });
            _count = MenuUi.CreateText(panel.transform, "Count", string.Empty, 24, TextAnchor.MiddleLeft, 32f);
            if (_party != null)
            {
                // Test tool: the shared camera reads the config every frame. Changes made in the Editor's Play mode
                // stay in Party.asset afterwards, so the distance you settle on is kept.
                _cameraDistance = MenuUi.CreateText(panel.transform, "Camera Distance", string.Empty, 24, TextAnchor.MiddleLeft, 32f);
                PanelButton(panel.transform, "Camera closer", () => NudgeCamera(-1f));
                PanelButton(panel.transform, "Camera farther", () => NudgeCamera(1f));
                NudgeCamera(0f);
            }

            if (_echo != null)
            {
                // Like the camera distance, a change made in the Editor's Play mode stays in the config asset.
                _echoAim = MenuUi.CreateText(panel.transform, "Echo Aim", string.Empty, 24, TextAnchor.MiddleLeft, 32f);
                PanelButton(panel.transform, "Fill echo charges", FillEchoCharges);
                PanelButton(panel.transform, "Switch echo aim help", () =>
                {
                    _echo.AimHelp = !_echo.AimHelp;
                    ShowEchoAim();
                });
                ShowEchoAim();
            }

            _hint = MenuUi.CreateText(panel.transform, "Hint", string.Empty, 20, TextAnchor.UpperLeft, 56f);
        }

        /// <summary>Every player gets all their echo charges, to practise without earning them.</summary>
        public void FillEchoCharges()
        {
            foreach (Player.PlayerController player in _joinManager.Players)
            {
                player.GetComponent<EchoCaster>().Charges.Fill();
            }
        }

        void ShowEchoAim()
        {
            _echoAim.text = $"Echo aim help: {(_echo.AimHelp ? "on" : "off")}";
        }

        void NudgeCamera(float metres)
        {
            _party.CameraClosestDistance = Mathf.Clamp(Mathf.Round(_party.CameraClosestDistance + metres), 6f, _party.CameraFarthestDistance);
            _cameraDistance.text = $"Solo camera: {_party.CameraClosestDistance:0} m";
        }

        static Button PanelButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            // Mouse only: never selected, so a controller's A (also Submit) or Jump can't press it.
            Button button = MenuUi.CreateButton(parent, label, () =>
            {
                onClick();
                EventSystem.current?.SetSelectedGameObject(null);
            }, selectOnHover: false);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.GetComponent<LayoutElement>().preferredHeight = 44f;
            button.GetComponentInChildren<Text>().fontSize = 24;
            return button;
        }

        static string Article(TrainingEnemy kind) => kind == TrainingEnemy.Bulwark ? "the Bulwark" : $"a {kind}";
    }
}
