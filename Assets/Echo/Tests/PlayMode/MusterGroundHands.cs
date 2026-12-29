using System.Collections;
using System.Collections.Generic;
using Echo.Bosses;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The Muster Ground played with the players' devices: strikes the skins between two strokes, right and left in turn, parries,
    /// jumps what comes over the ground, and strikes the Drum Captain while she is out of step.
    /// </summary>
    public abstract class MusterGroundHands : HandsOnTests
    {
        /// <summary>Not in the build: loaded by its path.</summary>
        protected const string Stage = "Assets/Echo/Scenes/MusterGround.unity";

        /// <summary>From the button to the blow (s): the first slash, and a frame.</summary>
        const float Swing = 0.215f;

        /// <summary>From here a blade reaches her skin (m from her middle).</summary>
        const float Near = 2.1f;

        protected DrumCaptain Captain { get; private set; }
        protected DrumCaptainArena Arena { get; private set; }
        protected DrumCaptainBrain Brain => Captain.Brain;

        /// <summary>How often she has lost the beat, and the moves she has made.</summary>
        protected int Lost { get; private set; }
        protected int Knees { get; private set; }
        protected Dictionary<DrumMove, int> Moves { get; } = new Dictionary<DrumMove, int>();

        /// <summary>False: they only keep out of the way, so that she gets to do everything she can.</summary>
        protected bool Strikes { get; set; } = true;

        /// <summary>False: they step out of a Downbeat instead of holding it up.</summary>
        protected bool Holds { get; set; } = true;

        readonly float[] _jumpRest = new float[2], _swingRest = new float[2], _parryRest = new float[2];
        DrumPhase _phaseBefore;
        DrumMove _moveBefore;

        protected IEnumerator Begin(bool two)
        {
            yield return Load(Stage);
            yield return For(0.2f);
            if (two)
            {
                yield return Join();
            }

            Captain = Object.FindAnyObjectByType<DrumCaptain>();
            Arena = Object.FindAnyObjectByType<DrumCaptainArena>();
            Lost = Knees = 0;
            Moves.Clear();
            yield return For(0.3f);
        }

        /// <summary>Up the ramp and onto her ground on foot.</summary>
        protected IEnumerator BeginFight(bool two)
        {
            yield return Begin(two);
            for (float t = 0f; t < 9f && Arena.State != CourtState.Fighting; t += Time.deltaTime)
            {
                Keys.Stick = new Vector2(Mathf.Abs(One.transform.position.x) > 1.6f ? -Mathf.Sign(One.transform.position.x) : 0f, 1f);
                Pad.Stick = two ? new Vector2(-Mathf.Clamp(Two.transform.position.x, -1f, 1f) * 0.3f, 1f) : Vector2.zero;
                yield return Frame();
            }

            Keys.Stick = Pad.Stick = Vector2.zero;
            Assert.That(Arena.State, Is.EqualTo(CourtState.Fighting), () => State(One));
        }

        protected void Heal()
        {
            foreach (PlayerController player in Party.Players)
            {
                if (!player.IsDead)
                {
                    player.Life.Health.Set(player.Life.Health.Max);
                }
            }
        }

        protected static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        /// <summary>Where it is, seen from her: 0 ahead, 90 her right (degrees).</summary>
        protected float Side(Vector2 at) => -Vector2.SignedAngle(Brain.Facing, at - Brain.Position);

        Vector2 Beside(float side, float far)
        {
            float a = -side * Mathf.Deg2Rad;
            Vector2 way = Brain.Facing;
            return Brain.Position + new Vector2(way.x * Mathf.Cos(a) - way.y * Mathf.Sin(a), way.x * Mathf.Sin(a) + way.y * Mathf.Cos(a)) * far;
        }

        /// <summary>Counts what she does; call it every frame of the fight.</summary>
        protected void Watch()
        {
            if (Brain.Phase != _phaseBefore)
            {
                Lost += Brain.Phase == DrumPhase.OutOfStep ? 1 : 0;
                Knees += Brain.Phase == DrumPhase.OnKnee ? 1 : 0;
                _phaseBefore = Brain.Phase;
            }

            if (Brain.Move != _moveBefore)
            {
                Moves[Brain.Move] = Moves.TryGetValue(Brain.Move, out int before) ? before + 1 : 1;
                _moveBefore = Brain.Move;
            }
        }

        /// <summary>One frame of the fight for everybody, before it is sent.</summary>
        protected void Fight()
        {
            Watch();
            Play(Keys, One, 0);
            if (Party.Players.Count > 1)
            {
                Play(Pad, Two, 1);
            }
        }

        void Play(TestControls h, PlayerController p, int who)
        {
            h.Held = Act.None;
            h.Stick = Vector2.zero;
            _jumpRest[who] -= Time.deltaTime;
            _swingRest[who] -= Time.deltaTime;
            _parryRest[who] -= Time.deltaTime;
            if (p.IsDead || !Brain.Fighting)
            {
                return;
            }

            Vector2 me = Flat(p.transform.position);
            if (_jumpRest[who] > 0.55f)
            {
                h.Held = Act.Jump;
                return;
            }

            var target = new BossTarget(who, new Vector3(me.x, Mathf.Max(0f, p.transform.position.y - Captain.Middle.y), me.y), true);
            float heavy = Brain.TimeToHeavy(target, out Vector2? comes);
            bool moving = Brain.Phase == DrumPhase.Moving;
            if (heavy > 0f && (moving && Brain.Cue.Take == DrumTake.Slam || comes.HasValue && Brain.Ranks.Count == 0) && heavy < 0.24f)
            {
                h.Held = _jumpRest[who] <= 0f ? Act.Jump : Act.None;
                _jumpRest[who] = _jumpRest[who] <= 0f ? 0.7f : _jumpRest[who];
                return;
            }

            if (moving && Brain.Cue.Take == DrumTake.Find)
            {
                Go(h, me, me + (me - Brain.Position).normalized * 3f, 0.2f);
                return;
            }

            if (moving && Brain.Cue.Take == DrumTake.Broadside && Brain.Clock.Until(Brain.Cue.Land) > 0f && Mathf.Abs(Vector2.Dot(me - Brain.Position, Brain.Facing)) < 3.4f)
            {
                // Before her or behind her is no snow.
                Go(h, me, me + Brain.Facing * (Vector2.Dot(me - Brain.Position, Brain.Facing) >= 0f ? 2f : -2f), 0.2f);
                return;
            }

            foreach (DrumRank rank in Brain.Ranks)
            {
                for (int i = 0; i < rank.Count; i++)
                {
                    Vector2 off = me - rank.At(i), across = new Vector2(rank.Way.y, -rank.Way.x);
                    float ahead = Vector2.Dot(off, rank.Way), aside = Vector2.Dot(off, across);
                    if (rank.Stands(i) && ahead > -0.5f && ahead < 6f && Mathf.Abs(aside) < 1.25f)
                    {
                        Go(h, me, me + across * (aside >= 0f ? 2f : -2f), 0.2f);
                        return;
                    }
                }
            }

            float parry = Brain.TimeToParry;
            bool great = moving && Brain.Cue.Take == DrumTake.Downbeat;
            bool reached = (me - Brain.Position).magnitude < (great ? 6.4f : 4.4f) && (great || Mathf.Abs(Side(me)) < 80f || Brain.Cue.Take == DrumTake.AboutTurn);
            if (parry > 0f && parry < 0.9f && reached)
            {
                if (great && !Holds)
                {
                    Go(h, me, me + new Vector2(Brain.Facing.y, -Brain.Facing.x) * (Side(me) >= 0f ? 3f : -3f), 0.2f);
                    return;
                }

                // Look at her, and press on the star.
                h.Stick = parry > 0.3f && Vector2.Angle(Flat(p.transform.forward), Brain.Position - me) > 30f ? (Brain.Position - me).normalized : Vector2.zero;
                if (parry < 0.15f && _parryRest[who] <= 0.3f)
                {
                    h.Held = Act.Parry;
                    _parryRest[who] = _parryRest[who] <= 0f ? 0.36f : _parryRest[who];
                }

                return;
            }

            if (!Strikes)
            {
                Go(h, me, Beside(who == 0 ? 25f : -25f, 5.4f), 0.6f);
                return;
            }

            if (Brain.IsOpen)
            {
                if (Brain.PhaseTime < Brain.OpenLength - 0.15f)
                {
                    Hit(h, p, who, Beside(who == 0 ? 35f : -35f, 1.75f), true);
                }

                return;
            }

            // Two of them take a side each; one alone goes round her.
            bool left = Party.Players.Count > 1 ? who == 1 : Brain.IsLoose(false) == Brain.IsLoose(true) ? Side(me) < 0f : Brain.IsLoose(true);
            float to = left ? -90f : 90f, from = Side(me);
            Vector2 place = Beside(Mathf.Abs(Mathf.DeltaAngle(from, to)) > 75f ? from + Mathf.Clamp(to - from, -55f, 55f) : to, Near);
            bool drummed = Brain.IsLoose(left);
            for (int beat = -1; beat < 2; beat++)
            {
                // Not on a stroke, but between two.
                double stroke = beat < 0 ? Brain.Clock.StrokeBefore(Brain.Clock.Beats) : beat == 0 ? Brain.Clock.StrokeAfter(Brain.Clock.Beats) : Brain.Clock.StrokeAfter(Brain.Clock.StrokeAfter(Brain.Clock.Beats));
                drummed &= Mathf.Abs(Brain.Clock.Until(stroke) - Swing - 0.03f) > 0.15f;
            }

            Hit(h, p, who, place, drummed);
        }

        static void Go(TestControls h, Vector2 me, Vector2 place, float near)
        {
            h.Stick = (place - me).magnitude > near ? (place - me).normalized : Vector2.zero;
        }

        void Hit(TestControls h, PlayerController p, int who, Vector2 place, bool now)
        {
            Vector2 me = Flat(p.transform.position), to = Brain.Position - me;
            if ((place - me).magnitude > 0.55f && _swingRest[who] <= 0.1f)
            {
                h.Stick = (place - me).normalized;
                return;
            }

            bool faces = Vector2.Angle(Flat(p.transform.forward), to) < 35f;
            h.Stick = faces ? Vector2.zero : to.normalized;
            if (_swingRest[who] > 0.38f)
            {
                h.Held = Act.Light;
            }
            else if (faces && now && _swingRest[who] <= 0f)
            {
                h.Held = Act.Light;
                _swingRest[who] = 0.44f;
            }
        }

        protected void LetGo()
        {
            Keys.Held = Pad.Held = Act.None;
            Keys.Stick = Pad.Stick = Vector2.zero;
        }
    }
}
