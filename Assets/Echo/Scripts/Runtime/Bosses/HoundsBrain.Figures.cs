using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What the two do together, one figure after the other.</summary>
    public sealed partial class HoundsBrain
    {
        // The hunt again and again, and between two hunts something that takes both of them. Never the same twice in a row.
        static readonly HoundsFigure[] Order =
        {
            HoundsFigure.Hunt, HoundsFigure.Drive, HoundsFigure.Cross, HoundsFigure.Feint, HoundsFigure.Vault, HoundsFigure.Hunt, HoundsFigure.Herd,
            HoundsFigure.Drive, HoundsFigure.Tug, HoundsFigure.Feint, HoundsFigure.Hunt, HoundsFigure.Cross, HoundsFigure.Vault, HoundsFigure.Herd,
        };

        // Lengths that only make a way look right (m).
        const float Lope = 8f, PastPrey = 4.2f, Lead = 2.8f, Near = 0.9f, InTheRing = 1.3f, NipRest = 2.4f, NipDelay = 0.2f;

        /// <summary>How far beside the fallen one it stands so that its nose touches it, as drawn.</summary>
        const float NudgeFar = 1.28f;

        readonly Dictionary<int, Vector2> _stood = new Dictionary<int, Vector2>();
        readonly float[] _run = new float[2];
        readonly float[] _near = new float[2];
        int _next;
        int _step;
        int _spin = 1;
        int _side = 1;
        int _friend = -1;
        int _warned = -1;
        bool _left;
        bool _again;
        bool _relieved;
        float _clock;
        float _open;
        float _nipRest;
        float _ringFar;
        int _cuts;
        Vector2 _ring;
        Vector2 _axis;
        Vector2 _mark;
        Hound _first, _second;

        /// <summary>Only this, one time after the other and never in a row, for tests and pictures.</summary>
        public HoundsFigure? Wanted { get; set; }

        void Enter(HoundsFigure figure)
        {
            Figure = figure;
            FigureTime = _clock = _open = 0f;
            _step = 0;
            _relieved = false;
            _near[0] = _near[1] = 0f;
            _chains[0] = _chains[1] = _returns[0] = _returns[1] = false;
            _done[(int)figure]++;
            foreach (Hound dog in _dogs)
            {
                dog.Low = false;
                dog.Vaults = false;
            }

            MindTheRow(figure);
            if (figure == HoundsFigure.Prowl)
            {
                _spin = -_spin;
                MindTheLight();
            }
        }

        void Step(int step)
        {
            _step = step;
            _clock = 0f;
        }

        void TickFigure(float dt)
        {
            _clock += dt;
            _nipRest -= dt;
            switch (Figure)
            {
                case HoundsFigure.Arrive: Arrive(dt); break;
                case HoundsFigure.Lie: LieThere(); break;
                case HoundsFigure.Prowl: Prowl(dt); break;
                case HoundsFigure.Cross: Cross(dt); break;
                case HoundsFigure.Herd: Herd(dt); break;
                case HoundsFigure.Vault: Vault(dt); break;
                case HoundsFigure.Tug: Tug(dt); break;
                case HoundsFigure.Drive: Drive(dt); break;
                case HoundsFigure.Feint: Feint(dt); break;
                case HoundsFigure.Hunt: Hunt(dt); break;
                case HoundsFigure.Bait: Bait(dt); break;
                case HoundsFigure.After: After(dt); break;
                case HoundsFigure.Watch: Watch(dt); break;
                case HoundsFigure.Howl: HowlTogether(dt); break;
                case HoundsFigure.Won: GoHome(dt); break;
            }
        }

        // ---- They come ------------------------------------------------------------------------------------------------------

        void Arrive(float dt)
        {
            Vector2 party = Party();
            bool both = true;
            foreach (Hound dog in _dogs)
            {
                float t = FigureTime - _config.ArriveFirst - dog.Index * _config.ArriveGap;
                if (dog.Act == HoundAct.Away)
                {
                    both = false;
                    if (t < 0f)
                    {
                        continue;
                    }

                    dog.Do(HoundAct.Arrive);
                    dog.From = new Vector2(Perches[dog.Index].x, Perches[dog.Index].y);
                    dog.To = Inside(Vector2.MoveTowards(dog.From, party, (party - dog.From).magnitude - _config.CircleFar), 2f);
                    dog.Position = dog.From;
                    dog.Heading = Hound.HeadingOf(dog.To - dog.From);
                    _run[dog.Index] = 0f;
                    Say(HoundEventKind.Leapt, dog);
                }

                if (dog.Act == HoundAct.Arrive)
                {
                    both = false;
                    float u = Mathf.Clamp01(t / _config.ArriveAir);
                    dog.Position = Vector2.Lerp(dog.From, dog.To, u);
                    dog.Height = Perches[dog.Index].z * (1f - u) + 5.2f * u * (1f - u);
                    if (u >= 1f)
                    {
                        dog.Do(HoundAct.Go);
                        dog.Speed = _config.RunSpeed * 0.8f;
                        Say(HoundEventKind.Landed, dog);
                        Remember();
                    }

                    continue;
                }

                if (dog.Act != HoundAct.Go)
                {
                    both &= dog.Act == HoundAct.Lie;
                    continue;
                }

                // Once round, then to its place before them.
                both = false;
                Vector2 ahead = _middle + Vector2.up * 5f - party;
                ahead = ahead.sqrMagnitude > 1f ? ahead.normalized : Vector2.up;
                float angle = Hound.HeadingOf(dog.Position - party);
                if (_run[dog.Index] < 330f)
                {
                    Vector2 goal = party + Hound.Way2(angle + Lead * 1.3f / _config.CircleFar * Mathf.Rad2Deg) * (_config.CircleFar + dog.Index * 0.9f);
                    dog.GoTo(goal, _config.RunSpeed, dt);
                    _run[dog.Index] += Mathf.Max(0f, Mathf.DeltaAngle(angle, Hound.HeadingOf(dog.Position - party)));
                }
                else
                {
                    // The first goes on to the farther place, so that the second needn't pass it.
                    Vector2 place = Inside(party + Hound.Way2(Hound.HeadingOf(ahead) + (dog.Index == Dawn ? 19f : -19f)) * _config.LieFar, 2f);
                    if (dog.GoTo(Round(dog.Position, place, party, PastPrey), Lope, dt) && dog.Face(party, dt))
                    {
                        dog.Do(HoundAct.LieDown);
                    }
                }
            }

            bool landed = _dogs[Dusk].Act != HoundAct.Away && _dogs[Dusk].Act != HoundAct.Arrive;
            if (landed && (Walked(_config.SkipStep) || FigureTime > 14f))
            {
                foreach (Hound dog in _dogs)
                {
                    if (dog.Act != HoundAct.Go)
                    {
                        dog.Do(HoundAct.Rise);
                    }
                }

                Enter(HoundsFigure.Prowl);
            }
            else if (both)
            {
                Enter(HoundsFigure.Lie);
                Remember();
            }
        }

        void Remember()
        {
            _stood.Clear();
            foreach (BossTarget player in _players)
            {
                _stood[player.Id] = Flat(player);
            }
        }

        bool Walked(float least)
        {
            foreach (BossTarget player in _players)
            {
                if (player.Alive && _stood.TryGetValue(player.Id, out Vector2 stood) && (Flat(player) - stood).magnitude > least)
                {
                    return true;
                }
            }

            return false;
        }

        void LieThere()
        {
            if (Walked(_config.RiseStep) || FigureTime > _config.LieMost)
            {
                foreach (Hound dog in _dogs)
                {
                    dog.Do(HoundAct.Rise);
                    Say(HoundEventKind.Growled, dog);
                }

                Enter(HoundsFigure.Prowl);
            }
        }

        // ---- Between two attacks --------------------------------------------------------------------------------------------

        bool BothFree => _dogs[Dawn].IsFree && _dogs[Dusk].IsFree;

        void Prowl(float dt)
        {
            foreach (Hound dog in _dogs)
            {
                if (dog.IsFree && Hunts(dog))
                {
                    Circle(dog, dt);
                }
                else if (dog.IsFree)
                {
                    Pace(dog, dt);
                }
            }

            float time = (Mathf.Lerp(_config.ProwlTimeLate, _config.ProwlTime, Share) * (Together ? _config.ProwlTogether : 1f) + _config.RowRest * Mathf.Max(0, _row - 1)) * Rest;
            if (FigureTime >= time && BothFree)
            {
                Next();
            }
        }

        /// <summary>Round the party, opposite the other one. Whoever comes too near gets it at them, and now and then whoever drinks.</summary>
        void Circle(Hound dog, float dt, bool nips = true)
        {
            if (dog.Act != HoundAct.Go)
            {
                dog.Do(HoundAct.Go);
            }

            if (!Nearest(dog.Position, out BossTarget near))
            {
                dog.GoTo(_middle, _config.WalkSpeed, dt);
                return;
            }

            // Whoever it goes round: all of them while they keep together.
            Vector2 party = Party();
            Vector2 centre = (Flat(near) - party).magnitude < _config.ProwlFar * 0.55f ? party : Flat(near);
            Hound other = Other(dog);
            float at = Hound.HeadingOf(dog.Position - centre), apart = Mathf.DeltaAngle(Hound.HeadingOf(other.Position - centre), at);
            bool besides = !other.IsDown && Mathf.Abs(apart) < 125f;
            float goal = besides ? at + (apart >= 0f ? 45f : -45f) : at + _spin * 30f;
            bool hurries = besides || Mathf.Abs((dog.Position - centre).magnitude - _config.ProwlFar) > 1.9f;
            dog.GoTo(Round(dog.Position, Spot(centre, goal, _config.ProwlFar), centre, PastPrey), hurries ? Lope : _config.WalkSpeed, dt);

            float far = (Flat(near) - dog.Position).magnitude;
            _near[dog.Index] = far < _config.NipReach ? _near[dog.Index] + dt : 0f;
            if (!nips || _nipRest > 0f)
            {
                return;
            }

            if (Find(_thirsty, out BossTarget drinks) && (Flat(drinks) - dog.Position).magnitude < _config.LeapFar + dog.PounceAhead)
            {
                _nipRest = NipRest;
                _thirsty = -1;
                Pounce(dog, drinks.Id, _config.LeapFar);
            }
            else if (_near[dog.Index] > NipDelay)
            {
                _nipRest = NipRest;
                Pounce(dog, near.Id);
            }
        }

        /// <summary>A place this far from another in about this direction, inside the court.</summary>
        Vector2 Spot(Vector2 centre, float heading, float far)
        {
            for (int i = 0; i < 12; i++)
            {
                Vector2 at = centre + Hound.Way2(heading + (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 15f) * far;
                if (Room(at) > 1.4f)
                {
                    return at;
                }
            }

            return Inside(centre + (_middle - centre).normalized * far);
        }

        void Next()
        {
            // One player after the other.
            TargetId = NextPrey(_middle, out BossTarget next, but: TargetId) || Nearest(_middle, out next) ? next.Id : -1;
            if (TargetId < 0)
            {
                Chain.End();
                Enter(HoundsFigure.Prowl);
                return;
            }

            Hunted(TargetId);

            if (HowlIsDue)
            {
                Enter(HoundsFigure.Howl);
                return;
            }

            CountTheRow();

            // A memory takes part in nothing: then the other hunts alone.
            HoundsFigure figure = Wanted ?? (Light != HoundLight.Both ? HoundsFigure.Hunt : NextInOrder());
            if (figure == HoundsFigure.Herd && Room(Flat(next)) < _config.HerdFar - 2.2f)
            {
                // There is no room for a ring round somebody at the wall.
                figure = HoundsFigure.Cross;
            }

            Enter(figure);
        }

        bool HowlIsDue => _howls < _config.Howls.Length && Share <= _config.Howls[_howls] && Light == HoundLight.Both;

        // ---- From both sides ------------------------------------------------------------------------------------------------

        void Cross(float dt)
        {
            if (!Find(TargetId, out BossTarget prey))
            {
                Enter(HoundsFigure.After);
                return;
            }

            Vector2 at = Flat(prey);
            Hound a = _dogs[Dawn], b = _dogs[Dusk];
            if (_step == 0)
            {
                if (FigureTime == _clock && _clock <= dt)
                {
                    _axis = Axis(at);
                    _again = Hard;
                }

                Vector2 mark = Inside(at, 3.3f);
                bool there = Take(a, mark + _axis * Reach(mark, _axis, _config.CrossFar), at, dt);
                there &= Take(b, mark - _axis * Reach(mark, -_axis, _config.CrossFar), at, dt);
                if (there || _clock > 2.6f && BothFree)
                {
                    a.Do(HoundAct.Stare);
                    b.Do(HoundAct.Stare);
                    Say(HoundEventKind.Growled, a);
                    Step(1);
                }
            }
            else if (_step == 1)
            {
                float time = _again || _howls == 0 ? _config.StareTime : _config.StareTimeAgain;
                if (_clock < time - _config.AimLock)
                {
                    _mark = Ahead(prey, 0.5f);
                }

                foreach (Hound dog in _dogs)
                {
                    if (dog.Act == HoundAct.Stare)
                    {
                        dog.Face(_mark, dt);
                    }
                }

                if (_clock >= time)
                {
                    _left = !_left;
                    foreach (Hound dog in _dogs)
                    {
                        if (dog.Act == HoundAct.Stare)
                        {
                            Charge(dog, prey.Id, _mark, _left);
                            dog.RunsOn = _again;
                        }
                    }

                    Step(2);
                }
            }
            else if (a.Act != HoundAct.Charge && b.Act != HoundAct.Charge && a.Act != HoundAct.Bite && b.Act != HoundAct.Bite)
            {
                if (!_again || !BothFree)
                {
                    Enter(HoundsFigure.After);
                    return;
                }

                // Later in the fight they turn round and come once more, for the other player.
                _again = false;
                TargetId = NextPrey(_middle, out BossTarget next, but: TargetId) || Nearest(_middle, out next) ? next.Id : -1;
                _axis = Axis(Find(TargetId, out next) ? Flat(next) : at);
                Step(0);
            }
        }

        /// <summary>The line through a place with the most room on both sides that is quickest to take up. Dawn stands on its near end.</summary>
        Vector2 Axis(Vector2 at)
        {
            Vector2 mark = Inside(at, 3.3f), best = Vector2.right;
            float least = float.MaxValue;
            for (int i = 0; i < 24; i++)
            {
                Vector2 way = Hound.Way2(i * 15f);
                float one = Reach(mark, way, _config.CrossFar), two = Reach(mark, -way, _config.CrossFar);
                float cost = (_dogs[Dawn].Position - mark - way * one).magnitude + (_dogs[Dusk].Position - mark + way * two).magnitude;
                cost += 40f * (Mathf.Max(0f, _config.CrossLeast - one) + Mathf.Max(0f, _config.CrossLeast - two));
                if (cost < least)
                {
                    least = cost;
                    best = way;
                }
            }

            return best;
        }

        /// <summary>How far one can go from there before the wall, up to so much.</summary>
        float Reach(Vector2 from, Vector2 way, float most)
        {
            Vector2 off = from - _middle;
            float half = Vector2.Dot(off, way), reach = _radius - 1.4f;
            float inner = half * half - off.sqrMagnitude + reach * reach;
            return inner <= 0f ? 0f : Mathf.Clamp(Mathf.Sqrt(inner) - half, 0f, most);
        }

        /// <summary>Takes up a place, round its prey and with its eyes on it at the end. True once it is there.</summary>
        bool Take(Hound dog, Vector2 place, Vector2 prey, float dt)
        {
            if (!dog.IsFree)
            {
                return false;
            }

            if (dog.Act != HoundAct.Go)
            {
                dog.Do(HoundAct.Go);
            }

            if ((place - dog.Position).magnitude < Near)
            {
                return dog.Face(prey, dt);
            }

            dog.GoTo(Round(dog.Position, place, prey, PastPrey), _config.RunSpeed, dt);
            return false;
        }

        // ---- The ring -------------------------------------------------------------------------------------------------------

        void Herd(float dt)
        {
            if (!Find(TargetId, out BossTarget prey))
            {
                Enter(HoundsFigure.After);
                return;
            }

            if (_step == 2)
            {
                Close(dt);
                return;
            }

            Vector2 at = Flat(prey);
            if (_step == 0 && _clock <= dt)
            {
                _cuts = 0;
                _ringFar = _config.HerdFar;
                _ring = Inside(at, _ringFar + _config.HerdLane + 1f);
            }

            if (_step == 1 && Together && _cuts < _config.HerdCuts && _clock > _config.HerdTime * (_cuts + 0.8f) / (_config.HerdCuts + 0.8f))
            {
                // One breaks out of the ring and cuts straight through it: the middle isn't safe either.
                Hound cuts = _dogs[(_cuts + _done[(int)HoundsFigure.Herd]) % 2];
                _cuts++;
                if (cuts.IsFree)
                {
                    Say(HoundEventKind.Growled, cuts);
                    Charge(cuts, prey.Id, Ahead(prey, 0.5f), Side(cuts, prey));
                    cuts.RunsOn = true;
                }
            }

            bool there = true;
            foreach (Hound dog in _dogs)
            {
                if (!dog.IsFree)
                {
                    there = false;
                    continue;
                }

                if (dog.Act != HoundAct.Go)
                {
                    dog.Do(HoundAct.Go);
                }

                // One goes round one way on the inside, the other the other way outside it.
                int way = dog.Index == Dawn ? _spin : -_spin;
                float far = _ringFar + (dog.Index == Dawn ? _config.HerdLane : -_config.HerdLane);
                Vector2 off = dog.Position - _ring;
                dog.Low = true;
                dog.GoTo(_ring + Hound.Way2(Hound.HeadingOf(off) + way * Lead / far * Mathf.Rad2Deg) * far, _config.RunSpeed, dt);
                there &= Mathf.Abs(off.magnitude - far) < 1.6f;
                if (_step == 1)
                {
                    Bump(dog);
                }
            }

            if (_step == 0)
            {
                if (there || _clock > 1.6f)
                {
                    Step(1);
                }

                return;
            }

            _ring = Inside(Vector2.MoveTowards(_ring, at, _config.HerdFollow * dt), _ringFar + _config.HerdLane + 1f);
            _ringFar = Mathf.Lerp(_config.HerdFar, _config.HerdNear, _clock / _config.HerdTime);
            BossTarget second = prey;
            int inside = 0;
            foreach (BossTarget player in _players)
            {
                if (player.Alive && (Flat(player) - _ring).magnitude < _ringFar + InTheRing)
                {
                    inside++;
                    second = player.Id != TargetId ? player : second;
                }
            }

            if (inside == 0)
            {
                // Nobody is left in it: they run into nothing.
                foreach (Hound dog in _dogs)
                {
                    if (dog.IsFree)
                    {
                        Finish(dog, _config.HerdOpen, dog.Speed);
                    }
                }

                Enter(HoundsFigure.After);
            }
            else if (_clock >= _config.HerdTime && (Vector2.Angle(_dogs[Dawn].Position - _ring, _dogs[Dusk].Position - _ring) > 110f || _clock > _config.HerdTime + 1f))
            {
                // Not while they pass each other: they would stop in the same place.
                _friend = second.Id;
                foreach (Hound dog in _dogs)
                {
                    if (dog.IsFree)
                    {
                        dog.Do(HoundAct.Stare);
                        Say(HoundEventKind.Growled, dog);
                    }
                }

                Step(2);
            }
        }

        /// <summary>It has closed: they stop, turn in and spring, from both sides.</summary>
        void Close(float dt)
        {
            foreach (Hound dog in _dogs)
            {
                int id = dog.Index == Dawn ? TargetId : _friend;
                if (dog.Act == HoundAct.Stare && Find(id, out BossTarget prey) && (dog.Face(Flat(prey), dt) || _clock > 0.6f))
                {
                    Pounce(dog, id);
                }
            }

            if (_clock > 0.8f || _dogs[Dawn].Act != HoundAct.Stare && _dogs[Dusk].Act != HoundAct.Stare)
            {
                Enter(HoundsFigure.After);
            }
        }

        // ---- Over the back --------------------------------------------------------------------------------------------------

        void Vault(float dt)
        {
            if (!Find(TargetId, out BossTarget prey))
            {
                Enter(HoundsFigure.After);
                return;
            }

            Vector2 at = Flat(prey);
            if (_step == 0 && _clock <= dt)
            {
                // The one that can hurt leaps.
                Hound flat = !_dogs[Dawn].Solid || _dogs[Dusk].Solid && _done[(int)HoundsFigure.Vault] % 2 == 1 ? _dogs[Dawn] : _dogs[Dusk];
                _first = flat;
                _second = Other(flat);
                Vector2 mark = Inside(at, 3f);
                float least = float.MaxValue;
                for (int i = 0; i < 24; i++)
                {
                    Vector2 way = Hound.Way2(i * 15f);
                    float room = Reach(mark, way, 20f), lies = _config.VaultFar, starts = lies + _config.VaultRunUp;
                    float cost = (_first.Position - mark - way * lies).magnitude + (_second.Position - mark - way * starts).magnitude + 20f * Mathf.Max(0f, starts - room);
                    if (cost < least)
                    {
                        least = cost;
                        _axis = way;
                    }
                }
            }

            if (_step == 0)
            {
                Vector2 lies = Inside(at + _axis * _config.VaultFar);
                bool there = Take(_first, lies, at, dt);
                Take(_second, Inside(lies + _axis * _config.VaultRunUp), at, dt);
                if (there || _clock > 2.4f && _first.IsFree)
                {
                    _first.Do(HoundAct.Flatten);
                    Say(HoundEventKind.Growled, _first);
                    Step(1);
                }
            }
            else if (_step == 1)
            {
                if (_first.Act != HoundAct.Flatten && _first.Act != HoundAct.Flat)
                {
                    Enter(HoundsFigure.After); // struck out of it
                    return;
                }

                if (_first.Act == HoundAct.Flatten && _first.Time < 0.3f)
                {
                    _first.Face(at, dt);
                }

                bool ready = Take(_second, Inside(_first.Position - _first.Forward * _config.VaultRunUp), _first.Position, dt);
                if (_first.Act == HoundAct.Flat && _first.Time > _config.FlatTime && (ready || _clock > 2.6f && _second.IsFree))
                {
                    Vector2 back = _first.Position - _first.Forward * 0.15f;
                    _second.Over = back;
                    _second.Way = (back - _second.Position).normalized;
                    _second.Left = (back - _second.Position).magnitude;
                    _second.Do(HoundAct.Charge);
                    _second.Vaults = true;
                    _struck[_second.Index].Clear();
                    Say(HoundEventKind.Started, _second);
                    Step(2);
                }
            }
            else if (_second.Act == HoundAct.Charge && _first.Act != HoundAct.Flat)
            {
                // There is no back to leap from any more.
                Finish(_second, _config.LandOpen, _second.Speed);
                Enter(HoundsFigure.After);
            }
            else if (_second.Act != HoundAct.Charge && _second.Act != HoundAct.Vault)
            {
                Enter(HoundsFigure.After);
            }
        }

        /// <summary>It pushes off the other's back: from now on it is known where it comes down.</summary>
        void PushOff(Hound dog)
        {
            Vector2 off = dog.Way * _config.VaultFar;
            if (Find(TargetId, out BossTarget prey))
            {
                off = Ahead(prey, Hound.VaultDown - Hound.VaultOff) - dog.Over;
            }

            float aside = Mathf.Clamp(Mathf.DeltaAngle(Hound.HeadingOf(dog.Way), Hound.HeadingOf(off)), -40f, 40f);
            dog.To = Inside(dog.Over + Hound.Way2(Hound.HeadingOf(dog.Way) + aside) * Mathf.Clamp(off.magnitude, _config.VaultNear, _config.VaultMost));
            Hound flat = Other(dog);
            if (flat.Act == HoundAct.Flat)
            {
                flat.Exposed = true;
                flat.OpenTime = flat.Time + _config.FlatOpen * Longer;
            }
        }

        // ---- By the cloak ---------------------------------------------------------------------------------------------------

        void Tug(float dt)
        {
            if (_step < 2 && !Find(TargetId, out _))
            {
                Enter(HoundsFigure.After);
                return;
            }

            Find(TargetId, out BossTarget prey);
            Vector2 at = Flat(prey);
            if (_step == 0 && _clock <= dt)
            {
                bool dusk = !_dogs[Dawn].Solid || _dogs[Dusk].Solid && (_dogs[Dusk].Position - at).magnitude < (_dogs[Dawn].Position - at).magnitude;
                _first = dusk ? _dogs[Dusk] : _dogs[Dawn];
                _second = Other(_first);
            }

            bool alone = !Nearest(_first.Position, out BossTarget friend, but: TargetId);
            if (_step == 0)
            {
                // One shows itself, the other comes from the far side of it.
                Distract(at, alone, friend, dt);
                Vector2 place = Spot(at, Hound.HeadingOf(_first.Position - at), _config.CreepFrom);
                if (Take(_first, place, at, dt) || _clock > 1.8f && _first.IsFree)
                {
                    _first.Do(HoundAct.Creep);
                    Step(1);
                }
            }
            else if (_step == 1)
            {
                Distract(at, alone, friend, dt);
                if (!_first.IsFree)
                {
                    Enter(HoundsFigure.After);
                    return;
                }

                bool rushes = _clock > _config.CreepTime;
                float far = (at - _first.Position).magnitude;
                if (far < _config.GrabFrom + (rushes ? 0.5f : 0f) && Vector2.Angle(at - _first.Position, _first.Forward) < 30f)
                {
                    Grab(_first, TargetId);
                    Step(2);
                    return;
                }

                if (rushes && _first.Act == HoundAct.Creep)
                {
                    _first.Do(HoundAct.Go);
                    _first.Low = true;
                    Say(HoundEventKind.Started, _first);
                }

                _first.GoTo(at, rushes ? _config.RunSpeed : _config.CreepSpeed, dt);
                if (_clock > _config.CreepTime + 2.5f)
                {
                    Pounce(_first, TargetId);
                    Enter(HoundsFigure.After);
                }
            }
            else if (_first.Act != HoundAct.Tug)
            {
                if (_first.Act != HoundAct.Grab || _clock > Hound.GrabAt + 0.15f)
                {
                    Enter(HoundsFigure.After);
                }
            }
            else if (_step == 2)
            {
                Step(3);
            }
            else
            {
                Help(at, alone, friend, dt);
            }
        }

        /// <summary>The other one keeps before their eyes; with two of them it goes for the friend.</summary>
        void Distract(Vector2 at, bool alone, in BossTarget friend, float dt)
        {
            if (!_second.IsFree)
            {
                return;
            }

            if (!Hunts(_second))
            {
                Pace(_second, dt);
                return;
            }

            if (!alone && _step == 1 && _clock > _config.CreepTime * 0.5f && _nipRest <= 0f && (Flat(friend) - _second.Position).magnitude < _config.PounceFar + 1.5f)
            {
                _nipRest = NipRest;
                Pounce(_second, friend.Id);
                return;
            }

            Vector2 mark = alone || _step == 0 ? at : Flat(friend);
            Vector2 off = alone || _step == 0 ? at - _first.Position : _second.Position - mark;
            Take(_second, Spot(mark, Hound.HeadingOf(off), _config.ProwlFar * 0.7f), mark, dt);
        }

        /// <summary>While one drags, the other comes: for them if they are alone, else it stands in the friend's way.</summary>
        void Help(Vector2 at, bool alone, in BossTarget friend, float dt)
        {
            if (!_second.IsFree)
            {
                return;
            }

            if (!Hunts(_second))
            {
                Pace(_second, dt);
                return;
            }

            bool crowded = (_second.Position - _first.Position).magnitude < 2.4f * _config.Size;
            if (alone)
            {
                Vector2 off = _second.Position - at;
                if (_clock > _config.TugHelp && !_relieved)
                {
                    _relieved = true;
                    Charge(_second, TargetId, at, left: false);
                }
                else if (!_relieved)
                {
                    Take(_second, Spot(at, Hound.HeadingOf(_first.Right * (Vector2.Dot(off, _first.Right) >= 0f ? 1f : -1f)), _config.ReliefFrom + 1f), at, dt);
                }

                return;
            }

            Vector2 to = Flat(friend) - _first.Position;
            if ((Flat(friend) - _second.Position).magnitude < _config.PounceFar + 0.8f && _nipRest <= 0f)
            {
                // Right beside the other one it has no room to spring.
                _nipRest = NipRest;
                if (crowded)
                {
                    Snap(_second, friend.Id, 1);
                }
                else
                {
                    Pounce(_second, friend.Id);
                }
            }
            else
            {
                Take(_second, _first.Position + to.normalized * Mathf.Min(2.6f, to.magnitude * 0.5f), Flat(friend), dt);
            }
        }

        // ---- After it -------------------------------------------------------------------------------------------------------

        void After(float dt)
        {
            if (Chain.GoesOn)
            {
                GoOn(dt);
                return;
            }

            Hound open = _dogs[Dawn].IsOpen ? _dogs[Dawn] : _dogs[Dusk].IsOpen ? _dogs[Dusk] : null;
            _open = open != null ? _open + dt : 0f;
            if (BothFree || FigureTime > 7f)
            {
                Enter(HoundsFigure.Prowl);
                return;
            }

            foreach (Hound dog in _dogs)
            {
                if (dog.Act == HoundAct.Flat && !dog.Exposed)
                {
                    // Nobody comes to leap from its back any more.
                    dog.Do(HoundAct.GetUp);
                }
                else if (dog.IsFree)
                {
                    if (!Hunts(dog))
                    {
                        Pace(dog, dt);
                    }
                    else if (open != null && open != dog && !_relieved && Nearest(open.Position, out BossTarget striker))
                    {
                        Relieve(dog, open, striker, dt);
                    }
                    else
                    {
                        Circle(dog, dt);
                    }
                }
            }
        }

        /// <summary>It comes along the open one's side, past whoever strikes it there.</summary>
        void Relieve(Hound dog, Hound open, in BossTarget striker, float dt)
        {
            Vector2 at = Flat(striker);
            if (dog.Act == HoundAct.Stare)
            {
                dog.Face(at, dt);
                if (dog.Time >= _config.ReliefStare)
                {
                    _relieved = true;
                    Vector2 way = at - dog.Position, right = new Vector2(way.y, -way.x);
                    Charge(dog, striker.Id, at, left: Vector2.Dot(open.Position - at, right) < 0f);
                }

                return;
            }

            // From before or behind the open one, so that it runs past it and not into it.
            Vector2 along = open.Forward * (Vector2.Dot(dog.Position - at, open.Forward) >= 0f ? 1f : -1f);
            if (Reach(at, along, _config.ReliefFrom) < _config.ReliefFrom - 0.5f)
            {
                along = -along;
            }

            Take(dog, at + along * Reach(at, along, _config.ReliefFrom), at, dt);
            float far = (dog.Position - at).magnitude;
            bool clear = Vector2.Angle(at - dog.Position, open.Position - at) > 50f || far < 0.1f;
            bool strikes = (at - open.Position).magnitude < 3f;
            if (_open >= (Together ? _config.ReliefTimeTogether : _config.ReliefTime) && strikes && clear && far > _config.ReliefFrom * 0.72f && far < _config.ReliefFrom * 1.7f)
            {
                dog.Do(HoundAct.Stare);
                Say(HoundEventKind.Growled, dog);
            }
        }

        // ---- Over the fallen one --------------------------------------------------------------------------------------------

        void Watch(float dt)
        {
            Hound fallen = Fallen;
            if (fallen == null)
            {
                Enter(HoundsFigure.Prowl);
                return;
            }

            Hound dog = Other(fallen);
            if (!dog.IsFree)
            {
                return;
            }

            bool any = Nearest(dog.Position, out BossTarget near);
            float far = any ? (Flat(near) - dog.Position).magnitude : float.MaxValue;
            if (dog.Act == HoundAct.Nudge)
            {
                dog.Face(fallen.Position, dt);
                if (dog.Time >= (Together ? _config.NudgeTimeTogether : _config.NudgeTime) && far < _config.GuardReach)
                {
                    dog.Do(HoundAct.Guard);
                    _warned = near.Id;
                    Say(HoundEventKind.Growled, dog);
                }
            }
            else if (dog.Act == HoundAct.Guard)
            {
                if (!any || far > _config.GuardReach + 1.5f)
                {
                    dog.Do(HoundAct.Go);
                }
                else
                {
                    // Whoever it growled at, or two at its sides would have it turn to and fro and never spring.
                    BossTarget prey = Find(_warned, out BossTarget warned) ? warned : near;
                    float warns = Together ? _config.GuardTimeTogether : _config.GuardTime;
                    if (dog.Face(Flat(prey), dt) && dog.Time >= warns || dog.Time >= warns + 0.6f)
                    {
                        // Whoever is right before it is snapped at, whoever is farther off gets it at them.
                        if ((Flat(prey) - dog.Position).magnitude < _config.SnapReach + 0.6f)
                        {
                            Snap(dog, prey.Id, 2);
                            _chains[dog.Index] = Hard;
                        }
                        else
                        {
                            Pounce(dog, prey.Id);
                            dog.GoesOn = Hard;
                        }
                    }
                }
            }
            else if (_drives && any && far < _config.GuardReach)
            {
                _drives = false;
                dog.Do(HoundAct.Guard);
                _warned = near.Id;
                Say(HoundEventKind.Growled, dog);
            }
            else
            {
                // Between whoever is nearest and the fallen one, at its side: head and tail are in the way elsewhere.
                float beside = NudgeFar * _config.Size;
                if (_step == 0)
                {
                    _side = any && Vector2.Dot(Flat(near) - fallen.Position, fallen.Right) < 0f ? -1 : 1;
                    if (Room(fallen.Position + fallen.Right * (_side * beside)) < 1.2f)
                    {
                        _side = -_side; // the wall is there
                    }

                    Step(1);
                }

                if (dog.Act != HoundAct.Go)
                {
                    dog.Do(HoundAct.Go);
                }

                Vector2 place = Inside(fallen.Position + fallen.Right * (_side * beside), 1.1f);
                bool there = dog.GoTo(Round(dog.Position, place, fallen.Position, beside - 0.1f), _config.RunSpeed, dt);

                // At the wall it could go round and round its place: after a while beside the other is near enough.
                there |= _clock > 3f && (dog.Position - fallen.Position).magnitude < beside + 0.6f;
                if (there && dog.Face(fallen.Position, dt))
                {
                    dog.Do(HoundAct.Nudge);
                    Say(HoundEventKind.Rescues, dog);
                    Step(0);
                }
            }
        }

        // ---- The howl -------------------------------------------------------------------------------------------------------

        void HowlTogether(float dt)
        {
            if (_step == 0)
            {
                bool there = true;
                foreach (Hound dog in _dogs)
                {
                    float side = dog.Index == Dawn ? -1f : 1f;
                    Vector2 place = _middle + new Vector2(side * 2.6f, 1f);
                    there &= Take(dog, place, place + new Vector2(side * 2f, -5f), dt);
                }

                if (there || _clock > 3.5f && BothFree)
                {
                    foreach (Hound dog in _dogs)
                    {
                        dog.Do(HoundAct.Howl);
                    }

                    Step(1);
                }
            }
            else if (_step == 1 && _clock >= Hound.HowlFrom)
            {
                _turns = _howls == 0 ? _config.FirstTurns : _config.SecondTurns;
                _howls++;
                _turn = 0;
                TurnTheLight();
                Say(HoundEventKind.Howled, Dawn, _middle);
                Step(2);
            }
            else if (_step == 2 && BothFree)
            {
                Enter(HoundsFigure.Prowl);
            }
        }

        // ---- Home -----------------------------------------------------------------------------------------------------------

        void GoHome(float dt)
        {
            if (IsHome)
            {
                return;
            }

            Vector2 ahead = Hound.Way2(HomeHeading), right = new Vector2(ahead.y, -ahead.x);
            bool rest = true;
            foreach (Hound dog in _dogs)
            {
                // Dusk lies across Dawn's neck: its place is measured from hers.
                Vector2 place = dog.Index == Dawn ? Home : Home + (right * 0.6f - ahead * 0.06f) * _config.Size;
                float side = dog.Index == Dawn ? -0.5f : 0.9f;
                Vector2 before = place - ahead * 3.4f + right * (side * _config.Size);
                if (dog.Act == HoundAct.Rest)
                {
                    dog.Position = place;
                    dog.Heading = HomeHeading;
                    continue;
                }

                rest = false;
                if (dog.IsDown && FigureTime >= _config.LieStill + dog.Index * 0.6f && dog.Time > Hound.DownTime + 0.3f)
                {
                    dog.Do(HoundAct.Wake);
                    _run[dog.Index] = 0f;
                }
                else if (dog.IsFree)
                {
                    if (dog.Act != HoundAct.Go)
                    {
                        dog.Do(HoundAct.Go);
                    }

                    if (_run[dog.Index] < 1f)
                    {
                        float far = (before - dog.Position).magnitude;
                        dog.GoTo(before, far > 4f ? _config.HomeSpeed : _config.WalkSpeed, dt);
                        _run[dog.Index] = far < 0.6f ? 1f : 0f;
                    }
                    else if (dog.GoTo(place, _config.WalkSpeed * 0.7f, dt) && dog.FaceWay(ahead, dt))
                    {
                        dog.Do(HoundAct.LieDown);
                    }
                }
                else if (dog.Act != HoundAct.LieDown && dog.Act != HoundAct.Wake && !dog.IsDown)
                {
                    // Whatever it was in the middle of.
                    dog.Do(HoundAct.Go);
                }
            }

            if (rest || FigureTime > _config.HomeMost)
            {
                foreach (Hound dog in _dogs)
                {
                    LieDownAtHome(dog);
                }

                IsHome = true;
                Say(HoundEventKind.Home, _dogs[Dawn]);
            }
        }
    }
}
