using System.Collections.Generic;
using System.Linq;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Greenwood;
using Echo.Player;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>What flies, lies or burns about and isn't a foe itself. Looked for anew every few frames, once for both of them.</summary>
    sealed class PairDangers
    {
        const int Every = 4;

        int _due;

        /// <summary>When each lump of metal and each cut of water was first there.</summary>
        public readonly Dictionary<Object, float> Since = new Dictionary<Object, float>();
        public IceShard[] Shards { get; private set; } = System.Array.Empty<IceShard>();
        public SlagLump[] Lumps { get; private set; } = System.Array.Empty<SlagLump>();
        public MoltenPool[] Pools { get; private set; } = System.Array.Empty<MoltenPool>();
        public WakeCut[] Wakes { get; private set; } = System.Array.Empty<WakeCut>();
        public bool Any => Shards.Length + Lumps.Length + Wakes.Length > 0;

        public void Look()
        {
            if (_due-- > 0)
            {
                return;
            }

            _due = Every;
            Shards = Object.FindObjectsByType<IceShard>(FindObjectsSortMode.None);
            Lumps = Object.FindObjectsByType<SlagLump>(FindObjectsSortMode.None);
            Pools = Object.FindObjectsByType<MoltenPool>(FindObjectsSortMode.None);
            Wakes = Object.FindObjectsByType<WakeCut>(FindObjectsSortMode.None);
            foreach (Object one in Lumps.Cast<Object>().Concat(Wakes))
            {
                if (!Since.ContainsKey(one))
                {
                    Since[one] = Time.time;
                }
            }
        }
    }

    /// <summary>
    /// Somebody of the simulated pair against common foes. Works out for every attack when it would reach them, sees it a little late, and
    /// then parries it, jumps over what is low, or gets out of its way; slips now and then, and strikes when nothing is about to land.
    /// </summary>
    sealed class PairBrawler
    {
        const float LooksFor = 0.35f;

        /// <summary>From the middle of a player to where a blow touches them, with a little to spare (m).</summary>
        const float Body = 0.4f;

        /// <summary>A parry is pressed so long before the blow (s): it stands from a frame later on, for 0.15 s.</summary>
        const float PressAhead = 0.105f;

        /// <summary>A jump so long before (s): higher than what is low from 0.1 s after the press on, for 0.4 s.</summary>
        const float JumpAhead = 0.2f;
        const float JumpHeld = 0.3f;

        /// <summary>Nothing higher than this can be jumped with certainty (m).</summary>
        const float LowBelow = 0.75f;

        /// <summary>One attack that would reach them where they stand.</summary>
        struct Blow
        {
            public string Key;

            /// <summary>In how many seconds.</summary>
            public float Time;
            public Vector2 From;
            public bool Parry;
            public bool Low;

            /// <summary>A parry is worth more than anything else here: it tips a shell over.</summary>
            public bool Shell;

            /// <summary>Which way it is over soonest, and how far that is (m).</summary>
            public Vector2 Way;
            public float Out;
        }

        readonly PairSkill _skill;
        readonly System.Random _dice;
        readonly int _who;
        readonly PairLook _look = new PairLook();
        readonly List<Blow> _blows = new List<Blow>();
        readonly Dictionary<Enemy, (int State, float Since, int Round)> _seen = new Dictionary<Enemy, (int, float, int)>();
        readonly Dictionary<Enemy, float> _rang = new Dictionary<Enemy, float>();
        readonly Dictionary<string, bool> _will = new Dictionary<string, bool>();
        readonly Dictionary<string, float> _errors = new Dictionary<string, float>();
        Vector2? _eyes;
        float _rollRest;
        float _parryRest;
        float _hold;
        float _jumpFor;
        float _echoRest;
        Enemy _prey;
        float _preyHealth;
        int _swing;
        int _vain;

        public PairBrawler(PairSkill skill, int who, int seed)
        {
            _skill = skill;
            _who = who;
            _dice = new System.Random(seed * 31 + who);
        }

        /// <summary>They get out of the way of something in this frame, or wait for it: nobody may send them elsewhere.</summary>
        public bool Busy { get; private set; }

        /// <summary>Whom they are going for.</summary>
        public Enemy Prey => _prey;

        /// <summary>Where the other one drinks or lies: whoever stands near there is struck first. Null when they can look after themselves.</summary>
        public Vector2? Covers { get; set; }

        /// <summary>They get out of the way and parry, but strike nobody: these foes are worth more alive.</summary>
        public bool Spares { get; set; }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        bool Will(string threat, float chance)
        {
            if (!_will.TryGetValue(threat, out bool will))
            {
                _will[threat] = will = _dice.NextDouble() < chance;
            }

            return will;
        }

        /// <summary>By how much this one parry is off (s).</summary>
        float ErrorOf(string threat)
        {
            if (!_errors.TryGetValue(threat, out float error))
            {
                double a = 1.0 - _dice.NextDouble(), b = _dice.NextDouble();
                _errors[threat] = error = (float)(System.Math.Sqrt(-2.0 * System.Math.Log(a)) * System.Math.Cos(2.0 * System.Math.PI * b)) * _skill.Off;
            }

            return error;
        }

        /// <summary>One frame of fighting these.</summary>
        public void Play(TestControls hands, PlayerController me, IReadOnlyList<Enemy> foes, PairDangers dangers)
        {
            float dt = Time.deltaTime;
            Act was = hands.Held;
            hands.Held = Act.None;
            hands.Stick = Vector2.zero;
            _rollRest -= dt;
            _parryRest -= dt;
            _echoRest -= dt;
            Busy = false;
            _eyes = null;
            if (me.IsDead || foes.Count == 0)
            {
                return;
            }

            if (_jumpFor > 0f)
            {
                PlungeOn(hands, me, dt);
                return;
            }

            if (_hold > 0f)
            {
                _hold -= dt;
                hands.Held = Act.Jump;
                Busy = true;
                return;
            }

            if (me.Holder != null)
            {
                Struggle(hands, me, was, foes);
                return;
            }

            Vector2 at = Flat(me.transform.position);
            float soon = 9f;
            See(me, at, foes, dangers);
            if (Answer(hands, me, was, ref soon))
            {
                Busy = true;
            }
            else if (!Spares)
            {
                Attack(hands, me, was, at, foes, soon);
            }

            _look.Turn(hands, me, _eyes);
        }

        // ---- What comes ------------------------------------------------------------------------------------------------------

        void See(PlayerController me, Vector2 at, IReadOnlyList<Enemy> foes, PairDangers dangers)
        {
            _blows.Clear();
            foreach (Enemy foe in foes)
            {
                if (foe.Ranged != null)
                {
                    SeeShooter(at, foe);
                }
                else if (foe.Pip != null)
                {
                    SeePipback(at, foe);
                }
                else if (foe.Melee != null && foe.Config is MeleeEnemyConfig config)
                {
                    SeeFighter(at, foe, config);
                }
            }

            foreach (IceShard shard in dangers.Shards)
            {
                if (shard != null)
                {
                    const float speed = 6.2f;
                    Along(at, Flat(shard.transform.position), Flat(shard.transform.forward).normalized, 0.26f + Body, 0.3f, 9f, 0f, speed, "shard" + shard.GetInstanceID(), true, false, 0f);
                }
            }

            foreach (WakeCut cut in dangers.Wakes)
            {
                if (cut != null && dangers.Since.TryGetValue(cut, out float since))
                {
                    // The same cut once more where it was, 0.85 s after it: in front of where it stands.
                    float left = 0.85f - (Time.time - since);
                    if (left > -0.1f)
                    {
                        Along(at, Flat(cut.transform.position), Flat(cut.transform.forward).normalized, 1.4f, 2.6f, 0f, left, 0f, "wake" + cut.GetInstanceID(), true, false, 0f);
                    }
                }
            }

            foreach (SlagLump lump in dangers.Lumps)
            {
                if (lump != null && dangers.Since.TryGetValue(lump, out float since))
                {
                    Round(at, Flat(lump.Landing), 1.2f + 0.3f, 0.95f - (Time.time - since), "lump" + lump.GetInstanceID(), false, false);
                }
            }

            foreach (MoltenPool pool in dangers.Pools)
            {
                // Whoever only ever stands in its own puddle has to be fetched there, and that costs a little.
                bool worth = pool != null && !Spares && foes.Any(foe => foe != null && (Flat(foe.transform.position) - Flat(pool.transform.position)).magnitude < pool.Radius) && Will("into" + pool.GetInstanceID(), _skill.Bold);
                if (pool != null && pool.Burns && !worth && Mathf.Abs(pool.transform.position.y - me.transform.position.y) < 1.5f)
                {
                    Round(at, Flat(pool.transform.position), pool.Radius + 0.35f, 0.1f, "pool" + pool.GetInstanceID(), false, false);
                }
            }

            _blows.Sort((a, b) => a.Time.CompareTo(b.Time));
        }

        /// <summary>Since when it is at this, and the how manieth attack of it this is.</summary>
        (float since, string key) Seen(Enemy foe, int state, bool begins)
        {
            if (!_seen.TryGetValue(foe, out var seen) || seen.State != state)
            {
                _seen[foe] = seen = (state, Time.time, seen.Round + (begins ? 1 : 0));
            }

            return (Time.time - seen.Since, $"{foe.GetInstanceID()}.{seen.Round}");
        }

        void SeeFighter(Vector2 at, Enemy foe, MeleeEnemyConfig config)
        {
            MeleeEnemyBrain brain = foe.Melee;
            bool winds = brain.State == MeleeState.Windup, strikes = brain.State == MeleeState.Strike;
            (float since, string key) = Seen(foe, (int)brain.State + (brain.IsHeaving ? 100 : 0), winds || brain.IsHeaving);
            MeleeAttack attack = config.Attack(brain.Attack);
            Vector2 from = Flat(foe.transform.position);
            bool lunge = brain.Attack == MeleeAttackKind.Lunge;
            float left = winds ? brain.CurrentWindup * (1f - brain.WindupProgress) : 0f, wide = attack.HitboxSize.x * 0.5f + Body;
            if (config.Tolls && lunge)
            {
                SeeRing(at, foe, config, winds, strikes, left, since, key);
                return;
            }

            if (config.Digs && lunge)
            {
                // Under the ground it only goes for a place; there it comes up.
                if (brain.IsHeaving || strikes)
                {
                    Round(at, from, wide, brain.IsHeaving ? config.HeaveTime - since : 0f, key, true, false);
                }
                else if (brain.IsUnder && (at - from).magnitude < 2.4f)
                {
                    Round(at, from, 2.4f, 0.3f, key + "under", false, false);
                }

                return;
            }

            if (!winds && !strikes || winds && since < _skill.React)
            {
                return;
            }

            bool low = attack.HitboxCenter.y + attack.HitboxSize.y * 0.5f < LowBelow;
            if (config.Drops || attack.Round > 0f)
            {
                Round(at, from, wide, left + (attack.Round > 0f ? 0.1f : 0f), key, attack.Round <= 0f, low);
                return;
            }

            // Until its aim is locked it still turns with them.
            float turns = winds && left > attack.WindupLockTime ? 0.45f : 0.12f, gone = strikes ? brain.StrikeProgress : 0f;
            float front = attack.HitboxCenter.z + attack.HitboxSize.z * 0.5f + Body, speed = attack.StepDistance / attack.StrikeTime;
            bool runs = config.Charges && lunge, throws = config.Casts && lunge;
            if (throws)
            {
                (wide, front) = (config.CastRadius + Body, 1f);
            }

            float goes = attack.StepDistance * (runs || throws ? 1f - gone : Mathf.Pow(1f - gone, 3f));
            Along(at, from, Flat(foe.transform.forward).normalized, wide + turns, front, goes, left, runs || throws ? speed : speed * 2f, key, !runs, low, turns, config.HasShell);
        }

        /// <summary>The ring a bell sends out: it runs over the floor, and a roll goes through it.</summary>
        void SeeRing(Vector2 at, Enemy foe, MeleeEnemyConfig config, bool winds, bool strikes, float left, float since, string key)
        {
            if (strikes && since <= Time.deltaTime)
            {
                _rang[foe] = Time.time;
            }

            float far = (at - Flat(foe.transform.position)).magnitude, comes = far / config.RingSpeed;
            if (winds && since > _skill.React)
            {
                comes += left;
            }
            else if (_rang.TryGetValue(foe, out float rang) && Time.time - rang < config.RingRadius / config.RingSpeed + 0.1f)
            {
                comes -= Time.time - rang;
            }
            else
            {
                return;
            }

            if (far < config.RingRadius + 0.3f && comes > -0.05f)
            {
                _blows.Add(new Blow { Key = key, Time = comes, From = Flat(foe.transform.position), Parry = true, Way = (at - Flat(foe.transform.position)).normalized, Out = config.RingRadius + 0.3f - far });
            }
        }

        void SeeShooter(Vector2 at, Enemy foe)
        {
            (float since, string key) = Seen(foe, (int)foe.Ranged.State, foe.Ranged.State == RangedState.Aim);
            if (foe.Ranged.State != RangedState.Aim || since < _skill.React || !(foe.Config is RangedEnemyConfig config) || config.Lobs || config.ShardCount > 0)
            {
                return;
            }

            float left = config.AimTime - foe.Ranged.AimElapsed, turns = left > config.AimLockTime ? 0.45f : 0.1f;
            Along(at, Flat(foe.transform.position), Flat(foe.transform.forward).normalized, config.LaserRadius + Body + turns, config.LaserRange, 0f, left, 0f, key, true, false, turns);
        }

        void SeePipback(Vector2 at, Enemy foe)
        {
            PipbackBrain pip = foe.Pip;
            var config = (PipbackConfig)foe.Config;
            (float since, string key) = Seen(foe, (int)pip.State, pip.State == PipState.Ready || pip.State == PipState.Rock);
            Vector2 from = Flat(foe.transform.position);
            float speed = config.LeapDistance / config.LeapTime;
            switch (pip.State)
            {
                case PipState.Ready when since > _skill.React:
                    Along(at, from, pip.Facing, config.PointRadius + Body + 0.3f, 1.1f, config.LeapDistance, pip.ReadyFor - pip.Time, speed, key, true, false, 0.3f);
                    return;
                case PipState.Leap:
                    Along(at, from, pip.Facing, config.PointRadius + Body, 1.1f, config.LeapDistance * (1f - pip.Time / config.LeapTime), 0f, speed, key, true, false, 0f);
                    return;
                case PipState.Rock when since > _skill.React:
                    // It rolls at whoever it is after, and one can't see at whom: at me, as far as I know.
                    Along(at, from, (at - from).normalized, 0.95f, 0.9f, config.BowlRange, config.RockTime - pip.Time, config.BowlSpeed, key, true, false, 0.3f);
                    return;
                case PipState.Bowl:
                    Along(at, from, pip.Roll.normalized, 0.95f, 0.9f, config.BowlRange, 0f, Mathf.Max(3f, pip.Roll.magnitude), key, true, false, 0f);
                    return;
            }
        }

        /// <summary>Something that goes straight that way: so wide to each side, so far ahead at once, and so much further at that speed.</summary>
        void Along(Vector2 at, Vector2 from, Vector2 way, float wide, float front, float goes, float left, float speed, string key, bool parry, bool low, float spare, bool shell = false)
        {
            var right = new Vector2(way.y, -way.x);
            Vector2 to = at - from;
            float along = Vector2.Dot(to, way), off = Vector2.Dot(to, right), beyond = Mathf.Max(0f, along - front);
            if (along < -0.6f || beyond > goes + 0.3f || Mathf.Abs(off) > wide)
            {
                return;
            }

            // The side they are on already, and it stays that one.
            float side = Will("side" + key, off >= 0f ? 1f : 0f) ? 1f : -1f, aside = wide - spare * 0.5f - off * side, back = front + goes + 0.3f - along;
            bool backs = goes <= 1.5f && back < aside;
            _blows.Add(new Blow { Key = key, Time = left + (speed > 0f ? beyond / speed : 0f), From = from, Parry = parry, Low = low, Shell = shell, Way = backs ? way : right * side, Out = backs ? back : aside });
        }

        /// <summary>Something that strikes everywhere within that far of there.</summary>
        void Round(Vector2 at, Vector2 from, float reach, float left, string key, bool parry, bool low)
        {
            Vector2 to = at - from;
            if (to.magnitude < reach && left > -0.1f)
            {
                _blows.Add(new Blow { Key = key, Time = Mathf.Max(0f, left), From = from, Parry = parry, Low = low, Way = to.sqrMagnitude > 0.01f ? to.normalized : Vector2.right, Out = reach - to.magnitude });
            }
        }

        // ---- What they do about it --------------------------------------------------------------------------------------------

        /// <summary>True when that is all there is to do in this frame.</summary>
        /// <param name="soon">When the first blow lands that they have seen (s).</param>
        bool Answer(TestControls hands, PlayerController me, Act was, ref float soon)
        {
            Vector2 aside = Vector2.zero;
            foreach (Blow blow in _blows)
            {
                if (blow.Time > 1f || !Will(blow.Key, _skill.Skill))
                {
                    continue;
                }

                soon = Mathf.Min(soon, blow.Time);
                if (blow.Parry && Will("parry" + blow.Key, blow.Shell ? 0.9f : _skill.Parries))
                {
                    if (blow.Time < 0.4f)
                    {
                        // Waits for it and looks at it: nothing else until it has come.
                        _eyes = _eyes ?? blow.From;
                        if (blow.Time < PressAhead + ErrorOf(blow.Key) && _parryRest <= 0f)
                        {
                            hands.Held = Act.Parry;
                            _parryRest = 0.3f;
                        }

                        return true;
                    }

                    continue;
                }

                if (blow.Low && me.IsGrounded && Will("jump" + blow.Key, 0.65f))
                {
                    if (blow.Time < JumpAhead)
                    {
                        hands.Held = Act.Jump;
                        _hold = JumpHeld;
                        return true;
                    }

                    if (blow.Time < 0.35f)
                    {
                        return true;
                    }

                    continue;
                }

                if (blow.Out > 0.25f && blow.Time < 0.17f && _rollRest <= 0f && aside == Vector2.zero)
                {
                    Roll(hands, was, blow.Way);
                    return true;
                }

                // At a run, and with a little time in hand.
                if (blow.Time < blow.Out / 6f + 0.3f)
                {
                    aside += blow.Way / (0.2f + blow.Time);
                }
            }

            if (aside == Vector2.zero)
            {
                return false;
            }

            hands.Stick = aside.normalized;
            return true;
        }

        void Roll(TestControls hands, Act was, Vector2 way)
        {
            hands.Stick = way.normalized;
            if (_rollRest <= 0f && was != Act.Roll)
            {
                hands.Held = Act.Roll;
                _rollRest = 0.75f;
            }
        }

        /// <summary>Held fast: the other one cuts them loose, or they tear loose themselves when it flares.</summary>
        void Struggle(TestControls hands, PlayerController me, Act was, IReadOnlyList<Enemy> foes)
        {
            Busy = true;
            Enemy holder = foes.FirstOrDefault(foe => foe.Prisoner == me);
            bool now = holder == null || holder.Snare == null || holder.Snare.Flares && Will($"flare{holder.GetInstanceID()}.{Mathf.FloorToInt(Time.time / 1.2f)}", _skill.Bold);
            hands.Held = now && was == Act.None ? Act.Roll : Act.None;
        }

        // ---- Their own blows ----------------------------------------------------------------------------------------------------

        void Attack(TestControls hands, PlayerController me, Act was, Vector2 at, IReadOnlyList<Enemy> foes, float soon)
        {
            // In the middle of four or more a good player gets out first.
            Enemy[] close = foes.Where(foe => (Flat(foe.transform.position) - at).magnitude < 3.6f).ToArray();
            if (close.Length >= 4 && !close.Any(IsOpen) && !me.IsAttacking && Will("crowd" + Mathf.FloorToInt(Time.time / 2.5f), _skill.Skill))
            {
                Vector2 middle = close.Aggregate(Vector2.zero, (sum, foe) => sum + Flat(foe.transform.position)) / close.Length;
                hands.Stick = (at - middle + new Vector2(0.01f, 0f)).normalized;
                return;
            }

            Enemy prey = foes.OrderBy(foe => Cost(foe, me, at)).First();
            if (prey != _prey)
            {
                (_prey, _preyHealth, _vain) = (prey, prey.Health.Current, 0);
            }

            // Blow after blow without any harm done: another blow, or round to its back.
            if (prey.Health.Current < _preyHealth - 0.01f)
            {
                (_preyHealth, _vain) = (prey.Health.Current, 0);
            }

            Vector2 to = Flat(prey.transform.position) - at, facing = Flat(prey.transform.forward).normalized;
            if (me.SwingId != _swing)
            {
                _swing = me.SwingId;
                _vain += to.magnitude < 2.4f ? 1 : 0;
            }

            var config = prey.Config as MeleeEnemyConfig;
            bool free = prey.Prisoner != null, snare = prey.Snare != null && !prey.Snare.CanBeHurt && !free, shut = prey.Pip != null && !prey.Pip.IsOpen;
            float range = 1.5f, height = prey.transform.position.y - me.transform.position.y;
            if (OutOfReach(prey))
            {
                // Not on top of where it comes up.
                hands.Stick = to.magnitude < 3f ? -to.normalized : Vector2.zero;
                return;
            }

            bool shell = config != null && config.HasShell && !prey.IsTipped, high = height > 1.3f && height < 4f, guards = _vain >= 3 && !shell && !shut && !snare;
            if (guards && Vector2.Dot(-to, facing) > 0f && to.magnitude < 5f && _vain % 6 < 4)
            {
                // Round it, one this way and the other that way.
                Vector2 behind = Flat(prey.transform.position) - facing * 1.3f + new Vector2(facing.y, -facing.x) * (_who % 2 == 0 ? 1.1f : -1.1f);
                Vector2 round = behind - at;
                hands.Stick = (round.normalized + new Vector2(facing.y, -facing.x) * (_who % 2 == 0 ? 0.8f : -0.8f)).normalized;
                if (round.magnitude < 0.8f)
                {
                    _vain = 0;
                }

                return;
            }

            hands.Stick = to.normalized * (to.magnitude > range ? 1f : 0.3f);
            if (to.magnitude > (snare ? 2.6f : range + 0.5f) || soon < _skill.Minds && !(IsOpen(prey) && soon > 0.3f))
            {
                return;
            }

            ComboState combo = me.GetComponent<PlayerCombat>().Combo;
            if (was != Act.None || combo.IsAttacking && combo.Elapsed < 0.44f)
            {
                return;
            }

            if ((high || snare) && me.IsGrounded)
            {
                // What flies, and what only opens to a smash from above.
                _jumpFor = LooksFor + 0.25f;
                hands.Held = Act.Jump;
                return;
            }

            // An echo beside them, as soon as there is somebody it is worth it for: it strikes once more what they strike now.
            EchoCaster echo = me.GetComponent<EchoCaster>();
            bool worth = foes.Count > 1 || prey.Health.Current > 40f;
            if (worth && to.magnitude < 1.9f && soon > 0.6f && _echoRest <= 0f && echo != null && echo.Phase == EchoPhase.Idle && echo.Charges != null && echo.Charges.Ready > 0 && !combo.IsAttacking && Will("echo" + Mathf.FloorToInt(Time.time / 4f), _skill.Echoes))
            {
                hands.Held = Act.Echo;
                _echoRest = 4f;
                return;
            }

            hands.Held = !free && (shell || shut || _vain >= 3) ? Act.Heavy : Act.Light;
        }

        /// <summary>Whom they would rather have in front of them: the smaller the sooner (m).</summary>
        float Cost(Enemy foe, PlayerController me, Vector2 at)
        {
            float cost = (Flat(foe.transform.position) - at).magnitude;
            cost += foe.Prisoner != null && foe.Prisoner != me ? -20f : 0f;
            cost += OutOfReach(foe) ? 20f : IsOpen(foe) ? -4f : 0f;
            cost -= Covers.HasValue && (Flat(foe.transform.position) - Covers.Value).magnitude < 5f ? 3f : 0f;
            return cost + (foe.Ranged != null ? 3f : 0f) - (foe == _prey ? 0.8f : 0f);
        }

        static bool OutOfReach(Enemy foe) => foe.Melee != null && foe.Melee.IsUnder || foe.Snare != null && foe.Snare.IsBuried;

        /// <summary>Up, and a blow at the top: for what flies, or a smash for what is shut.</summary>
        void PlungeOn(TestControls hands, PlayerController me, float dt)
        {
            _jumpFor -= dt;
            if (_prey != null)
            {
                hands.Stick = Vector2.ClampMagnitude(Flat(_prey.transform.position) - Flat(me.transform.position), 1f);
            }

            Act blow = _prey != null && _prey.Snare != null ? Act.Heavy : Act.Light;
            hands.Held = _jumpFor > LooksFor ? Act.Jump : _jumpFor > 0.2f && _jumpFor < 0.27f ? blow : Act.None;
        }

        public static bool IsOpen(Enemy foe)
        {
            return foe.IsTipped || foe.Melee != null && (foe.Melee.State == MeleeState.Recover || foe.Melee.State == MeleeState.Stagger) || foe.Ranged != null && (foe.Ranged.State == RangedState.Recover || foe.Ranged.State == RangedState.Stagger) ||
                foe.Pip != null && foe.Pip.IsOpen || foe.Snare != null && foe.Snare.CanBeHurt;
        }

        /// <summary>Out of the way of a woodcutter's axe. True when there was something to do about it.</summary>
        public bool AsideFrom(TestControls hands, PlayerController me, Woodcutter cutter)
        {
            _rollRest -= Time.deltaTime;
            Vector2 off = Flat(me.transform.position) - cutter.Brain.Position;
            if (me.IsDead || !cutter.Brain.Hunting || !cutter.Brain.Warning || off.magnitude > 4f || !Will($"axe{cutter.GetInstanceID()}.{cutter.Brain.Strokes}", _skill.Skill))
            {
                return false;
            }

            hands.Held = Act.None;
            hands.Stick = off.normalized;
            if (cutter.Brain.TimeToBlow < 0.22f && off.magnitude < 3.2f && _rollRest <= 0f)
            {
                hands.Held = Act.Roll;
                _rollRest = 0.75f;
            }

            return true;
        }
    }
}
