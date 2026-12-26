using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// A player's planted echo before a dog: it is something that runs, so it goes for it, and its teeth close on a memory that doesn't let
    /// go. For a moment it is held and open, and the other one stands there without it, before it comes for whoever strikes the held one. A
    /// dog that is about to get the fallen one up can be led away like this, but not one that is already at it.
    /// </summary>
    public sealed partial class HoundsBrain
    {
        /// <summary>It lunges from this near (m), and runs after an echo for no longer than this (s).</summary>
        const float BaitFrom = 3.4f, BaitMost = 2.2f;

        readonly EchoBait _bait = new EchoBait();
        Vector2 _baitAt;

        /// <summary>Where a planted echo of the players acts now, set by the owner before each step; null: nowhere.</summary>
        public Vector2? Planted { get; set; }

        /// <summary>How often one of them has gone for one, and the dog that is at it now, or null.</summary>
        public int Lures => _bait.Taken;
        public Hound Fooled => Figure == HoundsFigure.Bait ? _first : null;

        /// <summary>Nothing under way needs both of them.</summary>
        bool CanBeLured => Held < 0 && Figure switch
        {
            HoundsFigure.Prowl => true,
            HoundsFigure.Hunt => true,
            HoundsFigure.After => true,
            HoundsFigure.Watch => true,
            HoundsFigure.Cross => _step == 0,
            HoundsFigure.Herd => _step == 0,
            HoundsFigure.Vault => _step == 0,
            HoundsFigure.Tug => _step == 0,
            HoundsFigure.Drive => _step == 0,
            HoundsFigure.Feint => _step == 0,
            _ => false,
        };

        void MindTheEcho(float dt)
        {
            _bait.Tick(dt);
            if (!_bait.Tempts || !Planted.HasValue || !CanBeLured)
            {
                return;
            }

            Hound nearest = null;
            float least = _config.BaitReach;
            foreach (Hound dog in _dogs)
            {
                float far = (Planted.Value - dog.Position).magnitude;
                if (dog.IsFree && dog.Solid && Hunts(dog) && dog.Act != HoundAct.Nudge && far < least)
                {
                    least = far;
                    nearest = dog;
                }
            }

            if (nearest == null)
            {
                return;
            }

            _bait.Take(_config.BaitRest, _config.BaitRestMore);
            _first = nearest;
            _second = Other(nearest);
            _baitAt = Planted.Value;
            Enter(HoundsFigure.Bait);
            Say(HoundEventKind.Lured, _first.Index, _baitAt);
        }

        void Bait(float dt)
        {
            if (_step == 0)
            {
                _baitAt = Inside(Planted ?? _baitAt, 1f);
                if (!_first.IsFree || _clock > BaitMost)
                {
                    Leave();
                    return;
                }

                if (_first.Act != HoundAct.Go)
                {
                    _first.Do(HoundAct.Go);
                }

                if ((_baitAt - _first.Position).magnitude > BaitFrom)
                {
                    _first.Low = true;
                    _first.GoTo(_baitAt, _config.RunSpeed, dt);
                }
                else if (_first.Face(_baitAt, dt))
                {
                    _first.Low = false;
                    _first.Do(HoundAct.Worry, Hound.GrabAt + _config.BaitHold);
                    Say(HoundEventKind.Growled, _first);
                    Step(1);
                }
            }
            else if (_first.Act != HoundAct.Worry)
            {
                Leave();
                return;
            }

            if (!_second.IsFree)
            {
                return;
            }

            float held = _step == 0 ? 0f : _first.Time - Hound.GrabAt;
            if (!Hunts(_second))
            {
                Pace(_second, dt);
            }
            else if (held <= 0f)
            {
                Circle(_second, dt);
            }
            else if (held < _config.BaitAlarm)
            {
                // Its partner doesn't come: it stands there and doesn't know why.
                if (_second.Act != HoundAct.Guard)
                {
                    _second.Do(HoundAct.Guard);
                }

                _second.Face(_first.Position, dt);
            }
            else if (!_relieved && Nearest(_first.Position, out BossTarget striker))
            {
                _open += dt;
                Relieve(_second, _first, striker, dt);
            }
            else
            {
                Circle(_second, dt);
            }
        }

        void Leave() => Enter(Fallen != null ? HoundsFigure.Watch : HoundsFigure.After);

        /// <summary>It lunges, so that its teeth meet where the echo is; and then it pulls, and nothing gives.</summary>
        void TickWorry(Hound dog, float dt, bool bites)
        {
            dog.Speed = 0f;
            if (dog.Time < Hound.GrabAt)
            {
                Vector2 off = _baitAt - dog.Position;
                Vector2 way = off.sqrMagnitude > 0.04f ? off.normalized : dog.Forward;
                dog.Position = Vector2.MoveTowards(dog.Position, _baitAt - way * dog.GrabAhead, _config.RunSpeed * 0.6f * dt);
            }

            if (bites)
            {
                Say(HoundEventKind.Fooled, dog);
            }

            if (dog.Time >= dog.OpenTime)
            {
                dog.Do(HoundAct.Go);
            }
        }
    }
}
