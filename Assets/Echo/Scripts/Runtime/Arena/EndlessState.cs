using System;

namespace Echo.Arena
{
    public enum EndlessPhase
    {
        /// <summary>Until somebody stands on the stone in the middle.</summary>
        Waiting,

        /// <summary>A short breath; the ground changes.</summary>
        Breath,
        Fighting,

        /// <summary>All are down.</summary>
        Fallen,

        /// <summary>What it came to.</summary>
        Page,
    }

    /// <summary>
    /// Engine-independent course of an endless fight: a breath, a wave, a breath and the next, until all are down at once. It counts
    /// what will stand on the page.
    /// </summary>
    public sealed class EndlessState
    {
        readonly EndlessConfig _config;
        float _breath;
        bool _bossFell;
        float _bossAt;

        public EndlessState(EndlessConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
        }

        public EndlessPhase Phase { get; private set; } = EndlessPhase.Waiting;

        /// <summary>How long it has been so (s).</summary>
        public float PhaseTime { get; private set; }

        /// <summary>The one that is fought, or that comes next.</summary>
        public int Wave { get; private set; }

        /// <summary>The last one that has come: how far they got.</summary>
        public int Reached { get; private set; }
        public int Foes { get; private set; }
        public int Bosses { get; private set; }

        /// <summary>From the first step to the last fall (s).</summary>
        public float Time { get; private set; }

        /// <summary>The most who ever played in it: whoever leaves in the middle has helped until then, and it counts as theirs too.</summary>
        public int Party { get; private set; }

        /// <summary>Begun with the first wave, not somewhere in the middle to look at something.</summary>
        public bool IsWhole { get; private set; }

        public bool IsRunning => Phase == EndlessPhase.Breath || Phase == EndlessPhase.Fighting;

        /// <summary>True on the tick a wave steps out, one is over, the last player fell, and the page comes.</summary>
        public bool WaveBegins { get; private set; }
        public bool WaveEnds { get; private set; }
        public bool RunEnds { get; private set; }
        public bool PageComes { get; private set; }

        /// <returns>False while one runs already.</returns>
        public bool Begin(int players, int firstWave = 1)
        {
            if (Phase != EndlessPhase.Waiting)
            {
                return false;
            }

            Wave = Math.Max(1, firstWave);
            Reached = Foes = Bosses = 0;
            Time = 0f;
            Party = players;
            IsWhole = Wave == 1;
            _bossFell = false;
            _breath = _config.FirstBreath;
            Enter(EndlessPhase.Breath);
            return true;
        }

        /// <param name="left">Foes and bosses on the ground, and those who wait.</param>
        /// <param name="ready">The ground lies still.</param>
        public void Tick(float deltaTime, int players, int left, bool allDown, bool ready)
        {
            WaveBegins = WaveEnds = RunEnds = PageComes = false;
            PhaseTime += deltaTime;
            if (IsRunning)
            {
                Time += deltaTime;
                Party = Math.Max(Party, players);
                if (allDown)
                {
                    RunEnds = true;
                    Enter(EndlessPhase.Fallen);
                    return;
                }
            }

            switch (Phase)
            {
                case EndlessPhase.Breath when PhaseTime >= _breath && ready:
                    Reached = Wave;
                    WaveBegins = true;
                    Enter(EndlessPhase.Fighting);
                    break;

                // Not on the tick they are only just called.
                case EndlessPhase.Fighting when left <= 0 && PhaseTime > deltaTime:
                    // Its fall is a part of the breath after it.
                    _breath = _bossFell ? Math.Max(_config.Breath, _config.BreathAfterBoss - (Time - _bossAt)) : _config.Breath;
                    _bossFell = false;
                    Wave++;
                    WaveEnds = true;
                    Enter(EndlessPhase.Breath);
                    break;

                case EndlessPhase.Fallen when PhaseTime >= _config.PageAfter:
                    PageComes = true;
                    Enter(EndlessPhase.Page);
                    break;
            }
        }

        public void CountFoe() => Foes += IsRunning ? 1 : 0;

        public void CountBoss()
        {
            if (IsRunning)
            {
                Bosses++;
                _bossFell = true;
                _bossAt = Time;
            }
        }

        /// <summary>Back to the start.</summary>
        public void Leave()
        {
            Wave = 0;
            Enter(EndlessPhase.Waiting);
        }

        void Enter(EndlessPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }
    }
}
