using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum DrumPhase
    {
        /// <summary>Drumming into the pass, her back to everybody.</summary>
        Waiting,

        /// <summary>She has felt them: the beat stops, and she looks round.</summary>
        Halting,
        Marching,

        /// <summary>In one of her moves.</summary>
        Moving,

        /// <summary>She has lost the beat: wide open.</summary>
        OutOfStep,

        /// <summary>Parried out of the Downbeat: wide open, for a shorter time.</summary>
        OnKnee,
        Beaten,
    }

    public enum DrumMove
    {
        None,
        Strokes,
        Downbeat,
        Broadside,
        EverybodyUp,
        AboutTurn,
        Call,

        /// <summary>The end of her entrance: about-face, and the first stroke.</summary>
        Face,

        /// <summary>Looks for the beat, and finds it.</summary>
        Find,
        Rise,

        /// <summary>Between two stages: she stamps the new beat.</summary>
        Gather,

        /// <summary>Her sign to the stands, and the crowd throws snowballs.</summary>
        Throw,
        Gale,

        /// <summary>With the gale behind her.</summary>
        Rush,
        Feint,
        Leap,

        /// <summary>She and her echo, from two sides.</summary>
        Duet,
    }

    /// <summary>What her body does for one part of a move.</summary>
    public enum DrumTake
    {
        Stroke,
        Downbeat,
        Broadside,
        Roll,
        Slam,
        AboutTurn,
        Call,
        Face,
        Find,
        Rise,
        Stamp,

        /// <summary>Her beaters knock together over her head.</summary>
        Sign,

        /// <summary>A beater goes round over her head, and then points where the wind will blow.</summary>
        Whirl,
        Gale,

        /// <summary>One beat bent low, one beat on her way.</summary>
        Rush,

        /// <summary>The beaters go round behind her back, and then she only stands there.</summary>
        Twirl,

        /// <summary>The roll has broken off: both arms up, and nothing.</summary>
        Hush,

        /// <summary>Onto her drum, on it, off it, and without it until it is there again.</summary>
        Mount,
        Perch,
        Leap,
        Catch,
    }

    /// <summary>One part of a move: from which beat on it is seen, and on which it lands.</summary>
    public readonly struct DrumCue
    {
        public readonly DrumTake Take;
        public readonly double Start, Land;

        /// <summary>With her left hand, or to her left.</summary>
        public readonly bool Left;

        public DrumCue(DrumTake take, double start, double land, bool left = false)
        {
            Take = take;
            Start = start;
            Land = land;
            Left = left;
        }

        /// <summary>A beater that a blade can meet.</summary>
        public bool CanBeParried => Take == DrumTake.Stroke || Take == DrumTake.Downbeat || Take == DrumTake.AboutTurn;

        /// <summary>A stroke held back over a beat that passes in silence.</summary>
        public bool IsHeld => Take == DrumTake.Stroke && Land - Start > 1.2d;
    }

    /// <summary>What has just hit somebody.</summary>
    public enum DrumBlow
    {
        Stroke,
        Downbeat,
        Blast,
        Wave,
        Ground,
        Turn,
        Company,
        Accent,

        /// <summary>A snowball from the stands. A blade held against it sends it back.</summary>
        Snowball,
        Rush,

        /// <summary>She comes down out of her leap.</summary>
        Landing,

        /// <summary>Her drum rolls over them.</summary>
        Drum,
    }

    public readonly struct DrumStrike
    {
        public readonly int Id;
        public readonly DrumBlow Blow;

        /// <summary>Where it sends them.</summary>
        public readonly Vector2 Way;
        public readonly Vector2 From;

        /// <summary>Her echo struck it, not she.</summary>
        public readonly bool ByEcho;

        /// <summary>Which snowball it was; null for anything else.</summary>
        public readonly DrumSnowball Ball;

        public DrumStrike(int id, DrumBlow blow, Vector2 way, Vector2 from, bool byEcho = false, DrumSnowball ball = null)
        {
            Id = id;
            Blow = blow;
            Way = way;
            From = from;
            ByEcho = byEcho;
            Ball = ball;
        }
    }

    /// <summary>What happened in a tick, for eyes and ears.</summary>
    public enum DrumEvent
    {
        /// <summary>The drum is struck.</summary>
        Stroke,

        /// <summary>A whole beat: a boot comes down, whether the drum is struck or not.</summary>
        Foot,
        Landed,
        WaveSent,
        CompanyCalled,
        CompanyStep,
        LostBeat,
        FoundBeat,
        NewStage,

        /// <summary>She plays to the crowd, because she caught somebody or shrugged off a blow.</summary>
        Taunt,

        /// <summary>Snowballs leave the stands.</summary>
        CrowdThrows,

        /// <summary>Her gale begins.</summary>
        Gust,

        /// <summary>A blade has held up one of her blows.</summary>
        Parried,

        /// <summary>One of her blows has really hurt somebody.</summary>
        PlayerHit,
        Beaten,

        /// <summary>At the end of a long row she bows to the crowd.</summary>
        Bow,

        /// <summary>She has the beat again, and stamps because she had lost it.</summary>
        Rage,

        /// <summary>Before the first bar: a beater goes up for the stands.</summary>
        Greet,

        /// <summary>A snowball that somebody sent back has struck her.</summary>
        SnowballBack,

        /// <summary>Her echo steps out of her.</summary>
        EchoComes,

        /// <summary>A stroke of her echo falls.</summary>
        EchoStrikes,
        EchoBroken,

        /// <summary>She springs onto her own drum, and off it over the court.</summary>
        Mounts,
        Leaps,

        /// <summary>She has had enough while she stood open, and tears herself loose.</summary>
        TornLoose,
    }

    /// <summary>Which beater strikes.</summary>
    public enum DrumHand
    {
        Right,
        Left,
        Both,
    }

    /// <summary>What a blow met.</summary>
    public enum DrumAnswer
    {
        /// <summary>Iron, the barrel, or a slack skin.</summary>
        Iron,

        /// <summary>A loose skin between two strokes.</summary>
        WrongNote,

        /// <summary>A skin right on the stroke: it throws the blade back.</summary>
        Tight,

        /// <summary>She is open.</summary>
        Open,
    }

    /// <summary>A wall of snow on its way from one of her skins.</summary>
    public sealed class DrumWave
    {
        public Vector2 From, Way;
        public float Gone, Length;
        public Vector2 At => From + Way * Gone;
        internal HashSet<int> Struck;
    }

    /// <summary>
    /// The Drum Captain's fight. She does nothing between two beats but stand: steps, turns and blows all come on them, and every blow falls
    /// on a stroke of her drum. Players take the beat away from her: they strike a skin between two strokes, first one, then the other. When
    /// she has lost it she is wide open until she finds it again. Engine-free for tests; the scene side is <see cref="DrumCaptain"/>.
    /// Her other parts: rows (.Rows), wind and snowballs (.Storm), the leap (.Leap), her echo (.Echo), what she does for the crowd (.Show).
    /// </summary>
    public sealed partial class DrumCaptainBrain
    {
        const int Right = 0, Left = 1;

        /// <summary>So much of a beat before a blow she takes the long step into it.</summary>
        const float StepsIn = 0.5f;

        /// <summary>Somebody so little behind the row is still in it (m).</summary>
        const float LanceBehind = 0.4f;

        /// <summary>The snow wall begins this far out from her middle (m).</summary>
        const float WaveStart = 1.2f;

        readonly DrumCaptainConfig _config;
        readonly Vector2 _middle, _post, _front;
        readonly float _radius;
        readonly System.Random _dice;
        readonly List<DrumStrike> _strikes = new List<DrumStrike>();
        readonly List<DrumEvent> _events = new List<DrumEvent>();

        /// <summary>What blows have brought about since the last tick; told with the next.</summary>
        readonly List<DrumEvent> _between = new List<DrumEvent>();
        readonly List<DrumHand> _drummed = new List<DrumHand>();
        readonly List<DrumCue> _cues = new List<DrumCue>();
        readonly List<DrumRank> _ranks = new List<DrumRank>();
        readonly List<DrumWave> _waves = new List<DrumWave>();
        readonly HashSet<int> _struck = new HashSet<int>();
        readonly double[] _slackUntil = new double[2];
        readonly List<(double at, Vector2 from, Vector2 way)> _toCome = new List<(double, Vector2, Vector2)>();

        IReadOnlyList<BossTarget> _targets = Array.Empty<BossTarget>();
        int _landed, _target = -1, _rest, _lastSide = -1;
        double _end, _lastNote, _sinceStruck, _sinceGround, _sinceCall;
        float _activeLeft, _stride, _toStep, _stepAll, _beside, _behind, _airLeft;
        DrumMove _wish = DrumMove.None, _last = DrumMove.None;
        DrumCue _active;
        Vector2 _calls;
        HashSet<int> _waveStruck = new HashSet<int>();

        /// <param name="middle">Of her round ground, and that ground's radius. How high targets are counts from its floor.</param>
        /// <param name="post">Where she drums before the fight, looking <paramref name="front"/>: away from it.</param>
        public DrumCaptainBrain(DrumCaptainConfig config, Vector2 middle, float radius, Vector2 post, Vector2 front, int seed = 7)
        {
            _config = config;
            _middle = middle;
            _radius = radius;
            _post = post;
            _front = front.normalized;
            _dice = new System.Random(seed);
            _rowDice = new System.Random(seed + 1);
            Reset();
        }

        public BeatClock Clock { get; } = new BeatClock();
        public DrumPhase Phase { get; private set; }

        /// <summary>How long she is in it (s).</summary>
        public float PhaseTime { get; private set; }

        /// <summary>Which beat it is, counted from the first stroke; below 0 while she counts up to it. How far into it: <see cref="BeatClock.InBeat"/>.</summary>
        public int BeatIndex => (int)Math.Floor(Clock.Beats);
        public DrumMove Move { get; private set; }

        /// <summary>What her body does just now. Only while <see cref="Phase"/> is Moving.</summary>
        public DrumCue Cue { get; private set; }
        public Vector2 Position { get; private set; }
        public Vector2 Facing { get; private set; }

        /// <summary>This beat she takes a step; otherwise she marks time.</summary>
        public bool IsStepping => _stride > 0.01f;
        public IReadOnlyList<DrumRank> Ranks => _ranks;
        public IReadOnlyList<DrumWave> Waves => _waves;

        /// <summary>What happened in the last tick.</summary>
        public IReadOnlyList<DrumEvent> Events => _events;

        /// <summary>The strokes of the drum that fell in the last tick, each with the hand that struck it.</summary>
        public IReadOnlyList<DrumHand> Drummed => _drummed;

        /// <summary>The beat on which the move that runs is over.</summary>
        public double MoveEnds => _end;

        /// <summary>The part of a move that landed last (<see cref="DrumEvent.Landed"/>). By then <see cref="Cue"/> may be the next one.</summary>
        public DrumCue Landed => _active;

        /// <summary>What is left of her health (0 to 1). The scene keeps it.</summary>
        public float HealthLeft { get; set; } = 1f;

        /// <summary>For tests of one of her old moves: no wind, no snowballs, no leap, no echo of hers and no show for the crowd.</summary>
        public bool Plain { get; set; }

        /// <summary>There are stands round her ground, and people on them who can throw something.</summary>
        public bool Crowd { get; set; } = true;

        /// <summary>Two stand against her: it takes more wrong notes.</summary>
        public bool Together { get; set; }

        /// <summary>0, 1, 2. It changes only as she gathers, never within a move.</summary>
        public int Stage { get; private set; }
        public bool Fighting => Phase != DrumPhase.Waiting && Phase != DrumPhase.Halting && Phase != DrumPhase.Beaten;
        public bool IsOpen => Phase == DrumPhase.OutOfStep || Phase == DrumPhase.OnKnee;

        /// <summary>The beaters go so fast that no beat is heard in it: the skins are tight all the time.</summary>
        public bool IsRolling => Phase == DrumPhase.Moving && Cue.Take == DrumTake.Roll;

        /// <summary>How many wrong notes she has in her feet, and how many it takes.</summary>
        public int Notes { get; private set; }
        public int NotesNeeded => At(Together ? _config.NotesTogether : _config.NotesAlone) + _config.NotesForEach * BeyondTwo;

        /// <summary>The skin that was struck wrong last: true for the left one; and how long ago (s).</summary>
        public bool TrippedLeft { get; private set; }
        public float SinceTrip { get; private set; } = 99f;

        /// <summary>How long she stays open this time (s).</summary>
        public float OpenLength { get; private set; }

        /// <summary>A wrong note could be struck on it at the right moment.</summary>
        public bool IsLoose(bool left) => Fighting && !IsOpen && !IsRolling && !IsBare && Clock.Beats >= _slackUntil[left ? Left : Right];

        /// <summary>Right now it would throw a blade back.</summary>
        public bool IsTight
        {
            get
            {
                if (!Fighting || IsOpen || IsBare || !Clock.Runs)
                {
                    return false;
                }

                double next = Clock.StrokeAfter(Clock.Beats), last = Clock.StrokeBefore(Clock.Beats);
                return IsRolling || Clock.Until(next) <= _config.TightTime && Sounds(next) || -Clock.Until(last) <= _config.TightTime && Sounds(last);
            }
        }

        /// <summary>How long until the blow that can be parried now lands (s); 0 when there is none.</summary>
        public float TimeToParry => Phase == DrumPhase.Moving && Cue.CanBeParried && !IsStopped(Cue) ? Mathf.Max(0f, Clock.Until(Cue.Land)) : 0f;

        // ---- from outside -----------------------------------------------------------------------------------------------------

        public void Reset()
        {
            Phase = DrumPhase.Waiting;
            PhaseTime = 0f;
            Position = _post;
            Facing = _front;
            Stage = 0;
            HealthLeft = 1f;
            Notes = 0;
            SinceTrip = 99f;
            Move = _last = _wish = DrumMove.None;
            _stride = _stepAll = _beside = _behind = _activeLeft = _airLeft = 0f;
            _sinceStruck = _sinceGround = _sinceCall = 0d;
            _target = -1;
            Chain.End();
            ForgetWhom();
            ForgetTricks();
            Clear();
            Clock.Start(new[] { 0f, 1f, 2f, 3f }, _config.TiredBeat);
        }

        void Clear()
        {
            _cues.Clear();
            _ranks.Clear();
            _waves.Clear();
            _toCome.Clear();
            _strikes.Clear();
            _events.Clear();
            _between.Clear();
            _drummed.Clear();
            StopTricks();
            _breathFrom = _breathUntil = 0d;
            _stopped = -1d;
        }

        /// <summary>Somebody has stepped onto her ground.</summary>
        public void Begin()
        {
            Stage = StageByHealth;
            Chain.End();
            ForgetWhom();
            ForgetTricks();
            Clear();
            Clock.Stop();
            To(DrumPhase.Halting);
        }

        public void Beat()
        {
            Chain.End();
            Clear();
            Clock.Stop();
            To(DrumPhase.Beaten);
            _between.Add(DrumEvent.Beaten);
        }

        /// <summary>
        /// A blade meets her. On a loose skin it is a wrong note; enough of them, from both sides in turn, and she loses the beat.
        /// </summary>
        /// <param name="from">Where the blade comes from.</param>
        /// <param name="left">Which skin it was, if it was one.</param>
        /// <param name="echo">An echo of a player holds it. No iron stops that and no skin throws it back, and in the roll, where no blade
        /// finds a gap, it still is a wrong note.</param>
        public DrumAnswer Struck(Vector2 from, out bool left, bool echo = false)
        {
            left = false;
            if (!Fighting)
            {
                return DrumAnswer.Iron;
            }

            if (IsOpen)
            {
                _sinceStruck = 0d;
                return DrumAnswer.Open;
            }

            if (Phase == DrumPhase.Moving && Cue.Take == DrumTake.Stamp)
            {
                // She has eyes for nothing but the new beat.
                return DrumAnswer.Open;
            }

            float angle = Side(from);
            left = angle < 0f;
            if (IsBare)
            {
                _sinceStruck = 0d;
                return DrumAnswer.Open;
            }

            if (Show == DrumShow.Taunt || Show == DrumShow.Bow)
            {
                // In the middle of it, and all of them have seen it.
                _showUntil = Never;
                _sinceStruck = 0d;
                _lastNote = Clock.Beats;
                Trip(left);
                return DrumAnswer.WrongNote;
            }

            bool atSkin = Mathf.Abs(Mathf.Abs(angle) - 90f) <= _config.SkinAngle;
            if (atSkin && IsTight && !echo)
            {
                _gloats = true;
                return DrumAnswer.Tight;
            }

            if (!atSkin || !(IsLoose(left) && !IsTight || echo && IsRolling && Clock.Beats >= _slackUntil[left ? Left : Right]))
            {
                return echo ? DrumAnswer.Open : DrumAnswer.Iron;
            }

            // It hangs slack until she has forgotten it, or until the other one has been struck too. That one is as it was, or soon free again.
            int side = left ? Left : Right;
            _slackUntil[side] = Clock.Beats + _config.NotesKept;
            _slackUntil[1 - side] = Math.Min(_slackUntil[1 - side], Clock.Beats + _config.SlackBeats);
            _lastNote = Clock.Beats;
            _sinceStruck = 0d;
            Trip(left);
            return DrumAnswer.WrongNote;
        }

        /// <summary>One wrong note more in her feet; enough of them, and she loses the beat.</summary>
        void Trip(bool left)
        {
            if (IsBare)
            {
                // There is no drum to trip over.
                return;
            }

            Notes++;
            TrippedLeft = left;
            SinceTrip = 0f;
            if (Notes >= NotesNeeded)
            {
                LoseBeat(DrumPhase.OutOfStep, _config.LostTime);
            }
        }

        /// <summary>What such a blow does (share).</summary>
        public float Share(DrumAnswer answer) => answer switch
        {
            DrumAnswer.Open => IsOpen ? _config.OpenShare : 1f,
            DrumAnswer.WrongNote => 1f,
            DrumAnswer.Tight => _config.TightShare,
            _ => _config.ArmouredShare,
        };

        /// <summary>A blade has met one of her blows. Only the great one, with both beaters, throws her out of the beat.</summary>
        public bool Parried(DrumBlow blow)
        {
            _between.Add(DrumEvent.Parried);
            if (blow == DrumBlow.Stroke && Phase == DrumPhase.Moving && _landed > 0)
            {
                _stopped = _cues[_landed - 1].Land;
            }

            if (blow != DrumBlow.Downbeat || !Fighting || IsOpen)
            {
                return false;
            }

            LoseBeat(DrumPhase.OnKnee, _config.KneeTime);
            return true;
        }

        /// <summary>
        /// The players' echoes have left so much on her that she can't hold herself (<see cref="BossStrain"/>): she goes down on a knee as
        /// if her great blow had been parried. False while she can't: up on her drum or in the air, between two stages, open already.
        /// </summary>
        public bool GiveWay()
        {
            bool minds = Phase == DrumPhase.Marching || Phase == DrumPhase.Moving && !IsBare && MindsNotes(Cue.Take);
            if (minds)
            {
                LoseBeat(DrumPhase.OnKnee, _config.KneeTime);
            }

            return minds;
        }

        /// <summary>Not while she only has ears for the new beat, or gets up.</summary>
        static bool MindsNotes(DrumTake take) => take != DrumTake.Stamp && take != DrumTake.Face && take != DrumTake.Find && take != DrumTake.Rise;

        /// <summary>One of the company is struck.</summary>
        public bool BreakOne(DrumRank rank, int index)
        {
            if (!_ranks.Contains(rank) || !rank.Break(index))
            {
                return false;
            }

            _sinceStruck = 0d;
            TripByRow(rank);
            return true;
        }

        void LoseBeat(DrumPhase phase, float seconds)
        {
            // It ends the row. The longer that was, the longer she is open.
            seconds *= Chain.OpenShare;
            Chain.End();

            // Not the strikes: somebody may just be going through them.
            _cues.Clear();
            _ranks.Clear();
            _waves.Clear();
            _toCome.Clear();
            StopTricks();
            Clock.Stop();
            Notes = 0;
            _activeLeft = _airLeft = _stepAll = 0f;
            OpenLength = seconds;
            _openedAt = HealthLeft;
            Move = _wish = DrumMove.None;
            To(phase);
            _between.Add(DrumEvent.LostBeat);
        }

        void To(DrumPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }

        // ---- time -------------------------------------------------------------------------------------------------------------

        public IReadOnlyList<DrumStrike> Tick(float deltaTime, IReadOnlyList<BossTarget> targets)
        {
            _strikes.Clear();
            _events.Clear();
            _drummed.Clear();
            _events.AddRange(_between);
            _between.Clear();
            _targets = targets;
            Follow(deltaTime);
            PhaseTime += deltaTime;
            SinceTrip += deltaTime;
            _time += deltaTime;
            switch (Phase)
            {
                case DrumPhase.Waiting:
                    double before = Clock.Beats;
                    Clock.Tick(deltaTime);
                    Tell(before);
                    break;
                case DrumPhase.Halting:
                    LookRound(deltaTime);
                    if (PhaseTime >= _config.HaltTime)
                    {
                        TakeUp(DrumMove.Face, DrumTake.Face, 2);
                        _rest = Mathf.Max(1, _config.MarchFirst);
                    }

                    break;
                case DrumPhase.OutOfStep:
                    if (PhaseTime >= OpenLength || TearsLoose())
                    {
                        TakeUp(DrumMove.Find, DrumTake.Find, 2);
                    }

                    break;
                case DrumPhase.OnKnee:
                    if (PhaseTime >= OpenLength || TearsLoose())
                    {
                        TakeUp(DrumMove.Rise, DrumTake.Rise, 1);
                    }

                    break;
                case DrumPhase.Marching:
                case DrumPhase.Moving:
                    Fight(deltaTime);
                    break;
            }

            return _strikes;
        }

        /// <summary>The clock runs again: it counts up to the first stroke, and her body with it.</summary>
        void TakeUp(DrumMove move, DrumTake take, int beatsBefore)
        {
            Clock.Start(_config.Bar(Stage), _config.BeatLengths[Mathf.Min(Stage, _config.BeatLengths.Length - 1)], -beatsBefore);
            Rewind(_config.GuardBeats);
            Begin(move);
            _cues.Add(new DrumCue(take, -beatsBefore, 0d));
            Cue = _cues[0];
            _end = take == DrumTake.Rise ? 0d : 1d;
            _rest = Pause;
        }

        /// <summary>The clock has begun anew: whatever counts in beats does too.</summary>
        void Rewind(float slackUntil)
        {
            _slackUntil[Left] = _slackUntil[Right] = slackUntil;
            _lastNote = 0d;
            _breathFrom = _breathUntil = 0d;
            _stopped = -1d;
            Notes = 0;
            StopTricks();
        }

        int Pause => Mathf.Max(1, Mathf.RoundToInt(BossNumbers.Rest(At(_config.Pauses))));

        void Begin(DrumMove move)
        {
            _cues.Clear();
            _landed = 0;
            _activeLeft = _stepAll = 0f;
            Move = move;
            _wish = DrumMove.None;
            To(DrumPhase.Moving);
        }

        void Fight(float deltaTime)
        {
            double before = Clock.Beats;
            Clock.Tick(deltaTime);
            double now = Clock.Beats, passed = now - before;
            _sinceStruck += passed;
            _sinceGround += passed;
            _sinceCall += passed;
            CountTricks(passed);
            if (Notes > 0 && now - _lastNote > _config.NotesKept)
            {
                Notes = 0;
            }

            Watch(passed);
            Tell(before);
            for (double beat = Math.Floor(before) + 1d; beat <= now; beat += 1d)
            {
                OnBeat((int)beat);
            }

            if (Clock.Beats < now)
            {
                // A new stage has begun, and its beat from the start.
                return;
            }

            if (Phase == DrumPhase.Moving)
            {
                PickCue(now);
            }

            Turn(deltaTime, now);
            Go(before, now);
            Land(now);
            Linger(deltaTime);
            RunWaves(deltaTime);
            March(now);
            BendLeap(deltaTime);
            RollDrum();
            RunEcho(now, deltaTime);
            ThrowBalls(before, now);

            // Last: one that comes back may take the beat from her.
            RunBalls(deltaTime);
        }

        /// <summary>
        /// While both beaters are up for one great blow nobody strikes the drum: the hole in the beat is heard before the blow falls. And
        /// while she gets her breath only the first beat of a bar is left.
        /// </summary>
        public bool Sounds(double stroke)
        {
            if (Phase != DrumPhase.Moving)
            {
                return !InShow(stroke) && Math.Abs(stroke - _missed) > 0.01d && (!InBreath(stroke) || stroke % BeatClock.BeatsInBar < 0.01d);
            }

            foreach (DrumCue cue in _cues)
            {
                if (stroke > cue.Start + 0.01d && (Lifts(cue) && stroke < cue.Land - 0.01d || Silences(cue.Take) && stroke < cue.Land + 0.01d))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Until it lands nobody strikes the drum.</summary>
        static bool Lifts(DrumCue cue) => cue.IsHeld || cue.Take == DrumTake.Downbeat || cue.Take == DrumTake.Broadside || cue.Take == DrumTake.Slam || cue.Take == DrumTake.AboutTurn
            || cue.Take == DrumTake.Call || cue.Take == DrumTake.Gale || cue.Take == DrumTake.Mount || cue.Take == DrumTake.Catch;

        /// <summary>And here not even when it is over: it ends in silence, or without a drum.</summary>
        static bool Silences(DrumTake take) => take == DrumTake.Whirl || take == DrumTake.Twirl || take == DrumTake.Hush || take == DrumTake.Sign || take == DrumTake.Perch || take == DrumTake.Leap;

        /// <summary>Only on the way to a blow, or none at all.</summary>
        static bool IsNoBlow(DrumTake take) => take == DrumTake.Roll || take == DrumTake.Rise || take == DrumTake.Stamp || take == DrumTake.Whirl || take == DrumTake.Twirl || take == DrumTake.Hush;

        DrumHand HandOf(double stroke)
        {
            if (Phase == DrumPhase.Moving)
            {
                foreach (DrumCue cue in _cues)
                {
                    if (Math.Abs(cue.Land - stroke) < 0.01d)
                    {
                        return cue.Take == DrumTake.Stroke || cue.Take == DrumTake.AboutTurn || cue.Take == DrumTake.Call ? cue.Left ? DrumHand.Left : DrumHand.Right : DrumHand.Both;
                    }
                }
            }

            // Marching: right, left, right, left; the doubled one is the left hand's again.
            double whole = Math.Floor(stroke + 0.01d);
            return stroke - whole > 0.1d || whole % 2d > 0.5d ? DrumHand.Left : DrumHand.Right;
        }

        void Tell(double before)
        {
            foreach (double stroke in Clock.Struck)
            {
                if (Sounds(stroke))
                {
                    _events.Add(DrumEvent.Stroke);
                    _drummed.Add(HandOf(stroke));
                }
            }

            if (Math.Floor(before) < Math.Floor(Clock.Beats) && Clock.Beats >= 0d)
            {
                _events.Add(DrumEvent.Foot);
            }
        }

        /// <summary>How long somebody has been standing beside her, or behind her (beats).</summary>
        void Watch(double beats)
        {
            bool beside = false, behind = false;
            foreach (BossTarget target in _targets)
            {
                if (!target.Alive || Vector2.Distance(Flat(target), Position) > _config.SideReach)
                {
                    continue;
                }

                float off = Mathf.Abs(Side(Flat(target)));
                beside |= off > 45f && off < 130f;
                behind |= off >= 130f;
            }

            _beside = beside ? _beside + (float)beats : Mathf.Max(0f, _beside - 2f * (float)beats);
            _behind = behind ? _behind + (float)beats : 0f;
        }

        // ---- what she does next -----------------------------------------------------------------------------------------------

        void OnBeat(int beat)
        {
            bool changes = StageByHealth > Stage;
            if (Phase == DrumPhase.Moving)
            {
                if (beat < _end)
                {
                    return;
                }

                _last = Move;
                Move = DrumMove.None;
                To(DrumPhase.Marching);
                AfterMove(beat);
                if (_last == DrumMove.Find && !changes && !Plain)
                {
                    BeAngry(beat);
                }
            }

            if (Phase != DrumPhase.Marching)
            {
                return;
            }

            _target = Whom();
            if (changes)
            {
                Gather();
                return;
            }

            _rest--;
            if (beat < _showUntil)
            {
                _stride = 0f;
                return;
            }

            if (AnswersDrink(beat))
            {
                return;
            }

            if (_rest <= 0 && _target >= 0)
            {
                if (_wish == DrumMove.None || !Suits(_wish) || Pressing != DrumMove.None)
                {
                    _wish = Choose(beat);
                }

                if (_wish != DrumMove.None && StartsOn(_wish, beat) && !MeetsEcho(_wish, beat))
                {
                    Do(_wish, beat);
                    return;
                }
            }

            if (Chain.IsRunning && beat - _rowSince >= _config.RowWaits)
            {
                // Nothing she could go on with.
                EndRow(beat);
            }

            _stride = _target >= 0 && !IsBreathless ? _config.Stride : 0f;
        }

        /// <summary>
        /// Where she marches: at whoever is nearest, and once they are near, round them, a skin on their side and never too near the edge.
        /// </summary>
        Vector2 MarchWay()
        {
            Vector2 to = TargetAt - Position;
            if (to.magnitude > _config.Near)
            {
                return to;
            }

            Vector2 best = to;
            float least = float.MaxValue;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 way = Rotate(to, i * _config.Wheel).normalized;
                float cost = Vector2.Angle(Facing, way) / 90f + Mathf.Max(0f, Vector2.Distance(Position + way * 3f, _middle) - _radius * 0.45f);
                if (cost < least)
                {
                    least = cost;
                    best = way;
                }
            }

            return best;
        }

        int StageByHealth
        {
            get
            {
                int stage = 0;
                foreach (float share in _config.Stages)
                {
                    stage += HealthLeft <= share ? 1 : 0;
                }

                return stage;
            }
        }

        /// <summary>One bar of the new beat, stamped with both boots.</summary>
        void Gather()
        {
            Chain.End();
            Stage++;
            _ranks.Clear();
            _toCome.Clear();
            _waves.Clear();

            // This beat is the first of the new ones: its step has just been told, and its stroke too unless it fell into a hole.
            Clock.Start(_config.Bar(Stage), At(_config.BeatLengths), 0.001d);
            if (_drummed.Count == 0)
            {
                _events.Add(DrumEvent.Stroke);
                _drummed.Add(DrumHand.Both);
            }

            Rewind(BeatClock.BeatsInBar);
            Begin(DrumMove.Gather);
            _cues.Add(new DrumCue(DrumTake.Stamp, 0d, BeatClock.BeatsInBar));
            Cue = _cues[0];
            _end = BeatClock.BeatsInBar;
            _rest = Mathf.Max(1, _config.MarchFirst / 2);
            _sinceCall = 99d;
            _events.Add(DrumEvent.NewStage);
            BringEcho();
        }

        /// <summary>What can't wait: somebody has stayed too long where she can't have them.</summary>
        DrumMove Pressing => _behind >= _config.BehindBeats ? DrumMove.AboutTurn
            : _beside >= _config.BesideBeats && _ranks.Count == 0 && _last != DrumMove.Broadside ? DrumMove.Broadside
            : _sinceStruck >= _config.IdleBeats && Suits(DrumMove.EverybodyUp) ? DrumMove.EverybodyUp
            : DrumMove.None;

        /// <summary>The lost company is there, or on its way.</summary>
        bool CompanyIsOut => _ranks.Count > 0 || _toCome.Count > 0;

        bool Suits(DrumMove move)
        {
            float far = Vector2.Distance(TargetAt, Position);
            bool company = CompanyIsOut;
            return move switch
            {
                DrumMove.Strokes => far <= _config.StrokeRange,
                DrumMove.Downbeat => far <= _config.DownbeatRange,
                DrumMove.Broadside => !company,
                DrumMove.EverybodyUp => !company && _sinceGround >= _config.GroundEvery * 0.5f,
                DrumMove.AboutTurn => _behind > 0f,
                DrumMove.Call => !company && !EchoIsBusy && !EchoIsOwed && Rows > 0 && _sinceCall >= CallEvery,
                _ => !Plain && SuitsTrick(move, far),
            };
        }

        DrumMove Choose(int beat)
        {
            if (Pressing != DrumMove.None)
            {
                return Pressing;
            }

            float far = Vector2.Distance(TargetAt, Position);
            var weights = new (DrumMove move, float weight)[]
            {
                (DrumMove.Strokes, _config.StrokesOften),
                (DrumMove.Downbeat, far > _config.StrokeRange ? _config.DownbeatOften.y : _config.DownbeatOften.x),
                (DrumMove.Broadside, far > _config.DownbeatRange ? _config.BroadsideOften.y : _config.BroadsideOften.x),
                (DrumMove.EverybodyUp, _sinceGround >= _config.GroundEvery ? _config.GroundOften : 0f),
                (DrumMove.Call, _config.CallOften * Tricks * (CallIsDue ? 10f : 1f)),
                (DrumMove.Throw, far > _config.StrokeRange ? _config.ThrowOften.y : _config.ThrowOften.x),
                (DrumMove.Gale, _config.GaleOften),
                (DrumMove.Rush, _config.RushOften),
                (DrumMove.Feint, _config.FeintOften),
                (DrumMove.Leap, far > _config.StrokeRange ? _config.LeapOften.y : _config.LeapOften.x),
                (DrumMove.Duet, _config.DuetOften * (DuetIsNext ? 6f : 1f)),
            };
            float all = 0f, again = 0f;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i].move == _last || !Suits(weights[i].move))
                {
                    weights[i].weight = 0f;
                }

                weights[i].weight *= InRow(weights[i].move, beat) * Fresh(weights[i].move);
                all += weights[i].weight;
                again += CanBeRecalled(weights[i].move) ? weights[i].weight : 0f;
            }

            if (_echoDue && again > 0f)
            {
                // Something her echo can strike once more.
                all = again;
                for (int i = 0; i < weights.Length; i++)
                {
                    weights[i].weight = CanBeRecalled(weights[i].move) ? weights[i].weight : 0f;
                }
            }

            float roll = (float)_dice.NextDouble() * all;
            foreach ((DrumMove move, float weight) in weights)
            {
                if (weight > 0f && (roll -= weight) <= 0f)
                {
                    return move;
                }
            }

            // Only what she has just done would suit.
            return Suits(_last) && !Chain.IsRunning ? _last : DrumMove.None;
        }

        /// <summary>Whether it can begin on this beat, so that it lands where it belongs in the bar.</summary>
        bool StartsOn(DrumMove move, int beat)
        {
            int at = beat % BeatClock.BeatsInBar;
            float[] bar = _config.Bar(Stage);
            return move switch
            {
                DrumMove.Strokes => at == ((int)bar[FirstOf(bar)] + BeatClock.BeatsInBar - 1) % BeatClock.BeatsInBar,
                DrumMove.Downbeat => at == 2,
                DrumMove.Broadside => at == 1 || at == 3,
                DrumMove.EverybodyUp => at == (2 * BeatClock.BeatsInBar - _config.RollBeats - 1) % BeatClock.BeatsInBar,
                DrumMove.Gale => Clock.IsStroke(beat + 2),
                DrumMove.Rush => Clock.IsStroke(beat + 1) && Clock.IsStroke(beat + 2),
                DrumMove.Feint or DrumMove.Duet => at == 0,
                DrumMove.Leap => at == 3,
                _ => Clock.IsStroke(beat + 1),
            };
        }

        /// <summary>Which stroke of the bar is the first of her row, so that the row ends with the bar.</summary>
        int FirstOf(float[] bar) => Mathf.Max(0, bar.Length - At(_config.Strokes));

        void Do(DrumMove move, int beat)
        {
            Begin(move);

            // In her anger she plays the longest row there is.
            Chain.Attack(_angry ? 1f : (float)_rowDice.NextDouble());
            _angry = false;
            Remember(move);
            _stride = 0f;
            _rest = Pause;
            switch (move)
            {
                case DrumMove.Strokes:
                    float[] bar = _config.Bar(Stage);
                    int first = FirstOf(bar);
                    double before = beat;
                    bool left = Side(TargetAt) < 0f;
                    for (int i = first; i < bar.Length; i++)
                    {
                        // Each begins when the one before has landed, but no more than a beat ahead: the hole in the bar stays a hole.
                        double lands = beat + 1 + bar[i] - bar[first];
                        _cues.Add(new DrumCue(DrumTake.Stroke, Math.Max(before, lands - 1d), lands, left));
                        before = lands;
                        left = !left;
                    }

                    before = HoldBack(before);
                    _end = Math.Ceiling(before + 0.7d);
                    break;
                case DrumMove.Downbeat:
                    One(DrumTake.Downbeat, beat, 2);
                    break;
                case DrumMove.Broadside:
                    // For whoever stays beside her, or else for whoever keeps away.
                    _target = _beside > 1f ? Beside() : Standing > 2 ? Longest(-1) : Farthest();
                    One(DrumTake.Broadside, beat, 2);
                    _beside = 0f;
                    break;
                case DrumMove.EverybodyUp:
                    int up = beat + _config.RollBeats;
                    if (BreaksRoll())
                    {
                        // Half a beat too soon it is quiet, and nothing comes on the beat where everybody jumps.
                        _cues.Add(new DrumCue(DrumTake.Roll, beat, up - 0.5d));
                        _cues.Add(new DrumCue(DrumTake.Hush, up - 0.5d, ++up));
                    }
                    else
                    {
                        _cues.Add(new DrumCue(DrumTake.Roll, beat, up));
                    }

                    for (int i = 0; i < At(_config.Slams); i++)
                    {
                        _cues.Add(new DrumCue(DrumTake.Slam, up + i, up + i + 1, i % 2 == 1));
                    }

                    _end = up + At(_config.Slams) + 1;
                    _sinceGround = 0d;
                    _sinceStruck = Math.Min(_sinceStruck, 0d);
                    break;
                case DrumMove.AboutTurn:
                    _target = Behind();
                    One(DrumTake.AboutTurn, beat, 1, Side(TargetAt) < 0f);
                    break;
                case DrumMove.Call:
                    Vector2 way = CompanyWay();
                    _calls = _middle - way * _radius;
                    One(DrumTake.Call, beat, 1, Side(_calls) < 0f);
                    for (int i = 0; i < Rows; i++)
                    {
                        // The second row comes through where the first one had its gaps.
                        Vector2 across = new Vector2(way.y, -way.x);
                        float aside = Vector2.Dot(TargetAt - _middle, across) * 0.6f + (i % 2 == 0 ? 0f : _config.CompanySpacing * 0.5f);
                        Vector2 line = _middle + across * Mathf.Clamp(aside, -_radius * 0.4f, _radius * 0.4f);
                        float half = Half(line, across);
                        _toCome.Add((beat + 1 + i * _config.CompanyApart, line - way * half, way));
                    }

                    _sinceCall = 0d;
                    _echoOwed = true;
                    break;
                default:
                    DoTrick(move, beat);
                    break;
            }

            Cue = _cues[0];
            Aim();
            if (move != DrumMove.EverybodyUp && move != DrumMove.Call && move != DrumMove.Throw)
            {
                Mind();
            }
        }

        void One(DrumTake take, int beat, int beats, bool left = false)
        {
            _cues.Add(new DrumCue(take, beat, beat + beats, left));
            _end = beat + beats + 1;
        }

        /// <summary>From the west, the east or the north: where players see them stand up.</summary>
        Vector2 CompanyWay()
        {
            int side = _dice.Next(3);
            side = side == _lastSide ? (side + 1) % 3 : side;
            _lastSide = side;
            return side == 0 ? Vector2.right : side == 1 ? Vector2.left : Vector2.down;
        }

        /// <summary>How far it is from there to the edge the row can still stand at (m).</summary>
        float Half(Vector2 line, Vector2 across)
        {
            float wide = (_config.CompanySize - 1) * 0.5f * _config.CompanySpacing + Mathf.Abs(Vector2.Dot(line - _middle, across)), inside = _radius - 0.6f;
            return Mathf.Sqrt(Mathf.Max(16f, inside * inside - wide * wide));
        }

        // ---- moving -----------------------------------------------------------------------------------------------------------

        void PickCue(double now)
        {
            DrumCue cue = _cues[0];
            foreach (DrumCue one in _cues)
            {
                cue = one.Start <= now && !IsStopped(one) ? one : cue;
            }

            if (cue.Start != Cue.Start || cue.Take != Cue.Take)
            {
                Cue = cue;
                Aim();
            }
        }

        /// <summary>Whom the next blow is for: two who are near get them in turns.</summary>
        void Aim()
        {
            _stepAll = 0f;
            if (Cue.Take == DrumTake.Stroke)
            {
                // The doubled one is the same blow once more, for the same player: half a beat is too short to be news to another.
                int other = Cue.Start > _cues[0].Start && !IsDouble(Cue) && Move != DrumMove.Duet ? Next(_target) : -1;
                if (other >= 0 && Vector2.Distance(Flat(_targets[other]), Position) <= _config.StrokeRange)
                {
                    _target = other;
                    Mind();
                    return;
                }
            }

            // Whoever it was for may be down, or have left the game.
            if (_target < 0 || _target >= _targets.Count || !_targets[_target].Alive)
            {
                _target = Nearest(-1);
            }
        }

        void Turn(float deltaTime, double now)
        {
            if (_target < 0 || _target >= _targets.Count)
            {
                return;
            }

            float inBeat = Clock.InBeat;
            Vector2 want = TargetAt - Position;
            if (want.sqrMagnitude < 0.01f)
            {
                return;
            }

            float speed;
            if (Phase == DrumPhase.Marching)
            {
                want = MarchWay();
                speed = inBeat >= _config.Stands && !IsBreathless && Show == DrumShow.None ? _config.TurnSpeed : 0f;
            }
            else
            {
                double left = Cue.Land - now;
                bool turns = left > _config.Lock && inBeat >= _config.Stands;
                switch (Cue.Take)
                {
                    case DrumTake.Stroke:
                        speed = left > _config.Lock && left < 0.72d ? _config.StrokeTurnSpeed : 0f;
                        break;
                    case DrumTake.Call:
                        // Her beater points past her shoulder.
                        want = Rotate(_calls - Position, Cue.Left ? -40f : 40f);
                        speed = left > 0d ? _config.StrokeTurnSpeed : 0f;
                        break;
                    case DrumTake.Downbeat:
                        speed = turns ? _config.StrokeTurnSpeed : 0f;
                        break;
                    case DrumTake.Broadside:
                        // For somebody beside her she stays as she is; for anybody else she turns a skin to them.
                        want = Side(TargetAt) > 0f ? new Vector2(-want.y, want.x) : new Vector2(want.y, -want.x);
                        speed = turns ? _config.StrokeTurnSpeed : 0f;
                        break;
                    case DrumTake.AboutTurn:
                        speed = left > 0d && left < 0.35d ? 200f / (0.35f * Clock.BeatLength) : 0f;
                        break;
                    default:
                        if (!TurnsTo(left, ref want))
                        {
                            return;
                        }

                        speed = _config.StrokeTurnSpeed;
                        break;
                }
            }

            Facing = Rotate(Facing, Mathf.Clamp(Vector2.SignedAngle(Facing, want), -speed * deltaTime, speed * deltaTime)).normalized;
        }

        void Go(double before, double now)
        {
            if (Phase == DrumPhase.Marching)
            {
                float a = Step(before), b = Step(now);
                if (_stride > 0f && b > a)
                {
                    MoveBy(Facing * (_stride * (b - a)));
                }

                return;
            }

            if (Cue.Take == DrumTake.Rush)
            {
                RushOn(before, now);
                return;
            }

            if (Move == DrumMove.Leap)
            {
                Fly(now);
                return;
            }

            bool strides = Cue.Take == DrumTake.Stroke || Cue.Take == DrumTake.Downbeat;
            double from = Cue.Land - StepsIn;
            if (!strides || now < from || before >= Cue.Land)
            {
                return;
            }

            if (before < from || _stepAll <= 0f)
            {
                float most = Cue.Take == DrumTake.Stroke ? _config.StrokeStep : _config.DownbeatStep * Carry(Facing);
                _stepAll = _target >= 0 ? Mathf.Clamp(Vector2.Distance(TargetAt, Position) - _config.StopShort, 0.05f, most) : 0.05f;
            }

            float was = Mathf.SmoothStep(0f, 1f, (float)((before - from) / StepsIn)), is_ = Mathf.SmoothStep(0f, 1f, (float)((now - from) / StepsIn));
            MoveBy(Facing * (_stepAll * (is_ - was)));
        }

        /// <summary>How far through her step she is at this moment of the beat (0 to 1).</summary>
        float Step(double beat) => Math.Floor(beat) < Math.Floor(Clock.Beats) ? 0f
            : Mathf.SmoothStep(0f, 1f, ((float)(beat - Math.Floor(beat)) - _config.Stands) / (1f - _config.Stands));

        void MoveBy(Vector2 way)
        {
            Vector2 at = Position + way - _middle;
            Position = _middle + Vector2.ClampMagnitude(at, _radius - _config.Edge);
        }

        // ---- landing ----------------------------------------------------------------------------------------------------------

        void Land(double now)
        {
            while (Phase == DrumPhase.Moving && _landed < _cues.Count && now >= _cues[_landed].Land)
            {
                DrumCue cue = _cues[_landed++];
                if (IsNoBlow(cue.Take) || IsStopped(cue))
                {
                    continue;
                }

                _struck.Clear();
                _active = cue;
                _activeLeft = _config.Active;
                _events.Add(DrumEvent.Landed);
                Recall(cue);
                switch (cue.Take)
                {
                    case DrumTake.Broadside:
                        Fire();
                        break;
                    case DrumTake.Slam:
                        _airLeft = _config.Active;
                        break;
                    case DrumTake.Face:
                    case DrumTake.Find:
                        _events.Add(DrumEvent.FoundBeat);
                        break;
                    case DrumTake.Call:
                        _events.Add(DrumEvent.CompanyCalled);
                        break;
                    case DrumTake.Sign:
                        CallForSnow(cue.Land);
                        break;
                    case DrumTake.Gale:
                        _events.Add(DrumEvent.Gust);
                        break;
                    case DrumTake.Mount:
                        _events.Add(DrumEvent.Mounts);
                        break;
                    case DrumTake.Perch:
                        _events.Add(DrumEvent.Leaps);
                        break;
                }

                Hit();
            }
        }

        /// <summary>A beater is out there for a moment longer than the stroke.</summary>
        void Linger(float deltaTime)
        {
            if (_activeLeft > 0f && Phase == DrumPhase.Moving)
            {
                Hit();
                _activeLeft -= deltaTime;
            }

            if (_airLeft > 0f && Phase == DrumPhase.Moving)
            {
                // Whoever leaves the ground a moment late has still done it.
                _airLeft -= deltaTime;
                foreach (BossTarget target in _targets)
                {
                    if (target.Position.y >= _config.GroundHeight)
                    {
                        _struck.Add(target.Id);
                    }
                    else if (_airLeft <= 0f && Inside(target))
                    {
                        Strike(target, DrumBlow.Ground, Out(Flat(target)), Position);
                    }
                }
            }
        }

        void Hit()
        {
            foreach (BossTarget target in _targets)
            {
                if (Reaches(_active, Position, Facing, target, out DrumBlow blow, out Vector2 way))
                {
                    Strike(target, blow, way, Position);
                }
            }
        }

        /// <summary>Whether such a blow, struck from there, catches somebody where they are now. For her and for her echo.</summary>
        bool Reaches(DrumCue cue, Vector2 from, Vector2 facing, BossTarget target, out DrumBlow blow, out Vector2 way)
        {
            Vector2 at = Flat(target), off = at - from;
            float far = off.magnitude, side = -Vector2.SignedAngle(facing, off) * (cue.Left ? -1f : 1f);
            way = far > 0.01f ? off / far : facing;
            blow = DrumBlow.Stroke;
            if (!target.Alive || target.Position.y > _config.BodyHeight * 0.6f)
            {
                return false;
            }

            switch (cue.Take)
            {
                case DrumTake.Stroke:
                    return far <= _config.StrokeReach && side <= _config.StrokeAngles.x && side >= -_config.StrokeAngles.y;
                case DrumTake.Downbeat:
                    blow = DrumBlow.Downbeat;
                    return Vector2.Distance(at, from + facing * _config.DownbeatAhead) <= _config.DownbeatRadius;
                case DrumTake.AboutTurn:
                    // The beater leads the way round: where it has been is on the other side of where she looks now.
                    blow = DrumBlow.Turn;
                    return far <= _config.TurnReach && side >= -_config.TurnAngle && side <= _config.TurnOver;
                case DrumTake.Broadside:
                    blow = DrumBlow.Blast;
                    return InBlast(at, from, facing, out way);
                case DrumTake.Find:
                    blow = DrumBlow.Accent;
                    return far <= _config.AccentReach;
                case DrumTake.Leap:
                    blow = DrumBlow.Landing;
                    return far <= _config.LeapRadius;
                default:
                    return false;
            }
        }

        void Strike(BossTarget target, DrumBlow blow, Vector2 way, Vector2 from)
        {
            if (target.Alive && _struck.Add(target.Id))
            {
                if (blow == DrumBlow.Blast)
                {
                    _waveStruck.Add(target.Id);
                }

                _strikes.Add(new DrumStrike(target.Id, blow, way, from));
            }
        }

        bool InBlast(Vector2 at, Vector2 from, Vector2 facing, out Vector2 way)
        {
            Vector2 off = at - from, right = RightOf(facing);
            float aside = Vector2.Dot(off, right), ahead = Mathf.Abs(Vector2.Dot(off, facing));
            way = right * Mathf.Sign(aside);
            aside = Mathf.Abs(aside);
            return aside > 0.3f && aside <= _config.BlastReach && ahead <= _config.BlastHalfWidth + aside * _config.BlastSpread;
        }

        void Fire()
        {
            _waveStruck = new HashSet<int>();
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 way = RightOf(Facing) * i;
                _waves.Add(new DrumWave { From = Position + way * WaveStart, Way = way, Length = ToEdge(Position + way * WaveStart, way), Struck = _waveStruck });
            }

            _events.Add(DrumEvent.WaveSent);
        }

        /// <summary>From here to the edge of her ground (m).</summary>
        float ToEdge(Vector2 from, Vector2 way)
        {
            Vector2 off = from - _middle;
            float along = Vector2.Dot(off, way);
            return -along + Mathf.Sqrt(Mathf.Max(0f, along * along - off.sqrMagnitude + _radius * _radius));
        }

        void RunWaves(float deltaTime)
        {
            for (int i = _waves.Count - 1; i >= 0; i--)
            {
                DrumWave wave = _waves[i];
                float before = wave.Gone;
                wave.Gone += SpeedOf(wave) * deltaTime;
                foreach (BossTarget target in _targets)
                {
                    float along = Vector2.Dot(Flat(target) - wave.From, wave.Way);
                    if (target.Alive && InLane(wave, Flat(target)) && along >= before - 0.4f && along <= wave.Gone + 0.4f && target.Position.y < _config.WaveHeight
                        && wave.Struck.Add(target.Id))
                    {
                        _strikes.Add(new DrumStrike(target.Id, DrumBlow.Wave, wave.Way, wave.At));
                    }
                }

                if (wave.Gone >= wave.Length)
                {
                    _waves.RemoveAt(i);
                }
            }
        }

        /// <summary>Her gale carries it, or stands against it (m/s).</summary>
        float SpeedOf(DrumWave wave) => _config.WaveSpeed * Carry(wave.Way);

        bool InLane(DrumWave wave, Vector2 at) => Mathf.Abs(Vector2.Dot(at - wave.From, new Vector2(wave.Way.y, -wave.Way.x))) <= _config.WaveHalfWidth;

        // ---- the company ------------------------------------------------------------------------------------------------------

        void March(double now)
        {
            for (int i = _toCome.Count - 1; i >= 0; i--)
            {
                (double at, Vector2 from, Vector2 way) = _toCome[i];
                if (now >= at)
                {
                    _ranks.Add(new DrumRank(from, way, 2f * Vector2.Dot(_middle - from, way), at + _config.CompanyRise, _config.CompanySize, _config.CompanySpacing));
                    _toCome.RemoveAt(i);
                }
            }

            bool steps = false;
            for (int i = _ranks.Count - 1; i >= 0; i--)
            {
                DrumRank rank = _ranks[i];
                bool stepped = rank.Steps;
                rank.March(now, _config.CompanyStride, _config.Stands);
                steps |= stepped && !rank.Steps;
                if (rank.IsOver || !rank.AnyStands)
                {
                    _ranks.RemoveAt(i);
                    continue;
                }

                if (!rank.Steps)
                {
                    continue;
                }

                foreach (BossTarget target in _targets)
                {
                    for (int k = 0; k < rank.Count; k++)
                    {
                        Vector2 off = Flat(target) - rank.At(k);
                        float ahead = Vector2.Dot(off, rank.Way), aside = Mathf.Abs(Vector2.Dot(off, new Vector2(rank.Way.y, -rank.Way.x)));
                        if (target.Alive && rank.Stands(k) && target.Position.y < _config.CompanyHeight && aside <= _config.CompanyWide && ahead >= -LanceBehind && ahead <= _config.CompanyWide + _config.CompanyLance
                            && rank.Struck.Add(target.Id))
                        {
                            _strikes.Add(new DrumStrike(target.Id, DrumBlow.Company, rank.Way, rank.At(k)));
                        }
                    }
                }
            }

            if (steps)
            {
                _events.Add(DrumEvent.CompanyStep);
            }
        }

        // ---- the red sign -----------------------------------------------------------------------------------------------------

        /// <summary>
        /// How soon something no blade holds reaches a player where they stand now (s): both skins, the snow wall, the ground, her first
        /// stroke, a lance of the company. -1 for not at all.
        /// </summary>
        /// <param name="comes">Where it is now, if it has left her: the snow, or one of the company.</param>
        public float TimeToHeavy(BossTarget player, out Vector2? comes)
        {
            comes = null;
            if (!player.Alive || !Inside(player))
            {
                return -1f;
            }

            Vector2 at = Flat(player);
            float soonest = -1f;
            foreach (DrumWave one in _waves)
            {
                float left = (Vector2.Dot(at - one.From, one.Way) - one.Gone) / SpeedOf(one);
                if (left > 0f && InLane(one, at) && !one.Struck.Contains(player.Id) && (soonest < 0f || left < soonest))
                {
                    soonest = left;
                    comes = one.At;
                }
            }

            foreach (DrumRank rank in _ranks)
            {
                for (int k = 0; k < rank.Count; k++)
                {
                    Vector2 off = at - rank.At(k);
                    float ahead = Vector2.Dot(off, rank.Way), aside = Mathf.Abs(Vector2.Dot(off, new Vector2(rank.Way.y, -rank.Way.x))), way = rank.Gone + ahead - _config.CompanyWide - _config.CompanyLance;
                    if (!rank.Stands(k) || rank.Struck.Contains(player.Id) || aside > _config.CompanyWide || ahead < -LanceBehind || way > rank.Length)
                    {
                        continue;
                    }

                    // In whole steps, and then a part of one. Whoever has walked up to the lances while they stand is met by the very next step.
                    double steps = Mathf.Max(0f, way) / _config.CompanyStride, whole = Math.Floor(steps), part = steps - whole;
                    if (way <= rank.Gone)
                    {
                        whole = Math.Max(0d, Math.Floor(Clock.Beats - rank.First));
                        part = 0d;
                    }

                    float left = Clock.Until(rank.First + whole + _config.Stands + (1f - _config.Stands) * part);
                    if (left > 0f && (soonest < 0f || left < soonest))
                    {
                        soonest = left;
                        comes = rank.At(k);
                    }
                }
            }

            float rolls = TimeToDrum(player);
            if (rolls >= 0f && (soonest < 0f || rolls < soonest))
            {
                soonest = rolls;
                comes = DrumPlace;
            }

            if (Phase != DrumPhase.Moving || soonest >= 0f)
            {
                return soonest;
            }

            foreach (DrumCue cue in _cues)
            {
                float left = Clock.Until(cue.Land);
                if (left <= 0f)
                {
                    continue;
                }

                switch (cue.Take)
                {
                    case DrumTake.Slam:
                        return left;
                    case DrumTake.Leap when IsFlying && Vector2.Distance(at, LeapsTo) <= _config.LeapRadius:
                        return left;
                    case DrumTake.Rush when IsBeforeRush(at, out float along):
                        return Mathf.Max(0.01f, Mathf.Max(0f, left - Clock.BeatLength) + Mathf.Max(0f, along - _config.RushAhead) / _config.RushLength * Clock.BeatLength);
                    case DrumTake.Find when Vector2.Distance(at, Position) <= _config.AccentReach:
                        return left;
                    case DrumTake.Broadside:
                        if (InBlast(at, Position, Facing, out Vector2 aside))
                        {
                            return left;
                        }

                        Vector2 off = at - Position;
                        return Mathf.Abs(Vector2.Dot(off, Facing)) <= _config.WaveHalfWidth ? left + Mathf.Max(0f, Mathf.Abs(Vector2.Dot(off, RightOf(Facing))) - WaveStart) / (_config.WaveSpeed * Carry(aside)) : -1f;
                }
            }

            return -1f;
        }

        // ---- small things -----------------------------------------------------------------------------------------------------

        T At<T>(T[] each) => each[Mathf.Clamp(Stage, 0, each.Length - 1)];
        static Vector2 Flat(BossTarget target) => new Vector2(target.Position.x, target.Position.z);
        static Vector2 RightOf(Vector2 way) => new Vector2(way.y, -way.x);
        Vector2 TargetAt => _target >= 0 && _target < _targets.Count ? Flat(_targets[_target]) : Position + Facing;
        bool Inside(BossTarget target) => Vector2.Distance(Flat(target), _middle) <= _radius + 0.5f;

        /// <summary>Straight away from her.</summary>
        Vector2 Out(Vector2 at) => (at - Position).sqrMagnitude > 0.0001f ? (at - Position).normalized : Facing;

        /// <summary>Where it is, seen from her: 0 ahead, 90 her right, -90 her left (degrees).</summary>
        float Side(Vector2 at) => -Vector2.SignedAngle(Facing, at - Position);

        static Vector2 Rotate(Vector2 way, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(way.x * c - way.y * s, way.x * s + way.y * c);
        }

        int Nearest(int except)
        {
            int best = -1;
            for (int i = 0; i < _targets.Count; i++)
            {
                if (_targets[i].Alive && i != except && (best < 0 || Vector2.Distance(Flat(_targets[i]), Position) < Vector2.Distance(Flat(_targets[best]), Position)))
                {
                    best = i;
                }
            }

            return best;
        }

        int Farthest()
        {
            int best = _target;
            for (int i = 0; i < _targets.Count; i++)
            {
                if (_targets[i].Alive && (best < 0 || Vector2.Distance(Flat(_targets[i]), Position) > Vector2.Distance(Flat(_targets[best]), Position)))
                {
                    best = i;
                }
            }

            return best;
        }

        /// <summary>Who stands nearest to one of her skins.</summary>
        int Beside()
        {
            int best = _target;
            float least = float.MaxValue;
            for (int i = 0; i < _targets.Count; i++)
            {
                float off = Mathf.Abs(Mathf.Abs(Side(Flat(_targets[i]))) - 90f);
                if (_targets[i].Alive && Vector2.Distance(Flat(_targets[i]), Position) <= _config.SideReach && off < least)
                {
                    least = off;
                    best = i;
                }
            }

            return best;
        }

        int Behind()
        {
            int best = _target;
            float most = 0f;
            for (int i = 0; i < _targets.Count; i++)
            {
                float off = Mathf.Abs(Side(Flat(_targets[i])));
                if (_targets[i].Alive && Vector2.Distance(Flat(_targets[i]), Position) <= _config.SideReach && off > most)
                {
                    most = off;
                    best = i;
                }
            }

            return best;
        }
    }
}
