using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What each of them brings to its own end once it has begun it, whatever the other does.</summary>
    public sealed partial class HoundsBrain
    {
        /// <summary>Its teeth and paws catch from so long before the moment they are drawn at until so long after (s).</summary>
        const float Early = 0.05f, Late = 0.07f;

        /// <summary>In the ring somebody is run into only so often (s).</summary>
        const float BumpRest = 1f;

        /// <summary>How far each act had come at the step before: a dog that waits in its crouch gets no older.</summary>
        readonly float[] _wasAt = new float[2];

        /// <summary>It turns with its prey until so long after it has made ready to grab (s).</summary>
        const float GrabAims = 0.16f;

        readonly HashSet<int>[] _struck = { new HashSet<int>(), new HashSet<int>() };
        readonly Dictionary<int, float> _bumped = new Dictionary<int, float>();
        readonly int[] _preyOf = { -1, -1 };

        /// <summary>Whom the blow it is at is meant for.</summary>
        public int PreyOf(int dog) => _preyOf[dog];
        readonly float[] _leapFar = new float[2];

        // It has gone on once already after a miss: this time that is all. And how often they have charged and sprung.
        readonly bool[] _spent = new bool[2];
        int _charges;
        int _springs;
        float _tugged;
        float _dragged;

        void Hit(Hound dog, int id, HoundBlow blow, Vector2 push)
        {
            if (dog.Solid)
            {
                _hits.Add(new HoundHit(id, dog.Index, blow, push.sqrMagnitude > 1e-6f ? push.normalized : dog.Forward));
            }
        }

        void TickAct(Hound dog, float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            if (dog.IsFree || dog.IsOpen)
            {
                _spent[dog.Index] = false;
            }

            float before = _wasAt[dog.Index];
            _wasAt[dog.Index] = dog.Time;
            before = before <= dog.Time ? before : 0f;
            bool Passed(float at) => before < at && dog.Time >= at;
            switch (dog.Act)
            {
                case HoundAct.LieDown when dog.Time >= Hound.RiseTime:
                    dog.Do(IsWon ? HoundAct.Rest : HoundAct.Lie);
                    break;
                case HoundAct.Rise when dog.Time >= Hound.RiseTime:
                case HoundAct.Wake when dog.Time >= Hound.WakeTime:
                case HoundAct.GetUp when dog.Time >= Hound.GetUpTime:
                case HoundAct.Howl when dog.Time >= Hound.HowlTime:
                case HoundAct.LetGo when dog.Time >= dog.OpenTime:
                    dog.Do(HoundAct.Go);
                    break;
                case HoundAct.Flatten when dog.Time >= Hound.FlattenTime:
                    dog.Do(HoundAct.Flat);
                    break;
                case HoundAct.Flat when dog.Exposed && dog.Time >= dog.OpenTime:
                    dog.Do(HoundAct.GetUp);
                    break;
                case HoundAct.Down:
                    dog.Slide(dt);
                    break;
                case HoundAct.Reel:
                case HoundAct.Skid:
                    dog.Slide(dt);
                    if (dog.Time >= dog.OpenTime)
                    {
                        dog.Do(HoundAct.Go);
                    }

                    break;
                case HoundAct.Charge:
                    Bend(dog, dt);
                    dog.Dash(_config.RunSpeed, dt);
                    Catch(dog, bites: false);
                    if (dog.Left <= _config.RunSpeed * (dog.Vaults ? Hound.VaultOn : Hound.BiteAt))
                    {
                        dog.Do(dog.Vaults ? HoundAct.Vault : HoundAct.Bite);
                        dog.From = dog.Position;
                        dog.To = dog.Over + dog.Way * _config.VaultNear;
                    }

                    break;
                case HoundAct.Bite:
                    TickBite(dog, dt, Passed(Hound.BiteAt));
                    break;
                case HoundAct.Vault:
                    TickVault(dog, Passed(Hound.VaultOff), Passed(Hound.VaultDown));
                    break;
                case HoundAct.Pounce:
                    TickPounce(dog, dt, Passed(Hound.PounceAt));
                    break;
                case HoundAct.Grab:
                    TickGrab(dog, dt);
                    break;
                case HoundAct.Tug:
                    TickTug(dog, dt);
                    break;
                case HoundAct.Snap:
                    TickSnap(dog, dt, Passed(_config.SnapTime * Hound.SnapShare));
                    break;
                case HoundAct.Back:
                    TickBack(dog, dt);
                    break;
                case HoundAct.Worry:
                    TickWorry(dog, dt, Passed(Hound.GrabAt));
                    break;
            }
        }

        /// <summary>After an attack: on its feet if it caught somebody or the next figure follows, open if it missed.</summary>
        void Finish(Hound dog, float open, float speed)
        {
            dog.Speed = speed;
            open *= (Together ? _config.OpenTogether : 1f) * Longer;
            if (dog.Caught || RowGoesOn)
            {
                dog.Do(HoundAct.Go);
                return;
            }

            dog.Way = dog.Forward;
            dog.Do(HoundAct.Skid, open);
            Say(HoundEventKind.Skidded, dog);
        }

        // ---- The bite in passing --------------------------------------------------------------------------------------------

        /// <summary>Off it goes, past a place on one side of it.</summary>
        void Charge(Hound dog, int id, Vector2 mark, bool left)
        {
            _preyOf[dog.Index] = id;
            Vector2 way = mark - dog.Position;
            way = way.sqrMagnitude > 0.01f ? way.normalized : dog.Forward;

            // It keeps to one side, so that whoever it is after is beside it when it snaps.
            var right = new Vector2(way.y, -way.x);
            Vector2 past = mark + (left ? right : -right) * _config.CrossLane;
            dog.Way = (past - dog.Position).normalized;
            dog.Left = (past - dog.Position).magnitude;
            dog.BitesLeft = left;
            dog.Low = false;
            bool runsUp = (mark - dog.Position).magnitude > _config.RunSpeed * _config.JinkAt + 1f;
            dog.Do(HoundAct.Charge);
            dog.Jinks = Hard && runsUp && ++_charges % _config.JinkEvery == 0;
            _struck[dog.Index].Clear();
            Say(HoundEventKind.Started, dog);
        }

        /// <summary>The side somebody is going to is the one it bites to; whoever stands gets it now from here, now from there.</summary>
        bool Side(Hound dog, in BossTarget prey)
        {
            Vector2 way = (Flat(prey) - dog.Position).normalized;
            float aside = Vector2.Dot(Going(prey.Id), new Vector2(way.y, -way.x));
            _left = Mathf.Abs(aside) > 2f ? aside < 0f : !_left;
            return _left;
        }

        /// <summary>It bends after its prey, to where they will be when its teeth close, until it is too near for that.</summary>
        void Bend(Hound dog, float dt)
        {
            bool bites = dog.Act == HoundAct.Bite;
            if (dog.Vaults || !Find(_preyOf[dog.Index], out BossTarget prey))
            {
                return;
            }

            float left = bites ? Hound.BiteAt - dog.Time : (Flat(prey) - dog.Position).magnitude / _config.RunSpeed;
            if (left < _config.SteerLock)
            {
                return;
            }

            Vector2 mark = Ahead(prey, left), way = mark - dog.Position;
            if (way.sqrMagnitude < 0.5f || Vector2.Dot(way, dog.Way) <= 0f)
            {
                return;
            }

            // The wrong side first, if it means to step over at the last moment.
            bool toTheLeft = dog.BitesLeft != (dog.Jinks && left > _config.JinkAt);
            way = way.normalized;
            var right = new Vector2(way.y, -way.x);
            mark += (toTheLeft ? right : -right) * _config.CrossLane;
            way = mark - dog.Position;
            float turn = Mathf.DeltaAngle(Hound.HeadingOf(dog.Way), Hound.HeadingOf(way));
            dog.Way = Hound.Way2(Hound.HeadingOf(dog.Way) + Mathf.Clamp(turn, -_config.Steer * dt, _config.Steer * dt));
            dog.Left = Vector2.Dot(way, dog.Way);
        }

        /// <summary>From close by it comes slowly, so that its teeth are never there before they close (m/s).</summary>
        const float SlowestBite = 1.5f;

        /// <summary>As fast as it takes for its teeth to be beside its prey when they close.</summary>
        float InTime(Hound dog)
        {
            float left = Hound.BiteAt - dog.Time;
            if (left < 0.02f || !Find(_preyOf[dog.Index], out BossTarget prey))
            {
                return _config.RunSpeed;
            }

            float far = Vector2.Dot(Ahead(prey, left) - dog.Position, dog.Way) - 0.3f * _config.Size;
            return Mathf.Clamp(far / left, SlowestBite, _config.BiteSpeed);
        }

        /// <summary>It missed, but whoever it was after is still right before it: it isn't done yet, one time.</summary>
        bool GoesAfter(Hound dog, float least = 0f)
        {
            if (dog.Caught || !dog.Solid || _spent[dog.Index] || Fallen != null || !Find(_preyOf[dog.Index], out BossTarget prey))
            {
                return false;
            }

            Vector2 off = Flat(prey) - dog.Position;
            return off.magnitude < _config.AgainFar && off.magnitude > least && Vector2.Angle(off, dog.Forward) < _config.AgainAngle;
        }

        void TickBite(Hound dog, float dt, bool snaps)
        {
            Bend(dog, dt);
            dog.Dash(InTime(dog), dt);
            if (snaps)
            {
                Say(HoundEventKind.Snapped, dog);
            }

            Catch(dog, bites: dog.Time > Hound.BiteAt - Early && dog.Time < Hound.BiteAt + Late);
            bool over = dog.Time > Hound.BiteAt + Late + 0.05f;

            // Into the air: it skids. It never runs into the wall either.
            if (over && dog.RunsOn)
            {
                _returns[dog.Index] = _chains[dog.Index];
                _chains[dog.Index] = false;
                dog.Do(HoundAct.Go);
            }
            else if (over && (!dog.Caught || RowGoesOn || dog.Time >= Hound.BiteTime || Room(dog.Position + dog.Way * 2f) < 1.4f))
            {
                Finish(dog, _config.SkidOpen, dog.Speed);
            }
        }

        /// <summary>Its teeth to one side while it bites, and its body all the way.</summary>
        void Catch(Hound dog, bool bites)
        {
            if (dog.Speed < 5f && !bites)
            {
                return;
            }

            var right = new Vector2(dog.Way.y, -dog.Way.x);
            foreach (BossTarget player in _players)
            {
                Vector2 off = Flat(player) - dog.Position;
                float along = Vector2.Dot(off, dog.Way), toTheRight = Vector2.Dot(off, right), aside = dog.BitesLeft ? -toTheRight : toTheRight;
                bool almost = dog.Act == HoundAct.Bite && player.Id == _preyOf[dog.Index] && dog.Time <= Hound.BiteAt - Early;
                bool body = !almost && Mathf.Abs(aside) < _config.BodyRadius + 0.3f && along > 0f && along < _config.BodyFront + 0.35f;
                bool teeth = bites && aside > -_config.BiteOther && aside < _config.BiteReach && along > -0.5f && along < 1.3f * _config.Size;
                if (player.Alive && (body || teeth) && player.Position.y < _config.BodyHeight && _struck[dog.Index].Add(player.Id))
                {
                    dog.Caught |= dog.Solid;
                    Hit(dog, player.Id, HoundBlow.Bite, dog.Way + right * (toTheRight >= 0f ? 0.6f : -0.6f));
                }
            }
        }

        // ---- From the back --------------------------------------------------------------------------------------------------

        void TickVault(Hound dog, bool leaps, bool lands)
        {
            dog.Vault();
            if (leaps)
            {
                PushOff(dog);
                Say(HoundEventKind.Leapt, dog);
            }

            if (lands)
            {
                Say(HoundEventKind.Landed, dog);
                foreach (BossTarget player in _players)
                {
                    Vector2 off = Flat(player) - dog.Position;
                    if (player.Alive && off.magnitude < _config.LandRadius && player.Position.y < _config.BodyHeight)
                    {
                        dog.Caught |= dog.Solid;
                        Hit(dog, player.Id, HoundBlow.Landing, off + dog.Forward * 0.5f);
                    }
                }
            }

            if (dog.Time < Hound.VaultTime)
            {
                return;
            }

            if (Hard && Find(TargetId, out BossTarget prey) && (Flat(prey) - dog.Position).magnitude < _config.PounceFar + 2f)
            {
                // Under the leap they got away. Now it snaps at them.
                Snap(dog, prey.Id, 2);
            }
            else
            {
                Finish(dog, _config.LandOpen, 4f);
            }
        }

        // ---- The spring -----------------------------------------------------------------------------------------------------

        void Pounce(Hound dog, int id) => Pounce(dog, id, _config.PounceFar);

        /// <summary>High up, and down with its whole weight, wider than a spring. It can't be parried: there is no glint at its teeth. One gets out of there.</summary>
        void LeapHigh(Hound dog, int id)
        {
            Pounce(dog, id, _config.LeapFar);
            dog.High = true;
        }

        void Pounce(Hound dog, int id, float far)
        {
            _preyOf[dog.Index] = id;
            _leapFar[dog.Index] = far;
            dog.Do(HoundAct.Pounce);
            dog.Low = false;
            dog.From = dog.To = dog.Position;
            _struck[dog.Index].Clear();
            Say(HoundEventKind.Growled, dog);
            dog.Holds = Hard && ++_springs % _config.HoldEvery == 0 ? _config.HoldTime : 0f;
        }

        /// <summary>One that runs this fast is somewhere else by the time the other comes down (m/s).</summary>
        const float PassesBy = 5f;

        /// <summary>Where it comes down this far ahead, or less far, if the other stands there: its paws still reach whoever is at its side.</summary>
        Vector2 ShortOfTheOther(Hound dog, float far)
        {
            float room = 1.5f * _config.Size;
            Hound other = Other(dog);
            while (dog.Solid && other.Solid && !other.IsDown && other.Speed < PassesBy && far > 0.4f && (dog.Position + dog.Forward * far - other.Position).magnitude < room)
            {
                far -= 0.1f;
            }

            return Inside(dog.Position + dog.Forward * far);
        }

        /// <summary>How fast a spring can still be turned aside in the air (m/s).</summary>
        const float SwerveSpeed = 3.5f;

        /// <summary>The other one drags somebody about while this one is in the air: it comes down beside it, not on it.</summary>
        void KeepClearOfTheOther(Hound dog, float dt)
        {
            Hound other = Other(dog);
            Vector2 off = dog.To - other.Position;
            float room = 1.5f * _config.Size;
            if (dog.Solid && other.Solid && !other.IsDown && other.Speed < PassesBy && off.magnitude < room && off.sqrMagnitude > 1e-4f)
            {
                dog.To = Inside(Vector2.MoveTowards(dog.To, other.Position + off.normalized * room, SwerveSpeed * dt));
            }
        }

        void TickPounce(Hound dog, float dt, bool lands)
        {
            if (dog.Time < Hound.PounceUp)
            {
                // It crouches and turns to its prey until it is off the ground.
                dog.From = dog.To = dog.Position;
                if (Find(_preyOf[dog.Index], out BossTarget prey))
                {
                    Vector2 at = Ahead(prey, Hound.PounceAt - dog.Time);
                    dog.Face(at, dt);
                    dog.To = ShortOfTheOther(dog, Mathf.Clamp((at - dog.Position).magnitude - dog.PounceAhead, 0.4f, _leapFar[dog.Index]));
                }
            }
            else if (dog.Time < Hound.PounceAt + dt)
            {
                if (Find(_preyOf[dog.Index], out BossTarget prey))
                {
                    Vector2 paws = dog.Forward * dog.PounceAhead;
                    dog.To = Inside(Vector2.MoveTowards(dog.To, Ahead(prey, Hound.PounceAt - dog.Time) - paws, _config.AirSteer * dt));
                }

                KeepClearOfTheOther(dog, dt);
                dog.Position = Vector2.Lerp(dog.From, dog.To, (dog.Time - Hound.PounceUp) / (Hound.PounceAt - Hound.PounceUp));
            }

            dog.Soar();
            if (lands)
            {
                Say(HoundEventKind.Landed, dog);
            }

            if (dog.Time > Hound.PounceAt - Early * 0.5f && dog.Time < Hound.PounceAt + Late)
            {
                Vector2 paws = dog.Position + dog.Forward * dog.PounceAhead;
                foreach (BossTarget player in _players)
                {
                    Vector2 off = Flat(player) - paws;
                    if (player.Alive && off.magnitude < (dog.High ? _config.LandRadius : _config.PounceRadius) && player.Position.y < _config.BodyHeight && _struck[dog.Index].Add(player.Id))
                    {
                        dog.Caught |= dog.Solid;
                        Hit(dog, player.Id, dog.High ? HoundBlow.Landing : HoundBlow.Pounce, dog.Forward + off * 0.4f);
                    }
                }
            }

            if (!dog.GoesOn && !dog.High && dog.Time >= Hound.PounceAt + Late && !dog.IsOpen && GoesAfter(dog))
            {
                _spent[dog.Index] = dog.GoesOn = true;
            }

            if (dog.GoesOn && dog.Time >= Hound.PounceAt + (Together ? _config.ChainRest : _config.ChainRestAlone))
            {
                // Whoever jumped over it is still in the air.
                bool any = Nearest(dog.Position, out BossTarget near);
                int after = _spent[dog.Index] ? _preyOf[dog.Index] : any ? near.Id : -1;
                _spent[dog.Index] = true;
                Snap(dog, after, 1);
                dog.High = true;
            }
            else if (!dog.GoesOn && dog.Time >= (RowGoesOn ? Hound.PounceAt + Late : dog.Caught ? Hound.PounceTime : Hound.PounceAt + _config.PounceOpen * (Together ? _config.OpenTogether : 1f) * Longer))
            {
                dog.Do(HoundAct.Go);
            }
        }

        // ---- Snap after snap ------------------------------------------------------------------------------------------------

        /// <summary>It steps from this share of the time on until its teeth meet.</summary>
        const float SnapSteps = 0.25f;

        void Snap(Hound dog, int id, int count)
        {
            _preyOf[dog.Index] = id;
            dog.Do(HoundAct.Snap);
            dog.Low = false;
            dog.Snaps = count - 1;
            dog.Holds = _spent[dog.Index] ? 0f : _config.SnapHold;
            _struck[dog.Index].Clear();
            Say(HoundEventKind.Growled, dog);
        }

        void TickSnap(Hound dog, float dt, bool closes)
        {
            float shuts = _config.SnapTime * Hound.SnapShare;
            dog.Speed = 0f;
            bool any = Find(_preyOf[dog.Index], out BossTarget prey);
            Vector2 at = any ? Ahead(prey, shuts - dog.Time) : dog.Position + dog.Forward * _config.SnapReach;
            if (dog.Time < shuts * 0.6f)
            {
                dog.Face(at, dt);
            }

            // After whoever gives way, as far as it can reach with one step.
            float to = Vector2.Dot(at - dog.Position, dog.Forward) - _config.BodyFront - 0.5f;
            if (dog.Time > shuts * SnapSteps && dog.Time < shuts && to > 0f)
            {
                dog.Position += dog.Forward * Mathf.Min(to, _config.SnapStep / (shuts * (1f - SnapSteps)) * dt);
            }

            if (closes)
            {
                Say(HoundEventKind.Snapped, dog);
            }

            if (dog.Time > shuts - Early * 0.5f && dog.Time < shuts + Late)
            {
                foreach (BossTarget player in _players)
                {
                    Vector2 off = Flat(player) - dog.Position;
                    bool before = off.magnitude < _config.SnapReach && Vector2.Angle(off, dog.Forward) < _config.SnapAngle;
                    if (player.Alive && before && player.Position.y < (dog.High ? _config.HighSnap : _config.BodyHeight) && _struck[dog.Index].Add(player.Id))
                    {
                        dog.Caught |= dog.Solid;
                        Hit(dog, player.Id, HoundBlow.Snap, dog.Forward);
                    }
                }
            }

            if (dog.Time < _config.SnapTime)
            {
                return;
            }

            if (dog.Snaps > 0)
            {
                dog.Do(HoundAct.Snap);
                dog.Snaps--;
                _struck[dog.Index].Clear();
            }
            else if (_chains[dog.Index])
            {
                // The rhythm breaks: after the snaps it leaps, and that can't be parried.
                _chains[dog.Index] = false;
                LeapHigh(dog, _preyOf[dog.Index]);
            }
            else if (GoesAfter(dog, _config.SnapReach + 0.3f))
            {
                // They only gave way: it springs after them.
                _spent[dog.Index] = true;
                Pounce(dog, _preyOf[dog.Index], _config.LeapFar);
            }
            else
            {
                Finish(dog, _config.SnapOpen, 1f);
            }
        }

        // ---- It gives way, and charges --------------------------------------------------------------------------------------

        void TickBack(Hound dog, float dt)
        {
            if (!Find(_preyOf[dog.Index], out BossTarget prey))
            {
                dog.Do(HoundAct.Go);
                return;
            }

            dog.Speed = 0f;
            dog.Face(Flat(prey), dt);
            dog.GiveWay(_config.BackSpeed, dt);
            if (dog.Time >= _config.BackTime || Room(dog.Position - dog.Forward) < 1.3f)
            {
                Charge(dog, prey.Id, Ahead(prey, 0.5f), Side(dog, prey));
                dog.RunsOn = _chains[dog.Index];
                dog.Low = true;
            }
        }

        // ---- By the cloak ---------------------------------------------------------------------------------------------------

        void Grab(Hound dog, int id)
        {
            _preyOf[dog.Index] = id;
            dog.Do(HoundAct.Grab);
            dog.Holds = _config.GrabHold;
            dog.Low = false;
            Say(HoundEventKind.Growled, dog);
        }

        void TickGrab(Hound dog, float dt)
        {
            if (dog.Time < GrabAims && Find(_preyOf[dog.Index], out BossTarget prey))
            {
                dog.Face(Ahead(prey, Hound.GrabAt - dog.Time), dt);
            }
            else if (dog.Time < Hound.GrabAt)
            {
                dog.Speed = 0f;
                dog.Position += dog.Forward * (_config.GrabStep / (Hound.GrabAt - GrabAims) * dt);
            }

            if (dog.Solid && !dog.Caught && Held < 0 && dog.Time > Hound.GrabAt - 0.02f && dog.Time < Hound.GrabAt + Late)
            {
                foreach (BossTarget player in _players)
                {
                    Vector2 off = Flat(player) - dog.Position;
                    if (player.Alive && off.magnitude < _config.GrabReach && Vector2.Angle(off, dog.Forward) < _config.GrabAngle && player.Position.y < _config.BodyHeight)
                    {
                        dog.Caught = true;
                        _preyOf[dog.Index] = player.Id;
                        Hit(dog, player.Id, HoundBlow.Grab, dog.Forward);
                        return;
                    }
                }
            }

            if (dog.Caught)
            {
                // A parry would have made it reel by now: it has them.
                bool holds = Find(_preyOf[dog.Index], out _);
                dog.Do(holds ? HoundAct.Tug : HoundAct.Go);
                if (holds)
                {
                    Held = _preyOf[dog.Index];
                    Shakes = 0;
                    _tugged = _dragged = 0f;
                    Say(HoundEventKind.TookHold, dog);
                }
            }
            else if (dog.Time >= Hound.GrabAt + (RowGoesOn ? Late : _config.GrabOpen * Longer))
            {
                dog.Do(HoundAct.Go);
            }
        }

        /// <summary>Backwards with them, away from whoever could help.</summary>
        void TickTug(Hound dog, float dt)
        {
            if (!Find(Held, out BossTarget held))
            {
                Release();
                dog.Do(HoundAct.Go);
                return;
            }

            _tugged += dt;
            _dragged += dt;
            Vector2 back = -dog.Forward;
            Vector2 wanted = Nearest(dog.Position, out BossTarget friend, held.Id) ? dog.Position - Flat(friend) : _middle - dog.Position;
            if (Room(dog.Position + back * 3f) < 1.5f)
            {
                wanted = _middle - dog.Position;
            }

            if (wanted.sqrMagnitude > 0.01f)
            {
                dog.Heading += Mathf.Clamp(Vector2.SignedAngle(wanted, back), -70f * dt, 70f * dt);
            }

            dog.Speed = 0f;
            dog.Position -= dog.Forward * (_config.TugSpeed * dt);
            if (_dragged >= _config.TugEvery)
            {
                _dragged -= _config.TugEvery;
                Hit(dog, held.Id, HoundBlow.Drag, -dog.Forward);
            }

            if (_tugged >= _config.TugTime)
            {
                Release();
                Hit(dog, held.Id, HoundBlow.Fling, dog.Right);
                dog.Do(HoundAct.LetGo, Hound.LetGoTime);
            }
        }

        /// <summary>Whoever is dragged along pressed Attack.</summary>
        public void Shake(int id)
        {
            if (Held != id || ++Shakes < _config.Shakes)
            {
                return;
            }

            Hound dog = Holder;
            Release();
            dog.Do(HoundAct.LetGo, _config.ShakenOpen);
        }

        /// <summary>The one that drags somebody along, or null.</summary>
        public Hound Holder => Held < 0 ? null : _dogs[Dawn].Act == HoundAct.Tug ? _dogs[Dawn] : _dogs[Dusk];

        /// <summary>Where whoever is dragged along belongs: at its teeth.</summary>
        public Vector2 Mouth(Hound dog) => dog.Position + dog.Forward * (dog.GrabAhead + 0.2f);

        void Release()
        {
            if (Held >= 0)
            {
                Say(HoundEventKind.LetGo, Holder);
                Held = -1;
            }
        }

        // ---- Being run into -------------------------------------------------------------------------------------------------

        /// <summary>In the ring: whoever touches it is knocked away.</summary>
        void Bump(Hound dog)
        {
            foreach (BossTarget player in _players)
            {
                Vector2 off = Flat(player) - dog.Position;
                off -= dog.Forward * Mathf.Clamp(Vector2.Dot(off, dog.Forward), -_config.BodyBack, _config.BodyFront);
                bool rested = !_bumped.TryGetValue(player.Id, out float last) || FigureTime < last || FigureTime - last > BumpRest;
                if (player.Alive && dog.Solid && rested && dog.Speed > 5f && off.magnitude < _config.BodyRadius + 0.45f && player.Position.y < _config.BodyHeight)
                {
                    _bumped[player.Id] = FigureTime;
                    Hit(dog, player.Id, HoundBlow.Ring, off.normalized + dog.Forward * 0.6f);
                }
            }
        }

        // ---- When to parry --------------------------------------------------------------------------------------------------

        /// <summary>How long until its teeth or paws catch somebody who stands here (s), or -1: for the glint.</summary>
        public float TimeToBlow(int index, Vector3 player)
        {
            Hound dog = _dogs[index];
            var at = new Vector2(player.x, player.z);
            float shuts = _config.SnapTime * Hound.SnapShare;
            float left = dog.Act switch
            {
                HoundAct.Bite => Hound.BiteAt - Early,

                // The snap that follows a spring.
                HoundAct.Pounce when dog.GoesOn && dog.Time > Hound.PounceAt + Late => Hound.PounceAt + (Together ? _config.ChainRest : _config.ChainRestAlone) + shuts - Early * 0.5f,
                HoundAct.Pounce => Hound.PounceAt - Early * 0.5f,
                HoundAct.Grab => Hound.GrabAt - 0.02f,

                // And the next one of a chain, as soon as this one is over.
                HoundAct.Snap when dog.Snaps > 0 && dog.Time > shuts + Late => _config.SnapTime + shuts - Early * 0.5f,
                HoundAct.Snap => shuts - Early * 0.5f,
                _ => 0f,
            } - dog.Time + Mathf.Max(0f, dog.Holds);
            if (!dog.Solid || left <= 0f || dog.Act == HoundAct.Pounce && dog.High)
            {
                return -1f;
            }

            // For whoever it is after all the way down, wherever they go; for others where they stand or will be by then.
            if (_preyOf[index] >= 0 && Find(_preyOf[index], out BossTarget prey) && (Flat(prey) - at).sqrMagnitude < 0.01f && (at - dog.Position).magnitude < SignFar)
            {
                return left;
            }

            if (dog.Act == HoundAct.Bite && Mathf.Abs(Vector2.Dot(at - dog.Position, new Vector2(dog.Way.y, -dog.Way.x))) < _config.BodyRadius + 0.3f)
            {
                // It is on its way to somebody else, right through this one.
                float runs = (Vector2.Dot(at - dog.Position, dog.Way) - _config.BodyFront - 0.35f) / Mathf.Max(1f, dog.Speed);
                return runs > 0f && runs < left + 0.1f ? runs : -1f;
            }

            return Reaches(dog, at, left) || Reaches(dog, at + GoingFrom(at) * left, left) ? left : -1f;
        }

        /// <summary>Farther off than this a blow no longer means them (m).</summary>
        const float SignFar = 9f;

        /// <summary>How whoever stands here is going.</summary>
        Vector2 GoingFrom(Vector2 at)
        {
            foreach (BossTarget player in _players)
            {
                if ((Flat(player) - at).sqrMagnitude < 0.01f)
                {
                    return Going(player.Id);
                }
            }

            return Vector2.zero;
        }

        bool Reaches(Hound dog, Vector2 at, float left)
        {
            bool near;
            if (dog.Act == HoundAct.Bite)
            {
                Vector2 off = at - (dog.Position + dog.Way * (_config.RunSpeed * left));
                float aside = Vector2.Dot(off, new Vector2(dog.Way.y, -dog.Way.x)) * (dog.BitesLeft ? -1f : 1f);
                near = aside > -_config.BiteOther - 0.3f && aside < _config.BiteReach + 0.3f && Mathf.Abs(Vector2.Dot(off, dog.Way)) < 2f;
            }
            else if (dog.Act == HoundAct.Pounce)
            {
                near = (at - dog.To - dog.Forward * dog.PounceAhead).magnitude < _config.PounceRadius + 0.5f;
            }
            else if (dog.Act == HoundAct.Snap)
            {
                near = (at - dog.Position).magnitude < _config.SnapReach + _config.SnapStep && Vector2.Angle(at - dog.Position, dog.Forward) < _config.SnapAngle + 15f;
            }
            else
            {
                near = (at - dog.Position).magnitude < _config.GrabReach + _config.GrabStep && Vector2.Angle(at - dog.Position, dog.Forward) < _config.GrabAngle + 10f;
            }

            return near;
        }
    }
}
