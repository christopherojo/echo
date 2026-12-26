using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Vfx;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// Interactive echo reliquary reward on the Fractured Bridge east lookout terrace (PT-16).
    /// Awards EXP, plays a chime + shard burst, heals/grants a Flask pickup, and hides cleanly once collected.
    /// Its plinth and the walls round it are solid (TutorialStretchBuilder); co-op safe across all active players.
    /// </summary>
    public sealed class BridgeRelicPickup : MonoBehaviour, IStageWork
    {
        public const int ExpReward = 30;
        const float CollectRadius = 2.15f;

        static readonly Color VioletGlow = new Color(0.76f, 0.52f, 1.0f, 1f);
        static readonly Color WarmGold = new Color(1.0f, 0.88f, 0.46f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Transform _visual;

        Vector3 _baseLocalPos;
        float _animTime;
        bool _collected;

        public bool IsCollected => _collected;

        void Awake()
        {
            if (_visual != null)
            {
                _baseLocalPos = _visual.localPosition;
            }
        }

        void Update()
        {
            if (_collected)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _animTime += dt;
            if (_visual != null)
            {
                float bob = Mathf.Sin(_animTime * 2.4f) * 0.09f;
                _visual.localPosition = _baseLocalPos + Vector3.up * bob;
                _visual.localRotation = Quaternion.Euler(24f, _animTime * 55f, 18f);
            }

            if (_joinManager == null || _joinManager.Players == null)
            {
                return;
            }

            float radiusSq = CollectRadius * CollectRadius;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 delta = player.transform.position - transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude <= radiusSq)
                {
                    Collect();
                    return;
                }
            }
        }

        public int Done => _collected ? 1 : 0;

        public void SetDone(int done)
        {
            _collected = true;
            if (_visual != null)
            {
                _visual.gameObject.SetActive(false);
            }
        }

        void Collect()
        {
            _collected = true;
            if (_visual != null)
            {
                _visual.gameObject.SetActive(false);
            }

            JourneyProgression.Current.AddMemory(ExpReward);
            SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.90f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: transform.position);
            CheckpointRefugeVfx.SpawnRefuge(transform.position, flaskRefilled: false);

            Material debris = ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, transform.position + Vector3.up * 0.9f, Vector3.up, VioletGlow, WarmGold, 22, 6.0f, 0.12f);
            }

            if (_joinManager != null && _joinManager.Players != null)
            {
                FlaskPickup.Spawn(transform.position + Vector3.up * 0.25f, _joinManager.Players);
            }
        }
    }
}
