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
    /// Editorial NPC quest prompts, painterly translucent <c>Echo/Memory</c> golden-amber crank-socket rune halo +
    /// rising light motes, and subtle translucent progress halos for Lost Valley's three homes (Mill / Ferris Wheel,
    /// Washing / Laundry Line, Market / Baker Oven). Zero opaque unlit primitives; respects 1P &amp; 2P co-op.
    /// </summary>
    public sealed class ValleyQuestPrompts : MonoBehaviour
    {
        const float MillPromptRadius = 15.5f;
        const float WashingPromptRadius = 16.5f;
        const float MarketPromptRadius = 15.0f;
        const float CelebrationDuration = 4.2f;

        static readonly Color WarmGold = new Color(1f, 0.84f, 0.42f, 1f);
        static readonly Color WarmAmber = new Color(0.95f, 0.68f, 0.24f, 1f);
        static readonly Color SoftViolet = new Color(0.74f, 0.56f, 0.98f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] ValleyMorning _morning;
        [SerializeField] MillHome _mill;
        [SerializeField] WashingHome _washing;
        [SerializeField] MarketHome _market;
        [SerializeField] Caption _caption;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _moteMaterial;

        [Header("World-Space Target Spots")]
        [SerializeField] Vector3 _crankSocket;
        [SerializeField] Vector3 _poleSocket;
        [SerializeField] Vector3 _guestSpot;
        [SerializeField] Vector3 _bridgeMouth = new Vector3(0f, 12.1f, 45f);

        [Header("Pre-Built Translucent Scene Halo")]
        [SerializeField] Transform _crankRing;
        [SerializeField] Transform _crankInnerRing;
        [SerializeField] SmallLight _crankBeaconLight;

        Transform _poleRing;
        Transform _guestRing;
        Mesh _haloMesh;
        Material _goldHaloMat;
        Material _violetHaloMat;
        LightStream _motes;
        float _moteTimer;

        readonly bool[] _homeDone = new bool[3];
        string _celebrationText = string.Empty;
        float _celebrationLeft;
        bool _allDoneCelebrated;

        public string ActivePrompt => _caption != null ? _caption.Shown : string.Empty;
        public Transform CrankBeacon => _crankRing;

        void Awake()
        {
            BuildBeacons();
            if (_moteMaterial != null)
            {
                _motes = new LightStream(transform, _moteMaterial, 48);
            }
        }

        void OnDestroy()
        {
            DestroySafe(_haloMesh);
            DestroySafe(_goldHaloMat);
            DestroySafe(_violetHaloMat);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            CheckHomeCompletions();
            AnimateBeacons(dt);
            _motes?.Tick(dt);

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
                ShardBurst.Spawn(debris, spot + Vector3.up * 0.9f, Vector3.up, WarmGold, SoftViolet, 24, 5.4f, 0.16f);
            }
        }

        string ChoosePrompt()
        {
            if (_joinManager == null || _joinManager.Players.Count == 0)
            {
                return string.Empty;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;

            if (_mill != null && _mill.Crank != null && !_mill.Crank.IsHome && _mill.Crank.Bearer != null)
            {
                return "Carry the crank up the ferris wheel to the glowing golden rune socket!";
            }

            if (_washing != null && !_washing.Stands && _washing.Bearers > 0)
            {
                return "Bring the laundry pole to the stone socket beneath the sagging line!";
            }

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
            _haloMesh = CreateHaloRingMesh(innerRadius: 0.72f, outerRadius: 1.0f, segments: 32);
            _goldHaloMat = CreateMemoryHaloMaterial("ValleyHaloGold", WarmAmber, WarmGold, new Color(1f, 0.96f, 0.78f), alpha: 0.28f);
            _violetHaloMat = CreateMemoryHaloMaterial("ValleyHaloViolet", new Color(0.56f, 0.36f, 0.88f), SoftViolet, new Color(0.95f, 0.88f, 1f), alpha: 0.24f);

            if (_crankRing == null)
            {
                _crankRing = CreateHaloMarker("Crank Socket Halo", _crankSocket + Vector3.down * 0.92f, 1.18f, _goldHaloMat);
            }

            if (_crankInnerRing == null)
            {
                _crankInnerRing = CreateHaloMarker("Crank Socket Inner Halo", _crankSocket + Vector3.up * 0.05f, 0.62f, _violetHaloMat);
                _crankInnerRing.rotation = Quaternion.Euler(0f, 0f, 90f);
            }

            if (_crankBeaconLight == null)
            {
                var lightObj = new GameObject("Crank Beacon Light");
                lightObj.transform.SetParent(transform, false);
                lightObj.transform.position = _crankSocket + Vector3.up * 0.35f;
                _crankBeaconLight = lightObj.AddComponent<SmallLight>();
                _crankBeaconLight.SetColor(new Color(2.35f, 1.78f, 0.72f));
            }

            _poleRing = CreateHaloMarker("Pole Socket Halo", _poleSocket + Vector3.up * 0.12f, 1.05f, _goldHaloMat);
            _guestRing = CreateHaloMarker("Guest Echo Halo", _guestSpot + Vector3.up * 0.08f, 1.25f, _violetHaloMat);
        }

        Transform CreateHaloMarker(string label, Vector3 worldPos, float radius, Material mat)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(transform, false);
            obj.transform.position = worldPos;
            obj.transform.localScale = Vector3.one * radius;
            var mf = obj.AddComponent<MeshFilter>();
            mf.sharedMesh = _haloMesh;
            var mr = obj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return obj.transform;
        }

        void AnimateBeacons(float dt)
        {
            float now = Time.time;

            bool crankNeeded = _mill == null || _mill.Crank == null || !_mill.Crank.IsHome;
            bool carryingCrank = crankNeeded && _mill != null && _mill.Crank != null && _mill.Crank.Bearer != null;

            if (_crankRing != null)
            {
                _crankRing.gameObject.SetActive(crankNeeded);
                if (crankNeeded)
                {
                    float freq = carryingCrank ? 5.2f : 2.4f;
                    float amp = carryingCrank ? 0.16f : 0.08f;
                    float baseScale = carryingCrank ? 1.38f : 1.15f;
                    float s = baseScale * (1f + amp * Mathf.Sin(now * freq));
                    _crankRing.localScale = Vector3.one * s;
                    _crankRing.localRotation = Quaternion.Euler(0f, now * (carryingCrank ? 45f : 18f), 0f);
                }
            }

            if (_crankInnerRing != null)
            {
                _crankInnerRing.gameObject.SetActive(crankNeeded);
                if (crankNeeded)
                {
                    float s = (carryingCrank ? 0.76f : 0.58f) * (1f + 0.12f * Mathf.Sin(now * 3.8f + 0.8f));
                    _crankInnerRing.localScale = Vector3.one * s;
                    _crankInnerRing.localRotation = Quaternion.Euler(now * 24f, now * 38f, 90f);
                }
            }

            if (_crankBeaconLight != null)
            {
                _crankBeaconLight.gameObject.SetActive(crankNeeded);
                if (crankNeeded)
                {
                    _crankBeaconLight.SetColor(carryingCrank
                        ? new Color(2.75f, 2.05f, 0.85f)
                        : new Color(2.2f, 1.68f, 0.75f));
                }
            }

            if (crankNeeded && _motes != null)
            {
                _moteTimer += dt;
                float interval = carryingCrank ? 0.18f : 0.42f;
                if (_moteTimer >= interval)
                {
                    _moteTimer = 0f;
                    _motes.Flow(_crankSocket + Vector3.down * 0.4f, 0.35f, _crankSocket + Vector3.up * 2.1f, 0.5f, 1.35f,
                        carryingCrank ? 2 : 1, WarmGold, SoftViolet);
                }
            }

            bool poleNeeded = _washing == null || !_washing.Stands;
            if (_poleRing != null)
            {
                _poleRing.gameObject.SetActive(poleNeeded);
                if (poleNeeded)
                {
                    bool carrying = _washing != null && _washing.Bearers > 0;
                    float s = (carrying ? 1.25f : 1.02f) * (1f + 0.1f * Mathf.Sin(now * (carrying ? 4.8f : 2.2f)));
                    _poleRing.localScale = Vector3.one * s;
                    _poleRing.localRotation = Quaternion.Euler(0f, -now * 20f, 0f);
                }
            }

            bool marketNeeded = _market == null || _market.Work == null || !_market.Work.Done;
            if (_guestRing != null)
            {
                _guestRing.gameObject.SetActive(marketNeeded);
                if (marketNeeded)
                {
                    float share = _market != null && _market.Work != null ? _market.Work.Share : 0f;
                    float s = Mathf.Lerp(1.15f, 1.48f, share) * (1f + 0.08f * Mathf.Sin(now * (2.6f + share * 4f)));
                    _guestRing.localScale = Vector3.one * s;
                    _guestRing.localRotation = Quaternion.Euler(0f, now * 16f, 0f);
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

        /// <summary>Creates a soft translucent <c>Echo/Memory</c> halo material matching Echo's painterly glow language.</summary>
        public static Material CreateMemoryHaloMaterial(string matName, Color deep, Color bright, Color rim, float alpha)
        {
            Shader shader = Shader.Find("Echo/Memory") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(shader) { name = matName, hideFlags = HideFlags.DontSave };
            if (mat.HasProperty("_Deep"))
            {
                mat.SetColor("_Deep", deep);
                mat.SetColor("_Bright", bright);
                mat.SetColor("_Rim", rim);
                mat.SetFloat("_RimStrength", 1.75f);
                mat.SetFloat("_Alpha", alpha);
                mat.SetFloat("_Fade", 1f);
            }
            else
            {
                mat.color = new Color(bright.r, bright.g, bright.b, alpha);
            }

            return mat;
        }

        /// <summary>Builds a thin hollow ring (annulus) mesh in the XZ plane with upward normals and bright vertex shade.</summary>
        public static Mesh CreateHaloRingMesh(float innerRadius, float outerRadius, int segments)
        {
            int count = Mathf.Max(12, segments);
            var verts = new Vector3[count * 2];
            var normals = new Vector3[count * 2];
            var colors = new Color[count * 2];
            var tris = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.PI * 2f * i / count;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * innerRadius, 0f, s * innerRadius);
                verts[i * 2 + 1] = new Vector3(c * outerRadius, 0f, s * outerRadius);
                normals[i * 2] = Vector3.up;
                normals[i * 2 + 1] = Vector3.up;
                colors[i * 2] = new Color(0.5f, 0.95f, 0.5f, 1f);
                colors[i * 2 + 1] = new Color(0.5f, 0.45f, 0.5f, 1f);

                int next = (i + 1) % count;
                int t = i * 6;
                tris[t] = i * 2;
                tris[t + 1] = next * 2 + 1;
                tris[t + 2] = i * 2 + 1;
                tris[t + 3] = i * 2;
                tris[t + 4] = next * 2;
                tris[t + 5] = next * 2 + 1;
            }

            var mesh = new Mesh { name = "TranslucentHaloRing", hideFlags = HideFlags.DontSave };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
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
