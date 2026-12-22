using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// Light pink patches on the ground showing where a melee enemy's or the Bulwark's attack will hit: faint during the
    /// wind-up, stronger while the hit is live. Built from the same config values the hit checks use, so they always
    /// match. Flat, because a box as tall as the attack hides the swing itself.
    /// </summary>
    public sealed partial class Enemy
    {
        static readonly Color ZoneWindupColor = new Color(1f, 0.72f, 0.85f, 0.22f);
        static readonly Color ZoneLiveColor = new Color(1f, 0.6f, 0.8f, 0.5f);

        MeshRenderer _strikeZone;
        MeshRenderer _chargeZone;
        MaterialPropertyBlock _zoneBlock;

        void CreateAttackZones()
        {
            if (_attackZoneMaterial == null)
            {
                return;
            }

            _zoneBlock = new MaterialPropertyBlock();
            switch (_config)
            {
                case MeleeEnemyConfig melee:
                    _strikeZone = CreateZone("Strike Zone", melee.HitboxCenter, melee.HitboxSize);
                    break;
                case BossConfig boss:
                    _strikeZone = CreateZone("Sweep Zone", boss.SweepHitboxCenter, boss.SweepHitboxSize);
                    _chargeZone = CreateZone("Charge Zone", boss.ChargeHitboxCenter, boss.ChargeHitboxSize);
                    break;
            }
        }

        MeshRenderer CreateZone(string zoneName, Vector3 center, Vector3 size)
        {
            GameObject zone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            zone.name = zoneName;
            Destroy(zone.GetComponent<Collider>());
            zone.transform.SetParent(transform, false);
            LayZone(zone.transform, center, size);
            var renderer = zone.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _attackZoneMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            zone.SetActive(false);
            return renderer;
        }

        /// <summary>The hit box's footprint, just clear of the ground.</summary>
        static void LayZone(Transform zone, Vector3 center, Vector3 size)
        {
            zone.localPosition = new Vector3(center.x, 0.04f, center.z);
            zone.localScale = new Vector3(size.x, 0.02f, size.z);
        }

        /// <summary>0 = hidden, 1 = winding up, 2 = live.</summary>
        int StrikeZoneStage
        {
            get
            {
                if (_melee != null)
                {
                    return _melee.State == MeleeState.Windup ? 1 : _melee.State == MeleeState.Strike ? 2 : 0;
                }

                if (_boss != null)
                {
                    return _boss.State == BossState.SweepWindup ? 1 : _boss.State == BossState.Sweep ? 2 : 0;
                }

                return 0;
            }
        }

        int ChargeZoneStage => _boss == null ? 0
            : _boss.State == BossState.ChargeWindup ? 1
            : _boss.State == BossState.Charge ? 2 : 0;

        void UpdateAttackZones()
        {
            if (_melee != null && _strikeZone != null && _melee.IsAttacking)
            {
                MeleeAttack attack = ((MeleeEnemyConfig)_config).Attack(_melee.Attack);
                LayZone(_strikeZone.transform, attack.HitboxCenter, attack.HitboxSize);
            }

            ShowZone(_strikeZone, StrikeZoneStage);
            ShowZone(_chargeZone, ChargeZoneStage);
        }

        void ShowZone(MeshRenderer zone, int stage)
        {
            if (zone == null)
            {
                return;
            }

            zone.gameObject.SetActive(stage > 0);
            if (stage > 0)
            {
                _zoneBlock.SetColor(BaseColorId, stage == 2 ? ZoneLiveColor : ZoneWindupColor);
                zone.SetPropertyBlock(_zoneBlock);
            }
        }

        void HideAttackZones()
        {
            ShowZone(_strikeZone, 0);
            ShowZone(_chargeZone, 0);
        }

        /// <summary>The attack-zone patch for the strike (melee) or sweep (boss); null if the enemy has none.</summary>
        public GameObject StrikeZone => _strikeZone != null ? _strikeZone.gameObject : null;
    }
}
