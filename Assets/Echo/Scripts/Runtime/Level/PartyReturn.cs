using System;
using Echo.Bosses;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.World;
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
    /// What a party that is beaten comes back to. A checkpoint keeps everyone's health, echo and flasks
    /// (<see cref="PlayerController.Rest"/>) as they were when it was last rested at, and so does a beaten boss;
    /// <see cref="TryAgain"/> gives them back. Levels, memory and upgrades are never lost: they are written down as soon as they
    /// come (N239). Found things, solved riddles and beaten bosses stay as well; every ordinary fight of the stage begins again,
    /// also those won before the checkpoint (N230), and whoever listens to <see cref="WentBack"/> undoes what belongs to the lost try.
    /// One for each stage, made by itself wherever a party can play.
    /// </summary>
    public sealed class PartyReturn : MonoBehaviour
    {
        const float AwayFrom = 8f, BackAt = 2.5f;
        PlayerJoinManager _party;
        StageStatsSnapshot _before;
        StageWorks _works;
        int _order;
        Vector3 _place;
        float _yaw;
        bool _wentAway;
        bool _saveSoon;
        bool _fights;
        int _level;
        int _picks;
        int _lostTries;

        public static PartyReturn Here { get; private set; }

        /// <summary>Everything as it is now is what a beaten party comes back to.</summary>
        public static event Action Saved;

        /// <summary>The party lost and tries again from what was last saved.</summary>
        public static event Action WentBack;

        public PlayerJoinManager Party => _party;

        /// <summary>
        /// The party hasn't lost a try in this stage yet: whoever a boss brings along still has memory to give. Later they have
        /// none, or dying would be the quickest way to grow.
        /// </summary>
        public static bool IsFirstTry => Here == null || Here._lostTries == 0;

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
            made.HasGrown();
            BossWell.PutAll(party);
            return made;
        }

        void OnEnable()
        {
            Here = this;
            BossGround.FightStarted += OnFightStarted;
            BossGround.FightEnded += OnFightEnded;
        }

        void OnDisable()
        {
            BossGround.FightStarted -= OnFightStarted;
            BossGround.FightEnded -= OnFightEnded;
            // The stage is left: what memory came since the last level is kept too.
            JourneySave.OnGrown(gameObject.scene.name, JourneyProgression.Current);
            if (Here == this)
            {
                Here = null;
            }
        }

        void Update()
        {
            if (HasGrown())
            {
                JourneySave.OnGrown(gameObject.scene.name, JourneyProgression.Current);
            }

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

        /// <summary>A new level, or somebody chose an upgrade, since this was last asked.</summary>
        bool HasGrown()
        {
            SharedProgression progress = JourneyProgression.Current;
            int picks = 0;
            for (int i = 0; i < PlayerDeviceRoster.MaxPlayers; i++)
            {
                picks += progress.UpgradesFor(i).TotalPicked;
            }

            bool grown = progress.Level != _level || picks != _picks;
            _level = progress.Level;
            _picks = picks;
            return grown;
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

        /// <summary>What somebody keeps for good came after the last time it was written down. In the middle of a boss fight nothing is.</summary>
        public void WriteDownSoon() => _saveSoon |= !_fights;

        void OnFightStarted() => _fights = true;

        /// <summary>A boss that fell stays down, so what it gave is kept too, as soon as all of it has flown in.</summary>
        void OnFightEnded()
        {
            _fights = false;
            if (BossGround.WasCalledOff || PartyFight.EveryoneDown(_party.Players))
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
            }

            RestAll(elsewhere);
            Keep();
            JourneySave.OnCheckpoint(gameObject.scene.name, JourneyProgression.Current, Checkpoint());
            Saved?.Invoke();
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
            _before = _party.Stats.Snapshot();
        }

        /// <summary>What this player did since the party last saved or came back.</summary>
        public TryTally ThisTry(int playerIndex)
        {
            PlayerStageStats now = _party.Stats.For(playerIndex);
            PlayerStageStats then = _before.Players[playerIndex];
            return new TryTally(now.DamageDone - then.DamageDone, now.DamageTaken - then.DamageTaken, now.EnemiesBeaten - then.EnemiesBeaten);
        }

        /// <summary>Everyone gets up at the last checkpoint, with the health, echo and flasks they had when it was saved.</summary>
        public void TryAgain()
        {
            _lostTries++;
            _before = _party.Stats.Snapshot();
            foreach (PlayerController player in _party.Players)
            {
                player.Life.ReturnNow();
            }

            WentBack?.Invoke();
        }
    }
}
