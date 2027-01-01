using System;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// From his second part on: he is a memory himself, and so is what he has done. An echo of him steps out and does one of his earlier blows once
    /// more, from where he struck it: the swing or the blow from above with the pole he no longer has, or the last cut with the hooks. It never
    /// comes alone and never at the same moment as he does: against two it goes for the other one, between two of his blows; alone they get a
    /// moment between the two.
    /// </summary>
    public sealed partial class KeeperBrain
    {
        /// <summary>What he did, where, and which way he looked.</summary>
        struct Deed
        {
            public bool IsDone;
            public Vector2 At;
            public float Heading;
        }

        /// <summary>It stands so near to them when it strikes: the lantern on its chain needs room (m).</summary>
        static readonly float[] SelfStands = { 2.7f, 2.4f, 1.3f };

        /// <summary>It is there for so long before it moves; it stops so long before it strikes, and turns no more for so long (s).</summary>
        const float SelfWakes = 0.35f, SelfPlants = 0.3f, SelfSets = 0.14f;

        /// <summary>So far from him his cuts and strokes don't get, wherever he steps with them (m, times his size).</summary>
        const float SelfAside = 3f;

        /// <summary>It is seen for so long after its blow (s).</summary>
        const float SelfStays = 0.55f;

        readonly Deed[] _deeds = new Deed[Enum.GetValues(typeof(KeeperSelfKind)).Length];
        KeeperSelf _self;
        float _selfRest;
        int _selfNumber;
        int _lastSelf = -1;
        int _alongside;
        bool _cameInThisPart;

        /// <summary>Somebody sees to it that it can be seen: only then he sends any.</summary>
        public bool HasEchoes { get; set; }

        /// <summary>Foes that fight for him now: with two of them there is no room for an echo.</summary>
        public int Guests { get; set; }

        /// <summary>The echo of himself that is there now, or null.</summary>
        public KeeperSelf Self => _self;

        /// <summary>So many have come, for tests.</summary>
        public int SelvesCame => _selfNumber;

        /// <summary>So large it is: as he was when he did that.</summary>
        public float SelfSize => _self != null && _self.HasHooks ? _config.SizeOf(KeeperPart.Hooks) : 1f;

        void ClearSelf()
        {
            Array.Clear(_deeds, 0, _deeds.Length);
            _self = null;
            _selfRest = 0f;
            _selfNumber = _alongside = 0;
            _lastSelf = -1;
            _cameInThisPart = false;
        }

        /// <summary>In the third part they see one before the first lamp burns and before he opens his hands: with those there is no room for it.</summary>
        bool OwesOne => HasEchoes && HasWiles && !_cameInThisPart && Guests <= 1;

        /// <summary>He has just struck like that: that is what it will repeat.</summary>
        void Remembers(KeeperSelfKind kind) => _deeds[(int)kind] = new Deed { IsDone = true, At = Position, Heading = Heading };

        /// <summary>When his own blows fall in an act, from its beginning (s of its own time): the echo's comes between them, or after the last.</summary>
        static (float Between, float Last) Beats(KeeperAct act) => act switch
        {
            KeeperAct.Dance => (0.5f * (KeeperMoves.Dance[1].x + KeeperMoves.Dance[2].x), KeeperMoves.Dance[2].x),
            KeeperAct.Both => (KeeperMoves.BothLands + 0.6f, KeeperMoves.BothLands),
            KeeperAct.Snatch => (KeeperMoves.SnatchTo + 0.55f, KeeperMoves.SnatchTo),
            KeeperAct.Flail => (0.5f * (KeeperMoves.Flail[1] + KeeperMoves.Flail[2]), KeeperMoves.Flail[3]),
            // The ring has to have run out first.
            KeeperAct.Stomp => (KeeperMoves.StompAt + 1.5f, KeeperMoves.StompAt + 0.95f),
            KeeperAct.Pounce => (KeeperMoves.PounceAt - 0.42f, KeeperMoves.PounceAt),
            _ => (0f, 0f),
        };

        /// <summary>He begins an attack: perhaps one of them comes along with it. The first one of a part always, as early as there is one.</summary>
        void ComesAlong(KeeperAct act)
        {
            (float between, float last) = Beats(act);
            if (!HasEchoes || !HasWiles || last <= 0f || _breaksAfter >= 0 || _self != null || _selfRest > 0f || Part != KeeperPart.Hooks && Part != KeeperPart.Crown || Guests > 1 || IsTied || _lamps.Count > 0 || OneIsDown)
            {
                return;
            }

            // Never more than a few in a row without one.
            if (_cameInThisPart && ++_alongside < 3 && Luck() >= _config.SelfOften)
            {
                return;
            }

            // Its own time doesn't run faster with his attack. What he holds back moves only what comes after this.
            // Who stands so near him that his own blows reach them as well gets it after the last of those, like somebody alone.
            BossTarget to = Pair ? OtherThan(TargetId) : _standing[0];
            bool aside = Pair && (act == KeeperAct.Both || act == KeeperAct.Stomp || (Flat(to) - Position).magnitude > SelfAside * Size);
            float strikes = aside ? Takes(act, between) : 0f;
            if (strikes < _config.SelfForms)
            {
                strikes = Takes(act, last + _hold + (act == KeeperAct.Both && !Pair ? _config.BothApart : 0f)) + _config.SelfAlone;
            }

            SendSelf(to, strikes);
        }

        /// <summary>How long it is until that moment of the attack that begins now (s): the first cut of the dance keeps its time.</summary>
        float Takes(KeeperAct act, float time)
        {
            float slow = act == KeeperAct.Dance ? KeeperMoves.Dance[0].x : 0f;
            return slow + (time - slow) / _pace;
        }

        void SendSelf(in BossTarget target, float strikes)
        {
            // What he can't do any more, never the same one twice running if there is another.
            int kinds = Part == KeeperPart.Hooks ? 2 : 3, kind = _rowDice.Next(kinds);
            kind = kind == _lastSelf ? (kind + 1) % kinds : kind;
            for (int i = 0; i < kinds && !_deeds[kind].IsDone; i++)
            {
                kind = (kind + 1) % kinds;
            }

            // The first one steps out of him, before all eyes; and so does one of something he did too far from here.
            Deed deed = _deeds[kind];
            bool outOfHim = _selfNumber == 0 || !deed.IsDone || (deed.At - Flat(target)).magnitude > SelfGets(kind, strikes);
            _lastSelf = kind;
            _alongside = 0;
            _cameInThisPart = true;
            _self = new KeeperSelf(_selfNumber++, (KeeperSelfKind)kind, target.Id, outOfHim ? Position : deed.At, outOfHim ? Heading : deed.Heading, strikes);
            Say(KeeperEventKind.SelfCame, _self.At, _self.Number);
        }

        /// <summary>From so far off it can still be there in time (m).</summary>
        float SelfGets(int kind, float left) => SelfStands[kind] + _config.SelfSpeed * Mathf.Max(0f, left - SelfPlants - SelfWakes);

        void TickSelf(float dt)
        {
            _selfRest -= dt;
            if (_self == null)
            {
                return;
            }

            _self.Time += dt;
            float left = _self.StrikesAt - _self.Time;
            if (!_self.Struck && TryFind(_self.TargetId, out BossTarget target) && target.Alive)
            {
                Vector2 way = Flat(target) - _self.At;
                if (_self.Time > SelfWakes && left > SelfPlants)
                {
                    // It glides over the floor to where it can reach them.
                    float goes = way.magnitude - SelfStands[(int)_self.Kind];
                    _self.At = Vector2.ClampMagnitude(_self.At + way.normalized * Mathf.Clamp(goes, -2f * dt, _config.SelfSpeed * dt), _radius - 0.5f);
                }

                if (left > SelfSets && way.sqrMagnitude > 0.01f)
                {
                    _self.Heading = Mathf.Repeat(Mathf.MoveTowardsAngle(_self.Heading, HeadingOf(way), 420f * dt), 360f);
                }
            }

            if (!_self.Struck && left <= 0f)
            {
                _self.Struck = true;
                Say(KeeperEventKind.SelfStrikes, _self.At, _self.Number);
                foreach (BossTarget player in _players)
                {
                    if (player.Alive && SelfReaches(Flat(player)))
                    {
                        _alone[player.Id] = 0f;
                        Vector2 push = Flat(player) - _self.At;
                        _hits.Add(new KeeperHit(player.Id, _self.CanBeParried ? KeeperBlow.Self : KeeperBlow.SelfDrop, push.sqrMagnitude > 0.0001f ? push.normalized : Way(_self.Heading)));
                    }
                }
            }

            if (_self.Time >= _self.StrikesAt + SelfStays)
            {
                Say(KeeperEventKind.SelfGone, _self.At, _self.Number);
                EndSelf();
            }
        }

        void EndSelf()
        {
            _self = null;
            _selfRest = _config.SelfRest;
        }

        /// <summary>A parry, an echo of theirs, or his own fall: it flies to pieces and strikes nobody any more.</summary>
        public void BreakSelf()
        {
            if (_self == null)
            {
                return;
            }

            _self.Broken = true;
            Say(KeeperEventKind.SelfBreaks, _self.At, _self.Number);
            EndSelf();
        }

        /// <summary>The same places as when he did it: before it, where the lantern passes or comes down, or where the hooks cut.</summary>
        bool SelfReaches(Vector2 place)
        {
            Vector2 way = Way(_self.Heading), off = place - _self.At;
            float far = off.magnitude;
            switch (_self.Kind)
            {
                case KeeperSelfKind.Swing:
                    return far >= _config.Inside && far <= _config.Lantern.Reach + BodyReach && Vector2.Angle(way, off) <= 70f;
                case KeeperSelfKind.Drop:
                    float ahead = Vector2.Dot(off, way);
                    return ahead > 0.6f && ahead <= _config.Drop.Reach + BodyReach && Mathf.Abs(Cross(way, off)) <= _config.DropHalf + BodyReach;
                default:
                    return far <= _config.DanceLast.Reach * SelfSize + BodyReach && Vector2.Angle(way, off) <= 80f;
            }
        }

        /// <summary>Seconds until its blow reaches somebody there, or -1.</summary>
        /// <param name="heavy">The one from above, that no blade holds; else those that one does.</param>
        public float TimeToSelf(int id, Vector2 place, bool heavy)
        {
            if (_self == null || _self.Struck || _self.CanBeParried == heavy)
            {
                return -1f;
            }

            // Until it stands still it comes after whom it is for.
            float left = _self.StrikesAt - _self.Time, wakes = Mathf.Max(0f, SelfWakes - _self.Time);
            bool comes = left > SelfPlants && id == _self.TargetId && (place - _self.At).magnitude <= SelfGets((int)_self.Kind, left + SelfWakes - wakes) + 0.3f;
            return comes || SelfReaches(place) ? Mathf.Max(0.001f, left) : -1f;
        }

        /// <summary>
        /// Nobody ever has to do with both at once: alone, or when the one his echo is after stands beside him as well, his next attack waits
        /// until the echo's blow has fallen.
        /// </summary>
        void WaitsForHisEcho()
        {
            if (_self != null && !_self.Struck && (!Pair || TryFind(_self.TargetId, out BossTarget its) && (Flat(its) - Position).magnitude <= SelfAside * Size))
            {
                _pause = Mathf.Max(_pause, _self.StrikesAt - _self.Time);
            }
        }
    }
}
