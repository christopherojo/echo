using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// A stone bowl with the green light of life over it, where the way comes out of a court that hurts: whoever comes to it
    /// wounded gets the motes that fallen enemies leave too. It fills again after a while.
    /// </summary>
    public sealed class LifeBasin : MonoBehaviour
    {
        [SerializeField] TutorialConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("The light over the bowl; gone while it fills again.")]
        [SerializeField] Transform _orb;
        [SerializeField] SmallLight _light;

        Vector3 _rest;
        float _empty;

        public bool IsFull => _empty <= 0f;

        void Awake() => _rest = _orb.localPosition;

        void Update()
        {
            float delta = Time.deltaTime;
            _empty = Mathf.Max(0f, _empty - delta);
            float size = Mathf.MoveTowards(_orb.localScale.x, IsFull ? 1f : 0f, delta * (IsFull ? 1.2f : 6f));
            _orb.localScale = Vector3.one * size;
            _orb.localPosition = _rest + Vector3.up * (0.07f * Mathf.Sin(Time.time * 2.3f));
            _orb.localRotation = Quaternion.Euler(0f, Time.time * 40f, 0f);
            _light.Glow = size;
            if (!IsFull)
            {
                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (IsWounded(player) && Near(player, _config.BasinRadius))
                {
                    Give();
                    return;
                }
            }
        }

        void Give()
        {
            _empty = _config.BasinRefillTime;
            Vector3 at = _orb.position;
            for (int i = 0; i < _config.BasinMotes; i++)
            {
                HealthOrb.SpawnSingle(transform.position, EchoFlaskLink.Load().HealthOrbHeal, _joinManager.Players);
            }

            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.6f, worldPos: at);
        }

        /// <summary>Somebody wounded is this near, while there is something to give.</summary>
        public bool IsNeeded(float within)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (IsWounded(player) && Near(player, within))
                {
                    return IsFull;
                }
            }

            return false;
        }

        static bool IsWounded(PlayerController player) => player != null && !player.IsDead && player.Life.Health.Fraction < 0.995f;

        bool Near(PlayerController player, float within)
        {
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= within * within;
        }
    }
}
