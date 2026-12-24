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
        [SerializeField] LanternKeeper _keeper;
        [SerializeField] BossCrownDrop _crownDrop;
        [SerializeField] SmallLight[] _hallLamps = new SmallLight[0];
        [SerializeField] Color _warmLampColor = new Color(2.4f, 1.65f, 0.72f);
        [SerializeField] Color _violetLampColor = new Color(1.65f, 0.75f, 2.55f);

        bool _crownSpawned;

        public LanternKeeper Keeper => _keeper;
        public BossCrownDrop CrownDrop => _crownDrop;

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

        protected override void StartFight()
        {
            _crownSpawned = false;
            _crownDrop?.ResetDrop();
            SetLampColor(_violetLampColor);
            _keeper?.Begin();
        }

        protected override void ResetFight()
        {
            _crownSpawned = false;
            _crownDrop?.ResetDrop();
            SetLampColor(_warmLampColor);
            _keeper?.ResetFight();
        }

        void LateUpdate()
        {
            if (!_crownSpawned && _keeper != null && _keeper.IsDefeated)
            {
                _crownSpawned = true;
                SetLampColor(_warmLampColor);
                _crownDrop?.Reveal(Middle);
            }

            if (State == CourtState.Won)
            {
                SetLampColor(_warmLampColor);
            }
        }

        void SetLampColor(Color target)
        {
            for (int i = 0; i < _hallLamps.Length; i++)
            {
                if (_hallLamps[i] != null)
                {
                    _hallLamps[i].SetColor(target);
                }
            }
        }
    }
}
