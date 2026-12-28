using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>How the simulated pair gets from place to place, and what they do where they can't.</summary>
    public sealed partial class PairPlaythrough
    {
        const float There = 1.2f;
        const float TooFarAhead = 9f;
        const float CrumbEvery = 2.5f;

        /// <summary>After so long without getting nearer they look for another way (s).</summary>
        const float LooksAgain = 3f;

        // Where each of them is on the way: the next place, how near they have been to it and since when they get no nearer.
        readonly int[] _on = new int[2];
        readonly float[] _best = new float[2];
        readonly float[] _since = new float[2];

        // The way they have come, for whoever is brought back to a checkpoint: they walk it again.
        readonly List<Vector3> _crumbs = new List<Vector3>();
        readonly int[] _back = new int[2];
        readonly float[] _backBest = new float[2];

        // Whether somebody is on the way to a fallen partner, and at which place along the way they had come. Straight: they never
        // had to go back for them. Off: from the last place on that way straight on.
        const int Straight = -1, Off = -2;
        readonly bool[] _fetches = new bool[2];
        readonly int[] _along = new int[2];

        // Whoever is on the way to a fire, somewhere along the way they had come. And whoever goes back up the way took a short cut.
        readonly bool[] _errands = new bool[2];
        readonly bool[] _cuts = new bool[2];

        /// <summary>
        /// Where the way goes over something that moves, and somebody may be set down before it once more: what they do to get over again.
        /// True while this one is at that. Null where there is nothing of the kind.
        /// </summary>
        Func<int, bool> _ford;
        readonly bool[] _fords = new bool[2];

        /// <summary>The one light of the lantern town, and the water there; null elsewhere.</summary>
        Flame _flame;
        Lagoon _lagoon;

        readonly float[] _jumps = new float[2];
        readonly Vector2[] _jumpWay = new Vector2[2];
        readonly float[] _asideFor = new float[2];
        readonly float[] _lookedAt = new float[2];
        readonly Vector3[] _lookedFrom = new Vector3[2];
        readonly int[] _tries = new int[2];

        // A run-up before a gap, and where the jump goes; and for how long somebody has slid down something steep.
        readonly float[] _runUp = new float[2];
        readonly int[] _runUps = new int[2];
        readonly Vector3[] _jumpTo = new Vector3[2];
        readonly float[] _slides = new float[2];

        // The tide of the salt pans: which wave each of them has seen, whether in time, and how far off their jump over it will be.
        PansTide _tide;
        readonly float[] _overWave = new float[2];
        readonly int[] _waves = new int[2];
        readonly bool[] _waveSeen = new bool[2];
        readonly float[] _waveOff = new float[2];

        // ---- The step they are at ---------------------------------------------------------------------------------------------

        void GoOn()
        {
            _hands[0].Rest();
            _hands[1].Rest();
            if (PartyFight.EveryoneDown(Party.Players))
            {
                _doing = Doing.Waits;
                return;
            }

            Step step = _step;
            if (step.Skipped && step.Fight != null && !step.Fight.Won)
            {
                step.Fight.Beat();
            }

            bool walked = _on[0] >= step.Way.Length && _on[1] >= step.Way.Length && _back[0] < 0 && _back[1] < 0;
            _doing = walked && step.Play != null ? Doing.Solves : Doing.Walks;
            if (step.Done != null && step.Done() || step.Done == null && walked && step.Play == null)
            {
                NextStep();
                return;
            }

            if (step.Time > step.Longest)
            {
                GiveUp(step);
                return;
            }

            for (int i = 0; i < 2; i++)
            {
                PlayerController me = Player(i);
                if (me.IsDead || Fords(i))
                {
                    continue;
                }

                if (Player(1 - i).IsDowned)
                {
                    // Whatever they are at: first of all the other one.
                    if (!Defends(i) && (step.ToFallen == null || !step.ToFallen(i)))
                    {
                        Care(i, true, true);
                    }

                    continue;
                }

                if (_back[i] >= 0)
                {
                    GoBack(i);
                }
                else if (_on[i] < step.Way.Length)
                {
                    GoAlong(i, step);
                }
                else if (walked)
                {
                    step.Play?.Invoke(i);
                }
                else if (Defends(i))
                {
                    // The other one is still on the way here.
                    continue;
                }

                if (step.Play == null || !walked)
                {
                    Care(i, true, true);
                }
            }

            // Where whoever goes first has been.
            PlayerController first = Player(0).IsDead || _on[1] > _on[0] ? Player(1) : Player(0);
            bool together = !walked || step.Play == null || Flat(Player(0).transform.position - Player(1).transform.position).magnitude < 14f;
            if (together && !_fords[0] && !_fords[1] && first.IsGrounded && !Player(0).IsDead && !Player(1).IsDead && !_errands[0] && !_errands[1] && !IsAfloat(first.transform.position) && _back[0] < 0 && _back[1] < 0 && (_crumbs.Count == 0 || Vector3.Distance(_crumbs[_crumbs.Count - 1], first.transform.position) > CrumbEvery))
            {
                Crumb(first.transform.position);
            }
        }

        /// <summary>Over what moves, before anything else. Once over, on from there.</summary>
        bool Fords(int who)
        {
            bool fords = _ford != null && !Player(who).IsDead && _ford(who);
            if (_fords[who] && !fords)
            {
                Returned(who);
            }

            return _fords[who] = fords;
        }

        /// <summary>On something that moves: no place to come back to.</summary>
        static bool IsAfloat(Vector3 at) => Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1.2f, ~0, QueryTriggerInteraction.Ignore) && hit.rigidbody != null;

        /// <summary>One more place on the way they have come. Where they have been before, everything since then was a way round.</summary>
        void Crumb(Vector3 at)
        {
            int before = _crumbs.FindIndex(one => Vector3.Distance(one, at) < CrumbEvery * 0.7f);
            if (before >= 0)
            {
                _crumbs.RemoveRange(before + 1, _crumbs.Count - before - 1);
                return;
            }

            _crumbs.Add(at);
        }

        /// <summary>The place on a step's way they begin with: not the first one, if they stand further on already.</summary>
        int Begins(int who, Step step)
        {
            if (step.Way.Length < 2 || step.Play != null || step.Fight != null)
            {
                return 0;
            }

            Vector3 at = Player(who).transform.position;
            Vector3 Level(Vector3 place) => float.IsNaN(place.y) ? new Vector3(place.x, at.y, place.z) : place;
            float first = Vector3.Distance(at, Level(step.Way[0])), best = first;
            int nearest = 0;
            for (int i = 1; i < step.Way.Length; i++)
            {
                float far = Vector3.Distance(at, Level(step.Way[i]));
                if (far < best)
                {
                    (best, nearest) = (far, i);
                }
            }

            return first > 8f && best < first * 0.5f && _ways.Reaches(at, Level(step.Way[nearest])) ? nearest : 0;
        }

        /// <summary>They have tried long enough: what a test does instead, and if even that isn't enough, on past it.</summary>
        void GiveUp(Step step)
        {
            if (!step.Skipped)
            {
                step.Skipped = true;
                step.Time = step.Longest - 12f;
                if (!step.Shown)
                {
                    _notPlayed.Add($"{step.Name}: not done in {step.Longest:F0} s");
                }

                step.Skip?.Invoke();
                _ways.Forget();
                return;
            }

            NextStep();
        }

        void PutBothAtTheEnd(Step step)
        {
            if (step != null && step.Way.Length > 0)
            {
                Vector3 place = step.Way[step.Way.Length - 1];
                Put(Player(0), OnGround(place, Player(0)));
                Put(Player(1), OnGround(place + Vector3.right * 0.9f, Player(0)));
            }
        }

        // ---- On foot ------------------------------------------------------------------------------------------------------------

        void GoAlong(int who, Step step)
        {
            PlayerController me = Player(who), other = Player(1 - who);
            Vector3 place = step.Way[_on[who]], at = me.transform.position;
            if (float.IsNaN(place.y))
            {
                place.y = at.y;
            }

            float left = Flat(place - at).magnitude;

            // Where the other one stands already there is no room for a second.
            bool taken = !other.IsDead && Flat(place - other.transform.position).magnitude < 1f;
            if (left < (taken ? There + 1.4f : There) && Mathf.Abs(place.y - at.y) < 3f)
            {
                _on[who]++;
                (_since[who], _best[who]) = (0f, float.PositiveInfinity);
                return;
            }

            // They keep together: the camera has to show both.
            bool behind = !other.IsDead && _back[1 - who] < 0 && (_on[1 - who] < _on[who] || _on[1 - who] == _on[who] && Flat(place - other.transform.position).magnitude > left);
            bool returns = _back[1 - who] >= 0;
            if (other.IsDead && !other.IsDowned && !other.Life.IsOut || (behind || returns) && Flat(other.transform.position - at).magnitude > TooFarAhead)
            {
                return;
            }

            // Side by side, not one inside the other.
            Vector3 aside = Vector3.zero;
            if (left > 3f)
            {
                Vector2 way = Flat(place - at).normalized;
                aside = new Vector3(way.y, 0f, -way.x) * (who == 0 ? -0.5f : 0.5f);
            }

            Steer(who, place + aside);
            if (left < _best[who] - 0.4f)
            {
                (_best[who], _since[who]) = (left, 0f);
                return;
            }

            float before = _since[who];
            _since[who] += Tick;
            if (before <= LooksAgain && _since[who] > LooksAgain)
            {
                // Something may have opened or shut meanwhile; and a fight may have carried them past this place.
                _ways.Forget();
                for (int k = Mathf.Min(step.Way.Length - 1, _on[who] + 3); k > _on[who]; k--)
                {
                    Vector3 later = step.Way[k];
                    if (_ways.Reaches(at, float.IsNaN(later.y) ? new Vector3(later.x, at.y, later.z) : later))
                    {
                        (_on[who], _since[who], _best[who]) = (k, 0f, float.PositiveInfinity);
                        return;
                    }
                }
            }

            if (_since[who] > StuckAfter)
            {
                _stuck.Add($"{step.Name}: player {who + 1} at {At(at)} on the way to {At(place)}, before {InTheWay(me, place)}");
                Vector3 past = _on[1 - who] > _on[who] && !other.IsDead ? other.transform.position + Vector3.back * 0.8f : OnGround(place, me);
                Put(me, past);
                _on[who] = Mathf.Max(_on[who] + 1, Mathf.Min(_on[1 - who], step.Way.Length));
                (_since[who], _best[who]) = (0f, float.PositiveInfinity);
                _ways.Forget();
            }
        }

        /// <summary>Somebody was put somewhere else: if that is far from where they were going, back along the way they came.</summary>
        void Returned(int who)
        {
            if (_crumbs.Count == 0)
            {
                return;
            }

            Vector3 at = Player(who).transform.position;
            int nearest = 0;
            for (int i = 0; i < _crumbs.Count; i++)
            {
                if ((_crumbs[i] - at).sqrMagnitude <= (_crumbs[nearest] - at).sqrMagnitude + 0.5f)
                {
                    nearest = i;
                }
            }

            // Straight to the last place on it that can be walked to from here.
            (_cuts[who], _errands[who]) = (false, false);
            for (int i = _crumbs.Count - 1; i > nearest; i -= 3)
            {
                if (Vector3.Distance(at, _crumbs[i]) < 38f && _ways.Reaches(at, _crumbs[i]))
                {
                    nearest = i;
                    _cuts[who] = true;
                    break;
                }
            }

            (_since[who], _best[who], _backBest[who]) = (0f, float.PositiveInfinity, float.PositiveInfinity);
            _back[who] = Vector3.Distance(at, _crumbs[_crumbs.Count - 1]) > 6f ? nearest : -1;
        }

        /// <summary>The place on the way they have come that is nearest to there.</summary>
        int NearestCrumb(Vector3 there)
        {
            int nearest = 0;
            for (int i = 1; i < _crumbs.Count; i++)
            {
                nearest = (_crumbs[i] - there).sqrMagnitude < (_crumbs[nearest] - there).sqrMagnitude ? i : nearest;
            }

            return nearest;
        }

        /// <summary>
        /// To a fallen partner: straight there where one can walk it, and otherwise back along the way they have come. Whoever falls off the
        /// land lies at the last checkpoint, and that may be a long way back.
        /// </summary>
        void ToFallen(int who)
        {
            PlayerController me = Player(who);
            Vector3 at = me.transform.position, there = Player(1 - who).transform.position;
            if (Flat(there - at).magnitude < me.ReviveRadius * 0.55f && Mathf.Abs(there.y - at.y) < 2.4f)
            {
                if (me.Load != null)
                {
                    // Whoever carries something helps nobody up: a parry sets it down.
                    Body(who).Held = Act.Parry;
                }

                return;
            }

            GoTo(who, there, ref _fetches[who]);
        }

        /// <summary>Straight there, or along the way they have come.</summary>
        /// <param name="goes">They are on the way there already.</param>
        void GoTo(int who, Vector3 there, ref bool goes)
        {
            Vector3 at = Player(who).transform.position;
            bool Walks() => _crumbs.Count == 0 || Flat(there - at).magnitude < 30f && _ways.Reaches(at, there);
            if (!goes)
            {
                (goes, _along[who]) = (true, Walks() ? Straight : NearestCrumb(at));
            }

            if (_along[who] < 0)
            {
                Steer(who, there);
                return;
            }

            Vector3 next = _crumbs[Mathf.Min(_along[who], _crumbs.Count - 1)];
            if (Flat(next - at).magnitude < 1.5f)
            {
                int last = NearestCrumb(there);
                _along[who] = _along[who] == last || Walks() ? Off : _along[who] + Math.Sign(last - _along[who]);
            }

            Steer(who, next);
        }

        /// <summary>
        /// Nobody has the light: whoever is nearer picks it up where it lies, and if it is out the first one gets a new one at the next
        /// fire. The other one waits. False while somebody has it.
        /// </summary>
        bool FetchesLight(int who)
        {
            if (_flame.Bearer != null)
            {
                if (_errands[who])
                {
                    _errands[who] = false;
                    Returned(who);
                }

                return false;
            }

            Vector3 at = Player(who).transform.position;
            if (_flame.Work.Phase == FlamePhase.Lying)
            {
                Vector3 light = _flame.Position;
                if (Player(1 - who).IsDead || Flat(light - at).magnitude <= Flat(light - Player(1 - who).transform.position).magnitude)
                {
                    if (Flat(light - at).magnitude > 10f)
                    {
                        GoTo(who, light, ref _errands[who]);
                    }
                    else
                    {
                        StandAt(who, new Vector3(light.x, at.y, light.z), 0.5f);
                    }
                }

                return true;
            }

            FireSpot fire = FireSpot.Everywhere.Where(one => one != null && one.Burns && one.Gives).OrderBy(one => FarBack(one.transform.position)).FirstOrDefault();
            if (who == 0 && fire != null && _flame.Work.Phase == FlamePhase.Home)
            {
                Vector3 before = W(fire.transform.position.x, fire.transform.position.z - 2.2f);
                if (Flat(before - at).magnitude < 3f)
                {
                    StandAt(0, before, 0.25f);
                }
                else
                {
                    GoTo(0, new Vector3(before.x, fire.transform.position.y, before.z), ref _errands[0]);
                }
            }

            return true;
        }

        /// <summary>How far it is to there from the first one, back along the way they have come (m); one beside that way is better than any other.</summary>
        float FarBack(Vector3 there)
        {
            Vector3 at = Player(0).transform.position;
            if (_crumbs.Count == 0 || Flat(there - at).magnitude < 12f)
            {
                return Flat(there - at).magnitude;
            }

            int by = NearestCrumb(there), from = NearestCrumb(at);
            float off = Flat(_crumbs[by] - there).magnitude;
            return Mathf.Abs(by - from) * CrumbEvery + off * (off > 9f ? 10f : 1f);
        }

        void GoBack(int who)
        {
            PlayerController me = Player(who);
            if (_back[who] >= _crumbs.Count)
            {
                _back[who] = -1;
                return;
            }

            Vector3 to = _crumbs[_back[who]];
            float left = Flat(to - me.transform.position).magnitude;
            if (left < 1.5f)
            {
                _back[who]++;
                (_since[who], _backBest[who]) = (0f, float.PositiveInfinity);
                return;
            }

            Steer(who, to);
            if (left < _backBest[who] - 0.4f)
            {
                (_backBest[who], _since[who]) = (left, 0f);
                return;
            }

            float before = _since[who];
            _since[who] += Tick;
            if (before <= LooksAgain && _since[who] > LooksAgain && _back[who] < _crumbs.Count - 1)
            {
                // The short cut was none: every step of the way, then.
                _ways.Forget();
                _back[who] = _cuts[who] ? NearestCrumb(me.transform.position) : _back[who] + 1;
                _cuts[who] = false;
                _backBest[who] = float.PositiveInfinity;
            }

            if (_since[who] > StuckAfter)
            {
                Note(_trouble, $"{_step?.Name}: could not walk back to {At(to)} from {At(me.transform.position)}");
                Put(me, _crumbs[_crumbs.Count - 1]);
                _back[who] = -1;
                _since[who] = 0f;
            }
        }

        /// <summary>One frame on the way there: round what stands in the way, over what can be jumped, and through what can be struck.</summary>
        void Steer(int who, Vector3 goal)
        {
            PlayerController me = Player(who);
            TestControls hands = Body(who);
            Vector3 at = me.transform.position;
            if (_jumps[who] > 0f)
            {
                _jumps[who] -= Tick;
                hands.Held = Act.Jump;
                hands.Stick = Flat(_jumpTo[who] - at).normalized;
                return;
            }

            Vector2 way = Flat(_ways.Next(who, at, goal) - at);
            way = (way.magnitude > 0.05f ? way : Flat(goal - at)).normalized;
            if (!me.IsGrounded)
            {
                // In the air they still steer for the same place: eight directions of a keyboard hardly ever point straight at it.
                hands.Stick = _jumpWay[who] != Vector2.zero ? Flat(_jumpTo[who] - at).normalized : way;
                _slides[who] = Mathf.Abs(me.Velocity.y) < 1f ? _slides[who] + Tick : 0f;
                if (_slides[who] > 0.5f)
                {
                    // Neither standing nor falling: off that slope, and at it again.
                    hands.Stick = -way;
                    _slides[who] = _slides[who] > 0.9f ? 0f : _slides[who];
                }

                return;
            }

            (_jumpWay[who], _slides[who]) = (Vector2.zero, 0f);
            Unstick(who, me, hands, goal, ref way);
            var ahead = new Vector3(way.x, 0f, way.y);
            if (_runUp[who] > 0f)
            {
                _runUp[who] -= Tick;
                hands.Stick = Floor(at - ahead * 0.8f, 1f) ? -way : Vector2.zero;
                return;
            }

            hands.Stick = way;
            bool wall = (Blocked(at + Vector3.up * 0.45f, ahead, 0.95f) || Blocked(at + Vector3.up * 0.7f, ahead, 0.95f)) && !Blocked(at + Vector3.up * 1.75f, ahead, 1.2f) && LandsBeyond(at, ahead);

            // With something in their hands they jump less far, and only from the very edge.
            bool floor = Floor(at + ahead * (me.Load != null ? 0.25f : 0.7f), 2.4f);
            if (wall || !floor && (Floor(at + ahead * 2.6f, 2.4f) || Floor(at + ahead * 3.8f, 2.4f) || Floor(at + ahead * 5f, 2.4f)))
            {
                // A wide gap wants a run at it.
                if (!wall && !Floor(at + ahead * 2.6f, 2.4f) && Vector2.Dot(Flat(me.Velocity), way) < 5f && _runUps[who] < 2 && Floor(at - ahead * 1.2f, 1f))
                {
                    _runUps[who]++;
                    _runUp[who] = 0.3f;
                    hands.Stick = -way;
                    return;
                }

                _runUps[who] = 0;
                _jumps[who] = 0.26f;
                _jumpWay[who] = way;
                _jumpTo[who] = at + ahead * 7f;
                hands.Held = Act.Jump;
            }
            else if (!floor && !(goal.y < at.y - 1f && Floor(at + ahead * 0.9f, 9f)))
            {
                // Nothing to land on there.
                hands.Stick = Vector2.zero;
            }
        }

        /// <summary>Whoever hardly moves though they want to tries a blow, a step aside, a jump, and a hard blow.</summary>
        void Unstick(int who, PlayerController me, TestControls hands, Vector3 goal, ref Vector2 way)
        {
            Vector3 at = me.transform.position;
            if (_asideFor[who] > 0f)
            {
                _asideFor[who] -= Tick;
                way = new Vector2(way.y, -way.x) * (_tries[who] % 2 == 0 ? 1f : -1f) + way * 0.2f;
                way.Normalize();
            }

            if (_clock - _lookedAt[who] < 0.9f)
            {
                return;
            }

            bool still = _clock - _lookedAt[who] < 1.3f && Flat(at - _lookedFrom[who]).magnitude < 0.6f && Flat(goal - at).magnitude > There;
            (_lookedAt[who], _lookedFrom[who]) = (_clock, at);
            if (!still)
            {
                _tries[who] = 0;
                return;
            }

            switch (_tries[who]++ % 5)
            {
                case 0:
                    hands.Held = Act.Light;
                    break;
                case 1:
                case 4:
                    _asideFor[who] = 0.6f;
                    break;
                case 2 when LandsBeyond(at, new Vector3(way.x, 0f, way.y)):
                    _jumps[who] = 0.26f;
                    _jumpWay[who] = way;
                    _jumpTo[who] = at + new Vector3(way.x, 0f, way.y) * 7f;
                    hands.Held = Act.Jump;
                    break;
                default:
                    hands.Held = Act.Heavy;
                    break;
            }
        }

        /// <summary>
        /// Out on the low pans a wave comes every few seconds: whoever sees it stops running along with it and jumps it, whatever else they
        /// are at. Not everybody always sees it, and nobody jumps at the same moment twice.
        /// </summary>
        void OverTheWave(int who)
        {
            const float High = 0.85f, Speed = 8f, Before = 0.31f;
            PlayerController me = Player(who);
            TestControls hands = Body(who);
            if (_tide == null || _tide.Tide == null || me.IsDead)
            {
                return;
            }

            if (_overWave[who] > 0f)
            {
                _overWave[who] -= Tick;
                hands.Held = Act.Jump;
                hands.Stick.x = Mathf.Min(hands.Stick.x, 0f);
                return;
            }

            Vector3 at = me.transform.position;
            if (at.y > High || at.z < 11f || at.z > 83.6f)
            {
                return;
            }

            for (int i = 0; i < _tide.Tide.Count; i++)
            {
                float gap = at.x - _tide.Tide.Crest(i, at.z), comes = gap / (Speed - Mathf.Min(me.Velocity.x, 0f));
                if (gap < 0f || comes > 1.2f)
                {
                    continue;
                }

                if (_waves[who] != _tide.Tide.Number(i) + 1)
                {
                    _waves[who] = _tide.Tide.Number(i) + 1;
                    _waveSeen[who] = _dice.NextDouble() < _skill.Skill;
                    _waveOff[who] = (float)(_dice.NextDouble() + _dice.NextDouble() - 1.0) * 2f * _skill.Off;
                }

                if (!_waveSeen[who] || comes > 0.8f)
                {
                    return;
                }

                hands.Stick.x = Mathf.Min(hands.Stick.x, 0f);
                hands.Held &= ~(Act.Light | Act.Heavy | Act.Roll | Act.Jump);
                if (comes < Before + _waveOff[who] && me.IsGrounded)
                {
                    _overWave[who] = 0.27f;
                    hands.Held = Act.Jump;
                }

                return;
            }
        }

        /// <summary>In a fight: no step over an edge.</summary>
        void KeepOnLand(int who)
        {
            PlayerController me = Player(who);
            TestControls hands = Body(who);
            if ((hands.Held & (Act.Light | Act.Heavy)) != 0 && me.IsGrounded)
            {
                // Each blow is a step as well.
                Vector3 step = hands.Stick.sqrMagnitude > 0.01f ? new Vector3(hands.Stick.x, 0f, hands.Stick.y).normalized : me.transform.forward;
                hands.Held = Floor(me.transform.position + step * 1.3f, 2.4f) ? hands.Held : hands.Held & ~(Act.Light | Act.Heavy);
            }

            if (!me.IsGrounded || (hands.Held & Act.Jump) != 0)
            {
                // Up at what flies, but not out over the edge.
                Vector3 way = new Vector3(hands.Stick.x, 0f, hands.Stick.y).normalized;
                if (Floor(me.transform.position, 4f) && !Floor(me.transform.position + way * 1.8f, 4f))
                {
                    hands.Stick = Vector2.zero;
                }

                return;
            }

            if (hands.Stick.magnitude < 0.5f)
            {
                return;
            }

            foreach (float turn in new[] { 0f, 50f, -50f, 100f, -100f })
            {
                Vector3 way = Quaternion.Euler(0f, turn, 0f) * new Vector3(hands.Stick.x, 0f, hands.Stick.y).normalized;
                float far = (hands.Held & Act.Roll) != 0 ? 3.6f : 0.9f;
                if (Floor(me.transform.position + way * far, 2.4f))
                {
                    hands.Stick = new Vector2(way.x, way.z) * hands.Stick.magnitude;
                    return;
                }
            }

            hands.Stick = Vector2.zero;
            hands.Held &= ~Act.Roll;
        }

        /// <summary>Behind something one can jump over there is ground again, and not only the top of a railing.</summary>
        bool LandsBeyond(Vector3 at, Vector3 ahead) => Floor(at + ahead * 1.6f, 2.4f, 1.9f) && (Floor(at + ahead * 2.6f, 2.4f, 1.9f) || Floor(at + ahead * 3.8f, 2.4f, 1.9f));

        /// <summary>Ground so far below them at most, and none that is under water.</summary>
        /// <param name="from">Looked for from so far above their feet (m).</param>
        bool Floor(Vector3 at, float deep, float from = 0.7f)
        {
            return Physics.Raycast(at + Vector3.up * from, Vector3.down, out RaycastHit hit, deep + from, ~0, QueryTriggerInteraction.Ignore)
                && (_lagoon == null || !_lagoon.IsWet(hit.point + Vector3.up * 0.7f));
        }

        static bool Blocked(Vector3 from, Vector3 way, float far)
        {
            return Physics.Raycast(from, way, out RaycastHit hit, far, ~0, QueryTriggerInteraction.Ignore) && hit.normal.y < 0.5f && hit.collider.GetComponentInParent<PlayerController>() == null;
        }

        string InTheWay(PlayerController me, Vector3 place)
        {
            Vector3 from = me.transform.position + Vector3.up * 0.6f, way = place - me.transform.position;
            way.y = 0f;
            if (!Physics.SphereCast(from, 0.3f, way.normalized, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                return Floor(me.transform.position + way.normalized, 2.4f) ? "nothing that can be seen" : "an edge";
            }

            Transform it = hit.collider.transform;
            return it.parent != null ? $"{it.parent.name}/{it.name}" : it.name;
        }

        /// <summary>The ground there that is nearest to the height given, or to whoever stands near.</summary>
        static Vector3 OnGround(Vector3 place, PlayerController near)
        {
            float height = float.IsNaN(place.y) ? near.transform.position.y : place.y, best = float.PositiveInfinity;
            var found = new Vector3(place.x, height, place.z);
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(place.x, height + 14f, place.z), Vector3.down, 34f, ~0, QueryTriggerInteraction.Ignore))
            {
                float off = Mathf.Abs(hit.point.y - height);
                if (hit.normal.y > 0.6f && off < best && hit.collider.GetComponentInParent<PlayerController>() == null)
                {
                    (best, found) = (off, hit.point);
                }
            }

            return found;
        }

        // ---- What riddles are made of --------------------------------------------------------------------------------------------

        static Vector3 W(float x, float z) => new Vector3(x, float.NaN, z);
        static Vector3 W(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>To that place, and there they stay. True once they are there.</summary>
        bool StandAt(int who, Vector3 place, float near = 0.45f)
        {
            float left = Flat(place - Player(who).transform.position).magnitude;
            if (left < near)
            {
                return true;
            }

            if (left > 2f)
            {
                Steer(who, float.IsNaN(place.y) ? new Vector3(place.x, Player(who).transform.position.y, place.z) : place);
            }
            else
            {
                Body(who).Stick = Flat(place - Player(who).transform.position).normalized;
            }

            return false;
        }

        /// <summary>Up to that thing, and a blow on it, and another one.</summary>
        void StrikeAt(int who, Vector3 thing, float reach = 1.6f, Act with = Act.Light)
        {
            PlayerController me = Player(who);
            Vector2 to = Flat(thing - me.transform.position);
            if (to.magnitude > reach)
            {
                StandAt(who, thing, reach);
                return;
            }

            bool faces = Vector2.Angle(Flat(me.transform.forward), to) < 25f;
            Body(who).Stick = to.normalized * (faces && to.magnitude < reach * 0.8f ? 0.3f : 1f);
            Body(who).Held = faces && Time.frameCount % 8 < 4 ? with : Act.None;
        }

        /// <summary>
        /// On that spot, turned to that thing and with an echo that is being recorded. True while it is and has no blow yet: then only the blow
        /// may follow, because the first step would be recorded as well. With none left, to the nearest spring first.
        /// </summary>
        bool TakesEcho(int who, Vector3 spot, Vector3 thing)
        {
            PlayerController me = Player(who);
            EchoCaster echo = Echoes(me);
            if (echo.Phase != EchoPhase.Idle)
            {
                return echo.Recording.HitCount == 0;
            }

            Vector3 at = me.transform.position;
            if (echo.Charges.Ready == 0)
            {
                _onSpot[who] = false;
                EchoSpring spring = Object.FindObjectsByType<EchoSpring>(FindObjectsSortMode.None).OrderBy(one => Vector3.Distance(one.transform.position, at)).FirstOrDefault();
                if (spring != null)
                {
                    StandAt(who, spring.transform.position, 1.6f);
                }

                return false;
            }

            // Turning takes a small step: whoever has been on the spot needn't go back for that.
            _onSpot[who] = Flat(spot - at).magnitude < (_onSpot[who] ? 0.9f : 0.3f);
            if (!_onSpot[who])
            {
                StandAt(who, spot, 0.3f);
                return false;
            }

            Vector2 to = Flat(thing - at);
            if (PairLook.Off(me, to) > 23f)
            {
                Body(who).Stick = to.normalized;
                _stillFor[who] = 0;
            }
            else if (++_stillFor[who] > 6)
            {
                Body(who).Held = Time.frameCount % 8 < 4 ? Act.Echo : Act.None;
            }

            return false;
        }

        readonly bool[] _onSpot = new bool[2];
        readonly int[] _stillFor = new int[2];

        /// <summary>The one of its kind in this stage, even while it is still switched off.</summary>
        static T The<T>() where T : Object
        {
            T it = Object.FindAnyObjectByType<T>();
            return it != null ? it : Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        }

        static T Named<T>(string name) where T : Component => Object.FindObjectsByType<T>(FindObjectsSortMode.None).FirstOrDefault(one => one.name == name);

        static Step Walk(string name, params Vector3[] way) => new Step { Name = name, Way = way };

        static Step Riddle(string name, Action<int> play, Func<bool> done, Action skip = null, float longest = 60f, params Vector3[] way)
        {
            return new Step { Name = name, Play = play, Done = done, Skip = skip, Longest = longest, Way = way };
        }

        /// <summary>A stretch nobody plays here: they are set down at its end.</summary>
        Step Carry(string name, Vector3 to)
        {
            bool there = false;
            return new Step
            {
                Name = name,
                Shown = true,
                FoesFirst = false,
                Longest = 0.2f,
                Play = who =>
                {
                    if (!there)
                    {
                        there = true;
                        PutBothAt(to);
                    }
                },
                Done = () => there,
            };
        }

        void PutBothAt(Vector3 place)
        {
            Vector3 ground = OnGround(place, Player(0));
            Put(Player(0), ground);
            Put(Player(1), OnGround(new Vector3(place.x + 0.9f, ground.y, place.z), Player(0)));
            _back[0] = _back[1] = -1;
            _crumbs.Add(ground);
            _ways.Forget();
        }

        /// <summary>To the boss, the fight itself, and the piece of the crown it leaves.</summary>
        IEnumerable<Step> Boss(PairFight fight, float longest, params Vector3[] way)
        {
            Vector3 there = way[way.Length - 1];
            bool put = false;
            yield return new Step
            {
                Name = fight.Name,
                Fight = fight,
                Way = way,
                Longest = longest,
                Done = () => fight.Won,
                Play = who =>
                {
                    // The way has been walked and it hasn't begun: to its middle, and at last set down there.
                    if (_step.Time > longest * 0.5f && !put)
                    {
                        put = true;
                        _notPlayed.Add($"{fight.Name}: they were set down before it");
                        PutBothAt(there);
                    }

                    StandAt(who, new Vector3(fight.At.x, there.y, fight.At.y), 3f);
                },
                Skip = fight.Beat,
            };
            if (!fight.LeavesPiece)
            {
                yield break;
            }

            // It rises only when the banner over the fallen boss is gone, and counts once somebody has it.
            CrownPiece piece = null;
            int had = Taken();
            yield return new Step
            {
                Name = $"What {fight.Name} leaves",
                Longest = 25f,
                Play = who =>
                {
                    piece = Object.FindObjectsByType<CrownPiece>(FindObjectsSortMode.None).FirstOrDefault(one => one.State.IsSeen && !one.IsTaken);
                    if (piece != null)
                    {
                        StandAt(who, piece.transform.position, 0.2f);
                    }
                },
                Done = () => Taken() > had && _step.Time > 1f,
                Skip = () => piece?.Take(),
            };
        }

        static int Taken() => Object.FindObjectsByType<CrownPiece>(FindObjectsSortMode.None).Count(one => one.IsTaken);

        /// <summary>One of the four doors that open to a combined move: one of them does it, the other looks on.</summary>
        Step Door()
        {
            var door = The<Echo.Tutorial.MoveDoor>();
            bool rolls = door.State.Needs == GuardMove.DashSlash || door.State.Needs == GuardMove.RollingLunge;
            Act then = door.State.Needs == GuardMove.JumpingHeavy || door.State.Needs == GuardMove.RollingLunge ? Act.Heavy : Act.Light;
            float away = door.State.Needs == GuardMove.RollingLunge ? 5.5f : rolls ? 4.5f : 1.5f, since = -1f;
            bool turning = false;
            Vector3 stand = door.transform.position - door.transform.forward * away;
            return new Step
            {
                Name = $"Door that opens to {door.State.Needs}",
                Way = new[] { W(stand.x, door.transform.position.y, stand.z) },
                Longest = 25f,
                Done = () => door.WayClear,
                Skip = MoveDoorsInTheWay.Open,
                Play = who =>
                {
                    if (who == 1)
                    {
                        StandAt(1, stand - door.transform.forward * 1.5f, 1f);
                        return;
                    }

                    TestControls hands = Body(0);
                    PlayerController me = Player(0);
                    Vector2 way = Flat(door.transform.forward).normalized;
                    if (since < 0f)
                    {
                        // On the spot first, and then turned to it.
                        turning = turning && Flat(stand - me.transform.position).magnitude < 1f || StandAt(0, stand, 0.35f);
                        if (turning)
                        {
                            hands.Stick = Vector2.Angle(Flat(me.transform.forward), way) > 12f ? way * 0.6f : Vector2.zero;
                            since = hands.Stick == Vector2.zero ? 0f : -1f;
                        }

                        return;
                    }

                    since += Tick;
                    float second = rolls ? 0.1f : then == Act.Heavy ? 0.24f : 0.12f;
                    hands.Stick = rolls && since < 0.6f ? way : Vector2.zero;
                    hands.Held = since < 0.08f ? rolls ? Act.Roll : Act.Jump : since > second && since < second + 0.5f && Mathf.RoundToInt(since / Tick) % 6 < 3 ? then : Act.None;
                    if (since > 2f)
                    {
                        since = -1f;
                        turning = false;
                    }
                },
            };
        }

        /// <summary>Out of the stage: into the light, both of them.</summary>
        Step Exit(Vector3 middle, params Vector3[] way)
        {
            return new Step
            {
                Name = "The way out",
                Way = way,
                Longest = 25f,
                Play = who =>
                {
                    StandAt(who, middle + Vector3.right * (who == 0 ? -0.6f : 0.6f), 0.3f);
                },
                Done = () => StageTravel.IsTravelling,
                Skip = () => PutBothAt(middle),
            };
        }
    }
}
