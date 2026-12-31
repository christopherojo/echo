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
    /// A flask that somebody left on the plinth of the bridge's lookout (PT-16): whoever looks aside gets it, one for each player,
    /// and a little memory with it. It is a flask and looks like one; the first piece of the crown is the hare's.
    /// Its plinth and the walls round it are solid (TutorialStretchBuilder).
    /// </summary>
    public sealed class BridgeRelicPickup : MonoBehaviour, IStageWork
    {
        public const int ExpReward = 30;
        const float CollectRadius = 2.15f;

        static readonly Color Drink = new Color(1f, 0.72f, 0.24f, 1f);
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
                // It stands there; a small hop now and then catches the eye.
                float hop = Mathf.Max(0f, Mathf.Sin(_animTime * 2.6f)) * Mathf.Max(0f, Mathf.Sin(_animTime * 0.65f));
                _visual.localPosition = _baseLocalPos + Vector3.up * (0.16f * hop);
                _visual.localRotation = Quaternion.Euler(0f, _animTime * 25f, 7f * hop * Mathf.Sin(_animTime * 9f));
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
                ShardBurst.Spawn(debris, transform.position + Vector3.up * 0.9f, Vector3.up, Drink, WarmGold, 22, 6.0f, 0.12f);
            }

            if (_joinManager != null && _joinManager.Players != null)
            {
                for (int i = 0; i < _joinManager.Players.Count; i++)
                {
                    FlaskPickup.Spawn(transform.position + Vector3.up * 0.25f, _joinManager.Players, once: true);
                }
            }
        }
    }
}
