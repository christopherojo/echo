using System;

namespace Echo.Echoes
{
    /// <summary>What an echo does at once for a player who calls it in the middle of something (N419).</summary>
    public enum EchoHelpKind
    {
        /// <summary>Nothing is under way it could help with: an echo is planted as usual.</summary>
        None,

        /// <summary>In the air: it pushes them on.</summary>
        Push,

        /// <summary>In a roll: it stays where they were and takes what would have struck them, and they roll on.</summary>
        Dodge,

        /// <summary>Winding up a heavy: it strikes their blade, which is charged at once and goes further.</summary>
        Strike,

        /// <summary>With the blade up for a parry, or just after one that caught nothing: it holds its own blade up for them.</summary>
        Guard,
    }

    /// <summary>
    /// When an echo can help at once, what that costs, and for how long it stands in for its player, engine-free. The world remembers more
    /// of them than the last two seconds: this echo doesn't repeat, it lends a hand. <see cref="EchoCaster"/> shows it.
    /// </summary>
    public sealed class EchoHelp
    {
        readonly EchoConfig _config;
        bool _pushed;

        public EchoHelp(EchoConfig config)
        {
            _config = config;
        }

        /// <summary>For so much longer it holds its blade up for them (s).</summary>
        public float GuardLeft { get; private set; }

        /// <summary>For so much longer it takes every blow for them (s).</summary>
        public float SafeLeft { get; private set; }

        /// <param name="winding">A heavy that hasn't swung yet.</param>
        /// <param name="parrying">The blade is up, or comes down again after a parry that caught nothing.</param>
        public EchoHelpKind Which(bool airborne, bool rolling, bool winding, bool parrying)
        {
            if (rolling)
            {
                return EchoHelpKind.Dodge;
            }

            if (winding)
            {
                return EchoHelpKind.Strike;
            }

            if (parrying)
            {
                return EchoHelpKind.Guard;
            }

            return airborne ? EchoHelpKind.Push : EchoHelpKind.None;
        }

        /// <summary>One push for each jump.</summary>
        public bool CanDo(EchoHelpKind kind) => kind != EchoHelpKind.Push || !_pushed;

        /// <summary>Parts of a charge it costs.</summary>
        public int Cost(EchoHelpKind kind) => kind switch
        {
            EchoHelpKind.Push => _config.PushParts,
            EchoHelpKind.Dodge => _config.DodgeParts,
            EchoHelpKind.Strike => _config.StrikeParts,
            EchoHelpKind.Guard => _config.GuardParts,
            _ => 0,
        };

        public void Begin(EchoHelpKind kind)
        {
            _pushed |= kind == EchoHelpKind.Push;
            GuardLeft = kind == EchoHelpKind.Guard ? _config.GuardTime : GuardLeft;
            SafeLeft = kind == EchoHelpKind.Dodge ? _config.DodgeSafeTime : SafeLeft;
        }

        public void Tick(float deltaTime, bool grounded)
        {
            _pushed &= !grounded;
            GuardLeft = Math.Max(0f, GuardLeft - deltaTime);
            SafeLeft = Math.Max(0f, SafeLeft - deltaTime);
        }

        /// <summary>A blow is about to strike its player. True if the echo meets it instead; then it is gone.</summary>
        /// <param name="parryable">A blade can hold it. Only a dodge helps against anything else.</param>
        /// <param name="held">It was the guard that met it: whoever struck has been parried.</param>
        public bool Takes(bool parryable, out bool held)
        {
            held = false;
            if (SafeLeft > 0f)
            {
                SafeLeft = 0f;
                return true;
            }

            if (GuardLeft <= 0f || !parryable)
            {
                return false;
            }

            GuardLeft = 0f;
            held = true;
            return true;
        }

        /// <summary>They are down, or somewhere else.</summary>
        public void End() => GuardLeft = SafeLeft = 0f;
    }
}
