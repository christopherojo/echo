using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What takes both of them at one player: one drives and the other cuts off, or one only pretends and the other comes. Both begin alike,
    /// with one on each side, so that nobody knows which it is before the first one runs. Each blow wants its own answer.
    /// </summary>
    public sealed partial class HoundsBrain
    {
        /// <summary>The one that only pretends stops this much before the other crouches (s): whoever watches it sees both.</summary>
        const float Pretends = 0.08f;

        /// <summary>How far off the first one's line the second one stands (degrees).</summary>
        const float CutsIn = 35f;

        /// <summary>From where one runs and the other leaps, on both sides of their prey. True once both stare at it.</summary>
        bool TakeSides(Vector2 at, float dt)
        {
            if (_clock <= dt)
            {
                _axis = Axis(at);
                bool dusk = !_dogs[Dawn].Solid || _dogs[Dusk].Solid && _done[(int)Figure] % 2 == 0;
                _first = dusk ? _dogs[Dusk] : _dogs[Dawn];
                _second = Other(_first);
                _axis = _first.Index == Dawn ? _axis : -_axis;
            }

            Vector2 mark = Inside(at, 3f);
            bool there = Take(_first, mark + _axis * Reach(mark, _axis, _config.DriveFrom), at, dt);

            // The other one stands beside the first one's line, on the side it doesn't come along.
            Vector2 cut = Hound.Way2(Hound.HeadingOf(-_axis) + (_left ? CutsIn : -CutsIn));
            there &= Take(_second, mark + cut * Reach(mark, cut, _config.LeapFrom), at, dt);
            if (!there && !(_clock > 1.8f && BothFree))
            {
                return false;
            }

            _first.Do(HoundAct.Stare);
            _second.Do(HoundAct.Stare);
            Say(HoundEventKind.Growled, _first);
            return true;
        }

        /// <summary>Both keep their eyes on their prey. True once the first one has run off.</summary>
        bool SetOff(in BossTarget prey, float dt)
        {
            Vector2 at = Flat(prey) + Going(prey.Id) * 0.1f;
            foreach (Hound dog in _dogs)
            {
                if (dog.Act == HoundAct.Stare)
                {
                    dog.Face(at, dt);
                }
            }

            if (_clock < (Together ? _config.DriveStare : _config.StareTime) || _first.Act != HoundAct.Stare)
            {
                return false;
            }

            _left = !_left;
            Charge(_first, at, _left);
            _first.RunsOn = true;
            return true;
        }

        // ---- One drives, the other cuts off ---------------------------------------------------------------------------------

        void Drive(float dt)
        {
            if (!Find(TargetId, out BossTarget prey))
            {
                Enter(HoundsFigure.After);
                return;
            }

            if ((_step == 2 || _step == 3) && _second.Act == HoundAct.Stare)
            {
                _second.Face(Flat(prey) + Going(prey.Id) * 0.2f, dt);
            }

            switch (_step)
            {
                case 0 when TakeSides(Flat(prey), dt):
                    Step(1);
                    break;
                case 1 when SetOff(prey, dt) || !_first.IsFree:
                    Step(2);
                    break;
                case 2 when _first.Act != HoundAct.Charge:
                    // Its teeth are about to close, or it was turned away: from here on the other one counts.
                    Step(3);
                    break;
                case 3 when _clock >= Hound.BiteAt - Hound.PounceAt + (Together ? _config.DriveGap : _config.DriveGapAlone):
                    if (_second.IsFree && Hard)
                    {
                        LeapHigh(_second, prey.Id);
                    }
                    else if (_second.IsFree)
                    {
                        Pounce(_second, prey.Id, _config.LeapFar);
                    }

                    // With two of them the first one comes back, for whoever thinks it is over.
                    _friend = Nearest(_first.Position, out BossTarget friend, but: TargetId) ? friend.Id : -1;
                    _returns[_first.Index] = _friend >= 0;
                    Step(4);
                    break;
                case 4:
                    bool returns = _returns[_first.Index] && _first.Act != HoundAct.Reel;
                    if (returns && _first.IsFree && Find(_friend, out BossTarget other))
                    {
                        ComeBack(_first, other, _config.ComeBackStare, dt);
                    }

                    if (!returns && !_first.IsDangerous && !_second.IsDangerous || _clock > 3f)
                    {
                        Enter(HoundsFigure.After);
                    }

                    break;
            }
        }

        // ---- One only pretends ----------------------------------------------------------------------------------------------

        void Feint(float dt)
        {
            if (!Find(TargetId, out BossTarget prey))
            {
                Enter(HoundsFigure.After);
                return;
            }

            switch (_step)
            {
                case 0 when TakeSides(Flat(prey), dt):
                    Step(1);
                    break;
                case 1 when SetOff(prey, dt) || !_first.IsFree:
                    Step(2);
                    break;
                case 2 when _first.Act != HoundAct.Charge:
                    Step(3);
                    break;
                case 2 when _clock >= _config.FeintRun:
                    // It stops dead and lifts its head.
                    _first.Do(HoundAct.Guard);
                    Step(3);
                    break;
                case 3:
                    Brake(prey, dt);
                    if (_clock >= Pretends)
                    {
                        if (_second.IsFree)
                        {
                            Pounce(_second, prey.Id, _config.LeapFar);
                        }

                        Step(4);
                    }

                    break;
                case 4:
                    Brake(prey, dt);

                    // Every other time it means it after all.
                    if (Hard && _done[(int)HoundsFigure.Feint] % 2 == 0 && _first.Act == HoundAct.Guard && _clock >= Hound.PounceAt - Hound.BiteAt + (Together ? _config.DriveGap : _config.DriveGapAlone))
                    {
                        Say(HoundEventKind.Growled, _first);
                        Charge(_first, Flat(prey) + Going(prey.Id) * 0.1f, _left);
                        Step(5);
                    }
                    else if (!_second.IsDangerous)
                    {
                        Enter(HoundsFigure.After);
                    }

                    break;
                case 5 when !_first.IsDangerous && !_second.IsDangerous:
                    Enter(HoundsFigure.After);
                    break;
            }
        }

        void Brake(in BossTarget prey, float dt)
        {
            if (_first.Act == HoundAct.Guard)
            {
                _first.Face(Flat(prey), dt);
            }
        }
    }
}
