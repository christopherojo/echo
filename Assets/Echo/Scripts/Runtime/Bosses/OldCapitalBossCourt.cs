using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The grand final court atop the crown's isle in the Old Capital.
    /// Stepping across the hall threshold awakens the Lantern Keeper, dims the ring of lamps from warm amber to deep violet,
    /// and upon his defeat rekindles every lamp warm again and opens the Step of Choice finale beyond.
    /// </summary>
    public sealed class OldCapitalBossCourt : BossGround
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int StrengthId = Shader.PropertyToID("_Strength");

        [SerializeField] LanternKeeper _keeper;
        [SerializeField] BossCrownDrop _crownDrop;
        [SerializeField] SmallLight[] _hallLamps = new SmallLight[0];
        [SerializeField] Renderer[] _hallFlameRenderers = new Renderer[0];
        [SerializeField] Color _warmLampColor = new Color(2.4f, 1.65f, 0.72f);
        [SerializeField] Color _phase1LampColor = new Color(1.9f, 1.05f, 2.25f);
        [SerializeField] Color _phase2VioletColor = new Color(1.35f, 0.48f, 2.75f);
        [SerializeField] Color _victoryGoldColor = new Color(2.75f, 2.15f, 0.85f);

        MaterialPropertyBlock _flameBlock;
        bool _crownSpawned;
        int _appliedMood = -1;

        public LanternKeeper Keeper => _keeper;
        public BossCrownDrop CrownDrop => _crownDrop;
        public int PhysicalLanternCount => _hallFlameRenderers != null ? _hallFlameRenderers.Length : 0;

        protected override Vector3 Middle => _keeper != null ? _keeper.Middle : transform.position;
        protected override bool IsBeaten => _keeper != null && _keeper.IsDefeated && (_crownDrop == null || _crownDrop.IsCollected);
        protected override string BossTitle => "THE LANTERN KEEPER";
        protected override Transform BossFocus => _keeper != null ? _keeper.transform : null;
        protected override string Hint => _crownSpawned && _crownDrop != null && !_crownDrop.IsCollected
            ? "Claim the Final Crown Piece to step onto the Step of Choice."
            : "";

        protected override bool IsInside(Vector3 position)
        {
            Vector3 mid = Middle;
            float radius = _keeper != null ? _keeper.Radius : 17.5f;
            return new Vector2(position.x - mid.x, position.z - mid.z).magnitude < radius + 0.5f;
        }

        protected override void Awake()
        {
            base.Awake();
            _flameBlock = new MaterialPropertyBlock();
            ApplyLanternMood(0);
        }

        protected override void StartFight()
        {
            _crownSpawned = false;
            _crownDrop?.ResetDrop();
            ApplyLanternMood(1);
            _keeper?.Begin();
        }

        protected override void ResetFight()
        {
            _crownSpawned = false;
            _crownDrop?.ResetDrop();
            ApplyLanternMood(0);
            _keeper?.ResetFight();
        }

        void LateUpdate()
        {
            if (!_crownSpawned && _keeper != null && _keeper.IsDefeated)
            {
                _crownSpawned = true;
                ApplyLanternMood(3);
                _crownDrop?.Reveal(Middle);
            }
            else if (State == CourtState.Fighting && _keeper != null && _keeper.Brain != null)
            {
                ApplyLanternMood(_keeper.Brain.Stage >= 2 ? 2 : 1);
            }
            else if (State == CourtState.Won)
            {
                ApplyLanternMood(3);
            }
        }

        /// <summary>
        /// Shifts all 15 physical Grand Hall lantern flame cores + local lights:
        /// 0 = warm amber, 1 = Phase 1 dusk violet-gold, 2 = Phase 2 abyssal violet, 3 = radiant victory gold.
        /// </summary>
        void ApplyLanternMood(int mood)
        {
            if (_appliedMood == mood)
            {
                return;
            }

            _appliedMood = mood;
            (Color lightCol, Color coreCol, float strength) = mood switch
            {
                1 => (_phase1LampColor, new Color(0.84f, 0.56f, 1f, 1f), 2.0f),
                2 => (_phase2VioletColor, new Color(0.62f, 0.28f, 1f, 1f), 2.8f),
                3 => (_victoryGoldColor, new Color(1f, 0.88f, 0.42f, 1f), 2.6f),
                _ => (_warmLampColor, new Color(1f, 0.74f, 0.30f, 1f), 1.9f),
            };

            for (int i = 0; i < _hallLamps.Length; i++)
            {
                if (_hallLamps[i] != null)
                {
                    _hallLamps[i].SetColor(lightCol);
                }
            }

            if (_flameBlock == null)
            {
                _flameBlock = new MaterialPropertyBlock();
            }

            for (int i = 0; i < _hallFlameRenderers.Length; i++)
            {
                Renderer r = _hallFlameRenderers[i];
                if (r == null)
                {
                    continue;
                }

                r.GetPropertyBlock(_flameBlock);
                _flameBlock.SetColor(BaseColorId, coreCol);
                _flameBlock.SetFloat(StrengthId, strength);
                r.SetPropertyBlock(_flameBlock);
            }
        }
    }
}
