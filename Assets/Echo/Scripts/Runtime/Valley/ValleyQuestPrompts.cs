using System.Collections.Generic;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Valley
{
    /// <summary>
    /// Editorial NPC quest prompts, crank-socket golden-violet beacon, and subtle world-space progress markers
    /// for Lost Valley's three homes (Mill / Ferris Wheel, Washing / Laundry Line, Market / Baker Oven).
    /// Respects both solo and 2-player co-op without ever blocking gameplay.
    /// </summary>
    public sealed class ValleyQuestPrompts : MonoBehaviour
    {
        const float MillPromptRadius = 15.5f;
        const float WashingPromptRadius = 16.5f;
        const float MarketPromptRadius = 15.0f;
        const float CelebrationDuration = 4.2f;

        static readonly Color BeaconGold = new Color(1f, 0.84f, 0.36f, 0.92f);
        static readonly Color BeaconViolet = new Color(0.76f, 0.48f, 1f, 0.88f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] ValleyMorning _morning;
        [SerializeField] MillHome _mill;
        [SerializeField] WashingHome _washing;
        [SerializeField] MarketHome _market;
        [SerializeField] Caption _caption;
        [SerializeField] Material _debrisMaterial;

        [Header("World-Space Target Spots")]
        [SerializeField] Vector3 _crankSocket;
        [SerializeField] Vector3 _poleSocket;
        [SerializeField] Vector3 _guestSpot;
        [SerializeField] Vector3 _bridgeMouth = new Vector3(0f, 12.1f, 45f);

        [Header("Optional Pre-Built Scene Beacons")]
        [SerializeField] Transform _crankRing;
        [SerializeField] Transform _crankBeam;
        [SerializeField] SmallLight _crankBeaconLight;

        Transform _poleRing;
        Transform _guestRing;
        Material _goldMat;
        Material _violetMat;

        readonly bool[] _homeDone = new bool[3];
        string _celebrationText = string.Empty;
        float _celebrationLeft;
        bool _allDoneCelebrated;

        public string ActivePrompt => _caption != null ? _caption.Shown : string.Empty;
        public Transform CrankBeacon => _crankRing;

        void Awake()
        {
            BuildBeacons();
        }

        void OnDestroy()
        {
            DestroySafe(_goldMat);
            DestroySafe(_violetMat);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            CheckHomeCompletions();
            AnimateBeacons();

            if (_celebrationLeft > 0f)
            {
                _celebrationLeft -= dt;
                SetCaption(_celebrationText);
                return;
            }

            SetCaption(ChoosePrompt());
        }

        void CheckHomeCompletions()
        {
            if (_morning == null)
            {
                return;
            }

            int restCount = _morning.Morning.AtRest;
            CheckHome(0, _mill != null && _mill.Crank != null && _mill.Crank.IsHome,
                _crankSocket, $"The mill's morning is finished! ({restCount}/3 homes at rest)");
            CheckHome(1, _washing != null && _washing.Stands,
                _poleSocket, $"The laundry line catches the wind again! ({restCount}/3 homes at rest)");
            CheckHome(2, _market != null && _market.Work != null && _market.Work.Done,
                _guestSpot, $"A warm loaf is shared at last! ({restCount}/3 homes at rest)");

            if (!_allDoneCelebrated && restCount >= 3)
            {
                _allDoneCelebrated = true;
                _celebrationText = "All 3 homes are at rest — cross the risen bridge north to the Ring Tower!";
                _celebrationLeft = CelebrationDuration + 1.2f;
            }
        }

        void CheckHome(int index, bool done, Vector3 spot, string message)
        {
            if (!done || _homeDone[index])
            {
                return;
            }

            _homeDone[index] = true;
            _celebrationText = message;
            _celebrationLeft = CelebrationDuration;
            Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, spot + Vector3.up * 0.9f, Vector3.up, BeaconGold, BeaconViolet, 24, 5.4f, 0.16f);
            }
        }

        string ChoosePrompt()
        {
            if (_joinManager == null || _joinManager.Players.Count == 0)
            {
                return string.Empty;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;

            // Active item-carry prompts take priority so the player always knows where to take it.
            if (_mill != null && _mill.Crank != null && !_mill.Crank.IsHome && _mill.Crank.Bearer != null)
            {
                return "Carry the crank up the ferris wheel to the glowing golden-violet socket!";
            }

            if (_washing != null && !_washing.Stands && _washing.Bearers > 0)
            {
                return "Bring the laundry pole to the stone socket beneath the sagging line!";
            }

            // Proximity prompts for each unfinished home.
            if (_mill != null && _mill.Crank != null && !_mill.Crank.IsHome)
            {
                if (AnyPlayerNear(players, _crankSocket, MillPromptRadius) || AnyPlayerNear(players, _mill.BrakePlace, MillPromptRadius))
                {
                    return _mill.BrakeIsOn
                        ? "The ferris wheel is slowed — ride a seat down to fetch the crank!"
                        : "\"My ferris wheel needs its crank...\" Hold the brake lever to slow the wheel.";
                }
            }

            if (_washing != null && !_washing.Stands)
            {
                if (AnyPlayerNear(players, _poleSocket, WashingPromptRadius))
                {
                    return "\"Help free my laundry line...\" Carry the fallen pole up from the east steps.";
                }
            }

            if (_market != null && _market.Work != null && !_market.Work.Done)
            {
                if (AnyPlayerNear(players, _guestSpot, MarketPromptRadius))
                {
                    int pct = Mathf.RoundToInt(_market.Work.Share * 100f);
                    return pct >= 5
                        ? $"Sharing the baker's loaf... {pct}% — hold still inside the echo!"
                        : "\"Share a warm loaf by the oven...\" Stand still inside the guest's echo.";
                }
            }

            if (_morning != null && _morning.Morning.AtRest >= 3 && AnyPlayerNear(players, _bridgeMouth, 11f))
            {
                return "The twelve bridge arches stand whole — cross north to the Ring Tower!";
            }

            return string.Empty;
        }

        static bool AnyPlayerNear(IReadOnlyList<PlayerController> players, Vector3 spot, float radius)
        {
            float sqr = radius * radius;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 off = player.transform.position - spot;
                if (Mathf.Abs(off.y) < 7.5f && (off.x * off.x + off.z * off.z) <= sqr)
                {
                    return true;
                }
            }

            return false;
        }

        void BuildBeacons()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (unlit != null)
            {
                _goldMat = new Material(unlit) { name = "ValleyBeaconGold", color = BeaconGold, hideFlags = HideFlags.DontSave };
                _violetMat = new Material(unlit) { name = "ValleyBeaconViolet", color = BeaconViolet, hideFlags = HideFlags.DontSave };
            }

            // Crank socket beacon: reuse scene-built marker if present so it is visible from frame 0 and in Editor previews.
            if (_crankRing == null)
            {
                _crankRing = CreateMarker("Crank Socket Ring", _crankSocket + Vector3.down * 0.85f, new Vector3(1.65f, 0.06f, 1.65f), _goldMat);
            }

            if (_crankBeam == null)
            {
                _crankBeam = CreateMarker("Crank Socket Pillar", _crankSocket + Vector3.up * 0.45f, new Vector3(0.28f, 1.85f, 0.28f), _violetMat);
            }

            if (_crankBeaconLight == null)
            {
                var lightObj = new GameObject("Crank Beacon Light");
                lightObj.transform.SetParent(transform, false);
                lightObj.transform.position = _crankSocket + Vector3.up * 0.35f;
                _crankBeaconLight = lightObj.AddComponent<SmallLight>();
                _crankBeaconLight.SetColor(new Color(2.4f, 1.75f, 0.95f));
            }

            // Washing pole socket marker & Market guest spot marker.
            _poleRing = CreateMarker("Pole Socket Ring", _poleSocket + Vector3.up * 0.14f, new Vector3(1.55f, 0.05f, 1.55f), _goldMat);
            _guestRing = CreateMarker("Guest Echo Ring", _guestSpot + Vector3.up * 0.08f, new Vector3(1.85f, 0.04f, 1.85f), _violetMat);
        }

        Transform CreateMarker(string label, Vector3 worldPos, Vector3 scale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name = label;
            obj.transform.SetParent(transform, false);
            obj.transform.position = worldPos;
            obj.transform.localScale = scale;
            Collider col = obj.GetComponent<Collider>();
            if (col != null)
            {
                DestroySafe(col);
            }

            Renderer r = obj.GetComponent<Renderer>();
            if (r != null)
            {
                if (mat != null)
                {
                    r.sharedMaterial = mat;
                }

                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            return obj.transform;
        }

        void AnimateBeacons()
        {
            float now = Time.time;

            // Crank socket beacon pulses gently, intensifies dramatically while carrying the crank, hides once placed.
            bool crankNeeded = _mill == null || _mill.Crank == null || !_mill.Crank.IsHome;
            bool carryingCrank = crankNeeded && _mill != null && _mill.Crank != null && _mill.Crank.Bearer != null;
            if (_crankRing != null)
            {
                _crankRing.gameObject.SetActive(crankNeeded);
                if (crankNeeded)
                {
                    float freq = carryingCrank ? 6.2f : 3.0f;
                    float amp = carryingCrank ? 0.24f : 0.12f;
                    float baseScale = carryingCrank ? 2.05f : 1.65f;
                    float s = baseScale * (1f + amp * Mathf.Sin(now * freq));
                    _crankRing.localScale = new Vector3(s, 0.06f, s);
                }
            }

            if (_crankBeam != null)
            {
                _crankBeam.gameObject.SetActive(crankNeeded);
                if (crankNeeded)
                {
                    float pulse = carryingCrank ? 1.35f + 0.35f * Mathf.Sin(now * 6.2f) : 0.75f + 0.2f * Mathf.Sin(now * 3.0f);
                    _crankBeam.localScale = new Vector3(0.24f * pulse, carryingCrank ? 2.4f : 1.55f, 0.24f * pulse);
                    _crankBeam.localRotation = Quaternion.Euler(0f, now * (carryingCrank ? 120f : 48f), 0f);
                }
            }

            if (_crankBeaconLight != null)
            {
                _crankBeaconLight.gameObject.SetActive(crankNeeded);
                if (crankNeeded)
                {
                    _crankBeaconLight.SetColor(carryingCrank
                        ? new Color(2.8f, 1.95f, 0.85f)
                        : new Color(2.0f, 1.35f, 1.85f));
                }
            }

            // Pole socket ring.
            bool poleNeeded = _washing == null || !_washing.Stands;
            if (_poleRing != null)
            {
                _poleRing.gameObject.SetActive(poleNeeded);
                if (poleNeeded)
                {
                    bool carrying = _washing != null && _washing.Bearers > 0;
                    float s = (carrying ? 1.9f : 1.45f) * (1f + 0.14f * Mathf.Sin(now * (carrying ? 5.5f : 2.6f)));
                    _poleRing.localScale = new Vector3(s, 0.05f, s);
                }
            }

            // Market guest ring pulses with progress share.
            bool marketNeeded = _market == null || _market.Work == null || !_market.Work.Done;
            if (_guestRing != null)
            {
                _guestRing.gameObject.SetActive(marketNeeded);
                if (marketNeeded)
                {
                    float share = _market != null && _market.Work != null ? _market.Work.Share : 0f;
                    float s = Mathf.Lerp(1.65f, 2.2f, share) * (1f + 0.1f * Mathf.Sin(now * (3f + share * 5f)));
                    _guestRing.localScale = new Vector3(s, 0.04f, s);
                }
            }
        }

        void SetCaption(string text)
        {
            if (_caption != null && _caption.Shown != text)
            {
                _caption.Show(text);
            }
        }

        static void DestroySafe(Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
    }
}
