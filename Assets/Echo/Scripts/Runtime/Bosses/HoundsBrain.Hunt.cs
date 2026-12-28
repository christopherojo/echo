using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One Hound's ways to come for its prey in a hunt.</summary>
    public enum HoundMove
    {
        /// <summary>One long leap.</summary>
        Leap,

        /// <summary>A chain of quick snaps, a step ahead with each.</summary>
        Snaps,

        /// <summary>It gives way, and that ends in a charge.</summary>
        Charge,

        /// <summary>It takes hold and drags.</summary>
        Hold,
    }

    /// <summary>
    /// The hunt, what they do most. Against one player one Hound stands before them and holds their eyes while the other comes from the side;
    /// then they change places. Against two each has its own prey, never both at the same moment, and half way they swap. After the howl only
    /// the solid one hunts, and the memory keeps to the edge.
    /// </summary>
    public sealed partial class HoundsBrain
    {
        // Dawn runs and leaps, Dusk stays close and bites. Never the same twice in a row.
        static readonly HoundMove[][] Moves =
        {
            new[] { HoundMove.Leap, HoundMove.Charge, HoundMove.Snaps, HoundMove.Charge },
            new[] { HoundMove.Snaps, HoundMove.Hold, HoundMove.Snaps, HoundMove.Leap },
        };

        /// <summary>Whoever stands this close to the one before them for so long is snapped at (s).</summary>
        const float LureNips = 0.35f;

        /// <summary>Whoever is faster than this is on their way somewhere (m/s).</summary>
        const float WalksOff = 4.5f;

        /// <summary>Whoever is this near an open one strikes it (m).</summary>
        const float Strikes = 3f;

        readonly int[] _quarry = { -1, -1 };
        readonly int[] _moves = new int[2];
        readonly float[] _stalk = new float[2];

        // It has a second blow to follow the one it is at, and it has run past and comes back for it.
        readonly bool[] _chains = new bool[2];
        readonly bool[] _returns = new bool[2];
        // When each player was last gone for, counted in blows: only asked with three or four.
        readonly System.Collections.Generic.Dictionary<int, int> _hunted = new System.Collections.Generic.Dictionary<int, int>();
        int _hunts;
        int _blows;
        int _most;
        int _turnOf;
        float _since;

        /// <summary>Whom this one is after in the hunt, and what it does next.</summary>
        public int Quarry(int dog) => _quarry[dog];
        public HoundMove NextMove(int dog) => Moves[dog][_moves[dog] % Moves[dog].Length];

        /// <summary>Against two from the start, against one once they have howled.</summary>
        bool Hard => Together || _howls > 0;

        /// <summary>Whether this blow gets a second one of another kind: every other one, against two after the first howl all of them.</summary>
        bool Follows(Hound dog)
        {
            int begun = _moves[dog.Index] - 1;
            return Together && _howls > 0 || Hard && (begun + begun / Moves[dog.Index].Length + dog.Index) % 2 == 1;
        }

        /// <summary>It is solid, or will be as soon as the light has turned.</summary>
        bool Hunts(Hound dog) => Light == HoundLight.Both || Light == (dog.Index == Dawn ? HoundLight.Morning : HoundLight.Night);

        void Hunt(float dt)
        {
            if (_step == 0)
            {
                _blows = 0;
                _since = 0f;
                _stalk[0] = _stalk[1] = 0f;
                ShareOut();
                Step(1);
            }

            if (Holder != null)
            {
                // It has somebody. The other does what it does whenever one drags.
                _first = Holder;
                _second = Other(_first);
                TargetId = Held;
                Enter(HoundsFigure.Tug);
                Step(3);
                return;
            }

            Hound a = _dogs[Dawn], b = _dogs[Dusk];
            bool both = Hunts(a) && Hunts(b), together = both && _quarry[Dawn] == _quarry[Dusk];
            int most = _most = both && !together || Together ? _config.HuntBlows : _config.HuntBlowsAlone;
            bool danger = a.IsDangerous || b.IsDangerous || _returns[Dawn] || _returns[Dusk];
            _since = danger && (together || !both) ? 0f : _since + dt;
            if (_blows >= most && !danger)
            {
                Enter(HoundsFigure.After);
                return;
            }

            foreach (Hound dog in _dogs)
            {
                if (!dog.IsFree)
                {
                    _stalk[dog.Index] = 0f;
                }
                else if (!Hunts(dog))
                {
                    Pace(dog, dt);
                }
                else if (!Find(_quarry[dog.Index], out BossTarget prey))
                {
                    if (!ShareOut())
                    {
                        Enter(HoundsFigure.After);
                        return;
                    }
                }
                else if (Together && Other(dog).IsOpen && _blows < most && Nearest(Other(dog).Position, out BossTarget striker) && (Flat(striker) - Other(dog).Position).magnitude < Strikes)
                {
                    // Whoever strikes the open one has this one at their back: the partner has to look out for them.
                    _returns[dog.Index] = false;
                    Stalk(dog, striker, together: false, ready: true, dt);
                }
                else if (_returns[dog.Index])
                {
                    ComeBack(dog, prey, _config.ComeBackStare, dt);
                }
                else if (_blows < most && (!together || _turnOf == dog.Index))
                {
                    Stalk(dog, prey, together, _since >= (Together ? _config.HuntGap : _config.HuntGapAlone) * Rest, dt);
                }
                else
                {
                    Lure(dog, prey, dt);
                }
            }
        }

        /// <summary>One prey for each, the shortest ways. False if nobody is left.</summary>
        bool ShareOut()
        {
            Hound a = _dogs[Dawn], b = _dogs[Dusk];
            if (!NextPrey(a.Position, out BossTarget one))
            {
                return false;
            }

            _quarry[Dawn] = _quarry[Dusk] = TargetId = one.Id;
            if (NextPrey(b.Position, out BossTarget two, but: one.Id))
            {
                float straight = (Flat(one) - a.Position).magnitude + (Flat(two) - b.Position).magnitude;
                float across = (Flat(two) - a.Position).magnitude + (Flat(one) - b.Position).magnitude;
                _quarry[Dawn] = straight <= across ? one.Id : two.Id;
                _quarry[Dusk] = straight <= across ? two.Id : one.Id;
            }

            return true;
        }

        float From(HoundMove move) => move switch
        {
            HoundMove.Leap => _config.LeapFrom,
            HoundMove.Snaps => _config.SnapFrom,
            HoundMove.Charge => _config.BackFrom,
            _ => _config.GrabFrom - 0.3f,
        };

        /// <summary>It takes up its place, beside or behind whoever looks at the other one, stares, and comes.</summary>
        void Stalk(Hound dog, in BossTarget prey, bool together, bool ready, float dt)
        {
            Vector2 at = Flat(prey);
            HoundMove move = NextMove(dog.Index);
            float from = From(move), far = (at - dog.Position).magnitude;
            if (dog.Act == HoundAct.Stare)
            {
                dog.Face(Ahead(prey, 0.25f), dt);
                if (far > from + 2.4f)
                {
                    dog.Do(HoundAct.Go);
                }
                else if (ready && dog.Time >= _config.HuntStare)
                {
                    Attack(dog, prey.Id, move);
                }

                return;
            }

            if (dog.Act != HoundAct.Go)
            {
                dog.Do(HoundAct.Go);
            }

            float heading = Hound.HeadingOf(dog.Position - at);
            if (together)
            {
                float theirs = Hound.HeadingOf(Other(dog).Position - at), apart = Mathf.DeltaAngle(theirs, heading);
                heading = Mathf.Abs(apart) < 100f ? theirs + (apart >= 0f ? 125f : -125f) : heading;
            }

            _stalk[dog.Index] += dt;
            Vector2 place = Spot(at, heading, from);
            bool near = _stalk[dog.Index] > (Together ? _config.StalkTimeTogether : _config.StalkTime) && far < from + 1.6f;
            if (near || (place - dog.Position).magnitude < Near)
            {
                dog.Do(HoundAct.Stare);
                Say(HoundEventKind.Growled, dog);
                return;
            }

            dog.Low = true;
            dog.GoTo(Round(dog.Position, place, at, Mathf.Min(PastPrey, from)), _config.RunSpeed, dt);
        }

        void Attack(Hound dog, int id, HoundMove move)
        {
            _blows++;
            _moves[dog.Index]++;
            _since = 0f;
            _turnOf = 1 - dog.Index;
            _preyOf[dog.Index] = id;
            Hunted(id);
            bool follows = Follows(dog);
            _chains[dog.Index] = follows && (move == HoundMove.Snaps || move == HoundMove.Charge);
            switch (move)
            {
                case HoundMove.Leap:
                    Pounce(dog, id, _config.LeapFar);
                    dog.GoesOn = follows;
                    break;
                case HoundMove.Snaps:
                    Snap(dog, id, _config.SnapCount);
                    break;
                case HoundMove.Charge:
                    dog.Do(HoundAct.Back);
                    Say(HoundEventKind.Growled, dog);
                    break;
                case HoundMove.Hold:
                    Grab(dog, id);
                    break;
            }

            if (!Hunts(Other(dog)))
            {
                // Alone it goes for one after the other.
                _quarry[dog.Index] = Nearest(dog.Position, out BossTarget next, but: id) ? next.Id : id;
            }
            else if (_players.Count > 2)
            {
                // Never twice the same one, and never the other one's.
                _quarry[dog.Index] = NextPrey(dog.Position, out BossTarget next, but: id, alsoBut: _quarry[1 - dog.Index]) ? next.Id : id;
            }
            else if (_blows == _config.HuntBlows / 2)
            {
                (_quarry[Dawn], _quarry[Dusk]) = (_quarry[Dusk], _quarry[Dawn]);
            }
        }

        /// <summary>It has run past them: it wheels round, stares, and comes once more, with its teeth on the other side.</summary>
        void ComeBack(Hound dog, in BossTarget prey, float stare, float dt)
        {
            Vector2 at = Flat(prey);
            if (dog.Act != HoundAct.Stare)
            {
                dog.Low = true;
                if (dog.Face(at, dt))
                {
                    dog.Do(HoundAct.Stare);
                    Say(HoundEventKind.Growled, dog);
                }

                return;
            }

            dog.Face(at, dt);
            if (dog.Time >= stare)
            {
                _returns[dog.Index] = false;
                _left = !dog.BitesLeft;
                Charge(dog, prey.Id, Ahead(prey, 0.5f), Side(dog, prey));
            }
        }

        /// <summary>It stands before its prey and shows its teeth. Whoever comes too close to it is snapped at.</summary>
        void Lure(Hound dog, in BossTarget prey, float dt)
        {
            Vector2 at = Flat(prey);
            float far = (at - dog.Position).magnitude;
            if (dog.Act == HoundAct.Guard)
            {
                dog.Face(at, dt);
                _near[dog.Index] = far < _config.NipReach ? _near[dog.Index] + dt : 0f;
                if (_near[dog.Index] > LureNips && _nipRest <= 0f && !Other(dog).IsDangerous)
                {
                    _nipRest = NipRest;
                    Snap(dog, prey.Id, 1);
                }
                else if (far > _config.LureFar + 1.8f)
                {
                    dog.Do(HoundAct.Go);
                }

                return;
            }

            if (dog.Act != HoundAct.Go)
            {
                dog.Do(HoundAct.Go);
            }

            // Whoever walks off finds it waiting where they are going.
            Vector2 going = Going(prey.Id);
            bool cuts = going.magnitude > WalksOff;
            Vector2 place = Spot(at, Hound.HeadingOf(cuts ? going : dog.Position - at), _config.LureFar + (cuts ? 1f : 0f));
            if ((place - dog.Position).magnitude >= Near)
            {
                dog.GoTo(cuts ? Round(dog.Position, place, at, 2.6f) : place, cuts ? _config.RunSpeed : Lope, dt);
            }
            else if (dog.Face(at, dt))
            {
                dog.Do(HoundAct.Guard);
                Say(HoundEventKind.Growled, dog);
            }
        }

        /// <summary>Only a memory: it goes round at the edge, out of everybody's way.</summary>
        void Pace(Hound dog, float dt)
        {
            if (dog.Act != HoundAct.Go)
            {
                dog.Do(HoundAct.Go);
            }

            dog.GoTo(_middle + Hound.Way2(Hound.HeadingOf(dog.Position - _middle) + _spin * 25f) * (_radius - 1.8f), Lope, dt);
        }
    }
}
