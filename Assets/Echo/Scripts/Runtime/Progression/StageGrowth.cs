using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Progression
{
    /// <summary>
    /// What the bosses along the way do for the party's growth: each leaves its memory behind, and those that end a part of the
    /// journey let the party grow further (<see cref="ProgressionConfig.Caps"/>). One for each stage, made by its party.
    /// </summary>
    public sealed class StageGrowth : MonoBehaviour, IStageWork
    {
        /// <summary>From the boss's fall to the step up (s): first one sees it burst, then what it gave.</summary>
        const float RaiseAfter = 2.6f;

        static readonly Color Gold = new Color(1f, 0.86f, 0.42f);
        static readonly Color Violet = new Color(0.78f, 0.55f, 1f);

        PlayerJoinManager _party;
        int _stage;
        int _lastBlows;
        float _raiseIn = -1f;
        bool _fell;

        public static void Attach(PlayerJoinManager party)
        {
            StageGrowth growth = party.gameObject.AddComponent<StageGrowth>();
            growth._party = party;
            growth._stage = JourneySaveData.StageIndexFor(party.gameObject.scene.name);
            growth.Raise(bossBeaten: false);
            if (growth._stage > 0)
            {
                JourneyProgression.Current.BeginAtLeast(1);
            }
        }

        /// <summary>The boss of this stage fell: they may grow as far as that lets them.</summary>
        public int Done => _fell ? 1 : 0;

        public void SetDone(int done)
        {
            _fell = true;
            CountLastBlows(out _);
            Raise(bossBeaten: true);
        }

        void OnEnable() => BossGround.FightEnded += OnFightEnded;

        void OnDisable() => BossGround.FightEnded -= OnFightEnded;

        /// <summary>Also said when the party lost: only a boss that fell has taken somebody's last blow.</summary>
        void OnFightEnded()
        {
            CountLastBlows(out int by);
            IReadOnlyList<PlayerController> players = _party.Players;
            if (by < 0 || players.Count == 0)
            {
                return;
            }

            _fell = true;
            Transform striker = players[by < players.Count ? by : 0].transform;
            MemoryOrb.SpawnBurst(striker.position + striker.forward * 2f, 0f, isBoss: true, players);
            _raiseIn = RaiseAfter;
        }

        /// <param name="by">Who gave one since they were last counted, or -1.</param>
        void CountLastBlows(out int by)
        {
            int before = _lastBlows;
            by = -1;
            _lastBlows = 0;
            for (int i = 0; i < PlayerDeviceRoster.MaxPlayers; i++)
            {
                _lastBlows += _party.Stats.For(i).LastBlows;
                by = by < 0 && _lastBlows > before ? i : by;
            }
        }

        void Update()
        {
            if (_raiseIn < 0f || GamePause.IsPaused)
            {
                return;
            }

            _raiseIn -= Time.deltaTime;
            if (_raiseIn < 0f && Raise(bossBeaten: true))
            {
                Show();
            }
        }

        bool Raise(bool bossBeaten)
        {
            SharedProgression progress = JourneyProgression.Current;
            return progress.RaiseCap(progress.Config.CapAt(_stage, bossBeaten));
        }

        /// <summary>The light goes up round everybody; what it means stands at the top of the screen (<see cref="Echo.UI.ProgressionHud"/>).</summary>
        void Show()
        {
            CameraShake.Add(0.3f);
            Material shards = ShardBurst.DefaultMaterial;
            foreach (PlayerController player in _party.Players)
            {
                Vector3 at = player.transform.position;
                SoundPlayer.PlayCue(lib => lib.Refuge, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: at);
                if (shards != null)
                {
                    ShardBurst.Spawn(shards, at + Vector3.up * 0.4f, Vector3.up, Gold, Violet, 26, 6f, 0.15f);
                }
            }
        }
    }
}
