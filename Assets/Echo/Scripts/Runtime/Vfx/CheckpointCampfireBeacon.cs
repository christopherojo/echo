using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Vfx
{
    /// <summary>
    /// Procedural shared sanctuary campfire / brazier visual attached to every checkpoint across all 10 stages:
    /// 8 stylized faceted hearth stones, crossed charred logs, glowing ember bed, crafted tapered teardrop flames
    /// (outer amber flame + inner sunlit-ivory core), subtle sanctuary ground ring, rising spark motes, and a warm
    /// flickering <see cref="SmallLight"/> pool. Brightens into a tall golden sanctuary blaze once lit. Zero colliders.
    /// </summary>
    public sealed class CheckpointCampfireBeacon : MonoBehaviour
    {
        public const int StoneCount = 8;
        public const float StoneRingRadius = 0.54f;
        public const float UnlitLightReach = 6.2f;
        public const float LitLightReach = 9.5f;

        static readonly Color StoneColor = new Color(0.47f, 0.45f, 0.50f, 1f);
        static readonly Color LogColor = new Color(0.28f, 0.19f, 0.14f, 1f);
        static readonly Color EmberUnlitColor = new Color(0.95f, 0.42f, 0.14f, 1f);
        static readonly Color EmberLitColor = new Color(1.00f, 0.72f, 0.24f, 1f);
        static readonly Color OuterFlameUnlit = new Color(1.00f, 0.54f, 0.16f, 1f);
        static readonly Color OuterFlameLit = new Color(1.00f, 0.78f, 0.26f, 1f);
        static readonly Color InnerFlameUnlit = new Color(1.00f, 0.88f, 0.48f, 1f);
        static readonly Color InnerFlameLit = new Color(1.00f, 0.98f, 0.82f, 1f);
        static readonly Color LightUnlitColor = new Color(1.45f, 0.78f, 0.30f, 1f);
        static readonly Color LightLitColor = new Color(2.15f, 1.48f, 0.62f, 1f);

        static readonly int AlbedoId = Shader.PropertyToID("_Albedo");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly int GloomId = Shader.PropertyToID("_Gloom");

        static Mesh _flameMesh;
        static Mesh _stoneMesh;

        Transform _root;
        Transform _outerFlame;
        Transform _innerFlame;
        Transform _sideFlameA;
        Transform _sideFlameB;
        LineRenderer _groundRing;
        ParticleSystem _sparks;
        ParticleSystem.EmissionModule _sparkEmission;
        SmallLight _smallLight;
        Light _pointLight;

        Material _stoneMat;
        Material _logMat;
        Material _emberMat;
        Material _outerFlameMat;
        Material _innerFlameMat;
        Material _ringMat;
        Material _sparkMat;
        Texture2D _glowTex;

        readonly Gradient _ringGradient = new Gradient();
        readonly GradientColorKey[] _ringColorKeys = new GradientColorKey[2];
        readonly GradientAlphaKey[] _ringAlphaKeys = new GradientAlphaKey[2];

        float _litBlend;
        float _flareBoost;
        float _phaseOffset;

        public bool IsLit { get; private set; }
        public Transform CampfireRoot => _root;
        public SmallLight BeaconLight => _smallLight;

        /// <summary>Ensures a single <see cref="CheckpointCampfireBeacon"/> exists on <paramref name="host"/>.</summary>
        public static CheckpointCampfireBeacon Attach(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            if (!host.TryGetComponent(out CheckpointCampfireBeacon beacon))
            {
                beacon = host.AddComponent<CheckpointCampfireBeacon>();
            }

            beacon.EnsureBuilt();
            return beacon;
        }

        void Awake()
        {
            _phaseOffset = (transform.position.x * 0.37f + transform.position.z * 0.53f) % 6.28318f;
            EnsureBuilt();
            ApplyVisualState(0f);
        }

        /// <summary>Switches between warm unlit hearth and bright golden lit sanctuary blaze.</summary>
        public void SetLit(bool lit, bool triggerFlare = false)
        {
            EnsureBuilt();
            IsLit = lit;
            if (triggerFlare)
            {
                _flareBoost = 1f;
            }

            if (!Application.isPlaying)
            {
                _litBlend = lit ? 1f : 0f;
                ApplyVisualState(0f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt < 0f)
            {
                return;
            }

            _litBlend = Mathf.MoveTowards(_litBlend, IsLit ? 1f : 0f, dt * 2.4f);
            _flareBoost = Mathf.MoveTowards(_flareBoost, 0f, dt * 1.4f);
            ApplyVisualState(Time.time);
        }

        void ApplyVisualState(float time)
        {
            if (_root == null)
            {
                return;
            }

            float flickerA = Mathf.Sin(time * 8.4f + _phaseOffset) * 0.5f + Mathf.Sin(time * 15.7f + _phaseOffset * 1.7f) * 0.5f;
            float flickerB = Mathf.Cos(time * 11.2f + _phaseOffset * 1.3f);
            float intensity = Mathf.Clamp01(_litBlend + _flareBoost * 0.55f);

            if (_outerFlame != null)
            {
                float width = Mathf.Lerp(0.30f, 0.48f, intensity) * (1f + 0.08f * flickerA);
                float height = Mathf.Lerp(0.54f, 1.05f, intensity) * (1f + 0.14f * flickerA + 0.25f * _flareBoost);
                _outerFlame.localScale = new Vector3(width, height, width);
                _outerFlame.localPosition = new Vector3(0.015f * flickerB, 0.11f, 0.015f * flickerA);
                _outerFlame.localRotation = Quaternion.Euler(5f * flickerB, time * 26f, 5f * flickerA);
            }

            if (_innerFlame != null)
            {
                float width = Mathf.Lerp(0.17f, 0.28f, intensity) * (1f - 0.07f * flickerB);
                float height = Mathf.Lerp(0.34f, 0.68f, intensity) * (1f + 0.12f * flickerB + 0.22f * _flareBoost);
                _innerFlame.localScale = new Vector3(width, height, width);
                _innerFlame.localPosition = new Vector3(-0.01f * flickerA, 0.13f, -0.01f * flickerB);
                _innerFlame.localRotation = Quaternion.Euler(-4f * flickerA, -time * 34f + 45f, 4f * flickerB);
            }

            if (_sideFlameA != null)
            {
                float w = Mathf.Lerp(0.15f, 0.25f, intensity) * (1f + 0.10f * flickerB);
                float h = Mathf.Lerp(0.30f, 0.60f, intensity) * (1f + 0.15f * flickerB);
                _sideFlameA.localScale = new Vector3(w, h, w);
                _sideFlameA.localRotation = Quaternion.Euler(14f + 6f * flickerA, time * 20f + 35f, -10f);
            }

            if (_sideFlameB != null)
            {
                float w = Mathf.Lerp(0.14f, 0.23f, intensity) * (1f - 0.09f * flickerA);
                float h = Mathf.Lerp(0.28f, 0.54f, intensity) * (1f - 0.14f * flickerA);
                _sideFlameB.localScale = new Vector3(w, h, w);
                _sideFlameB.localRotation = Quaternion.Euler(-12f, -time * 24f + 160f, 12f + 5f * flickerB);
            }

            SetMaterialColor(_emberMat, Color.Lerp(EmberUnlitColor, EmberLitColor, intensity));
            SetMaterialColor(_outerFlameMat, Color.Lerp(OuterFlameUnlit, OuterFlameLit, intensity));
            SetMaterialColor(_innerFlameMat, Color.Lerp(InnerFlameUnlit, InnerFlameLit, intensity));

            if (_smallLight != null)
            {
                _smallLight.SetReach(Mathf.Lerp(UnlitLightReach, LitLightReach, intensity) + _flareBoost * 2.2f);
                _smallLight.SetColor(Color.Lerp(LightUnlitColor, LightLitColor, intensity));
                _smallLight.Glow = Mathf.Lerp(0.68f, 1.0f, intensity) * (0.92f + 0.08f * flickerA) + _flareBoost * 0.35f;
            }

            if (_pointLight != null)
            {
                _pointLight.color = Color.Lerp(OuterFlameUnlit, InnerFlameLit, 0.35f + 0.45f * intensity);
                _pointLight.range = Mathf.Lerp(5.5f, 8.8f, intensity) + _flareBoost * 1.8f;
                _pointLight.intensity = (Mathf.Lerp(0.95f, 2.25f, intensity) + _flareBoost * 1.4f) * (0.93f + 0.07f * flickerA);
            }

            if (_groundRing != null)
            {
                float ringAlpha = Mathf.Lerp(0.28f, 0.62f, intensity) * (0.92f + 0.08f * flickerB);
                Color ringColor = Color.Lerp(OuterFlameUnlit, InnerFlameLit, 0.25f + 0.55f * intensity);
                _ringColorKeys[0] = new GradientColorKey(ringColor, 0f);
                _ringColorKeys[1] = new GradientColorKey(OuterFlameLit, 1f);
                _ringAlphaKeys[0] = new GradientAlphaKey(ringAlpha, 0f);
                _ringAlphaKeys[1] = new GradientAlphaKey(ringAlpha, 1f);
                _ringGradient.SetKeys(_ringColorKeys, _ringAlphaKeys);
                _groundRing.colorGradient = _ringGradient;
                float ringWidth = Mathf.Lerp(0.045f, 0.075f, intensity);
                _groundRing.startWidth = ringWidth;
                _groundRing.endWidth = ringWidth;
            }

            if (_sparks != null)
            {
                _sparkEmission.rateOverTime = Mathf.Lerp(5f, 14f, intensity) + _flareBoost * 16f;
            }
        }

        public void EnsureBuilt()
        {
            if (_root != null)
            {
                return;
            }

            Shader toon = Shader.Find("Echo/Toon") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
            Shader glow = Shader.Find("Echo/Glow") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            Shader sprite = Shader.Find("Sprites/Default") ?? glow;

            _stoneMat = CreateMat("CampfireStone", toon, StoneColor, glowStrength: 0f);
            _logMat = CreateMat("CampfireLog", toon, LogColor, glowStrength: 0f);
            _emberMat = CreateMat("CampfireEmbers", glow, EmberUnlitColor, glowStrength: 1.85f);
            _outerFlameMat = CreateMat("CampfireOuterFlame", glow, OuterFlameUnlit, glowStrength: 2.3f);
            _innerFlameMat = CreateMat("CampfireInnerFlame", glow, InnerFlameUnlit, glowStrength: 2.75f);
            _ringMat = new Material(sprite) { name = "CampfireSanctuaryRing", color = Color.white, hideFlags = HideFlags.DontSave };
            _glowTex = CreateSoftGlowTexture();
            _sparkMat = new Material(sprite)
            {
                name = "CampfireSparkMote",
                color = Color.white,
                mainTexture = _glowTex,
                hideFlags = HideFlags.DontSave,
            };

            var rootObj = new GameObject("Checkpoint Campfire");
            _root = rootObj.transform;
            _root.SetParent(transform, false);
            _root.localPosition = ComputeClearLocalOffset();
            _root.localRotation = Quaternion.identity;

            BuildStoneRing();
            BuildLogsAndEmbers();
            BuildFlames();
            BuildGroundRing();
            BuildSparks();
            BuildLights();
        }

        /// <summary>
        /// If this checkpoint already has a tall pillar/monolith at its origin, offset the campfire neatly beside it
        /// so the stone ring never clips into existing architecture.
        /// </summary>
        Vector3 ComputeClearLocalOffset()
        {
            Vector3 worldOrigin = transform.position;
            bool blockedAtCenter = false;
            Collider[] overlaps = Physics.OverlapSphere(worldOrigin + Vector3.up * 0.65f, 0.42f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider col = overlaps[i];
                if (col == null || col.bounds.size.y < 0.45f)
                {
                    continue;
                }

                // Ignore ground planes/floors whose top is near worldOrigin.y.
                if (col.bounds.max.y <= worldOrigin.y + 0.25f)
                {
                    continue;
                }

                blockedAtCenter = true;
                break;
            }

            if (!blockedAtCenter)
            {
                return Vector3.zero;
            }

            Vector3[] offsets =
            {
                new Vector3(1.35f, 0f, 0f),
                new Vector3(-1.35f, 0f, 0f),
                new Vector3(0f, 0f, -1.35f),
                new Vector3(0f, 0f, 1.35f),
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 candidate = worldOrigin + offsets[i];
                if (!Physics.CheckSphere(candidate + Vector3.up * 0.65f, 0.45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && Physics.Raycast(candidate + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && hit.normal.y >= 0.75f)
                {
                    return transform.InverseTransformPoint(hit.point);
                }
            }

            return Vector3.zero;
        }

        void BuildStoneRing()
        {
            Mesh stoneMesh = GetOrCreateStoneMesh();
            var ringParent = new GameObject("Stone Ring").transform;
            ringParent.SetParent(_root, false);
            for (int i = 0; i < StoneCount; i++)
            {
                float angle = (i / (float)StoneCount) * Mathf.PI * 2f;
                GameObject stone = CreateCustomMeshObject($"Hearth Stone {i + 1}", ringParent, stoneMesh, _stoneMat);
                float radius = StoneRingRadius + ((i % 2 == 0) ? 0.025f : -0.02f);
                float height = 0.19f + (i % 3) * 0.035f;
                stone.transform.localPosition = new Vector3(Mathf.Sin(angle) * radius, height * 0.38f, Mathf.Cos(angle) * radius);
                stone.transform.localRotation = Quaternion.Euler((i % 2 == 0 ? 5f : -4f), angle * Mathf.Rad2Deg + 12f, (i % 3 - 1) * 5f);
                stone.transform.localScale = new Vector3(0.28f, height, 0.23f);
            }
        }

        void BuildLogsAndEmbers()
        {
            for (int i = 0; i < 3; i++)
            {
                float yaw = i * 60f + 18f;
                GameObject log = CreateNoColliderPrimitive(PrimitiveType.Cylinder, $"Campfire Log {i + 1}", _root, _logMat);
                log.transform.localPosition = new Vector3(0f, 0.09f + i * 0.015f, 0f);
                log.transform.localRotation = Quaternion.Euler(78f, yaw, 0f);
                log.transform.localScale = new Vector3(0.11f, 0.34f, 0.11f);
            }

            GameObject embers = CreateNoColliderPrimitive(PrimitiveType.Cylinder, "Ember Bed", _root, _emberMat);
            embers.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            embers.transform.localScale = new Vector3(0.74f, 0.04f, 0.74f);
        }

        void BuildFlames()
        {
            Mesh flameMesh = GetOrCreateFlameMesh();

            GameObject outer = CreateCustomMeshObject("Sanctuary Flame Outer", _root, flameMesh, _outerFlameMat);
            outer.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            outer.transform.localScale = new Vector3(0.32f, 0.56f, 0.32f);
            _outerFlame = outer.transform;

            GameObject inner = CreateCustomMeshObject("Sanctuary Flame Core", _root, flameMesh, _innerFlameMat);
            inner.transform.localPosition = new Vector3(0f, 0.13f, 0f);
            inner.transform.localScale = new Vector3(0.18f, 0.36f, 0.18f);
            _innerFlame = inner.transform;

            GameObject sideA = CreateCustomMeshObject("Sanctuary Flame Lick A", _root, flameMesh, _outerFlameMat);
            sideA.transform.localPosition = new Vector3(0.10f, 0.10f, 0.06f);
            sideA.transform.localScale = new Vector3(0.16f, 0.32f, 0.16f);
            _sideFlameA = sideA.transform;

            GameObject sideB = CreateCustomMeshObject("Sanctuary Flame Lick B", _root, flameMesh, _outerFlameMat);
            sideB.transform.localPosition = new Vector3(-0.09f, 0.10f, -0.07f);
            sideB.transform.localScale = new Vector3(0.15f, 0.29f, 0.15f);
            _sideFlameB = sideB.transform;
        }

        /// <summary>
        /// Crafted low-poly faceted tapered teardrop flame mesh (base at y=0, pointed swaying tip at y=1).
        /// </summary>
        public static Mesh GetOrCreateFlameMesh()
        {
            if (_flameMesh != null)
            {
                return _flameMesh;
            }

            const int sides = 8;
            // Profile rings (y, radius, twistRad): plump teardrop belly tapering gracefully to a sharp pointed tip.
            (float y, float r, float twist)[] rings =
            {
                (0.06f, 0.34f, 0.00f),
                (0.24f, 0.50f, 0.16f),
                (0.50f, 0.36f, 0.38f),
                (0.76f, 0.17f, 0.62f),
            };

            var verts = new System.Collections.Generic.List<Vector3>(2 + rings.Length * sides);
            var tris = new System.Collections.Generic.List<int>();

            int bottomIndex = 0;
            verts.Add(new Vector3(0f, 0f, 0f));

            for (int ring = 0; ring < rings.Length; ring++)
            {
                float y = rings[ring].y;
                float r = rings[ring].r;
                float twist = rings[ring].twist;
                for (int s = 0; s < sides; s++)
                {
                    float a = (s / (float)sides) * Mathf.PI * 2f + twist;
                    // Alternate slight flute ridge for crisp stylized flame silhouettes.
                    float flute = (s % 2 == 0) ? 1.08f : 0.88f;
                    float swayX = ring == rings.Length - 1 ? 0.04f : 0f;
                    verts.Add(new Vector3(Mathf.Cos(a) * r * flute + swayX, y, Mathf.Sin(a) * r * flute));
                }
            }

            int tipIndex = verts.Count;
            verts.Add(new Vector3(0.03f, 1.0f, 0.01f));

            // Bottom cap
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                tris.Add(bottomIndex);
                tris.Add(1 + s);
                tris.Add(1 + next);
            }

            // Side bands
            for (int ring = 0; ring < rings.Length - 1; ring++)
            {
                int rowA = 1 + ring * sides;
                int rowB = 1 + (ring + 1) * sides;
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    tris.Add(rowA + s);
                    tris.Add(rowB + s);
                    tris.Add(rowB + next);

                    tris.Add(rowA + s);
                    tris.Add(rowB + next);
                    tris.Add(rowA + next);
                }
            }

            // Tip cap
            int topRow = 1 + (rings.Length - 1) * sides;
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                tris.Add(topRow + s);
                tris.Add(tipIndex);
                tris.Add(topRow + next);
            }

            _flameMesh = new Mesh { name = "CampfireTeardropFlame", hideFlags = HideFlags.DontSave };
            _flameMesh.SetVertices(verts);
            _flameMesh.SetTriangles(tris, 0);
            _flameMesh.RecalculateNormals();
            _flameMesh.RecalculateBounds();
            return _flameMesh;
        }

        /// <summary>Crafted faceted rounded cobble stone mesh for the hearth ring.</summary>
        static Mesh GetOrCreateStoneMesh()
        {
            if (_stoneMesh != null)
            {
                return _stoneMesh;
            }

            const int sides = 6;
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();

            int bot = 0;
            verts.Add(new Vector3(0f, -0.45f, 0f));
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.56f, -0.22f, Mathf.Sin(a) * 0.50f));
            }

            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * Mathf.PI * 2f + 0.25f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.44f, 0.36f, Mathf.Sin(a) * 0.40f));
            }

            int top = verts.Count;
            verts.Add(new Vector3(0f, 0.52f, 0f));

            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                tris.Add(bot);
                tris.Add(1 + s);
                tris.Add(1 + next);

                int a0 = 1 + s, a1 = 1 + next;
                int b0 = 1 + sides + s, b1 = 1 + sides + next;
                tris.Add(a0);
                tris.Add(b0);
                tris.Add(b1);
                tris.Add(a0);
                tris.Add(b1);
                tris.Add(a1);

                tris.Add(b0);
                tris.Add(top);
                tris.Add(b1);
            }

            _stoneMesh = new Mesh { name = "CampfireHearthStone", hideFlags = HideFlags.DontSave };
            _stoneMesh.SetVertices(verts);
            _stoneMesh.SetTriangles(tris, 0);
            _stoneMesh.RecalculateNormals();
            _stoneMesh.RecalculateBounds();
            return _stoneMesh;
        }

        void BuildGroundRing()
        {
            const int segments = 36;
            const float radius = 0.86f;
            var ringGo = new GameObject("Sanctuary Ring");
            ringGo.transform.SetParent(_root, false);
            _groundRing = ringGo.AddComponent<LineRenderer>();
            _groundRing.useWorldSpace = false;
            _groundRing.loop = true;
            _groundRing.positionCount = segments;
            _groundRing.sharedMaterial = _ringMat;
            _groundRing.shadowCastingMode = ShadowCastingMode.Off;
            _groundRing.receiveShadows = false;
            _groundRing.alignment = LineAlignment.View;
            _groundRing.startWidth = 0.05f;
            _groundRing.endWidth = 0.05f;

            float step = Mathf.PI * 2f / segments;
            for (int i = 0; i < segments; i++)
            {
                float a = i * step;
                _groundRing.SetPosition(i, new Vector3(Mathf.Sin(a) * radius, 0.05f, Mathf.Cos(a) * radius));
            }
        }

        void BuildSparks()
        {
            var sparksGo = new GameObject("Campfire Sparks");
            sparksGo.transform.SetParent(_root, false);
            sparksGo.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            sparksGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            _sparks = sparksGo.AddComponent<ParticleSystem>();
            _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = _sparks.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.20f);
            main.startColor = new ParticleSystem.MinMaxGradient(OuterFlameLit, InnerFlameLit);
            main.gravityModifier = -0.10f;
            main.maxParticles = 28;

            _sparkEmission = _sparks.emission;
            _sparkEmission.rateOverTime = 5f;

            ParticleSystem.ShapeModule shape = _sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.28f;

            ParticleSystem.ColorOverLifetimeModule col = _sparks.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(InnerFlameLit, 0f), new GradientColorKey(OuterFlameLit, 0.55f), new GradientColorKey(new Color(0.55f, 0.45f, 0.42f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.88f, 0.18f), new GradientAlphaKey(0.45f, 0.65f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            ParticleSystem.SizeOverLifetimeModule size = _sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0.1f)));

            var renderer = sparksGo.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _sparkMat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (Application.isPlaying)
            {
                _sparks.Play();
            }
        }

        void BuildLights()
        {
            var lightGo = new GameObject("Campfire SmallLight");
            lightGo.transform.SetParent(_root, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);

            _smallLight = lightGo.AddComponent<SmallLight>();
            _smallLight.SetReach(UnlitLightReach);
            _smallLight.SetColor(LightUnlitColor);
            _smallLight.Glow = 0.72f;

            _pointLight = lightGo.AddComponent<Light>();
            _pointLight.type = LightType.Point;
            _pointLight.range = 5.5f;
            _pointLight.intensity = 1.0f;
            _pointLight.color = OuterFlameLit;
            _pointLight.shadows = LightShadows.None;
        }

        static GameObject CreateCustomMeshObject(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        static GameObject CreateNoColliderPrimitive(PrimitiveType primitive, string name, Transform parent, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                DestroySafe(col);
            }

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return go;
        }

        static Material CreateMat(string name, Shader shader, Color color, float glowStrength)
        {
            var mat = new Material(shader) { name = name, hideFlags = HideFlags.DontSave };
            SetMaterialColor(mat, color);
            if (glowStrength > 0f)
            {
                if (mat.HasProperty(StrengthId))
                {
                    mat.SetFloat(StrengthId, glowStrength);
                }

                if (mat.HasProperty(AlphaId))
                {
                    mat.SetFloat(AlphaId, 0.94f);
                }

                if (mat.HasProperty(GloomId))
                {
                    mat.SetFloat(GloomId, 0f);
                }
            }

            return mat;
        }

        static void SetMaterialColor(Material mat, Color color)
        {
            if (mat == null)
            {
                return;
            }

            if (mat.HasProperty(BaseColorId))
            {
                mat.SetColor(BaseColorId, color);
            }

            if (mat.HasProperty(AlbedoId))
            {
                mat.SetColor(AlbedoId, color);
            }

            if (mat.HasProperty(ColorId))
            {
                mat.SetColor(ColorId, color);
            }
        }

        static Texture2D CreateSoftGlowTexture()
        {
            const int size = 24;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = "CampfireSparkGlow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };

            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float alpha = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha * alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }

        void OnDestroy()
        {
            DestroySafe(_stoneMat);
            DestroySafe(_logMat);
            DestroySafe(_emberMat);
            DestroySafe(_outerFlameMat);
            DestroySafe(_innerFlameMat);
            DestroySafe(_ringMat);
            DestroySafe(_sparkMat);
            DestroySafe(_glowTex);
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
