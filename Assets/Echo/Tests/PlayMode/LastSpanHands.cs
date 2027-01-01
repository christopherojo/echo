using System.Collections;
using System.Collections.Generic;
using Echo.Bosses;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Last Span played with the players' devices: walks its way, hammers pins and strikes the Cablewright while it is held.</summary>
    public abstract class LastSpanHands : HandsOnTests
    {
        protected static readonly Vector3 LastShelf = new Vector3(0.6f, 9.4f, 88f);

        protected Cablewright Wright { get; private set; }
        protected CablewrightArena Arena { get; private set; }

        /// <summary>The bridge with a pin of its own, and the one the winch hauls up.</summary>
        protected HangingBridge Bridge { get; private set; }
        protected HangingBridge Wound { get; private set; }
        protected RunawayWinch Winch => Wound.Winch;
        protected CablewrightBrain Brain => Wright.Brain;

        /// <summary>Pins it has seen nailed fast, and the phases the boss has been in.</summary>
        protected int Nailings { get; private set; }
        protected HashSet<WrightPhase> Seen { get; } = new HashSet<WrightPhase>();

        readonly float[] _jumpRest = new float[2];
        readonly int[] _taps = new int[2];
        bool _wasNailed;

        /// <summary>False: they leave the pins alone, so that it gets to do everything it can.</summary>
        protected bool Hammers { get; set; } = true;

        protected IEnumerator Begin(bool two, bool guards = false)
        {
            yield return Load(SceneNames.LastSpan);
            yield return For(0.2f);
            if (two)
            {
                yield return Join();
            }

            if (!guards)
            {
                SendGuardsAway();
            }

            Wright = Object.FindAnyObjectByType<Cablewright>();
            Arena = Object.FindAnyObjectByType<CablewrightArena>();
            Bridge = GameObject.Find("Hanging Bridge").GetComponent<HangingBridge>();
            Wound = GameObject.Find("Wound Bridge").GetComponent<HangingBridge>();
            Nailings = 0;
            Seen.Clear();
            yield return For(0.3f);
        }

        /// <summary>From the last shelf over the threshold on foot.</summary>
        protected IEnumerator BeginFight(bool two)
        {
            yield return Begin(two);
            for (int i = 0; i < Party.Players.Count; i++)
            {
                Put(Party.Players[i], LastShelf + Vector3.right * (i * 1.6f - 0.8f * (Party.Players.Count - 1)));
            }

            yield return For(0.3f);
            for (float t = 0f; t < 6f && Arena.State != CourtState.Fighting; t += Time.deltaTime)
            {
                Keys.Stick = new Vector2(-Mathf.Clamp(One.transform.position.x, -1f, 1f) * 0.2f, 1f);
                Pad.Stick = two ? Keys.Stick : Vector2.zero;
                yield return Frame();
            }

            Keys.Stick = Pad.Stick = Vector2.zero;
            NUnit.Framework.Assert.That(Arena.State, NUnit.Framework.Is.EqualTo(CourtState.Fighting), () => State(One));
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

        /// <summary>One frame of the fight for everybody, before it is sent.</summary>
        protected void Fight()
        {
            Seen.Add(Brain.Phase);
            bool nailed = Brain.Phase == WrightPhase.Nailed;
            Nailings += nailed && !_wasNailed ? 1 : 0;
            _wasNailed = nailed;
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
            if (p.IsDead || !Brain.Fighting)
            {
                return;
            }

            if (_jumpRest[who] > 0.75f)
            {
                h.Held = Act.Jump;
                return;
            }

            Vector2 me = Flat(p.transform.position);
            if (_jumpRest[who] <= 0f && (LineComes(me) || HumpComes(me) || LowLine(p, who)))
            {
                h.Held = Act.Jump;
                _jumpRest[who] = 0.9f;
                return;
            }

            if (Brain.IsOpen || Brain.Phase == WrightPhase.Gather)
            {
                Strike(h, p, who, Brain.Position, 1.5f);
                return;
            }

            if (Hammers && Brain.EndsHold)
            {
                // It hangs on the cable: one of its ends for each of them, and alone one after the other.
                CablewrightEnd end = Brain.Ends[who % Brain.Ends.Count];
                end = Party.Players.Count < 2 && end.IsLoose ? Brain.Ends[1] : end;
                Strike(h, p, who, end.Position, 1.15f);
                return;
            }

            WrightPin best = null;
            foreach (WrightPin pin in Brain.Pins)
            {
                if (Hammers && pin.State == PinState.Stuck && (best == null || (pin.Position - me).sqrMagnitude < (best.Position - me).sqrMagnitude))
                {
                    best = pin;
                }
            }

            if (best != null)
            {
                Strike(h, p, who, best.Position, 1.15f);
                return;
            }

            // Far enough away that it throws, and not both on one spot.
            Vector2 away = me - Brain.Position;
            Vector2 stand = Brain.Position + (Vector2)(Quaternion.Euler(0f, 0f, who == 0 ? 14f : -14f) * away.normalized * 6.5f);
            stand = Vector2.ClampMagnitude(stand - Flat(Wright.Middle), 12f) + Flat(Wright.Middle);
            h.Stick = (stand - me).magnitude > 0.8f ? (stand - me).normalized : Vector2.zero;
        }

        /// <summary>The low cable it draws over the ground, or the line its echo and it hold between them.</summary>
        bool LowLine(PlayerController p, int who)
        {
            float time = Brain.TimeToHeavy(new BossTarget(who, p.transform.position - Vector3.up * Wright.Middle.y, true), out int line);
            return line >= 0 && time >= 0f && time < 0.2f && (Brain.Sweeps || Brain.SpanRuns);
        }

        /// <summary>One frame in the winch's yard: each at a pin of their own, over the line as it comes, hammering in between.</summary>
        protected void Catch()
        {
            CatchLine(Party.Players.Count > 1 ? Keys : Pad, One, 0);
            if (Party.Players.Count > 1)
            {
                CatchLine(Pad, Two, 1);
            }
        }

        void CatchLine(TestControls h, PlayerController p, int who)
        {
            h.Held = Act.None;
            h.Stick = Vector2.zero;
            _jumpRest[who] -= Time.deltaTime;
            if (_jumpRest[who] > 0.75f)
            {
                h.Held = Act.Jump;
                return;
            }

            Vector2 off = Flat(p.transform.position - Winch.transform.position);
            bool comes = false;
            for (int line = 0; line < Winch.Riddle.Lines && Winch.Riddle.State == WinchState.Spins && off.magnitude < 7f; line++)
            {
                comes |= Mathf.Repeat(WinchRiddle.AngleOf(off) - Winch.Riddle.LineAngle(line, off.magnitude), 360f) < 0.24f * Winch.Riddle.Speed;
            }

            if (_jumpRest[who] <= 0f && comes)
            {
                h.Held = Act.Jump;
                _jumpRest[who] = 0.9f;
                return;
            }

            if (Winch.Riddle.Pins[who].State == PinState.Stuck)
            {
                Strike(h, p, who, Winch.Riddle.Pins[who].Position + Flat(Winch.transform.position), 1.15f);
            }
        }

        void Strike(TestControls h, PlayerController p, int who, Vector2 at, float from)
        {
            Vector2 to = at - Flat(p.transform.position);
            if (to.magnitude > from)
            {
                h.Stick = to.normalized;
                return;
            }

            bool faces = Vector2.Angle(Flat(p.transform.forward), to) < 40f;
            h.Stick = faces ? Vector2.zero : to.normalized;
            h.Held = faces && _taps[who]++ % 6 < 3 ? Act.Light : Act.None;
        }

        /// <summary>The line will be here in a quarter of a second.</summary>
        bool LineComes(Vector2 me)
        {
            if (!Brain.Mowing)
            {
                return false;
            }

            Vector2 pin = Brain.Pins[Brain.Hub].Position, line = Brain.Position - pin, off = me - pin;
            if (off.magnitude > line.magnitude + 1f || off.magnitude < 0.6f)
            {
                return false;
            }

            float angle = Vector2.SignedAngle(line, off), speed = Wright.Config.RoundSpeed[Brain.Stage] * Mathf.Sign(Brain.RoundWay);
            foreach (float way in new[] { speed, -speed })
            {
                float time = Mathf.Repeat(angle * Mathf.Sign(way), 360f) / Mathf.Abs(way);
                if (time < 0.2f && way * Turned > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        float _angleBefore, _turnedSign;
        int _turnedFrame = -1;

        /// <summary>Which way the line really goes round, seen from above.</summary>
        float Turned
        {
            get
            {
                if (_turnedFrame != Time.frameCount)
                {
                    Vector2 line = Brain.Position - Brain.Pins[Brain.Hub].Position;
                    float angle = Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg, step = Mathf.DeltaAngle(_angleBefore, angle);
                    _turnedSign = Mathf.Abs(step) > 0.01f ? Mathf.Sign(step) : _turnedSign;
                    _angleBefore = angle;
                    _turnedFrame = Time.frameCount;
                }

                return _turnedSign;
            }
        }

        bool HumpComes(Vector2 me)
        {
            foreach (WrightHump hump in Brain.Humps)
            {
                Vector2 to = me - hump.At, way = (Brain.Pins[hump.Pin].Position - hump.At).normalized;
                float ahead = Vector2.Dot(to, way);
                if (ahead > 0f && ahead < Wright.Config.RippleSpeed * 0.2f && Mathf.Abs(way.x * to.y - way.y * to.x) < 1.4f)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
