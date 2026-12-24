using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Lethal deep ocean hazard beneath coastal cliffs and quays (PT-25): any living player who jumps or falls
    /// into the deep sea below <see cref="_waterSurfaceY"/> triggers a dramatic splash and drowns immediately.
    /// Supports distinct sea levels by Z band (e.g. WarFront high cliffs vs. Saltcoast lower cove sea).
    /// </summary>
    public sealed class OceanWaterHazard : MonoBehaviour
    {
        static readonly Color Foam = new Color(0.92f, 0.98f, 1f);
        static readonly Color Turquoise = new Color(0.24f, 0.72f, 0.78f);

        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Players north of SplitZ drown below SaltcoastWaterY; south of SplitZ drown below WarFrontWaterY.")]
        [SerializeField] float _splitZ = 307f;

        [SerializeField] float _warFrontWaterY = -3.8f;
        [SerializeField] float _saltcoastWaterY = -1.35f;

        [Tooltip("Damage dealt on deep-ocean plunge (>= max health kills immediately).")]
        [SerializeField] float _drownDamage = 1000f;

        readonly HashSet<PlayerController> _drownedThisFall = new HashSet<PlayerController>();

        /// <summary>Total deep-ocean drownings recorded so far (for tests).</summary>
        public int Drownings { get; private set; }

        void Update()
        {
            if (GamePause.IsPaused || StageTravel.IsTravelling || _joinManager == null)
            {
                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null)
                {
                    continue;
                }

                if (player.IsDead)
                {
                    continue;
                }

                Vector3 pos = player.transform.position;
                float surfaceY = pos.z >= _splitZ ? _saltcoastWaterY : _warFrontWaterY;
                if (pos.y > surfaceY + 0.5f)
                {
                    _drownedThisFall.Remove(player);
                    continue;
                }

                if (pos.y <= surfaceY && _drownedThisFall.Add(player))
                {
                    Drown(player, pos);
                }
            }
        }

        void Drown(PlayerController player, Vector3 pos)
        {
            Drownings++;
            SoundPlayer.PlayCue(lib => lib.Breach, volume: 0.92f, pitchJitter: 0.04f, cooldown: 0.1f, worldPos: pos);
            Material debris = ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, pos + Vector3.up * 0.3f, Vector3.up, Foam, Turquoise, 28, 7.5f, 0.22f);
            }

            FloatingText.Spawn(pos + Vector3.up * 1.4f, "SWEPT UNDER", Turquoise);
            player.ReceiveHit(new IncomingHit(_drownDamage, Vector3.up, 0f));
        }
    }
}
