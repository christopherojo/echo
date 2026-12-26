using System;
using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Echo.Enemies
{
    /// <summary>
    /// The stroke of a bell on its way out: a wall of stirred air that runs over the ground and stops where it ends. Whoever it meets
    /// is dazed. One can roll as it passes, parry it toward the bell, or be out of its reach. It goes on even if the bell falls.
    /// </summary>
    public sealed class TollWave : MonoBehaviour
    {
        /// <summary>A row of puffs every so many metres, one puff to so many metres of its edge, and no more than so many in a row.</summary>
        const float RowEvery = 0.75f, PuffEvery = 0.75f, Lead = 0.55f;
        const int MostInARow = 64;

        /// <summary>How long its dust still hangs there (s).</summary>
        const float Settles = 1.2f;

        readonly HashSet<PlayerController> _met = new HashSet<PlayerController>();
        RingSpread _ring;
        MeleeEnemyConfig _config;
        IReadOnlyList<PlayerController> _players;
        Material _material;
        Action _parried;
        DustCloud _air;
        float _nextRow;
        float _over;

        public static TollWave Send(Vector3 from, MeleeEnemyConfig config, IReadOnlyList<PlayerController> players, Material dust, Action parried)
        {
            var wave = new GameObject("Toll Wave").AddComponent<TollWave>();
            wave.transform.position = from;
            wave._config = config;
            wave._players = players;
            wave._material = dust;
            wave._parried = parried;
            wave._ring = new RingSpread(config.RingRadius, config.RingSpeed);
            wave._air = dust != null ? new DustCloud(wave.transform, dust, config.DustLight, config.DustShade, 620) : null;
            return wave;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_ring.IsOver)
            {
                _over += Time.deltaTime;
                if (_over >= Settles)
                {
                    Destroy(gameObject);
                }

                return;
            }

            _ring.Tick(Time.deltaTime);
            for (; _nextRow <= _ring.Radius; _nextRow += RowEvery)
            {
                Row(_nextRow, 1f);
            }

            if (_ring.IsOver)
            {
                // Here it ends: a last thick row that stands up.
                Row(_ring.Radius, 1.7f);
            }

            if (_players == null)
            {
                return;
            }

            foreach (PlayerController player in _players)
            {
                if (player != null && !player.IsDead && _ring.Reaches(player.transform.position - transform.position) && _met.Add(player) && !player.IsRolling)
                {
                    Meet(player);
                }
            }
        }

        void Meet(PlayerController player)
        {
            DazedPlayer dazed = DazedPlayer.On(player, _material);
            if (!dazed.MayBeDazed)
            {
                return;
            }

            Vector3 out_ = player.transform.position - transform.position;
            out_.y = 0f;
            out_ = out_.sqrMagnitude > 0.01f ? out_.normalized : -player.transform.forward;
            int before = player.HitsTaken;

            // It breaks off whatever they were at, like a hook does.
            player.ReceiveHit(new IncomingHit(_config.RingDamage, out_, 0f, parryable: true, parried: _parried, drags: true, from: transform.position));
            if (player.HitsTaken > before && !player.IsDead)
            {
                dazed.Begin(_config.RingDaze, _config.RingRest);
                CameraShake.Add(0.15f);
            }
        }

        /// <summary>One row of its front, from the knee to the shoulder.</summary>
        void Row(float radius, float thick)
        {
            if (_air == null || radius < 0.5f)
            {
                return;
            }

            int count = Mathf.Min(MostInARow, Mathf.CeilToInt(Mathf.PI * 2f * radius / PuffEvery * thick));
            float turn = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float angle = turn + i * Mathf.PI * 2f / count;
                var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float high = i % 3 == 0 ? Random.Range(0.9f, 1.4f) : Random.Range(0.2f, 0.7f);
                Vector3 at = transform.position + way * Mathf.Max(0f, radius - Lead) + Vector3.up * high;
                _air.Throw(at, transform.position + way * radius + Vector3.up * (high + 0.15f * thick), 0.3f * thick, 0.3f + 0.15f * thick);
            }
        }
    }
}
