using System;
using Echo.Audio;
using Echo.Bosses;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Level
{
    /// <summary>One player's numbers for one try.</summary>
    public readonly struct TryTally
    {
        public TryTally(int dealt, int taken, int beaten)
        {
            Dealt = dealt;
            Taken = taken;
            Beaten = beaten;
        }

        public int Dealt { get; }
        public int Taken { get; }
        public int Beaten { get; }
    }

    /// <summary>
    /// What a party that is beaten comes back to. A checkpoint keeps the level, the memory and everyone's upgrades, health, echo
    /// and flasks (<see cref="PlayerController.Rest"/>) as they were when it was last rested at, and so does a beaten boss; <see cref="TryAgain"/> goes back to that. Everything won since is
    /// lost. The stage itself stays: opened ways, found things and beaten bosses are still there, unfinished fights begin again
    /// by themselves, and whoever listens to <see cref="WentBack"/> undoes what belongs to the lost try.
    /// One for each stage, made by itself wherever a party can play.
    /// </summary>
    public sealed class PartyReturn : MonoBehaviour
    {
        const float AwayFrom = 8f, BackAt = 2.5f;
        PlayerJoinManager _party;
        ProgressSave _save;
        StageStatsSnapshot _before;
        StageWorks _works;
        int _order;
        Vector3 _place;
        float _yaw;
        bool _wentAway;
        bool _saveSoon;

        public static PartyReturn Here { get; private set; }

        /// <summary>Everything as it is now is what a beaten party comes back to.</summary>
        public static event Action Saved;

        /// <summary>The party lost and tries again from what was last saved.</summary>
        public static event Action WentBack;

        public PlayerJoinManager Party => _party;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            PlayerJoinManager party = FindAnyObjectByType<PlayerJoinManager>();
            if (party != null)
            {
                Attach(party);
            }
        }

        public static PartyReturn Attach(PlayerJoinManager party)
        {
            if (party.TryGetComponent(out PartyReturn there))
            {
                return there;
            }

            party.gameObject.AddComponent<Lifeblood>().Init(party);
            PartyReturn made = party.gameObject.AddComponent<PartyReturn>();
            made._party = party;
            made._works = StageWorks.Attach(party);
            made._yaw = party.SpawnYaw;
            made.Keep();
            return made;
        }

        void OnEnable()
        {
            Here = this;
            BossGround.FightEnded += OnFightEnded;
        }

        void OnDisable()
        {
            BossGround.FightEnded -= OnFightEnded;
            if (Here == this)
            {
                Here = null;
            }
        }

        void Update()
        {
            BringBackAtCheckpoint();
            // Checkpoints a script sets (Awakening, the beacons of Fenlight) show only by their order.
            if (_party.CheckpointOrder != _order)
            {
                Save();
            }
            else if (_saveSoon && !PartyFight.EveryoneDown(_party.Players) && FindAnyObjectByType<MemoryOrb>() == null)
            {
                Save();
            }
        }

        /// <summary>
        /// Somebody is down for good: the partner can walk back to the last checkpoint for them, whether something stands there or
        /// a script set it. Falling beside it doesn't count, or a fight there would never end.
        /// </summary>
        void BringBackAtCheckpoint()
        {
            bool isOut = false;
            float nearest = float.MaxValue;
            foreach (PlayerController player in _party.Players)
            {
                isOut |= player.Life.IsOut;
                if (!player.IsDead)
                {
                    nearest = Mathf.Min(nearest, Vector3.Distance(player.transform.position, _party.SpawnPosition));
                }
            }

            _wentAway = isOut && nearest < float.MaxValue && (_wentAway || nearest > AwayFrom);
            if (_wentAway && nearest < BackAt)
            {
                _wentAway = false;
                RestAll(elsewhere: false);
            }
        }

        /// <summary>A boss that fell stays down, so what it gave is kept too, as soon as all of it has flown in.</summary>
        void OnFightEnded()
        {
            if (PartyFight.EveryoneDown(_party.Players))
            {
                return;
            }

            _saveSoon = true;
            RestAll(elsewhere: false);
        }

        void RestAll(bool elsewhere)
        {
            foreach (PlayerController player in _party.Players)
            {
                player.Rest(elsewhere);
            }
        }

        /// <summary>From here on a beaten party comes back to this.</summary>
        public void Save()
        {
            bool elsewhere = _party.CheckpointOrder != _order || _party.SpawnPosition != _place;
            if (elsewhere)
            {
                _yaw = WayOn();
                FillFlasks();
            }

            RestAll(elsewhere);
            Keep();
            JourneySave.OnCheckpoint(gameObject.scene.name, JourneyProgression.Current, Checkpoint());
            Saved?.Invoke();
        }

        /// <summary>Every new checkpoint fills them, also one that only a script sets; one that stands in the stage has done it already.</summary>
        void FillFlasks()
        {
            bool any = false;
            foreach (PlayerController player in _party.Players)
            {
                any |= player != null && !player.IsDead && player.TryRefillFlaskAtCheckpoint();
            }

            if (any)
            {
                SoundPlayer.PlayCue(lib => lib.FlaskRefill, volume: 0.65f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: _party.SpawnPosition);
            }
        }

        /// <summary>Whoever gets there first is going the way the journey goes.</summary>
        float WayOn()
        {
            float yaw = _yaw;
            float nearest = float.MaxValue;
            foreach (PlayerController player in _party.Players)
            {
                float far = player == null || player.IsDead ? float.MaxValue : (player.transform.position - _party.SpawnPosition).sqrMagnitude;
                if (far < nearest)
                {
                    nearest = far;
                    yaw = player.transform.eulerAngles.y;
                }
            }

            return yaw;
        }

        /// <summary>What Continue goes back to; null as long as no checkpoint was lit.</summary>
        SavedCheckpoint Checkpoint()
        {
            if (_party.CheckpointOrder < 0)
            {
                return null;
            }

            var checkpoint = new SavedCheckpoint { Lit = true, Order = _order, Position = _place, Yaw = _yaw, Works = _works.Done() };
            foreach (PlayerStageStats player in _before.Players)
            {
                checkpoint.Players.Add(PlayerTally.Of(player));
            }

            foreach (PlayerController player in _party.Players)
            {
                if (player.Kept != null)
                {
                    checkpoint.Rests.Add(player.Kept);
                }
            }

            return checkpoint;
        }

        void Keep()
        {
            _order = _party.CheckpointOrder;
            _place = _party.SpawnPosition;
            _saveSoon = false;
            _save = JourneyProgression.Current.Remember();
            _before = _party.Stats.Snapshot();
        }

        /// <summary>What this player did since the party last saved or came back.</summary>
        public TryTally ThisTry(int playerIndex)
        {
            PlayerStageStats now = _party.Stats.For(playerIndex);
            PlayerStageStats then = _before.Players[playerIndex];
            return new TryTally(now.DamageDone - then.DamageDone, now.DamageTaken - then.DamageTaken, now.EnemiesBeaten - then.EnemiesBeaten);
        }

        /// <summary>Everyone who is down gets up at the last checkpoint, with what they had when it was saved.</summary>
        public void TryAgain()
        {
            // A boss fell and everyone went down before its memory had arrived: it won't come again, so they keep it.
            if (!_saveSoon)
            {
                JourneyProgression.Current.GoBackTo(_save);
                foreach (MemoryOrb orb in FindObjectsByType<MemoryOrb>(FindObjectsSortMode.None))
                {
                    Destroy(orb.gameObject);
                }
            }

            _before = _party.Stats.Snapshot();
            foreach (PlayerController player in _party.Players)
            {
                player.ApplyUpgrades(JourneyProgression.Current.UpgradesFor(player.PlayerIndex));
                player.Life.ReturnNow();
            }

            WentBack?.Invoke();
        }
    }
}
