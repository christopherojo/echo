using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The First War Front: remembered ranks charge across their own strips of the road on a fixed cycle
    /// (<see cref="ChargeBand"/>). A rank heaves up its spears, levels them and coils before any motion, with a gleam on the
    /// spears at the end; only a rank that is moving can hit, once per player per charge. Between the strips archers shoot
    /// (<see cref="ArcherLine"/>), and in the gate the two armies fight in the way (<see cref="MeleeKnot"/>). Once every
    /// living player is past <see cref="_endZ"/> (the Silent Road), the memory ends. The clock stands still until an
    /// arriving party has control. How loud all of it is goes by how near the party has come (<see cref="BattleHearing"/>).
    /// </summary>
    public sealed class WarFront : MonoBehaviour, IStageWork, IRiddle
    {
        [System.Serializable]
        public sealed class Strip
        {
            public float Z = 238f;
            public float Depth = 3f;
            public float FromX = 5f;
            public float ToX = 21f;
            public float Delay;

            [Tooltip("The formation (moved along X) and the soldiers in it.")]
            public Transform Formation;

            public Animator[] Soldiers = new Animator[0];
        }

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] WarFrontConfig _config;
        [SerializeField] Strip[] _strips = new Strip[0];
        [SerializeField] float _playerRadius = 0.4f;

        [Tooltip("The memory ends once every living player is past this Z.")]
        [SerializeField] float _endZ = 261f;

        [Header("Look")]
        [Tooltip("The warning: spear up, levelled, a coil back and the first push. Fitted to the warning's length.")]
        [SerializeField] AnimationClip _ready;

        [Tooltip("The run, one loop.")]
        [SerializeField] AnimationClip _charge;

        [Tooltip("Ground covered by one loop of the run (m).")]
        [Min(0.1f)] [SerializeField] float _stride = 4.4f;

        [Tooltip("They appear in this time at the start of the warning (s).")]
        [Min(0.01f)] [SerializeField] float _appear = 0.3f;

        [Tooltip("After crossing they run on, harmless, while they fade for this long (s).")]
        [Min(0.01f)] [SerializeField] float _vanish = 0.35f;

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly Color GoldTint = new Color(1f, 0.82f, 0.38f);
        static readonly Color TideTint = new Color(0.45f, 0.72f, 1f);
        static readonly Color EchoViolet = new Color(0.68f, 0.44f, 1f);

        ClipPoser[][] _posers;
        Renderer[][] _bodies;
        Vector3[][] _soldierRestLocal;
        ChargePhase[] _prevPhase;
        bool[] _materialized;
        bool[] _dissolved;
        StarFlash[] _spearGlints;
        DustCloud _dust;
        Material _glintFallback;
        float _dustTimer;
        MaterialPropertyBlock _block;
        float _sinceEnd;
        ChargeBand[] _bands;
        Rect _field;
        float _time;
        readonly HashSet<(int strip, int player, int cycle)> _struck = new HashSet<(int, int, int)>();

        public IReadOnlyList<ChargeBand> Bands => _bands;
        public float Time => _time;
        public bool Ended { get; private set; }

        /// <summary>1 while the memory lasts; fades to 0 once it has ended.</summary>
        public float Left => Ended ? 1f - Mathf.Clamp01(_sinceEnd / 0.8f) : 1f;

        /// <summary>The front stands still: paused, or its party isn't here yet.</summary>
        public static bool Waits => GamePause.IsPaused || StageTravel.IsTravelling;

        public int HitsDealt { get; private set; }

        /// <summary>How loud the battle is for whoever is nearest to it: 0 far off, 1 at its edge. All its sounds go by this.</summary>
        public float Loudness { get; private set; }

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _posers = new ClipPoser[_strips.Length][];
            _bodies = new Renderer[_strips.Length][];
            _soldierRestLocal = new Vector3[_strips.Length][];
            _prevPhase = new ChargePhase[_strips.Length];
            _materialized = new bool[_strips.Length];
            _dissolved = new bool[_strips.Length];
            _spearGlints = new StarFlash[_strips.Length];
            _bands = new ChargeBand[_strips.Length];
            Material debris = ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                _dust = new DustCloud(transform, debris, new Color(0.9f, 0.84f, 0.78f), new Color(0.65f, 0.58f, 0.7f), 160);
            }

            Shader glow = Shader.Find("Echo/Glow") ?? Shader.Find("Sprites/Default");
            if (glow != null)
            {
                _glintFallback = new Material(glow) { name = "WarFront Glint", hideFlags = HideFlags.DontSave };
                StarFlash.SeeThrough(_glintFallback);
            }

            float south = _endZ, west = float.MaxValue, east = float.MinValue;
            foreach (Strip strip in _strips)
            {
                south = Mathf.Min(south, strip.Z - strip.Depth * 0.5f);
                west = Mathf.Min(west, Mathf.Min(strip.FromX, strip.ToX));
                east = Mathf.Max(east, Mathf.Max(strip.FromX, strip.ToX));
            }

            _field = Rect.MinMaxRect(west, south, east, _endZ);
            for (int i = 0; i < _strips.Length; i++)
            {
                Strip s = _strips[i];
                _bands[i] = new ChargeBand(s.Z, s.Depth, s.FromX, s.ToX, s.Delay, _config.Cycle, _config.Warning, _config.Cross, _config.FormationWidth);
                _prevPhase[i] = ChargePhase.Waiting;
                _posers[i] = new ClipPoser[s.Soldiers.Length];
                _soldierRestLocal[i] = new Vector3[s.Soldiers.Length];
                for (int k = 0; k < s.Soldiers.Length; k++)
                {
                    _posers[i][k] = new ClipPoser(s.Soldiers[k], $"{name} {i} {k}");
                    if (s.Soldiers[k] != null)
                    {
                        _soldierRestLocal[i][k] = s.Soldiers[k].transform.localPosition;
                    }
                }

                _bodies[i] = s.Formation != null ? s.Formation.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
                if (_glintFallback != null && s.Formation != null)
                {
                    _spearGlints[i] = StarFlash.Create(transform, _glintFallback, StarHue.Pale); // can't be parried
                }
            }

            Present();
        }

        public int Done => Ended ? 1 : 0;

        public void SetDone(int done)
        {
            Ended = true;
            _sinceEnd = 2f;
            Present();
        }

        public bool IsSolved => Ended;

        /// <summary>The first strip that has to be crossed.</summary>
        public Vector3 Place
        {
            get
            {
                float ground = _strips.Length > 0 && _strips[0].Formation != null ? _strips[0].Formation.position.y : transform.position.y;
                return new Vector3(_field.center.x, ground, _field.yMin);
            }
        }

        /// <summary>The memory ends as when everybody is across: the ranks fade, and nothing hits any more.</summary>
        public void Solve() => Ended = true;

        void OnDestroy()
        {
            foreach (ClipPoser[] rank in _posers)
            {
                foreach (ClipPoser poser in rank)
                {
                    poser.Destroy();
                }
            }
        }

        void Update()
        {
            if (Waits || (Ended && _sinceEnd > 1f))
            {
                return;
            }

            if (Ended)
            {
                // The last ranks run out and fade; nothing hits any more.
                _time += UnityEngine.Time.deltaTime;
                _sinceEnd += UnityEngine.Time.deltaTime;
                Present();
                return;
            }

            _time += UnityEngine.Time.deltaTime;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Listen(players);
            bool anyoneBefore = false;
            bool anyoneAlive = false;
            for (int p = 0; p < players.Count; p++)
            {
                PlayerController player = players[p];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 position = player.transform.position;
                anyoneAlive = true;
                anyoneBefore |= position.z < _endZ;
                for (int i = 0; i < _bands.Length; i++)
                {
                    ChargeBand band = _bands[i];
                    var key = (i, player.GetInstanceID(), band.CycleIndex(_time));
                    if (band.Strikes(_time, position, _playerRadius) && _struck.Add(key))
                    {
                        HitsDealt++;
                        float direction = Mathf.Sign(band.ToX - band.FromX);
                        SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.9f, pitchJitter: 0.04f, cooldown: 0.04f, worldPos: position);
                        SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.65f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: position);
                        Material debris = ShardBurst.DefaultMaterial;
                        if (debris != null)
                        {
                            bool gold = _strips[i].Formation != null && _strips[i].Formation.name.Contains("Gold");
                            Color army = gold ? GoldTint : TideTint;
                            ShardBurst.Spawn(debris, position + Vector3.up * 1.1f, new Vector3(direction, 0.45f, 0f), army, Color.white, 16, 6.2f, 0.14f);
                        }

                        CameraShake.Add(0.32f);
                        player.ReceiveHit(new IncomingHit(_config.RankDamage, new Vector3(direction, 0f, 0f), _config.RankKnockback));
                    }
                }
            }

            // A wipe is not a crossing: the dead come back before the front.
            if (anyoneAlive && !anyoneBefore)
            {
                Ended = true;
            }

            Present();
        }

        void Listen(IReadOnlyList<PlayerController> players)
        {
            float nearest = float.MaxValue;
            foreach (PlayerController player in players)
            {
                if (player != null && !player.IsDead)
                {
                    Vector3 at = player.transform.position;
                    nearest = Mathf.Min(nearest, BattleHearing.Distance(_field, new Vector2(at.x, at.z)));
                }
            }

            if (nearest < float.MaxValue)
            {
                Loudness = BattleHearing.Loudness(nearest, _config.HearFull, _config.HearFrom);
            }
        }

        void Present()
        {
            float left = Left;
            float warning = _config.Warning;
            _dustTimer += UnityEngine.Time.deltaTime;
            bool emitDust = _dustTimer >= 0.07f;
            if (emitDust)
            {
                _dustTimer = 0f;
            }

            Material debris = ShardBurst.DefaultMaterial;
            for (int i = 0; i < _strips.Length; i++)
            {
                Strip strip = _strips[i];
                ChargeBand band = _bands[i];
                float t = band.CycleTime(_time);
                float past = t - (warning + _config.Cross);
                ChargePhase phase = band.PhaseAt(_time);
                ChargePhase prev = _prevPhase[i];
                _prevPhase[i] = phase;
                bool gold = strip.Formation != null && strip.Formation.name.Contains("Gold");
                Color army = gold ? GoldTint : TideTint;
                if (strip.Formation == null)
                {
                    continue;
                }

                float way = Mathf.Sign(band.ToX - band.FromX);
                if (phase == ChargePhase.Warning && prev != ChargePhase.Warning && !Ended)
                {
                    _materialized[i] = true;
                    _dissolved[i] = false;
                    if (Loudness > 0f)
                    {
                        SoundPlayer.PlayCue(lib => lib.SpearBrace, volume: 0.95f * Loudness, pitchJitter: 0.04f, cooldown: 0.08f, worldPos: new Vector3(band.FromX, strip.Formation.position.y, band.Z), rank: Loudness >= 1f ? SoundRank.Warning : SoundRank.Small);
                    }

                    if (debris != null)
                    {
                        ShardBurst.Spawn(debris, new Vector3(band.FromX, strip.Formation.position.y + 0.85f, band.Z), Vector3.up, EchoViolet, army, 18, 4.8f, 0.16f);
                    }
                }
                else if (phase == ChargePhase.Crossing && prev != ChargePhase.Crossing && !Ended && Loudness > 0f)
                {
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.8f * Loudness, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: new Vector3(band.FromX, strip.Formation.position.y, band.Z));
                }

                float fade = left * Mathf.Clamp01(t / _appear) * (1f - Mathf.Clamp01(past / _vanish));
                bool shown = t >= 0f && past < _vanish && left > 0f;
                if (!shown && _materialized[i] && !_dissolved[i])
                {
                    _dissolved[i] = true;
                    if (debris != null)
                    {
                        ShardBurst.Spawn(debris, new Vector3(band.ToX, strip.Formation.position.y + 0.85f, band.Z), Vector3.up, EchoViolet, army, 18, 4.6f, 0.15f);
                    }
                }

                strip.Formation.gameObject.SetActive(shown);
                StarFlash glint = _spearGlints[i];
                if (!shown)
                {
                    glint?.Hide();
                    continue;
                }

                float speed = (band.ToX - band.FromX) / _config.Cross;
                float run = Mathf.Max(0f, t - warning);
                Vector3 formationPos = new Vector3(band.FormationX(_time) + speed * Mathf.Max(0f, past), strip.Formation.position.y, strip.Z);
                strip.Formation.position = formationPos;

                // Crisp spear-tip glint during the final 0.35 s of Warning.
                if (glint != null)
                {
                    if (!Ended && t >= warning - 0.35f && t < warning)
                    {
                        float p = Mathf.Clamp01((t - (warning - 0.35f)) / 0.35f);
                        float pulse = Mathf.Sin(p * Mathf.PI);
                        glint.Show(formationPos + new Vector3(way * (_config.FormationWidth * 0.65f), 1.35f, 0f), 0.72f * pulse, p * 140f, pulse * left);
                    }
                    else
                    {
                        glint.Hide();
                    }
                }

                if (emitDust && !Ended && phase == ChargePhase.Crossing && _dust != null)
                {
                    for (int d = 0; d < 2; d++)
                    {
                        float dz = UnityEngine.Random.Range(-band.Depth * 0.38f, band.Depth * 0.38f);
                        Vector3 at = formationPos + new Vector3(-way * 0.35f, 0.08f, dz);
                        _dust.Throw(at, at + new Vector3(-way * UnityEngine.Random.Range(0.7f, 1.4f), UnityEngine.Random.Range(0.12f, 0.32f), UnityEngine.Random.Range(-0.25f, 0.25f)), 0.48f, 0.6f);
                    }
                }

                for (int k = 0; k < _posers[i].Length; k++)
                {
                    if (run <= 0f && _ready != null)
                    {
                        // Not quite in step, but all of them set before the first one moves.
                        _posers[i][k].Pose(_ready, _ready.length * Mathf.Clamp01((t - 0.03f * k) / (warning - 0.03f * k)));
                    }
                    else if (_charge != null)
                    {
                        float loops = Mathf.Abs(speed) * run / _stride + 0.21f * k;
                        _posers[i][k].Pose(_charge, _charge.length * Mathf.Repeat(loops, 1f));
                    }

                    // Subtle per-soldier local surge/bob (±0.08 m max) so ranks feel alive without breaking hitbox bounds.
                    Animator soldier = strip.Soldiers[k];
                    if (soldier != null)
                    {
                        float surge = run > 0f ? Mathf.Sin(run * 7.5f + k * 1.37f) * 0.08f : Mathf.Sin(t * 5f + k * 1.1f) * 0.03f;
                        float bob = run > 0f ? Mathf.Abs(Mathf.Sin(run * 9.5f + k * 0.9f)) * 0.04f : 0f;
                        soldier.transform.localPosition = _soldierRestLocal[i][k] + new Vector3(way * surge, bob, 0f);
                    }
                }

                _block.Clear();
                _block.SetFloat(FadeId, fade);
                foreach (Renderer body in _bodies[i])
                {
                    body.SetPropertyBlock(_block);
                }
            }
        }
    }
}
