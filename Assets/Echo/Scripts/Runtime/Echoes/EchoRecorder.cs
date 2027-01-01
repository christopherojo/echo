using System;

namespace Echo.Echoes
{
    /// <summary>When an echo recording starts and ends. Plain logic; <see cref="EchoCaster"/> captures the frames.</summary>
    public sealed class EchoRecorder
    {
        readonly EchoConfig _config;

        public EchoRecorder(EchoConfig config)
        {
            _config = config;
        }

        public EchoPhase Phase { get; private set; }

        /// <summary>Extra recording length granted by per-player upgrades (s).</summary>
        public float ExtraRecordTime { get; set; }

        /// <summary>For testing: from the press of the button to the end of the recording (s), whatever else is set; below 0 as usual (N417).</summary>
        public float FixedTime { get; set; } = -1f;

        /// <summary>A foe was struck in this recording.</summary>
        bool _struck;

        float EffectiveRecordTime => FixedTime >= 0f ? FixedTime
            : (_struck ? Math.Min(_config.FightTime, _config.RecordTime) : _config.RecordTime) + ExtraRecordTime;

        float _quiet;

        /// <summary>Time since the button was pressed (s).</summary>
        public float Time { get; private set; }

        /// <summary>How much of the recording time is used (0 to 1).</summary>
        public float Progress => Phase != EchoPhase.Recording ? 0f : Time >= EffectiveRecordTime ? 1f : Time / EffectiveRecordTime;

        public bool BeganThisTick { get; private set; }
        public bool FinishedThisTick { get; private set; }

        /// <summary>True when this moment belongs in the recording.</summary>
        public bool CaptureThisTick { get; private set; }

        /// <param name="pressed">The echo button was pressed: the recording begins at once (N354), or ends early.</param>
        /// <param name="attacking">An attack is in progress, so the recording may run over to finish it.</param>
        /// <param name="interrupted">Staggered, dead or moved by the game: the recording ends before this moment.</param>
        /// <param name="quiet">A foe has been struck, and since then they only walk or stand: soon nothing more is worth waiting for.</param>
        /// <param name="struck">A foe has been struck since the recording began: from then on it is kept short.</param>
        public void Tick(float deltaTime, bool pressed, bool attacking, bool interrupted, bool quiet = false, bool struck = false)
        {
            BeganThisTick = FinishedThisTick = CaptureThisTick = false;
            if (Phase == EchoPhase.Recording)
            {
                if (interrupted)
                {
                    Finish();
                    return;
                }

                Time += deltaTime;
                _struck |= struck;
                CaptureThisTick = true;
                bool timeUp = Time >= EffectiveRecordTime && (!attacking || Time >= EffectiveRecordTime + _config.FinishAttackTime);
                _quiet = quiet ? _quiet + deltaTime : 0f;
                if (pressed || timeUp || FixedTime < 0f && _quiet >= _config.QuietTime)
                {
                    Finish();
                }

                return;
            }

            if (pressed && !interrupted)
            {
                Phase = EchoPhase.Recording;
                _struck = false;
                Time = _quiet = 0f;
                BeganThisTick = CaptureThisTick = true;
            }
        }

        void Finish()
        {
            Phase = EchoPhase.Idle;
            FinishedThisTick = true;
        }
    }
}
