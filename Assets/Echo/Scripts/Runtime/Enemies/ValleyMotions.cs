namespace Echo.Enemies
{
    /// <summary>Which clip the Lost Valley's enemies play, from their brains. Names match what LostValleyFoeBuilder cuts from their takes.</summary>
    public static class ValleyMotions
    {
        // The Gleaner. Its whole strokes are its echo's; its own are cut in three, like everybody's.
        public const string Sweep = "Sweep";
        public const string SweepBack = "SweepBack";
        public const string Pull = "Pull";
        public const string BackWindup = "Back_Windup";
        public const string Back = "Back";
        public const string BackRecover = "Back_Recover";
        public const string Spill = "Spill";

        // The Snarebloom.
        public const string Closed = "Closed";
        public const string Tremble = "Tremble";
        public const string Snap = "Snap";
        public const string Hold = "Hold";
        public const string HitHolding = "Hit_Holding";
        public const string Release = "Release";
        public const string Open = "Open";
        public const string Close = "Close";

        // The Pipback.
        public const string Curl = "Curl";
        public const string Rolled = "Rolled";
        public const string Uncurl = "Uncurl";
        public const string Land = "Land";
        public const string Stuck = "Stuck";
        public const string PullOut = "Pull_Out";
        public const string Dizzy = "Dizzy";

        /// <summary>How long a flinch takes (s).</summary>
        public const float FlinchTime = 0.4f;

        /// <summary>From letting go to lying wide open; from its point's landing to stuck, and from stuck to free (s).</summary>
        const float ReleaseTime = 0.7f, LandTime = 0.13f, PullOutTime = 0.24f;

        /// <summary>One sway of a dizzy one (s).</summary>
        const float Sway = 1f;

        /// <summary>A stagger longer than this is an opening: it stays doubled over (s).</summary>
        const float Long = 0.8f;

        /// <param name="back">Its cut goes from its left to its right.</param>
        public static EnemyMotion Gleaner(MeleeEnemyBrain brain, MeleeEnemyConfig config, bool back, bool spilled, HitReaction reaction, float groundSpeed, int take)
        {
            bool cut = brain.Attack == MeleeAttackKind.Cut;
            switch (brain.State)
            {
                case MeleeState.Windup:
                    float lead = brain.IsFollowingUp ? 0f : config.EchoLead;
                    float elapsed = brain.WindupProgress * brain.CurrentWindup;
                    return EchoLead.BodyWaits(elapsed, lead) ? new EnemyMotion(EnemyMotions.Idle)
                        : new EnemyMotion(!cut ? EnemyMotions.Windup : back ? BackWindup : EnemyMotions.CutWindup, EchoLead.Body(brain.CurrentWindup, lead));
                case MeleeState.Strike:
                    return new EnemyMotion(!cut ? EnemyMotions.Strike : back ? Back : EnemyMotions.Cut, config.Attack(brain.Attack).StrikeTime);
                case MeleeState.Recover:
                    return new EnemyMotion(!cut ? EnemyMotions.Recover : back ? BackRecover : EnemyMotions.CutRecover, config.Attack(brain.Attack).RecoverTime);
                case MeleeState.Stagger:
                    return spilled ? new EnemyMotion(Spill, config.SpillTime, 0f, take)
                        : reaction == HitReaction.Parried || brain.CurrentStagger > Long ? new EnemyMotion(EnemyMotions.Parried, 0f, 0f, take)
                        : new EnemyMotion(EnemyMotions.Stagger, brain.CurrentStagger, 0f, take);
                default:
                    return EnemyMotions.Melee(brain.State, brain.Attack, groundSpeed, config, reaction, brain.CurrentStagger, take);
            }
        }

        /// <param name="flinching">It was struck just now.</param>
        public static EnemyMotion Snare(SnarebloomBrain brain, SnarebloomConfig config, bool flinching, int take)
        {
            switch (brain.State)
            {
                case SnareState.Tremble:
                    return new EnemyMotion(Tremble, config.TrembleTime);
                case SnareState.Snap:
                    return new EnemyMotion(Snap, config.SnapTime);
                case SnareState.Hold:
                    return flinching ? new EnemyMotion(HitHolding, FlinchTime, 0f, take) : new EnemyMotion(Hold);
                case SnareState.Open:
                    return brain.Time < ReleaseTime ? new EnemyMotion(Release, ReleaseTime)
                        : flinching ? new EnemyMotion(EnemyMotions.Stagger, FlinchTime, 0f, take)
                        : new EnemyMotion(Open);
                case SnareState.Close:
                    return new EnemyMotion(Close, config.CloseTime);
                case SnareState.Dead:
                    return new EnemyMotion(EnemyMotions.Death);
                default:
                    return new EnemyMotion(Closed);
            }
        }

        public static EnemyMotion Pip(PipbackBrain brain, PipbackConfig config, bool flinching, float groundSpeed, int take)
        {
            switch (brain.State)
            {
                case PipState.Curl:
                    return new EnemyMotion(Curl, config.CurlTime);
                case PipState.Egg:
                case PipState.Rolling:
                    return new EnemyMotion(Rolled);
                case PipState.Uncurl:
                    return new EnemyMotion(Uncurl, config.UncurlTime);
                case PipState.Ready:
                    return new EnemyMotion(EnemyMotions.Windup, config.ReadyTime);
                case PipState.Leap:
                    return new EnemyMotion(EnemyMotions.Strike, config.LeapTime);
                case PipState.Stuck:
                    return brain.Time < LandTime ? new EnemyMotion(Land, LandTime)
                        : config.StuckTime - brain.Time <= PullOutTime ? new EnemyMotion(PullOut, PullOutTime)
                        : new EnemyMotion(Stuck);
                case PipState.Dizzy:
                    return flinching ? new EnemyMotion(EnemyMotions.Stagger, FlinchTime, 0f, take) : new EnemyMotion(Dizzy, Sway);
                case PipState.Dead:
                    return new EnemyMotion(EnemyMotions.Death);
                default:
                    return groundSpeed > EnemyMotions.MovingSpeed ? new EnemyMotion(EnemyMotions.Move, 0f, config.Stride) : new EnemyMotion(EnemyMotions.Idle);
            }
        }
    }
}
