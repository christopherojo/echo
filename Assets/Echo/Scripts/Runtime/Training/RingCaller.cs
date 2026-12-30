using System.Collections.Generic;
using Echo.Arena;
using Echo.Audio;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The ring in which one fights whomever one calls: any small foe, a few of them at once, or one of the bosses. Nobody is there
    /// until somebody is called; and once everybody has gone away for a while it is empty again.
    /// </summary>
    public sealed class RingCaller : MonoBehaviour
    {
        const int Spots = 8;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;
        [SerializeField] FoeList _foes;
        [SerializeField] BossGuests _guests;

        readonly List<(Enemy One, FoeList.Foe Kind)> _here = new List<(Enemy, FoeList.Foe)>();
        readonly List<Vector3> _spots = new List<Vector3>();
        readonly List<Vector3> _living = new List<Vector3>();
        int _nextSpot;
        float _left;

        public IReadOnlyList<FoeList.Foe> Foes => _foes.Foes;
        public IReadOnlyList<IBossGuest> Bosses => _guests.All;

        /// <summary>The boss that is there, or null.</summary>
        public IBossGuest Boss => _guests.Here;

        /// <summary>A boss that isn't beaten yet is on the ground: nobody comes and goes.</summary>
        public bool IsBossFight => Boss != null && !Boss.IsBeaten;

        /// <summary>How many small foes live there now.</summary>
        public int FoesHere
        {
            get
            {
                _here.RemoveAll(foe => foe.One == null || foe.One.IsDead);
                return _here.Count;
            }
        }

        public bool IsQuiet => FoesHere == 0 && Boss == null;

        void Awake()
        {
            for (int i = 0; i < Spots; i++)
            {
                _spots.Add(RingRules.Spot(transform.position, _config.SpawnRadius, i, Spots));
            }
        }

        void OnEnable() => PartyReturn.WentBack += SendAway;

        void OnDisable() => PartyReturn.WentBack -= SendAway;

        /// <returns>How many came: never more than there is room for.</returns>
        public int CallFoe(int index, int count)
        {
            FoeList.Foe kind = index >= 0 && index < Foes.Count ? Foes[index] : null;
            if (kind == null || kind.Prefab == null)
            {
                return 0;
            }

            int here = FoesHere + (Boss != null ? _config.BossRoom : 0), same = 0, shooters = 0;
            foreach ((Enemy _, FoeList.Foe other) in _here)
            {
                same += other == kind ? 1 : 0;
                shooters += other.Shoots ? 1 : 0;
            }

            int come = RingRules.MayCome(count, here, _config.MostFoes, same, kind.Most, kind.Shoots, shooters, _config.MostShooters);
            for (int i = 0; i < come; i++)
            {
                Enemy one = FoeList.Call(kind, NextSpot(), _joinManager.Players);
                // Whoever is called as often as one likes has no memory to give.
                one.GivesMemory = false;
                _here.Add((one, kind));
            }

            _left = 0f;
            return come;
        }

        /// <summary>A boss comes alone: whoever is there goes first.</summary>
        public bool CallBoss(int index)
        {
            if (index < 0 || index >= Bosses.Count)
            {
                return false;
            }

            SendAway();
            Bosses[index].Come();
            _left = 0f;
            return true;
        }

        public void SendAway()
        {
            foreach ((Enemy one, FoeList.Foe _) in _here)
            {
                if (one != null && !one.IsDead)
                {
                    one.Dissolve();
                }
            }

            _here.Clear();
            Boss?.Leave();
        }

        public void FillEchoes()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && player.TryGetComponent(out EchoCaster caster))
                {
                    caster.Charges.Fill();
                }
            }

            SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.5f);
        }

        /// <summary>Everybody on their feet, with all their life, flasks and echoes.</summary>
        public void MakeWhole()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null)
                {
                    player.FullHeal();
                }
            }

            SoundPlayer.PlayCue(lib => lib.FlaskRefill, volume: 0.6f);
        }

        /// <summary>The next one round the ring that isn't right beside somebody.</summary>
        Vector3 NextSpot()
        {
            _living.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead)
                {
                    _living.Add(player.transform.position);
                }
            }

            int chosen = SpawnSpots.Choose(_spots, _living, _nextSpot, _config.SpawnClearance);
            _nextSpot = chosen + 1;
            return _spots[chosen] + Vector3.up * 0.05f;
        }

        void Update()
        {
            // A boss doesn't wait for somebody who practises elsewhere: with everybody in the ring down it goes, and the mist with it.
            bool near = PracticeNear.Anybody(_joinManager, transform.position, Boss != null ? _config.RingRadius : _config.RingLeftFrom);
            _left = near ? 0f : _left + Time.deltaTime;
            if (_left > _config.RingLeftFor && !IsQuiet)
            {
                SendAway();
            }
        }
    }
}
