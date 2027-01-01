using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What the people on the stands see and hear of the fight just now.</summary>
    public struct DrumCrowdView
    {
        public DrumPhase Phase;

        /// <summary>How long she is in it, and how long her halt before the fight takes (s).</summary>
        public float PhaseTime, HaltTime;
        public int Stage;

        /// <summary>Her drum has a beat; which one it is, and how long one takes (s).</summary>
        public bool Runs;
        public double Beats;
        public float BeatLength;

        /// <summary>The next stroke (beats), how soon it falls (s), and whether she will really strike it.</summary>
        public double Stroke;
        public float UntilStroke;
        public bool Struck;

        /// <summary>She stamps, or rolls for a great blow into the ground: the stands stamp with her.</summary>
        public bool Stamps;

        /// <summary>In the middle of a row of blows.</summary>
        public bool InRow;

        /// <summary>She has given the stands the sign to throw.</summary>
        public bool Signs;

        /// <summary>She gets her breath: of her drum only the first beat of a bar is left.</summary>
        public bool Rests;

        /// <summary>While she has lost the beat: how many beats, in her next time, until it is there again.</summary>
        public float BackIn;

        public static DrumCrowdView Of(DrumCaptainBrain brain, DrumCaptainConfig config)
        {
            BeatClock clock = brain.Clock;
            double stroke = clock.Runs ? clock.StrokeAfter(clock.Beats) : 0d;
            var view = new DrumCrowdView
            {
                Phase = brain.Phase,
                PhaseTime = brain.PhaseTime,
                HaltTime = config.HaltTime,
                Stage = brain.Stage,
                Runs = clock.Runs,
                Beats = clock.Beats,
                BeatLength = clock.BeatLength,
                Stroke = stroke,
                UntilStroke = clock.Runs ? clock.Until(stroke) : 0f,
                Struck = clock.Runs && brain.Sounds(stroke),
                Stamps = brain.Move == DrumMove.Gather || brain.IsRolling || brain.Show == DrumShow.Rage,
                InRow = brain.Chain.IsRunning,
                Signs = brain.Phase == DrumPhase.Moving && brain.Cue.Take == DrumTake.Sign,
                Rests = brain.IsBreathless,
            };
            if (brain.IsOpen)
            {
                view.BeatLength = config.BeatLengths[Mathf.Min(brain.Stage, config.BeatLengths.Length - 1)];
                view.BackIn = Mathf.Max(0f, brain.OpenLength - brain.PhaseTime) / view.BeatLength + (brain.Phase == DrumPhase.OnKnee ? 1f : 2f);
            }

            return view;
        }
    }

    /// <summary>A sound from the stands: how loud (share), and where on the ring (0 to 1, clockwise from the north), below 0 for everywhere.</summary>
    public readonly struct DrumCrowdCall
    {
        public readonly DrumSound Sound;
        public readonly float Volume, Ring;

        public DrumCrowdCall(DrumSound sound, float volume, float ring = -1f)
        {
            Sound = sound;
            Volume = volume;
            Ring = ring;
        }
    }

    /// <summary>
    /// What the stands of the Muster Ground do. They clap with her drum, never without it: a stroke she leaves out they leave out too, and while
    /// she lifts for a great blow they hold their breath. When she loses the beat it is silent, until a few begin to clap, slowly at first, and
    /// their last clap falls right before the beat is back. Most came to see her; the longer the players hold out the more go over to them, half
    /// of the stands in the last part. When she is beaten they bow, and fade one after another: they were only a memory.
    /// Engine-free apart from the numbers it uses; <see cref="DrumCrowd"/> shows it, Echo/Crowd (the shader) moves the figures.
    /// </summary>
    public sealed class DrumCrowdMood
    {
        /// <summary>The middle of a clap, or a stamp, by so many people lies so long after its start (s).</summary>
        public const float ClapAhead = 0.022f;

        /// <summary>So many are there before the fight: she has drummed for nobody for a long time (share).</summary>
        public const float AFew = 0.12f;

        /// <summary>For so long after she lost the beat nobody makes a sound (s).</summary>
        public const float Hush = 1f;

        /// <summary>When the slow clap falls, in beats before the drum is back.</summary>
        static readonly double[] SlowClaps = { -8d, -6d, -4d, -3d, -2d, -1d };

        /// <summary>Of eight bars they clap through so many, then sway, and in the seventh a wave goes round.</summary>
        const int Phrase = 8, Clapped = 5, WaveBar = 6;

        // How long things last (s).
        const float Kindles = 0.5f, Joy = 1.7f, Shock = 0.9f, WaveTime = 3.2f, ThrowTime = 0.6f, SwingTime = 0.18f;
        const float BowsAfter = 1f, FadesAfter = 4f, Fades = 9f;

        /// <summary>The same shout isn't heard again so soon (s).</summary>
        const float SameAgain = 2.2f;

        // How quickly they get up and sit down again, and the share of the stands that changes sides in a second.
        const float Up = 10f, Down = 3.5f, GoesOver = 0.03f;

        // Who is for the players: at the start of each part, by holding out (whole after so many seconds), and for each parry.
        static readonly float[] ForThem = { 0.05f, 0.22f, 0.4f };
        const float ByTime = 0.1f, ByTimeAfter = 60f, ByParry = 0.012f, ByParries = 0.06f, MostForThem = 0.55f;

        // What they said since the last tick, and what is told with this one.
        readonly List<DrumCrowdCall> _said = new List<DrumCrowdCall>(), _calls = new List<DrumCrowdCall>();
        readonly Dictionary<DrumSound, float> _heard = new Dictionary<DrumSound, float>();
        Vector4 _hers, _theirs, _all, _wave, _throw;
        DrumPhase _phase = DrumPhase.Waiting;
        float _time, _herJoy, _herShock, _theirJoy, _theirShock, _waveLeft, _throwLeft, _held, _parries, _pulse, _sinceBeaten;
        double _claps = double.NegativeInfinity, _stamps = double.NegativeInfinity, _beats;
        int _stage, _slow, _waved = -1;
        bool _lost, _ticks;

        /// <summary>What her people do, and those on the players' side: how many clap, hop, have their arms up, gasp (shares).</summary>
        public Vector4 Hers => _hers;
        public Vector4 Theirs => _theirs;

        /// <summary>All of them: sway, stamp, bow, sit (0 to 1).</summary>
        public Vector4 All => _all;

        /// <summary>The wave: where on the ring, how wide to each side (0 to 1), how strong.</summary>
        public Vector4 Wave => _wave;

        /// <summary>Snowballs: where on the ring they come from, how wide, how strong, and how far the arm has come (0 back, 1 thrown).</summary>
        public Vector4 Throwing => _throw;

        /// <summary>How many are there (share), and whether they come and go in any order instead of round the ring.</summary>
        public float Shown { get; private set; } = AFew;
        public bool InAnyOrder => _phase == DrumPhase.Beaten;

        /// <summary>The share of the stands that is on the players' side.</summary>
        public float Support { get; private set; }

        /// <summary>The beat they move on; whole numbers are where hands meet.</summary>
        public double Beat { get; private set; }

        /// <summary>How much brighter they are just now (share), and how loud their talking is (0 to 1).</summary>
        public float Glow { get; private set; }
        public float Murmur { get; private set; }

        /// <summary>They look at her (0 to 1).</summary>
        public float Watches { get; private set; }

        /// <summary>What is heard from them since the last tick.</summary>
        public IReadOnlyList<DrumCrowdCall> Calls => _calls;

        /// <summary>Something happens on the court. Before the <see cref="Tick"/> of the same frame.</summary>
        public void Hear(DrumEvent one)
        {
            switch (one)
            {
                case DrumEvent.Stroke:
                    _pulse = 1f;
                    break;
                case DrumEvent.Greet:
                case DrumEvent.NewStage:
                    Cheers(Joy);
                    Call(DrumSound.CrowdRoar, 0.8f);
                    break;
                case DrumEvent.PlayerHit:
                    Cheers(Joy);
                    _theirShock = Shock;
                    Call(DrumSound.CrowdRoar, 0.75f - 0.4f * Support);
                    break;
                case DrumEvent.Taunt:
                    Cheers(Joy);
                    Call(DrumSound.CrowdCheer, 0.8f);
                    if (Support > 0.15f)
                    {
                        Call(DrumSound.CrowdBoo, 0.35f + Support);
                    }

                    break;
                case DrumEvent.Bow:
                    Cheers(Joy);
                    Call(DrumSound.CrowdCheer, 0.8f);
                    StartWave(0.6f);
                    break;
                case DrumEvent.Parried:
                    _parries++;
                    _herShock = Shock;
                    _theirJoy = Joy;
                    Call(DrumSound.CrowdGasp, 0.7f - 0.4f * Support);
                    Call(DrumSound.CrowdAnswer, 0.35f + Support);
                    break;
                case DrumEvent.SnowballBack:
                case DrumEvent.EchoBroken:
                    _theirJoy = Joy;
                    Call(DrumSound.CrowdAnswer, 0.4f + Support);
                    break;
                case DrumEvent.EchoComes:
                case DrumEvent.Leaps:
                    _herJoy = _theirShock = Shock;
                    Call(DrumSound.CrowdGasp, 0.6f);
                    break;
                case DrumEvent.Gust:
                    StartWave(0.7f);
                    break;
                case DrumEvent.LostBeat:
                    _herShock = _theirShock = Shock;
                    Call(DrumSound.CrowdGasp, 0.9f);
                    break;
                case DrumEvent.Beaten:
                    _herShock = _theirShock = Shock;
                    Call(DrumSound.CrowdGasp, 0.9f);
                    break;
            }
        }

        /// <summary>Snowballs leave the stands there.</summary>
        public void Throw(float ring)
        {
            _throw.x = Mathf.Repeat(ring, 1f);
            _throwLeft = ThrowTime;
            Call(DrumSound.CrowdThrow, 0.7f, _throw.x);
        }

        public void Tick(float deltaTime, DrumCrowdView view)
        {
            _calls.Clear();
            _calls.AddRange(_said);
            _said.Clear();
            _ticks = true;
            _time += deltaTime;
            if (view.Phase != _phase)
            {
                Turn(view.Phase);
            }

            if (view.Beats < _beats - 0.5d)
            {
                // A new beat, counted from its start.
                _claps = _stamps = double.NegativeInfinity;
                _waved = -1;
            }

            _beats = view.Beats;

            Count(deltaTime);
            var hers = Vector4.zero;
            var theirs = Vector4.zero;
            var all = Vector4.zero;
            float murmur = 0f;
            Watches = Mathf.MoveTowards(Watches, view.Phase == DrumPhase.Waiting ? 0f : 0.9f, deltaTime * 1.5f);
            switch (view.Phase)
            {
                case DrumPhase.Waiting:
                    Shown = Mathf.MoveTowards(Shown, AFew, deltaTime);
                    Support = 0f;
                    Beat = view.Beats;
                    all = new Vector4(0.25f, 0f, 0f, 1f);
                    murmur = 0.12f;
                    break;
                case DrumPhase.Halting:
                    // One after another they remember that they came to see something.
                    float come = Mathf.Clamp01((view.PhaseTime - Kindles) / Mathf.Max(0.1f, view.HaltTime - Kindles));
                    Shown = Mathf.Max(Shown, Mathf.Lerp(AFew, 1f, come));
                    all = new Vector4(0.2f, 0f, 0f, 1f - come);
                    murmur = Mathf.Lerp(0.12f, 1f, come);
                    break;
                case DrumPhase.Beaten:
                    Leave(deltaTime, ref hers, ref theirs, ref all);
                    murmur = _sinceBeaten < BowsAfter ? 0f : 0.2f * Shown;
                    break;
                default:
                    Shown = Mathf.MoveTowards(Shown, 1f, deltaTime);
                    Side(deltaTime, view);
                    if (_lost)
                    {
                        FindBeat(view, ref hers, ref theirs);
                    }
                    else
                    {
                        murmur = GoAlong(deltaTime, view, ref hers, ref theirs, ref all);
                    }

                    break;
            }

            if (view.Phase != DrumPhase.Waiting && !(view.Phase == DrumPhase.Beaten && _sinceBeaten > Shock))
            {
                React(ref hers, _herJoy, _herShock);
                React(ref theirs, _theirJoy, _theirShock);
            }

            _hers = Ease(_hers, hers, deltaTime);
            _theirs = Ease(_theirs, theirs, deltaTime);
            _all = Ease(_all, all, deltaTime);
            Murmur = Mathf.Lerp(Murmur, murmur, 1f - Mathf.Exp(-(murmur < Murmur ? 9f : 2.5f) * deltaTime));
            Glow = 0.14f * _pulse + 0.2f * Mathf.Max(_hers.y, _theirs.y);
            RunWave();
            _throw = new Vector4(_throw.x, 0.045f, Mathf.Clamp01(_throwLeft / (ThrowTime * 0.4f)), Mathf.Clamp01((ThrowTime - _throwLeft) / SwingTime));
            _ticks = false;
        }

        void Turn(DrumPhase phase)
        {
            switch (phase)
            {
                case DrumPhase.Waiting:
                case DrumPhase.Halting:
                    // A new try, and the same people as before.
                    _held = _parries = _herJoy = _herShock = _theirJoy = _theirShock = _waveLeft = _throwLeft = 0f;
                    _stage = 0;

                    // The first beat is still to come: they clap it in.
                    _lost = true;
                    _slow = SlowClaps.Length - 2;
                    break;
                case DrumPhase.OutOfStep:
                case DrumPhase.OnKnee:
                    _lost = true;
                    _slow = 0;
                    _waveLeft = _herJoy = _theirJoy = 0f;
                    _calls.RemoveAll(call => call.Sound != DrumSound.CrowdGasp);
                    break;
                case DrumPhase.Beaten:
                    // Before anything began: she was beaten long ago, and nobody comes for that.
                    _sinceBeaten = _phase == DrumPhase.Waiting ? FadesAfter + Fades : 0f;
                    _waveLeft = _throwLeft = _herJoy = _theirJoy = 0f;
                    break;
            }

            _phase = phase;
        }

        void Count(float deltaTime)
        {
            _herJoy = Mathf.Max(0f, _herJoy - deltaTime);
            _herShock = Mathf.Max(0f, _herShock - deltaTime);
            _theirJoy = Mathf.Max(0f, _theirJoy - deltaTime);
            _theirShock = Mathf.Max(0f, _theirShock - deltaTime);
            _waveLeft = Mathf.Max(0f, _waveLeft - deltaTime);
            _throwLeft = Mathf.Max(0f, _throwLeft - deltaTime);
            _pulse *= Mathf.Exp(-6f * deltaTime);
        }

        /// <summary>Whole groups go over to the players, and nobody goes back.</summary>
        void Side(float deltaTime, DrumCrowdView view)
        {
            if (view.Stage != _stage)
            {
                _stage = view.Stage;
                _held = 0f;
            }

            _held += deltaTime;
            float wanted = ForThem[Mathf.Clamp(_stage, 0, ForThem.Length - 1)] + ByTime * Mathf.Clamp01(_held / ByTimeAfter) + Mathf.Min(ByParries, ByParry * _parries);
            Support = Mathf.Max(Support, Mathf.MoveTowards(Support, Mathf.Min(MostForThem, wanted), GoesOver * deltaTime));
        }

        /// <summary>The fight is on, and there is a beat.</summary>
        float GoAlong(float deltaTime, DrumCrowdView view, ref Vector4 hers, ref Vector4 theirs, ref Vector4 all)
        {
            Beat = view.Beats;
            float warm = view.Stage * 0.5f;
            int bar = (int)Math.Floor(Math.Max(0d, view.Beats) / BeatClock.BeatsInBar), inPhrase = bar % Phrase;
            float their = 0.15f + Support;
            if (view.Stamps)
            {
                all.y = 1f;
                hers.z = 0.3f;
                theirs.z = their * 0.6f;
                Stamp(deltaTime, view);
                return 0.6f;
            }

            if (view.Rests)
            {
                all.x = 0.6f;
                theirs.z = their;
                return 0.5f;
            }

            if (!view.Struck)
            {
                // The hole in the beat is the warning: nothing may fill it.
                hers.z = view.Signs ? 0.6f : 0f;
                return view.Signs ? 0.7f : 0.1f;
            }

            bool claps = view.InRow || inPhrase < Clapped;
            if (claps)
            {
                hers.x = view.InRow ? 0.95f : 0.6f + 0.2f * warm;
                hers.y = view.InRow ? 0.35f : 0.1f * warm;
                theirs.x = 0.4f;
                Clap(deltaTime, view, view.InRow ? 0.6f : 0.42f + 0.1f * warm);
            }
            else
            {
                all.x = 0.8f;
                hers.z = 0.12f;
                if (inPhrase == WaveBar && _waved != bar)
                {
                    _waved = bar;
                    StartWave(0.5f + 0.15f * warm);
                }
            }

            all.x = Mathf.Max(all.x, 0.15f);
            theirs.y = 0.5f * Support;
            theirs.z = their;
            return 0.45f + 0.25f * warm;
        }

        void Clap(float deltaTime, DrumCrowdView view, float volume)
        {
            if (view.Beats >= 0d && view.Stroke > _claps && view.UntilStroke <= ClapAhead + deltaTime * 0.5f)
            {
                _claps = view.Stroke;
                Call(DrumSound.CrowdClap, volume * (view.Stroke % BeatClock.BeatsInBar < 0.01d ? 1.15f : 1f), always: true);
            }
        }

        /// <summary>Boots on every half beat.</summary>
        void Stamp(float deltaTime, DrumCrowdView view)
        {
            double next = Math.Ceiling(view.Beats * 2d) * 0.5d;
            if (view.Runs && next > _stamps && (next - view.Beats) * view.BeatLength <= ClapAhead + deltaTime * 0.5f)
            {
                _stamps = next;
                Call(DrumSound.CrowdStamp, next % 1d < 0.01d ? 0.7f : 0.45f, always: true);
            }
        }

        /// <summary>No beat: they stand and hold their breath, and then a few begin to look for it with their hands.</summary>
        void FindBeat(DrumCrowdView view, ref Vector4 hers, ref Vector4 theirs)
        {
            double at = view.Runs ? view.Beats : -view.BackIn;
            Beat = at;
            bool quiet = !view.Runs && view.PhaseTime < Hush;
            while (_slow < SlowClaps.Length && at + ClapAhead / view.BeatLength >= SlowClaps[_slow])
            {
                // One that is long over isn't clapped any more.
                if (!quiet && at - SlowClaps[_slow] < 0.25d)
                {
                    Call(_slow < 4 ? DrumSound.CrowdHands : DrumSound.CrowdClap, _slow < 4 ? 0.5f + 0.12f * _slow : 0.2f + 0.05f * _slow, always: true);
                }

                _slow++;
            }

            if (!quiet && at > -4.5d)
            {
                hers.x = theirs.x = Mathf.Lerp(0.08f, 0.7f, (float)(at + 4.5d) / 4.5f);
            }

            if (view.Runs && at >= 0d)
            {
                _lost = false;
                Cheers(Joy);
                _theirJoy = Joy;
                Call(DrumSound.CrowdCheer, 0.8f);
            }
        }

        /// <summary>First they can't believe it. Then they bow or hold up a hand, and one after another is gone.</summary>
        void Leave(float deltaTime, ref Vector4 hers, ref Vector4 theirs, ref Vector4 all)
        {
            bool stood = _sinceBeaten < BowsAfter;
            _sinceBeaten += deltaTime;
            Beat += deltaTime * 0.25f;
            if (_sinceBeaten >= BowsAfter)
            {
                all.z = 1f;
                hers.z = theirs.z = 0.25f;
                if (stood)
                {
                    Call(DrumSound.CrowdSigh, 0.9f);
                }
            }

            Shown = Mathf.Min(Shown, 1f - Mathf.Clamp01((_sinceBeaten - FadesAfter) / Fades));
        }

        static void React(ref Vector4 does, float joy, float shock)
        {
            if (shock > 0f)
            {
                does = new Vector4(0f, 0f, 0f, 0.85f);
            }
            else if (joy > 0f)
            {
                does.x = 0f;
                does.y = Mathf.Max(does.y, 0.9f);
                does.z = Mathf.Max(does.z, 0.85f);
            }
        }

        static Vector4 Ease(Vector4 now, Vector4 wanted, float deltaTime)
        {
            for (int i = 0; i < 4; i++)
            {
                now[i] = Mathf.Lerp(now[i], wanted[i], 1f - Mathf.Exp(-(wanted[i] > now[i] ? Up : Down) * deltaTime));
            }

            return now;
        }

        void Cheers(float seconds)
        {
            _herJoy = seconds;
            _herShock = 0f;
        }

        void StartWave(float volume)
        {
            if (_waveLeft <= 0f && !_lost)
            {
                _waveLeft = WaveTime;
                Call(DrumSound.CrowdWave, volume);
            }
        }

        /// <summary>From one end of the stands in the south over the north to the other: the way in lies between them.</summary>
        void RunWave()
        {
            float gone = 1f - _waveLeft / WaveTime;
            _wave = _waveLeft <= 0f ? new Vector4(0f, 0.07f, 0f, 0f) : new Vector4(Mathf.Repeat(0.58f + 0.84f * gone, 1f), 0.07f, Mathf.Clamp01(Mathf.Min(gone, 1f - gone) * 12f), 0f);
        }

        void Call(DrumSound sound, float volume, float ring = -1f, bool always = false)
        {
            if (!always && _heard.TryGetValue(sound, out float last) && _time - last < SameAgain)
            {
                return;
            }

            _heard[sound] = _time;
            (_ticks ? _calls : _said).Add(new DrumCrowdCall(sound, Mathf.Clamp01(volume), ring));
        }
    }
}
