using System;
using System.Collections.Generic;

namespace Echo.World
{
    public enum FlamePhase
    {
        /// <summary>Nobody has it: whoever comes to a fire that burns may take a light from it.</summary>
        Home,
        Carried,
        Flying,

        /// <summary>On the ground, where it lasts only a while.</summary>
        Lying,

        /// <summary>Just gone out. In a moment a fire will give another.</summary>
        Out,
    }

    /// <summary>
    /// Engine-independent rules of the one lantern the party has: who holds it, how it changes hands, and how long it lasts. Where three
    /// or four carry it, it burns down in the same hands, and only somebody who hasn't had it yet makes it burn well again: once round,
    /// and then anew.
    /// </summary>
    public sealed class FlameWork
    {
        readonly FenlightConfig _config;
        int _last = -1;
        float _rest;
        float _sinceTouch = float.MaxValue;

        /// <summary>Who has had it this round, and whose turn it can be at all: empty where it doesn't go round.</summary>
        readonly List<int> _had = new List<int>(), _round = new List<int>();

        public FlameWork(FenlightConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Strength = Full;
        }

        public FlamePhase Phase { get; private set; } = FlamePhase.Home;

        /// <summary>The player who carries it, or -1.</summary>
        public int Bearer { get; private set; } = -1;

        /// <summary>Whoever held it last, or -1.</summary>
        public int Last => _last;

        /// <summary>Seconds in this phase.</summary>
        public float Elapsed { get; private set; }

        /// <summary>How far whoever stands beside it has got with taking it, 0 to 1. It sinks again once they step away.</summary>
        public float Taking { get; private set; }

        /// <summary>In the middle of a fight nobody has time to stand about: it is taken as fast as from the ground.</summary>
        public bool Quick { get; set; }
        public float TakeTime => Quick || Phase == FlamePhase.Lying ? _config.TakeTimeQuick : _config.TakeTime;

        /// <summary>Touches it can still take.</summary>
        public int Strength { get; private set; }

        /// <summary>A second lantern round it: the next time its bearer falls into the water it stays alight.</summary>
        public bool Spare { get; set; }

        /// <summary>One player only: it lasts longer.</summary>
        public bool Alone { get; set; }
        public int Full => Alone ? _config.TouchesAlone : _config.Touches;
        public float BurnTime => Alone ? _config.BurnTimeAlone : _config.BurnTime;

        /// <summary>Three or four carry it in turns. Not in the middle of a fight.</summary>
        public bool GoesRound => _round.Count > 2 && !Quick;

        /// <summary>What is left of the time it burns in these hands, 1 to 0.</summary>
        public float InHands { get; private set; } = 1f;

        /// <summary>1 while it burns well, down to 0 as it dies on the ground, or in hands that have had it too long.</summary>
        public float Life => Phase == FlamePhase.Out ? 0f : Phase == FlamePhase.Lying ? Math.Max(0f, 1f - Elapsed / BurnTime) : GoesRound ? InHands : 1f;
        public bool Burns => Phase != FlamePhase.Out;

        /// <summary>How often somebody caught it out of the air, and how often it went out.</summary>
        public int Catches { get; private set; }
        public int Losses { get; private set; }

        /// <summary>Whoever has had it this round can carry it on, but makes it burn no better.</summary>
        public bool HasHadIt(int who) => _had.Contains(who);

        /// <summary>Tells it who stands on their feet. It goes round among them if they are more than two.</summary>
        public void Among(IReadOnlyList<int> standing)
        {
            _round.Clear();
            for (int i = 0; i < standing.Count; i++)
            {
                _round.Add(standing[i]);
            }

            CloseRound();
        }

        public void Tick(float deltaTime)
        {
            if (Phase == FlamePhase.Carried && GoesRound)
            {
                InHands = Math.Max(0f, InHands - deltaTime / Math.Max(0.01f, _config.HandTime));
                if (InHands <= 0f)
                {
                    GoOut();
                }
            }

            Elapsed += deltaTime;
            _rest -= deltaTime;
            _sinceTouch += deltaTime;
            if (Phase == FlamePhase.Lying && Elapsed >= BurnTime)
            {
                GoOut();
            }
            else if (Phase == FlamePhase.Out && Elapsed >= _config.OutTime)
            {
                Strength = Full;
                Enter(FlamePhase.Home);
            }
        }

        /// <summary>Tells it who stands within reach with free hands, or -1. Whoever stays takes it.</summary>
        /// <returns>True once they have it.</returns>
        public bool Offer(int who, float deltaTime)
        {
            if (Phase != FlamePhase.Home && Phase != FlamePhase.Lying)
            {
                return false;
            }

            float step = deltaTime / Math.Max(0.001f, TakeTime);
            if (who < 0 || who == _last && _rest > 0f)
            {
                Taking = Math.Max(0f, Taking - step);
                return false;
            }

            Taking = Math.Min(1f, Taking + step);
            if (Taking < 1f)
            {
                return false;
            }

            Hold(who);
            return true;
        }

        /// <summary>Out of the air. Never by whoever threw it.</summary>
        public bool Catch(int who)
        {
            if (Phase != FlamePhase.Flying || who == _last)
            {
                return false;
            }

            Catches++;
            Hold(who);
            return true;
        }

        public void Throw()
        {
            if (Phase == FlamePhase.Carried)
            {
                LetGo();
                Enter(FlamePhase.Flying);
            }
        }

        /// <summary>Put down, dropped, or come down at the end of a throw.</summary>
        public void Lie()
        {
            if (Phase == FlamePhase.Carried)
            {
                LetGo();
            }

            if (Phase != FlamePhase.Out)
            {
                Enter(FlamePhase.Lying);
            }
        }

        /// <summary>Its bearer is in the water, or it fell in.</summary>
        /// <returns>True if that put it out.</returns>
        public bool Drench()
        {
            if (Phase == FlamePhase.Out)
            {
                return false;
            }

            if (Spare && Phase == FlamePhase.Carried)
            {
                Spare = false;
                return false;
            }

            GoOut();
            return true;
        }

        /// <summary>A Snuffwing got to it.</summary>
        /// <returns>True if that was one touch too many.</returns>
        public bool Touch()
        {
            if (Phase == FlamePhase.Out || Phase == FlamePhase.Home || _sinceTouch < _config.TouchRest)
            {
                return false;
            }

            _sinceTouch = 0f;
            Strength--;
            if (Strength > 0)
            {
                return false;
            }

            GoOut();
            return true;
        }

        /// <summary>At a fire it burns as well as ever, and a new round begins.</summary>
        public void Kindle()
        {
            Strength = Full;
            NewRound();
        }

        /// <summary>Gone without a loss, for a new try.</summary>
        public void Reset()
        {
            Bearer = -1;
            Strength = Full;
            NewRound();
            Enter(FlamePhase.Home);
        }

        void NewRound()
        {
            InHands = 1f;
            _had.Clear();
            if (Bearer >= 0)
            {
                _had.Add(Bearer);
            }
        }

        /// <summary>Everybody has had it: from whoever has it now it goes round once more.</summary>
        void CloseRound()
        {
            if (_round.Count > 0 && _round.TrueForAll(_had.Contains))
            {
                _had.Clear();
                if (Bearer >= 0)
                {
                    _had.Add(Bearer);
                }
            }
        }

        void Hold(int who)
        {
            Bearer = who;
            _last = who;
            if (!_had.Contains(who))
            {
                _had.Add(who);
                InHands = 1f;
                CloseRound();
            }

            Enter(FlamePhase.Carried);
        }

        void LetGo()
        {
            _last = Bearer;
            _rest = _config.RestTime;
            Bearer = -1;
        }

        void GoOut()
        {
            Losses++;
            if (Phase == FlamePhase.Carried)
            {
                LetGo();
            }

            NewRound();
            Enter(FlamePhase.Out);
        }

        void Enter(FlamePhase phase)
        {
            Phase = phase;
            Elapsed = 0f;
            Taking = 0f;
        }
    }
}
