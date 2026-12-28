using System;
using System.Collections.Generic;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>A boss as the simulated pair sees it: whether the fight is on, what threatens, and what each of them does about it.</summary>
    abstract class PairFight
    {
        protected readonly float Skill;
        protected readonly float React;
        protected readonly float Bold;
        protected readonly int Seed;
        /// <summary>Seats for a party of four too (see PartyTrials).</summary>
        const int Seats = 4;

        protected readonly float[] _rollRest = new float[Seats];
        protected readonly float[] _jumpRest = new float[Seats];
        protected readonly float[] _parryRest = new float[Seats];

        /// <summary>What each of them keeps an eye on in this frame; null for nothing.</summary>
        protected readonly Vector2?[] Eyes = new Vector2?[Seats];

        /// <summary>A jump holds the button until so much of its rest is left (s): 0.3 s, so that they are above what is low for as long as they can be.</summary>
        protected const float JumpRest = 0.45f;
        const float JumpHeld = 0.15f;

        readonly PairLook[] _looks = { new PairLook(), new PairLook(), new PairLook(), new PairLook() };
        readonly bool _plants;
        readonly float[] _planting = { -1f, -1f, -1f, -1f };
        readonly float[] _recorded = new float[Seats];
        readonly Dictionary<string, bool> _will = new Dictionary<string, bool>();
        readonly System.Random _dice;

        protected PairFight(PairSkill skill, int seed)
        {
            (Skill, React, Bold, Seed) = (skill.Skill, skill.React, skill.Bold, seed);
            _plants = skill.Plants;
            _dice = new System.Random(seed);
        }

        public abstract string Name { get; }
        public abstract bool Begun { get; }
        public abstract bool Won { get; }
        public abstract int Wipes { get; }

        /// <summary>What it has left (0 to 1).</summary>
        public abstract float Left { get; }

        /// <summary>A piece of the crown lies there when it has fallen.</summary>
        public virtual bool LeavesPiece => false;

        /// <summary>It stands open for blows now.</summary>
        public abstract bool IsOpen { get; }

        /// <summary>Something of it is on its way to somebody, or winds up.</summary>
        public abstract bool Threatens { get; }

        /// <summary>What it does now; whoever is hurt was hurt by that.</summary>
        public abstract string Doing { get; }
        public abstract Vector2 At { get; }

        /// <summary>Common foes join it, and whoever has one of them close by has to deal with that first.</summary>
        public virtual bool HasCompany => false;

        /// <summary>How often each of its blows met somebody, where the fight itself counts them.</summary>
        public virtual IReadOnlyDictionary<string, int> Hits => null;

        /// <summary>What else there is to say about this one; null for nothing.</summary>
        public virtual IDictionary<string, object> More => null;

        // How often it stood open, and what it was doing then; and how much it had left whenever a try was lost, and at the time limit.
        readonly Dictionary<string, int> _openings = new Dictionary<string, int>();
        readonly List<string> _tries = new List<string>();
        float _share = 1f, _lasted;
        float? _atTheLimit;
        int _wiped;
        bool _stoodOpen;

        /// <summary>Once a frame, whoever plays: counts what the line about this fight tells.</summary>
        public void Count()
        {
            if (Wipes != _wiped)
            {
                _tries.Add($"{_share:P0} left after {_lasted:F0} s");
                (_wiped, _lasted) = (Wipes, 0f);
            }

            bool open = Begun && !Won && IsOpen;
            if (open && !_stoodOpen)
            {
                _openings[Doing] = (_openings.TryGetValue(Doing, out int times) ? times : 0) + 1;
            }

            _stoodOpen = open;
            CountRows();
            if (Begun && !Won)
            {
                (_share, _lasted) = (Left, _lasted + Time.deltaTime);
            }
        }

        /// <summary>Their time is over: from here on it is only made to end.</summary>
        public void Limit() => _atTheLimit ??= Left;

        /// <summary>How it strings its attacks together; null if it doesn't.</summary>
        protected virtual BossChain Chain => null;

        /// <summary>How often so many of its attacks came in one row.</summary>
        readonly SortedDictionary<string, int> _rows = new SortedDictionary<string, int>();
        int _inRow;

        /// <summary>Once a frame: a row is over when the next one begins, or when nothing more follows.</summary>
        void CountRows()
        {
            int begun = Chain?.Begun ?? 0;
            if (begun < _inRow)
            {
                string of = _inRow.ToString();
                _rows[of] = (_rows.TryGetValue(of, out int so) ? so : 0) + 1;
            }

            _inRow = begun;
        }

        public IDictionary<string, object> Told()
        {
            var told = new Dictionary<string, object> { ["openings"] = _openings, ["lostTries"] = _tries, ["leftAtTheLimit"] = _atTheLimit, ["rows"] = _rows };
            foreach (KeyValuePair<string, object> more in More ?? new Dictionary<string, object>())
            {
                told[more.Key] = more.Value;
            }

            return told;
        }

        /// <summary>How many echoes they planted on purpose.</summary>
        protected int Planted { get; private set; }

        /// <summary>What this one has done to it so far. Only whether it has grown matters.</summary>
        /// <param name="counted">What the stage has counted for them.</param>
        public virtual int Dealt(int who, int counted) => counted;

        /// <summary>Once a frame, before anybody plays.</summary>
        public virtual void Tick()
        {
        }

        /// <summary>One frame of one player's fight, and that they look where they have to.</summary>
        public void Frame(TestControls h, PlayerController p, int who, int players)
        {
            Eyes[who] = At;
            Play(h, p, who, players);
            _looks[who].Turn(h, p, Eyes[who]);
        }

        /// <summary>What one player does in a frame.</summary>
        protected abstract void Play(TestControls h, PlayerController p, int who, int players);

        /// <summary>Ends it, whatever it takes: asked every frame until it is won.</summary>
        public abstract void Beat();

        protected static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        /// <summary>Whether this one deals rightly with this threat: decided once for each.</summary>
        protected bool Will(int who, string threat, float chance)
        {
            string key = who + threat;
            if (!_will.TryGetValue(key, out bool will))
            {
                _will[key] = will = _dice.NextDouble() < chance;
            }

            return will;
        }

        protected static void Strike(TestControls h, PlayerController p, Act was, Vector2 to, Act with = Act.Light)
        {
            ComboState combo = p.GetComponent<PlayerCombat>().Combo;
            h.Stick = to.normalized * 0.3f;
            if (was == Act.None && (!combo.IsAttacking || combo.Elapsed > 0.42f))
            {
                h.Held = with;
            }
        }

        protected static HitInfo Crushing(Vector2 forward)
        {
            return new HitInfo(99999f, AttackKind.AerialHeavy, -1, new Vector3(-forward.x, 0f, -forward.y), 0f);
        }

        protected static IReadOnlyDictionary<string, int> Counted<T>(int[] hits) where T : Enum
        {
            var by = new Dictionary<string, int>();
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] > 0)
                {
                    by[Enum.GetName(typeof(T), i) ?? i.ToString()] = hits[i];
                }
            }

            return by;
        }

        // ---- What the simpler fights share ----------------------------------------------------------------------------------

        /// <summary>Lets go of everything but a jump that isn't over. Gives what was held before.</summary>
        protected Act Begin(TestControls h, int who)
        {
            Act was = h.Held;
            h.Held = Act.None;
            h.Stick = Vector2.zero;
            _rollRest[who] -= Time.deltaTime;
            _jumpRest[who] -= Time.deltaTime;
            _parryRest[who] -= Time.deltaTime;
            if (_jumpRest[who] > JumpHeld)
            {
                h.Held = Act.Jump;
            }

            return was;
        }

        protected void Jump(TestControls h, int who)
        {
            if (_jumpRest[who] <= 0f)
            {
                h.Held = Act.Jump;
                _jumpRest[who] = JumpRest;
            }
        }

        protected void Roll(TestControls h, int who, Act was, Vector2 way)
        {
            h.Stick = way.normalized;
            if (_rollRest[who] <= 0f && was != Act.Roll)
            {
                h.Held = Act.Roll;
                _rollRest[who] = 0.75f;
            }
        }

        protected void Parry(TestControls h, int who)
        {
            if (_parryRest[who] <= 0f)
            {
                h.Held = Act.Parry;
                _parryRest[who] = 0.5f;
            }
        }

        protected static void Go(TestControls h, Vector2 me, Vector2 to, float near = 0.4f)
        {
            Vector2 way = to - me;
            if (way.magnitude > near)
            {
                h.Stick = way.normalized;
            }
        }

        /// <summary>To the side of it they are on already, and it stays that side for as long as it is the same threat.</summary>
        /// <param name="aside">How far they are to its right (m).</param>
        protected float SideOf(int who, string threat, float aside) => Will(who, "side" + threat, aside >= 0f ? 1f : 0f) ? 1f : -1f;

        /// <summary>That way, or the other way round where it would lead off the floor.</summary>
        protected static Vector2 Safe(Vector2 me, Vector2 way, Vector2 middle, float radius)
        {
            return (me + way.normalized * 2.5f - middle).magnitude > radius - 0.8f ? -way : way;
        }

        /// <summary>Whether this one plants an echo now. If so <see cref="Planting"/> does it, over the next second.</summary>
        /// <param name="when">Decided once for each of these.</param>
        protected bool MayPlant(PlayerController p, int who, string when, float chance)
        {
            EchoCaster echo = p.GetComponent<EchoCaster>();
            if (!_plants || _planting[who] >= 0f || echo.Phase != EchoPhase.Idle || echo.Charges == null || echo.Charges.Ready <= 0 || !p.IsGrounded || p.IsAttacking || !Will(who, "plant" + when, chance))
            {
                return false;
            }

            // Once for each.
            _will[who + "plant" + when] = false;
            (_planting[who], _recorded[who]) = (0f, 0f);
            return true;
        }

        /// <summary>One frame of planting an echo that strikes that way. False when there is none in hand.</summary>
        protected bool Planting(TestControls h, PlayerController p, int who, Act was, Vector2 way)
        {
            if (_planting[who] < 0f)
            {
                return false;
            }

            EchoPhase phase = p.GetComponent<EchoCaster>().Phase;
            _planting[who] += Time.deltaTime;
            if (_planting[who] > 3f || _recorded[who] > 0f && phase == EchoPhase.Idle)
            {
                Planted += _recorded[who] > 0f ? 1 : 0;
                _planting[who] = -1f;
                return false;
            }

            if (phase == EchoPhase.Idle && _recorded[who] <= 0f && PairLook.Off(p, way) > 25f)
            {
                // Turned to it first: once the echo is asked for, the first step is already recorded.
                h.Stick = way.normalized;
                return true;
            }

            _recorded[who] += phase == EchoPhase.Recording ? Time.deltaTime : 0f;
            bool ends = _recorded[who] > 0.6f;
            h.Stick = phase == EchoPhase.Recording ? way.normalized * 0.3f : Vector2.zero;
            if (was == Act.None)
            {
                h.Held = phase == EchoPhase.Idle || ends ? Act.Echo : !p.IsAttacking ? Act.Light : Act.None;
            }

            return true;
        }

        /// <summary>Over a ring that comes this way.</summary>
        protected bool OverRings(TestControls h, int who, Vector2 me, RingWaves waves)
        {
            for (int i = 0; i < waves.Count; i++)
            {
                float gap = (me - waves.Centre(i)).magnitude - waves.Radius(i);
                if (gap > 0f && gap < 1.6f && Will(who, "ring" + waves.Centre(i) + Mathf.RoundToInt(Time.time / 4f), Skill))
                {
                    Jump(h, who);
                    return true;
                }
            }

            return false;
        }
    }
}
