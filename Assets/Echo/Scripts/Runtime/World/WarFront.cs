using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The First War Front: two remembered formations charge across their own strips of the road on a fixed cycle
    /// (<see cref="ChargeBand"/>). The ranks heave up their spears, level them and coil before any motion, while arrows
    /// light across their strip the way they will run; only a formation that is moving can hit, once per player per charge;
    /// the ground between the strips is always safe. No gates. Once every living player is past <see cref="_endZ"/> (the
    /// Silent Road), the memory ends. The clock stands still until an arriving party has control.
    /// </summary>
    public sealed class WarFront : MonoBehaviour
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

            [Tooltip("Arrows on the ground, in the order they light up.")]
            public Renderer[] Arrows = new Renderer[0];
        }

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Strip[] _strips = new Strip[0];
        [Min(0.1f)] [SerializeField] float _cycle = 4.8f;
        [Min(0f)] [SerializeField] float _warning = 1.2f;
        [Min(0.1f)] [SerializeField] float _cross = 1.6f;

        [Tooltip("The formation's size along X (m).")]
        [Min(0.1f)] [SerializeField] float _formationWidth = 2.4f;

        [SerializeField] float _damage = 15f;
        [SerializeField] float _knockback = 7f;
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
        float _time;
        readonly HashSet<(int strip, int player, int cycle)> _struck = new HashSet<(int, int, int)>();

        public IReadOnlyList<ChargeBand> Bands => _bands;
        public float Time => _time;
        public bool Ended { get; private set; }
        public int HitsDealt { get; private set; }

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
            }

            for (int i = 0; i < _strips.Length; i++)
            {
                Strip s = _strips[i];
                _bands[i] = new ChargeBand(s.Z, s.Depth, s.FromX, s.ToX, s.Delay, _cycle, _warning, _cross, _formationWidth);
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
                    _spearGlints[i] = StarFlash.Create(transform, _glintFallback, StarHue.Gold);
                }
            }

            Present();
        }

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
            if (GamePause.IsPaused || StageTravel.IsTravelling || (Ended && _sinceEnd > 1f))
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
                        player.ReceiveHit(new IncomingHit(_damage, new Vector3(direction, 0f, 0f), _knockback));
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

        void Present()
        {
            float left = Ended ? 1f - Mathf.Clamp01(_sinceEnd / 0.8f) : 1f;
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
                float past = t - (_warning + _cross);
                ChargePhase phase = band.PhaseAt(_time);
                ChargePhase prev = _prevPhase[i];
                _prevPhase[i] = phase;
                bool gold = strip.Formation != null && strip.Formation.name.Contains("Gold");
                Color army = gold ? GoldTint : TideTint;
                ShowArrows(strip, t, left);
                if (strip.Formation == null)
                {
                    continue;
                }

                float way = Mathf.Sign(band.ToX - band.FromX);
                if (phase == ChargePhase.Warning && prev != ChargePhase.Warning && !Ended)
                {
                    _materialized[i] = true;
                    _dissolved[i] = false;
                    SoundPlayer.PlayCue(lib => lib.SpearBrace, volume: 0.72f, pitchJitter: 0.04f, cooldown: 0.08f, worldPos: new Vector3(band.FromX, strip.Formation.position.y, band.Z));
                    if (debris != null)
                    {
                        ShardBurst.Spawn(debris, new Vector3(band.FromX, strip.Formation.position.y + 0.85f, band.Z), Vector3.up, EchoViolet, army, 18, 4.8f, 0.16f);
                    }
                }
                else if (phase == ChargePhase.Crossing && prev != ChargePhase.Crossing && !Ended)
                {
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: new Vector3(band.FromX, strip.Formation.position.y, band.Z));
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

                float speed = (band.ToX - band.FromX) / _cross;
                float run = Mathf.Max(0f, t - _warning);
                Vector3 formationPos = new Vector3(band.FormationX(_time) + speed * Mathf.Max(0f, past), strip.Formation.position.y, strip.Z);
                strip.Formation.position = formationPos;

                // Crisp spear-tip glint during the final 0.35 s of Warning.
                if (glint != null)
                {
                    if (!Ended && t >= _warning - 0.35f && t < _warning)
                    {
                        float p = Mathf.Clamp01((t - (_warning - 0.35f)) / 0.35f);
                        float pulse = Mathf.Sin(p * Mathf.PI);
                        glint.Show(formationPos + new Vector3(way * (_formationWidth * 0.65f), 1.35f, 0f), 0.72f * pulse, p * 140f, pulse * left);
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
                        _posers[i][k].Pose(_ready, _ready.length * Mathf.Clamp01((t - 0.03f * k) / (_warning - 0.03f * k)));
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

        /// <summary>Lights the arrows one after another through the warning; they go out behind the charge.</summary>
        void ShowArrows(Strip strip, float t, float left)
        {
            for (int k = 0; k < strip.Arrows.Length; k++)
            {
                float place = (k + 0.5f) / strip.Arrows.Length;
                float lit = Mathf.Clamp01((t / _warning - place * 0.75f) * 8f);
                float passed = Mathf.Clamp01(((t - _warning) / _cross - place) * 8f);
                float glow = t < 0f ? 0f : lit * (1f - passed) * left;
                strip.Arrows[k].enabled = glow > 0.01f;
                _block.Clear();
                _block.SetFloat(FadeId, glow);
                strip.Arrows[k].SetPropertyBlock(_block);
            }
        }
    }
}
