using System.Collections.Generic;
using Echo.Arena;
using Echo.Audio;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A wall of rushing water across the way on beside a crab fight. It stands there from the start, over the whole width of
    /// the land and down into the sea on either side, and sweeps whoever walks into it off the edge into
    /// <see cref="OceanWaterHazard"/>. Once the crabs are beaten it runs dry, from its upper end down to the sea. Its sheet is
    /// built here from the ground's height across, so it follows the shore, and falls down a cliff if there is one.
    /// </summary>
    public sealed class FlowingWaterBarrier : MonoBehaviour, IStageWork
    {
        static readonly Color Foam = new Color(0.94f, 0.99f, 1f);
        static readonly Color Torrent = new Color(0.26f, 0.78f, 0.86f);

        const int Rows = 10;

        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("The fight that keeps it running. Without one it never runs dry.")]
        [SerializeField] WaveArena _arena;

        [Tooltip("Keeps everybody from getting through while it runs.")]
        [SerializeField] Collider _solid;
        [SerializeField] Material _water;

        [Tooltip("Where the sheet begins and ends (local X), in the sea or against a cliff.")]
        [SerializeField] float _from = -8f;
        [SerializeField] float _to = 8f;

        [Tooltip("Height of the ground under it at even steps from there to there (local Y).")]
        [SerializeField] float[] _ground = { 0f, 0f };

        [Tooltip("How high it stands (m).")]
        [SerializeField] float _height = 1.8f;

        [Tooltip("How long it takes to run dry (s).")]
        [Min(0.1f)] [SerializeField] float _drainTime = 2.8f;

        [Tooltip("The path's width: near its seaward end the water throws people over the edge (m).")]
        [SerializeField] float _width = 6f;
        [SerializeField] float _depth = 2.6f;

        [Tooltip("Lateral push speed carrying anyone who enters the torrent toward the seaward edge (m/s).")]
        [SerializeField] float _lateralPushSpeed = 16.5f;

        [Tooltip("Gentle back current resisting forward crossing while the torrent sweeps players laterally off the edge (m/s).")]
        [SerializeField] float _backPushSpeed = 0.8f;

        [Tooltip("Local direction (+1 = local right, -1 = local left) the rapid water surges toward.")]
        [SerializeField] float _flowSign = 1f;

        // The way is free once this much of it has run off; the fight starts for whoever comes this near without one (m).
        const float ClearAt = 0.6f, StartsWithin = 4f, SeenWithin = 45f;

        readonly Dictionary<PlayerController, float> _edgePinTime = new Dictionary<PlayerController, float>();
        readonly Dictionary<PlayerController, float> _tossRemaining = new Dictionary<PlayerController, float>();
        Mesh _mesh;
        MeshRenderer _sheet;
        Vector3[] _points;
        ParticleSystem _spray;
        float _sprayTimer;
        float _drained;
        bool _openAtCheckpoint;

        /// <summary>Nobody gets through.</summary>
        public bool Closed => _drained < ClearAt;

        /// <summary>How much of it has run off (0 to 1).</summary>
        public float Drained => _drained;

        /// <summary>Total frames/pushes applied to players attempting to cross while active.</summary>
        public int PushesApplied { get; private set; }

        /// <summary>Number of times the waterfall lip swept a pinned player clean over the seaward rail into the ocean.</summary>
        public int WashedOverEdge { get; private set; }

        void Awake()
        {
            _spray = GetComponentInChildren<ParticleSystem>(true);
            BuildSheet();
            Shape();
        }

        void OnEnable()
        {
            PartyReturn.Saved += Remember;
            PartyReturn.WentBack += GoBack;
        }

        void OnDisable()
        {
            PartyReturn.Saved -= Remember;
            PartyReturn.WentBack -= GoBack;
        }

        void OnDestroy() => Destroy(_mesh);

        void Remember() => _openAtCheckpoint = _drained > 0f;

        /// <summary>The party tries again: what ran dry since the last checkpoint runs once more, as the crabs are back too.</summary>
        void GoBack()
        {
            if (_drained <= 0f)
            {
                return;
            }

            if (_openAtCheckpoint)
            {
                SetDone(1);
                return;
            }

            _drained = 0f;
            _solid.enabled = true;
            _sheet.enabled = true;
            Shape();
            if (_spray != null)
            {
                _spray.Play();
            }
        }

        /// <summary>It runs dry, or has.</summary>
        public int Done => _drained > 0f ? 1 : 0;

        public void SetDone(int done)
        {
            _drained = 1f;
            _openAtCheckpoint = true;
            _solid.enabled = false;
            _sheet.enabled = false;
            if (_spray != null)
            {
                _spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_drained >= 1f)
            {
                return;
            }

            bool seen = Near(SeenWithin);
            Watch();
            if (seen)
            {
                Shape();
                Spray();
            }

            PushPlayers();
        }

        /// <summary>Starts the fight for whoever comes to the water without one, and lets the water run off once it is won.</summary>
        void Watch()
        {
            EncounterState fight = _arena != null ? _arena.State : null;
            if (fight == null)
            {
                return;
            }

            if (fight.Phase == EncounterPhase.Waiting && _arena.isActiveAndEnabled && Near(StartsWithin))
            {
                _arena.Begin();
            }

            if (fight.Phase != EncounterPhase.Cleared && fight.Phase != EncounterPhase.Completed)
            {
                return;
            }

            if (_drained <= 0f)
            {
                SoundPlayer.PlayCue(lib => lib.TideDraw, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.2f, worldPos: transform.position);
                if (_spray != null)
                {
                    _spray.Stop();
                }
            }

            _drained = Mathf.MoveTowards(_drained, 1f, Time.deltaTime / _drainTime);
            if (!Closed && _solid.enabled)
            {
                _solid.enabled = false;
                SoundPlayer.PlayCue(lib => lib.FoamFall, volume: 0.8f, pitchJitter: 0.02f, cooldown: 0.2f, worldPos: transform.position);
            }

            _sheet.enabled = _drained < 1f;
        }

        /// <summary>Whether a living player is this near to its middle line.</summary>
        bool Near(float range)
        {
            if (_joinManager == null)
            {
                return false;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 at = transform.InverseTransformPoint(player.transform.position);
                if (Mathf.Abs(at.z) <= range && at.x >= _from - range * 0.5f && at.x <= _to + range * 0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        // ---- The sheet of water ------------------------------------------------------------------------------------

        void BuildSheet()
        {
            int columns = _ground.Length;
            _points = new Vector3[columns * Rows];
            var streaks = new Vector2[_points.Length];
            var paint = new Color[_points.Length];
            var faces = new int[(columns - 1) * (Rows - 1) * 6];
            float run = 0f;
            for (int c = 0; c < columns; c++)
            {
                // From the upper end down: the shader's streaks run along V, in metres of water passed.
                int i = _flowSign > 0f ? c : columns - 1 - c;
                float fall = 0f;
                if (c > 0)
                {
                    fall = Mathf.Abs(_ground[i] - _ground[_flowSign > 0f ? i - 1 : i + 1]);
                    float step = (_to - _from) / (columns - 1);
                    run += Mathf.Sqrt(step * step + fall * fall);
                }

                for (int row = 0; row < Rows; row++)
                {
                    float across = row / (Rows - 1f);
                    float crown = Mathf.Sin(across * Mathf.PI);
                    streaks[i * Rows + row] = new Vector2(across * _depth * 1.6f, run);
                    float foam = 0.18f + 0.55f * Mathf.Pow(crown, 6f) + 0.5f * (1f - Mathf.Clamp01(crown * 3f)) + Mathf.Clamp01(fall) * 0.4f;
                    paint[i * Rows + row] = new Color(Mathf.Clamp01(foam), 0.95f, 0.85f, 1f);
                }
            }

            int f = 0;
            for (int c = 0; c < columns - 1; c++)
            {
                for (int row = 0; row < Rows - 1; row++)
                {
                    int a = c * Rows + row, b = a + 1, d = a + Rows, e = d + 1;
                    faces[f++] = a;
                    faces[f++] = b;
                    faces[f++] = e;
                    faces[f++] = a;
                    faces[f++] = e;
                    faces[f++] = d;
                }
            }

            _mesh = new Mesh { name = "Rushing Water" };
            _mesh.MarkDynamic();
            _mesh.vertices = _points;
            _mesh.uv = streaks;
            _mesh.colors = paint;
            _mesh.triangles = faces;
            var sheet = new GameObject("Rushing Water", typeof(MeshFilter), typeof(MeshRenderer));
            sheet.transform.SetParent(transform, false);
            sheet.GetComponent<MeshFilter>().sharedMesh = _mesh;
            _sheet = sheet.GetComponent<MeshRenderer>();
            _sheet.sharedMaterial = _water;
            _sheet.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Humps race down it all the time; as it runs dry its upper end goes first.</summary>
        void Shape()
        {
            int columns = _ground.Length;
            float t = Time.time;
            for (int c = 0; c < columns; c++)
            {
                float along = c / (columns - 1f);
                float x = Mathf.Lerp(_from, _to, along);
                float down = _flowSign > 0f ? along : 1f - along;
                float left = 1f - Mathf.SmoothStep(0f, 1f, _drained * 1.7f - down * 0.7f);
                float hump = 0.1f * Mathf.Sin(x * _flowSign * 1.5f - t * 9f) + 0.06f * Mathf.Sin(x * _flowSign * 3.7f - t * 14f);
                float high = (_height * (1f + hump) + 0.3f) * left - 0.3f; // the last of it goes under the ground
                float wide = _depth * 0.5f * Mathf.Lerp(0.55f, 1f, left);
                for (int row = 0; row < Rows; row++)
                {
                    float turn = row / (Rows - 1f) * Mathf.PI;
                    float up = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(turn)), 0.7f);
                    float ripple = 0.07f * Mathf.Sin(x * 2.3f * _flowSign - t * 11f + row * 1.3f) * left;
                    _points[c * Rows + row] = new Vector3(x, _ground[c] - 0.3f + (high + 0.3f) * up, -Mathf.Cos(turn) * wide + ripple);
                }
            }

            _mesh.vertices = _points;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }

        void Spray()
        {
            _sprayTimer += Time.deltaTime;
            Material debris = ShardBurst.DefaultMaterial;
            if (_sprayTimer < 0.14f || debris == null || !Closed)
            {
                return;
            }

            _sprayTimer = 0f;
            float along = Random.value;
            float ground = _ground[Mathf.Clamp(Mathf.RoundToInt(along * (_ground.Length - 1)), 0, _ground.Length - 1)];
            Vector3 at = transform.TransformPoint(new Vector3(Mathf.Lerp(_from, _to, along), ground + _height, Random.Range(-_depth * 0.35f, _depth * 0.35f)));
            ShardBurst.Spawn(debris, at, (transform.right * _flowSign + Vector3.up * 0.45f).normalized, Foam, Torrent, 4, 4.2f, 0.12f);
        }

        void PushPlayers()
        {
            if (_joinManager == null || Time.deltaTime <= 1e-6f)
            {
                return;
            }

            float halfD = _depth * 0.58f;
            Vector3 flowWorld = transform.right * _flowSign;
            Vector3 backWorld = -transform.forward;

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    _edgePinTime.Remove(player);
                    _tossRemaining.Remove(player);
                    continue;
                }

                // Active wave-crest toss carries a player who hit the seaward lip cleanly over the 0.92 m rail into deep water.
                if (_tossRemaining.TryGetValue(player, out float rem) && rem > 0f)
                {
                    float step = Mathf.Min(rem, Time.deltaTime);
                    rem -= step;
                    CharacterController cc = player.GetComponent<CharacterController>();
                    if (cc != null && cc.enabled)
                    {
                        float tNorm = 1f - rem / 0.36f;
                        // Strong upward crest arc in the first half to overcome gravity and clear the 0.92 m parapet,
                        // followed by a brisk outward waterfall throw past the shore rocks into the deep ocean below.
                        float upSpeed = tNorm < 0.50f ? 12.5f : 1.0f;
                        Vector3 arc = (Vector3.up * upSpeed + flowWorld * 23.5f) * step;
                        cc.Move(arc);
                    }

                    if (rem <= 0f)
                    {
                        _tossRemaining.Remove(player);
                    }
                    else
                    {
                        _tossRemaining[player] = rem;
                    }

                    continue;
                }

                Vector3 local = transform.InverseTransformPoint(player.transform.position);
                if (!Closed || local.x < _from || local.x > _to || Mathf.Abs(local.z) > halfD || local.y < -1.2f || local.y > 3f)
                {
                    _edgePinTime.Remove(player);
                    continue;
                }

                PushesApplied++;
                Vector3 before = player.transform.position;
                Vector3 push = (flowWorld * _lateralPushSpeed + backWorld * _backPushSpeed) * Time.deltaTime;
                player.Shove(push);
                float movedFlow = Vector3.Dot(player.transform.position - before, flowWorld);
                float expectedFlow = _lateralPushSpeed * Time.deltaTime;
                SoundPlayer.PlayCue(lib => lib.TideDraw, volume: 0.65f, pitchJitter: 0.05f, cooldown: 0.35f, worldPos: player.transform.position);

                // When the torrent pins a grounded player against the seaward lip (SL_Rail), crest upward & wash them right off the edge!
                bool nearSeaLip = local.x * _flowSign >= _width * 0.20f;
                bool blockedByLip = movedFlow < expectedFlow * 0.45f;
                if (nearSeaLip && blockedByLip)
                {
                    float pinned = (_edgePinTime.TryGetValue(player, out float prev) ? prev : 0f) + Time.deltaTime;
                    _edgePinTime[player] = pinned;
                    if (pinned >= 0.05f)
                    {
                        _edgePinTime.Remove(player);
                        _tossRemaining[player] = 0.36f;
                        WashedOverEdge++;
                        SoundPlayer.PlayCue(lib => lib.Surge, volume: 0.9f, pitchJitter: 0.04f, cooldown: 0.15f, worldPos: player.transform.position);
                        Material debris = ShardBurst.DefaultMaterial;
                        if (debris != null)
                        {
                            ShardBurst.Spawn(debris, player.transform.position + Vector3.up * 0.5f, (flowWorld + Vector3.up * 0.7f).normalized, Foam, Torrent, 16, 6.2f, 0.16f);
                        }
                    }
                }
                else
                {
                    _edgePinTime.Remove(player);
                }
            }
        }
    }
}
