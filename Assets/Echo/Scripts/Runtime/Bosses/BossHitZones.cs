using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Shows on a boss's own body where a blow counts (docs/design/WHERE_TO_HIT.md). The light inside gets out of an open part: it shines
    /// through the seams, falls on the plates around it and streams away. A shield is closed and dull, and a blow on it sends a ring of
    /// light along it. The boss says what each part is, this shows it, through property blocks on the boss's own materials.
    /// </summary>
    public sealed class BossHitZones : MonoBehaviour
    {
        static readonly int[] Places = { Shader.PropertyToID("_OpenA"), Shader.PropertyToID("_OpenB") };
        static readonly int[] Turns = { Shader.PropertyToID("_OpenTurnA"), Shader.PropertyToID("_OpenTurnB") };
        static readonly int[] RingPlaces = { Shader.PropertyToID("_RingA"), Shader.PropertyToID("_RingB") };
        static readonly int ShareId = Shader.PropertyToID("_OpenShare"), LightId = Shader.PropertyToID("_OpenLight"), CracksId = Shader.PropertyToID("_OpenCracks");
        static readonly int RingShareId = Shader.PropertyToID("_RingShare"), RingLightId = Shader.PropertyToID("_RingLight");
        static readonly Color Spark = new Color(0.72f, 0.86f, 1f), RingColour = new Color(0.85f, 1.15f, 1.6f);

        /// <summary>One part of the body. The boss sets <see cref="Kind"/> and <see cref="Wide"/> every frame.</summary>
        public sealed class Zone
        {
            internal Transform Bone;
            internal Vector3 At;
            internal float Reach;
            internal PartLight Light;
            internal float Owed;

            public string Id { get; internal set; }

            /// <summary>What a blow does here now; null while the boss can't be struck at all.</summary>
            public BodyZoneKind? Kind;

            /// <summary>It is open because the boss's guard is down, not only a part that is never covered.</summary>
            public bool Wide;

            public Vector3 Position => Bone.TransformPoint(At);

            /// <summary>How bright its light is (0: none).</summary>
            public float Bright => Light != null ? Light.Bright : 0f;
        }

        readonly List<Zone> _zones = new List<Zone>();
        readonly ShieldRing[] _rings = new ShieldRing[2];
        HitZonesConfig _config;
        GameObject _model;
        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        Material _debris;
        Color _light;
        float _core;
        LightSlivers _slivers;
        float _dull;
        bool _shown;

        /// <summary>Every part this boss has; check <see cref="Zone.Kind"/> for what it is now.</summary>
        public IReadOnlyList<Zone> Zones => _zones;

        /// <summary>A blow on its shield rings right now.</summary>
        public bool Rings => _rings[0].Runs || _rings[1].Runs;

        public int CountOf(BodyZoneKind kind)
        {
            int count = 0;
            foreach (Zone zone in _zones)
            {
                count += zone.Kind == kind ? 1 : 0;
            }

            return count;
        }

        /// <param name="model">The body whose materials show it: Echo/Toon and Echo/Glow.</param>
        /// <param name="debris">For the sparks off a shield.</param>
        /// <param name="light">The colour of the light inside this boss.</param>
        /// <param name="core">How much of the light's reach the boss's own core and its frame take up (share): no seams run over it.</param>
        public static BossHitZones Create(Transform boss, GameObject model, Material debris, Color light, float core = 0f)
        {
            var zones = boss.gameObject.AddComponent<BossHitZones>();
            zones._config = HitZonesLink.Load();
            zones._model = model;
            zones._debris = debris;
            zones._light = light;
            zones._core = core;
            zones._block = new MaterialPropertyBlock();
            zones._renderers = System.Array.FindAll(model.GetComponentsInChildren<Renderer>(true), one => !(one is ParticleSystemRenderer));
            zones._slivers = new LightSlivers(boss, light);
            return zones;
        }

        /// <summary>A part that can be hurt, with light inside.</summary>
        /// <param name="bone">The bone it sits on.</param>
        /// <param name="at">Where it is while the boss stands at rest: to its right, up, ahead (m).</param>
        /// <param name="reach">How far its light gets (m).</param>
        public Zone Weak(string id, string bone, Vector3 at, float reach)
        {
            Zone zone = Plate(id, bone, at);
            zone.Reach = reach;
            zone.Light = new PartLight(_config);
            return zone;
        }

        /// <summary>A part that only ever rings.</summary>
        public Zone Plate(string id, string bone, Vector3 at)
        {
            Transform on = Find(_model.transform, bone);
            var zone = new Zone { Id = id, Bone = on != null ? on : _model.transform };
            zone.At = AtRest(zone.Bone, at);
            _zones.Add(zone);
            return zone;
        }

        /// <summary>Something else that rings with it: a cage around it.</summary>
        public void AlsoRings(IEnumerable<GameObject> shields)
        {
            var all = new List<Renderer>(_renderers);
            foreach (GameObject shield in shields)
            {
                all.AddRange(shield.GetComponentsInChildren<Renderer>(true));
            }

            _renderers = all.ToArray();
        }

        /// <summary>A blow has landed on a shield.</summary>
        /// <param name="way">Where the blow was going.</param>
        public void Ring(Vector3 at, Vector3 way)
        {
            Zone nearest = null;
            foreach (Zone zone in _zones)
            {
                // The boss only knows about where it was struck. What rang is a plate, so the ring starts toward the one nearest.
                if (zone.Kind == BodyZoneKind.Shielded && (nearest == null || (zone.Position - at).sqrMagnitude < (nearest.Position - at).sqrMagnitude))
                {
                    nearest = zone;
                }
            }

            at = nearest != null ? Vector3.Lerp(at, nearest.Position, 0.6f) : at;
            int free = _rings[0].Runs && !_rings[1].Runs || _rings[0].Runs && _rings[0].Bright(_config) > _rings[1].Bright(_config) ? 1 : 0;
            _rings[free].Strike(at);
            ShardBurst.Spawn(_debris, at, Vector3.up * 0.5f - way, Color.white, Spark, _config.Sparks, 6f, 0.12f);
        }

        /// <summary>Once a frame, after the boss has posed its body and said what each part is.</summary>
        /// <param name="healthLeft">0 to 1.</param>
        public void Tick(float healthLeft, IReadOnlyList<PlayerController> players)
        {
            float dt = Time.deltaTime, worn = 1f - Mathf.Clamp01(healthLeft);
            bool struck = false, anything = false;
            Zone first = null, second = null;
            foreach (Zone zone in _zones)
            {
                anything |= zone.Kind != null;
                if (zone.Light == null)
                {
                    continue;
                }

                zone.Light.Tick(dt, zone.Kind == BodyZoneKind.Open, zone.Wide, Near(zone.Position, players), worn);
                Stream(zone, dt);
                struck |= zone.Light.JustOpened;
                if (first == null || zone.Bright > first.Bright)
                {
                    second = first;
                    first = zone;
                }
                else if (second == null || zone.Bright > second.Bright)
                {
                    second = zone;
                }

                if (zone.Light.JustShut)
                {
                    SoundPlayer.PlayCue(lib => lib.PlateClose, volume: _config.ShutVolume, pitchJitter: 0.03f, cooldown: 0.3f, worldPos: zone.Position);
                }
            }

            if (struck)
            {
                SoundPlayer.PlayCue(lib => lib.WardOpen, volume: _config.OpenVolume, pitchJitter: 0.03f, cooldown: 0.3f, worldPos: first.Position);
            }

            _dull = Mathf.MoveTowards(_dull, anything ? _config.Dull : 0f, dt / _config.ShutTime);
            for (int i = 0; i < _rings.Length; i++)
            {
                _rings[i].Tick(dt, _config);
            }

            Show(first, second, worn);
        }

        void OnDestroy() => _slivers?.Dispose();

        bool Near(Vector3 at, IReadOnlyList<PlayerController> players)
        {
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 off = player.transform.position - at;
                if (off.x * off.x + off.z * off.z < _config.NearDistance * _config.NearDistance)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Light streams out of a wide open part, away from the middle of the body and up.</summary>
        void Stream(Zone zone, float deltaTime)
        {
            zone.Owed = zone.Kind == BodyZoneKind.Open && zone.Wide ? zone.Owed + _config.Slivers * deltaTime : 0f;
            int now = Mathf.FloorToInt(zone.Owed);
            zone.Owed -= now;
            now += zone.Light.JustOpened ? _config.SliversAtOnce : 0;
            Vector3 at = zone.Position, out_ = at - transform.position;
            out_.y = 0f;
            out_ = Vector3.ClampMagnitude(out_, 1f) + Vector3.up * 0.7f;
            for (int i = 0; i < now; i++)
            {
                Vector3 way = (out_ + Random.insideUnitSphere * 0.9f).normalized;
                _slivers.Throw(at + Random.insideUnitSphere * (zone.Reach * 0.25f), way * (zone.Reach * _config.SliverFlight * Random.Range(0.5f, 1f)), zone.Reach * 0.32f, _config.SliverLife);
            }
        }

        void Show(Zone a, Zone b, float worn)
        {
            bool shows = _dull > 0f || Rings || a != null && a.Bright > 0f;
            if (!shows && !_shown)
            {
                return;
            }

            _shown = shows;
            float reach = 1f + _config.WornReach * worn;
            foreach (Renderer one in _renderers)
            {
                // What else is on it stays: the boss goes white when it is struck.
                one.GetPropertyBlock(_block);
                Put(0, a, reach);
                Put(1, b, reach);
                _block.SetVector(ShareId, new Vector4(a != null ? a.Bright : 0f, b != null ? b.Bright : 0f, _dull, _core));
                _block.SetVector(LightId, _light.linear);
                _block.SetVector(CracksId, new Vector4(_config.Pieces * reach, Mathf.Lerp(_config.SeamFresh, _config.SeamWorn, worn), Wide(a), Wide(b)));
                for (int i = 0; i < _rings.Length; i++)
                {
                    Vector3 from = _rings[i].From;
                    _block.SetVector(RingPlaces[i], new Vector4(from.x, from.y, from.z, _rings[i].Radius(_config)));
                }

                _block.SetVector(RingShareId, new Vector4(_rings[0].Bright(_config), _rings[1].Bright(_config), _config.RingWidth, 0f));
                _block.SetVector(RingLightId, RingColour);
                one.SetPropertyBlock(_block);
            }
        }

        /// <summary>0 for a part that is only never covered, 1 for an opening.</summary>
        float Wide(Zone zone) => zone != null ? Mathf.InverseLerp(_config.Guarded, 1f, zone.Light.Open) : 0f;

        void Put(int slot, Zone zone, float reach)
        {
            if (zone == null)
            {
                return;
            }

            Vector3 at = zone.Position;
            Quaternion turn = Quaternion.Inverse(zone.Bone.rotation);
            _block.SetVector(Places[slot], new Vector4(at.x, at.y, at.z, zone.Reach * reach));
            _block.SetVector(Turns[slot], new Vector4(turn.x, turn.y, turn.z, turn.w));
        }

        /// <summary>A place on the resting body, seen from the bone that carries it. The body may be anywhere in a move by now, so it comes from the mesh's own rest pose.</summary>
        Vector3 AtRest(Transform bone, Vector3 at)
        {
            foreach (SkinnedMeshRenderer skin in _model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int index = System.Array.IndexOf(skin.bones, bone);
                if (index >= 0)
                {
                    Vector3 place = _model.transform.position + transform.rotation * at;
                    return skin.sharedMesh.bindposes[index].MultiplyPoint3x4(skin.transform.InverseTransformPoint(place));
                }
            }

            return bone.InverseTransformPoint(_model.transform.position + transform.rotation * at);
        }

        static Transform Find(Transform within, string name)
        {
            if (within.name == name)
            {
                return within;
            }

            foreach (Transform child in within)
            {
                Transform found = Find(child, name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
