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

        /// <summary>It turns with its prey until so long after it has made ready to grab (s).</summary>
        const float GrabAims = 0.16f;

        readonly HashSet<int>[] _struck = { new HashSet<int>(), new HashSet<int>() };
        readonly Dictionary<int, float> _bumped = new Dictionary<int, float>();
        readonly int[] _preyOf = { -1, -1 };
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

            float before = dog.Time - dt;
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
                    dog.Dash(dt);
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
            }
        }

        /// <summary>After an attack: on its feet if it caught somebody, open if it missed.</summary>
        void Finish(Hound dog, float open, float speed)
        {
            dog.Speed = speed;
            if (dog.Caught)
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
        void Charge(Hound dog, Vector2 mark, bool left)
        {
            Vector2 way = mark - dog.Position;
            way = way.sqrMagnitude > 0.01f ? way.normalized : dog.Forward;

            // It keeps to one side, so that whoever it is after is beside it when it snaps.
            var right = new Vector2(way.y, -way.x);
            Vector2 past = mark + (left ? right : -right) * _config.CrossLane;
            dog.Way = (past - dog.Position).normalized;
            dog.Left = (past - dog.Position).magnitude;
            dog.BitesLeft = left;
            dog.Low = false;
            dog.Do(HoundAct.Charge);
            _struck[dog.Index].Clear();
            Say(HoundEventKind.Started, dog);
        }

        void TickBite(Hound dog, float dt, bool snaps)
        {
            dog.Dash(dt);
            if (snaps)
            {
                Say(HoundEventKind.Snapped, dog);
            }

            Catch(dog, bites: dog.Time > Hound.BiteAt - Early && dog.Time < Hound.BiteAt + Late);
            bool over = dog.Time > Hound.BiteAt + Late + 0.05f;

            // Into the air: it skids. It never runs into the wall either.
            if (over && dog.RunsOn)
            {
                dog.Do(HoundAct.Go);
            }
            else if (over && (!dog.Caught || dog.Time >= Hound.BiteTime || Room(dog.Position + dog.Way * 2f) < 1.4f))
            {
                Finish(dog, _config.SkidOpen, dog.Speed);
            }
        }

        /// <summary>Its teeth to one side while it bites, and its body all the way.</summary>
        void Catch(Hound dog, bool bites)
        {
            if (dog.Speed < 5f)
            {
                return;
            }

            var right = new Vector2(dog.Way.y, -dog.Way.x);
            foreach (BossTarget player in _players)
            {
                Vector2 off = Flat(player) - dog.Position;
                float along = Vector2.Dot(off, dog.Way), toTheRight = Vector2.Dot(off, right), aside = dog.BitesLeft ? -toTheRight : toTheRight;
                bool body = Mathf.Abs(aside) < _config.BodyRadius + 0.3f && along > 0f && along < _config.BodyFront + 0.35f;
                bool teeth = bites && aside > -_config.BiteOther && aside < _config.BiteReach && along > -0.45f && along < 1.4f;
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

            if (dog.Time >= Hound.VaultTime)
            {
                Finish(dog, _config.LandOpen, 4f);
            }
        }

        // ---- The spring -----------------------------------------------------------------------------------------------------

        void Pounce(Hound dog, int id)
        {
            _preyOf[dog.Index] = id;
            dog.Do(HoundAct.Pounce);
            dog.Low = false;
            dog.From = dog.To = dog.Position;
            _struck[dog.Index].Clear();
            Say(HoundEventKind.Growled, dog);
        }

        /// <summary>Where it comes down this far ahead, or less far, if the other stands there: its paws still reach whoever is at its side.</summary>
        Vector2 ShortOfTheOther(Hound dog, float far)
        {
            const float room = 1.8f;
            Hound other = Other(dog);
            while (dog.Solid && other.Solid && !other.IsDown && far > 0.4f && (dog.Position + dog.Forward * far - other.Position).magnitude < room)
            {
                far -= 0.1f;
            }

            return Inside(dog.Position + dog.Forward * far);
        }

        void TickPounce(Hound dog, float dt, bool lands)
        {
            if (dog.Time < Hound.PounceUp)
            {
                // It crouches and turns to its prey until it is off the ground.
                dog.From = dog.To = dog.Position;
                if (Find(_preyOf[dog.Index], out BossTarget prey))
                {
                    Vector2 at = Flat(prey) + Going(prey.Id) * 0.1f;
                    dog.Face(at, dt);
                    dog.To = ShortOfTheOther(dog, Mathf.Clamp((at - dog.Position).magnitude - Hound.PounceAhead, 0.4f, _config.PounceFar));
                }
            }
            else if (dog.Time < Hound.PounceAt + dt)
            {
                dog.Position = Vector2.Lerp(dog.From, dog.To, (dog.Time - Hound.PounceUp) / (Hound.PounceAt - Hound.PounceUp));
            }

            if (lands)
            {
                Say(HoundEventKind.Landed, dog);
            }

            if (dog.Time > Hound.PounceAt - Early * 0.5f && dog.Time < Hound.PounceAt + Late)
            {
                Vector2 paws = dog.Position + dog.Forward * Hound.PounceAhead;
                foreach (BossTarget player in _players)
                {
                    Vector2 off = Flat(player) - paws;
                    if (player.Alive && off.magnitude < _config.PounceRadius && player.Position.y < _config.BodyHeight && _struck[dog.Index].Add(player.Id))
                    {
                        dog.Caught |= dog.Solid;
                        Hit(dog, player.Id, HoundBlow.Pounce, dog.Forward + off * 0.4f);
                    }
                }
            }

            if (dog.Time >= (dog.Caught ? Hound.PounceTime : Hound.PounceAt + _config.PounceOpen))
            {
                dog.Do(HoundAct.Go);
            }
        }

        // ---- By the cloak ---------------------------------------------------------------------------------------------------

        void Grab(Hound dog, int id)
        {
            _preyOf[dog.Index] = id;
            dog.Do(HoundAct.Grab);
            dog.Low = false;
            Say(HoundEventKind.Growled, dog);
        }

        void TickGrab(Hound dog, float dt)
        {
            if (dog.Time < GrabAims && Find(_preyOf[dog.Index], out BossTarget prey))
            {
                dog.Face(Flat(prey), dt);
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
            else if (dog.Time >= Hound.GrabAt + _config.GrabOpen)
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
        public Vector2 Mouth(Hound dog) => dog.Position + dog.Forward * (Hound.GrabAhead + 0.28f);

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
            float left = (dog.Act == HoundAct.Bite ? Hound.BiteAt : dog.Act == HoundAct.Pounce ? Hound.PounceAt : dog.Act == HoundAct.Grab ? Hound.GrabAt : 0f) - dog.Time;
            if (!dog.Solid || left <= 0f)
            {
                return -1f;
            }

            bool near;
            if (dog.Act == HoundAct.Bite)
            {
                Vector2 off = at - (dog.Position + dog.Way * (_config.RunSpeed * left));
                float aside = Vector2.Dot(off, new Vector2(dog.Way.y, -dog.Way.x)) * (dog.BitesLeft ? -1f : 1f);
                near = aside > -_config.BiteOther - 0.3f && aside < _config.BiteReach + 0.3f && Mathf.Abs(Vector2.Dot(off, dog.Way)) < 2f;
            }
            else if (dog.Act == HoundAct.Pounce)
            {
                near = (at - dog.To - dog.Forward * Hound.PounceAhead).magnitude < _config.PounceRadius + 0.5f;
            }
            else
            {
                near = (at - dog.Position).magnitude < _config.GrabReach + _config.GrabStep && Vector2.Angle(at - dog.Position, dog.Forward) < _config.GrabAngle + 10f;
            }

            return near ? left : -1f;
        }
    }
}
