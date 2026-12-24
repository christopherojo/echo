using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Echoes
{
    /// <summary>
    /// Gives a player who stands at it with no echo charge one more, so a puzzle can always be tried again without a fight.
    /// Displays an animated floating glowing purple Echo Essence orb hovering above the basin (PT-26) so players immediately
    /// read that it recharges Echoes.
    /// </summary>
    [ExecuteAlways]
    public sealed class EchoSpring : MonoBehaviour
    {
        static readonly int RimStrengthId = Shader.PropertyToID("_RimStrength");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color EssenceViolet = new Color(0.68f, 0.34f, 1f);
        static readonly Color EssencePale = new Color(0.95f, 0.82f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TideLockConfig _config;
        [SerializeField] Transform _essenceOrb;
        [SerializeField] Transform _essenceOrbit;
        [SerializeField] Renderer _essenceCore;
        [SerializeField] Renderer _essenceRing;
        [SerializeField] Light _essenceLight;

        MaterialPropertyBlock _coreBlock;
        MaterialPropertyBlock _ringBlock;
        Vector3 _orbRestLocal;
        bool _hasOrbRest;
        float _flare;

        void Awake()
        {
            if (_essenceOrb != null)
            {
                _orbRestLocal = _essenceOrb.localPosition;
                _hasOrbRest = true;
            }

            ApplyCrystalVisuals(2.5f);
        }

        void OnEnable() => ApplyCrystalVisuals(2.5f);

        void ApplyCrystalVisuals(float rimStrength)
        {
            if (_essenceCore != null)
            {
                if (_coreBlock == null)
                {
                    _coreBlock = new MaterialPropertyBlock();
                }

                _coreBlock.SetFloat(RimStrengthId, rimStrength);
                _coreBlock.SetFloat(AlphaId, 0.88f);
                _essenceCore.SetPropertyBlock(_coreBlock);
            }

            if (_essenceRing != null)
            {
                if (_ringBlock == null)
                {
                    _ringBlock = new MaterialPropertyBlock();
                }

                _ringBlock.SetFloat(RimStrengthId, rimStrength * 0.85f);
                _ringBlock.SetFloat(AlphaId, 0.42f);
                _essenceRing.SetPropertyBlock(_ringBlock);
            }
        }

        void Update()
        {
            if (!Application.isPlaying)
            {
                ApplyCrystalVisuals(2.5f);
                return;
            }

            if (GamePause.IsPaused)
            {
                return;
            }

            bool anyoneEmptyNearby = false;
            if (_joinManager != null && _config != null)
            {
                foreach (PlayerController player in _joinManager.Players)
                {
                    if (player == null || player.IsDead)
                    {
                        continue;
                    }

                    Vector3 offset = player.transform.position - transform.position;
                    offset.y = 0f;
                    var caster = player.GetComponent<EchoCaster>();
                    if (caster != null && caster.Charges.Ready == 0 && offset.magnitude <= _config.SpringRadius * 2.4f)
                    {
                        anyoneEmptyNearby = true;
                    }

                    if (offset.magnitude > _config.SpringRadius || caster == null)
                    {
                        continue;
                    }

                    if (caster.Charges.Refill())
                    {
                        _flare = 1f;
                        SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.8f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position);
                        FloatingText.Spawn(player.transform.position + Vector3.up * 2.8f, "+1 echo", player.Color);
                        Material debris = ShardBurst.DefaultMaterial;
                        if (debris != null)
                        {
                            Vector3 burstAt = _essenceOrb != null ? _essenceOrb.position : transform.position + Vector3.up * 1.4f;
                            ShardBurst.Spawn(debris, burstAt, Vector3.up, EssenceViolet, EssencePale, 18, 4.6f, 0.14f);
                        }
                    }
                }
            }

            AnimateEssenceOrb(anyoneEmptyNearby);
        }

        void AnimateEssenceOrb(bool beckon)
        {
            _flare = Mathf.MoveTowards(_flare, 0f, Time.deltaTime * 2.4f);
            float t = Time.time;
            float pulse = 1f + (beckon ? 0.14f : 0.06f) * Mathf.Sin(t * (beckon ? 5.2f : 2.8f)) + 0.28f * _flare;

            if (_essenceOrb != null)
            {
                if (!_hasOrbRest)
                {
                    _orbRestLocal = _essenceOrb.localPosition;
                    _hasOrbRest = true;
                }

                float bob = Mathf.Sin(t * 2.4f) * 0.14f;
                _essenceOrb.localPosition = _orbRestLocal + Vector3.up * bob;
                _essenceOrb.localRotation = Quaternion.Euler(12f * Mathf.Sin(t * 1.7f), t * 52f, 0f);
                _essenceOrb.localScale = Vector3.one * pulse;
            }

            if (_essenceOrbit != null)
            {
                _essenceOrbit.localRotation = Quaternion.Euler(18f, -t * 95f, 14f);
            }

            if (_essenceLight != null)
            {
                _essenceLight.intensity = (beckon ? 3.2f : 2.2f) + 0.5f * Mathf.Sin(t * 3.5f) + 2.0f * _flare;
            }

            float rim = (beckon ? 3.1f : 2.45f) + 0.35f * Mathf.Sin(t * 3.2f) + 1.4f * _flare;
            ApplyCrystalVisuals(rim);
        }
    }
}
