using System.Collections.Generic;
using Echo.Echoes;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// The lessons that stand in the way before and after Duel Street's three courts: thorns for the first light blow, a
    /// barricade for the heavy, a walled-up gateway for the charged heavy, and the gate of the echo. Whoever comes near sees the
    /// remembered guard do it and the button at the place. From the barricade on, every player has to do it. Also shows where life and echoes come back, when somebody needs them.
    /// </summary>
    public sealed class ExpandedMechanicsTrials : MonoBehaviour, IStageWork
    {
        public const string RootObjectName = "Expanded Mechanics Trials";
        const float SignHeight = 1.7f;

        [SerializeField] TutorialConfig _config;

        [Tooltip("In the order of the way.")]
        [SerializeField] WayBarrier[] _barriers = new WayBarrier[0];
        [SerializeField] EchoGate _gate;
        [SerializeField] RememberedGuard _guard;
        [SerializeField] LifeBasin _basin;
        [SerializeField] EchoSpring[] _springs = new EchoSpring[0];

        PlayerJoinManager _joinManager;
        TutorialDirector _director;
        TeachingLoop[] _loops;
        (TeachingLoop Guard, TeachingLoop Echo) _echoLoops;
        WayBarrier _taught;
        bool _gateTaught;
        PlaceSign _sign;
        PlaceSign _lifeSign;
        PlaceSign _echoSign;
        PlaceSign[] _drinkSigns;
        readonly bool[] _drank = new bool[PlayerDeviceRoster.MaxPlayers];
        readonly List<Vector3> _thirsty = new List<Vector3>(PlayerDeviceRoster.MaxPlayers);

        public WayBarrier[] Barriers => _barriers;
        public EchoGate Gate => _gate;
        public RememberedGuard Guard => _guard;
        public LifeBasin Basin => _basin;

        /// <summary>The sign at the thing in the way.</summary>
        public PlaceSign Sign => _sign;
        public PlaceSign LifeSign => _lifeSign;
        public PlaceSign EchoSign => _echoSign;
        public PlaceSign DrinkSign(int player) => _drinkSigns[player];

        public void Initialize(PlayerJoinManager joinManager, TutorialDirector director = null)
        {
            _joinManager = joinManager;
            _director = director;
            if (_joinManager == null || _config == null || _sign != null)
            {
                return;
            }

            _sign = PlaceSign.Create(transform, "Lesson Sign");
            _lifeSign = PlaceSign.Create(transform, "Life Sign");
            _echoSign = PlaceSign.Create(transform, "Echo Sign");
            _drinkSigns = new PlaceSign[PlayerDeviceRoster.MaxPlayers];
            for (int i = 0; i < _drinkSigns.Length; i++)
            {
                _drinkSigns[i] = PlaceSign.Create(transform, $"Flask Sign {i + 1}");
                _drinkSigns[i].PadOf = i;
            }

            _loops = new TeachingLoop[_barriers.Length];
            for (int i = 0; i < _loops.Length; i++)
            {
                _loops[i] = TeachingLoop.For(_barriers[i].Needs);
            }

            foreach (EchoSpring spring in _springs)
            {
                spring.Needed = player => !_gate.IsOpen && !_gate.State.HasDone(player.PlayerIndex);
            }

            _echoLoops = TeachingLoop.ForEcho(Vector3.Distance(_gate.DiscAt(EchoGateState.Echoed), _gate.DiscAt(EchoGateState.Living)));
        }

        /// <summary>One bit for each player who has drunk from a flask: they aren't told again.</summary>
        public int Done
        {
            get
            {
                int drank = 0;
                for (int i = 0; i < _drank.Length; i++)
                {
                    drank |= _drank[i] ? 1 << i : 0;
                }

                return drank;
            }
        }

        public void SetDone(int done)
        {
            for (int i = 0; i < _drank.Length; i++)
            {
                _drank[i] = (done & 1 << i) != 0;
            }
        }

        void Update()
        {
            if (_sign == null || Time.deltaTime <= 0f)
            {
                return;
            }

            bool empty = ShowEchoBack();
            Teach(empty);
            ShowLife();
            ShowDrink();
        }

        // ---- What stands in the way ----------------------------------------------------------------------------------

        /// <param name="empty">Somebody near a spring has no echo left; its own sign speaks then.</param>
        void Teach(bool empty)
        {
            WayBarrier barrier = null;
            TeachingLoop loop = null;
            for (int i = 0; i < _barriers.Length && barrier == null; i++)
            {
                if (!_barriers[i].IsBroken && AnyoneBefore(_barriers[i].transform, out _, out _))
                {
                    barrier = _barriers[i];
                    loop = _loops[i];
                }
            }

            bool gate = barrier == null && !_gate.IsOpen && AnyoneBefore(_gate.transform, out _, out _);
            if ((_taught != null && _taught.IsBroken) || (_gateTaught && _gate.IsOpen))
            {
                _sign.Done();
            }

            _taught = barrier;
            _gateTaught = gate;
            if (barrier != null)
            {
                AnyoneBefore(barrier.transform, out bool keyboard, out PadInHand pad);
                BarrierState state = barrier.State;
                _sign.Show(ActFor(barrier.Needs), barrier.transform.position + Vector3.up * SignHeight, keyboard, pad, state.Taken, state.Blows > 1 ? state.Blows : 0);
                Remember(barrier.Lesson, barrier.LastStruck, loop, null);
                if (barrier.IsForEach)
                {
                    foreach (PlayerController player in _joinManager.Players)
                    {
                        AskFor(player, barrier.transform, ActFor(barrier.Needs), state.HasDone, state.Taken > 0);
                    }
                }
            }
            else if (gate)
            {
                ShowGateSign(empty);
                Remember(_gate.Lesson, _gate.LastStruck, _echoLoops.Guard, _echoLoops.Echo);
                foreach (PlayerController player in _joinManager.Players)
                {
                    AskFor(player, _gate.transform, SignAct.EchoThenLight, _gate.State.HasDone, _gate.State.Done > 0);
                }
            }
            else
            {
                _sign.Hide();
                _guard.Leave();
            }

            _guard.Tick(Time.deltaTime);
            if (barrier != null && _guard.Place == barrier.Lesson && _guard.GuardBlow >= 0)
            {
                barrier.Remember();
            }
            else if (gate && _guard.Place == _gate.Lesson)
            {
                if (_guard.GuardBlow >= 0)
                {
                    // First he strikes the violet disc himself, and nothing comes of it; then the golden one.
                    _gate.Remember(_guard.GuardBlow == 0 ? EchoGateState.Echoed : EchoGateState.Living, byEcho: false);
                }

                if (_guard.EchoBlow)
                {
                    _gate.Remember(EchoGateState.Echoed, byEcho: true);
                }
            }
        }

        /// <summary>
        /// The director lights up whoever a lesson has been waiting for: somebody before it who hasn't done their part, or anybody
        /// who hasn't, wherever they are, once their partner has.
        /// </summary>
        void AskFor(PlayerController player, Transform thing, SignAct act, System.Predicate<int> hasDone, bool partnerThrough)
        {
            if (_director != null && player != null && !player.IsDead && !hasDone(player.PlayerIndex) && (partnerThrough || IsBefore(thing, player)))
            {
                _director.Ask(player, act, 0, partnerThrough);
            }
        }

        /// <summary>He makes way for whoever tries it, and comes back when they stop.</summary>
        void Remember(Transform place, float lastStruck, TeachingLoop guard, TeachingLoop echo)
        {
            if (Time.time - lastStruck < _config.LessonPause || (_guard.Place != null && _guard.Place != place))
            {
                _guard.Leave();
            }
            else
            {
                _guard.Teach(place, guard, echo);
            }
        }

        public static SignAct ActFor(BlowNeeded needs)
        {
            return needs == BlowNeeded.Heavy ? SignAct.Heavy : needs == BlowNeeded.ChargedHeavy ? SignAct.ChargedHeavy : SignAct.Light;
        }

        /// <summary>The next thing to do for the gate: plant and strike at the violet disc; then strike the golden one.</summary>
        void ShowGateSign(bool empty)
        {
            AnyoneBefore(_gate.transform, out bool keyboard, out PadInHand pad);
            bool planted = false;
            bool charged = false;
            bool rings = false;
            int done = _gate.State.Done;
            int of = _gate.State.Pupils > 1 ? _gate.State.Pupils : 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !_gate.State.HasDone(player.PlayerIndex) && player.TryGetComponent(out EchoCaster caster))
                {
                    rings |= _gate.State.Ringing(EchoGateState.Echoed, player.PlayerIndex) > 0f;
                    // Until a blow is in the recording, the first one is still to come, and it belongs to the violet disc.
                    bool struck = caster.Recording.HitCount > 0;
                    planted |= caster.Phase == EchoPhase.Recording ? struck : IsOut(caster);
                    charged |= caster.Phase == EchoPhase.Recording && !struck || caster.Charges.Ready > 0;
                }
            }

            if (planted || rings)
            {
                _sign.Show(SignAct.Light, _gate.DiscAt(EchoGateState.Living) + Vector3.up, keyboard, pad, done, of);
            }
            else if (charged || !empty)
            {
                _sign.Show(SignAct.EchoThenLight, _gate.DiscAt(EchoGateState.Echoed) + Vector3.up, keyboard, pad, done, of);
            }
            else
            {
                _sign.Hide();
            }
        }

        /// <summary>Somebody living is near and hasn't passed it yet; and what they play with.</summary>
        bool AnyoneBefore(Transform thing, out bool keyboard, out PadInHand pad)
        {
            keyboard = false;
            pad = default;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead && IsBefore(thing, player))
                {
                    PadInHand plays = HudCorner.InHand(player.InputSource);
                    if (plays && !pad)
                    {
                        pad = plays;
                        _sign.PadOf = player.PlayerIndex;
                    }

                    keyboard |= !plays;
                }
            }

            return keyboard || pad;
        }

        bool IsBefore(Transform thing, PlayerController player)
        {
            Vector3 offset = thing.position - player.transform.position;
            offset.y = 0f;
            return offset.magnitude <= _config.LessonRange && Vector3.Dot(offset, thing.forward) > -0.3f;
        }

        // ---- What gives something back -------------------------------------------------------------------------------

        /// <summary>Over a spring while somebody near it has no echo left. True when there is such a one.</summary>
        bool ShowEchoBack()
        {
            foreach (EchoSpring spring in _springs)
            {
                foreach (PlayerController player in _joinManager.Players)
                {
                    if (player == null || player.IsDead || !player.TryGetComponent(out EchoCaster caster)
                        || caster.Charges.Ready > 0 || caster.Phase != EchoPhase.Idle || IsOut(caster))
                    {
                        continue;
                    }

                    Vector3 offset = player.transform.position - spring.transform.position;
                    offset.y = 0f;
                    if (offset.magnitude <= _config.LessonRange)
                    {
                        _echoSign.Show(SignAct.EchoBack, spring.transform.position + Vector3.up * 2.3f, false, false);
                        return true;
                    }
                }
            }

            _echoSign.Hide();
            return false;
        }

        static bool IsOut(EchoCaster caster) => caster.Ghost != null && caster.Ghost.IsVisible;

        void ShowLife()
        {
            if (_basin.IsNeeded(_config.LessonRange))
            {
                _lifeSign.Show(SignAct.Life, _basin.transform.position + Vector3.up * 1.6f, false, false);
            }
            else
            {
                _lifeSign.Hide();
            }
        }

        /// <summary>Over the head of somebody badly hurt who has a flask and has never drunk from it.</summary>
        void ShowDrink()
        {
            for (int i = 0; i < _drinkSigns.Length; i++)
            {
                PlayerController player = PlayerAt(i);
                if (player != null && player.IsDrinkingFlask && !_drank[i])
                {
                    _drank[i] = true;
                    _drinkSigns[i].Done();
                }

                if (player == null || _drank[i] || !NeedsFlask(player))
                {
                    _drinkSigns[i].Hide();
                    continue;
                }

                PadInHand pad = HudCorner.InHand(player.InputSource);
                _drinkSigns[i].Show(SignAct.Drink, player.transform.position + Vector3.up * 2.2f + Aside(player), !pad, pad);
            }
        }

        /// <summary>With more than two, the signs of those who stand close together hang beside each other.</summary>
        Vector3 Aside(PlayerController player)
        {
            if (_joinManager.Players.Count <= 2)
            {
                return Vector3.zero;
            }

            _thirsty.Clear();
            int who = 0;
            for (int i = 0; i < _drinkSigns.Length; i++)
            {
                PlayerController one = PlayerAt(i);
                if (one != null && (one == player || _drinkSigns[i].Shown.HasValue))
                {
                    who = one == player ? _thirsty.Count : who;
                    _thirsty.Add(one.transform.position);
                }
            }

            return Vector3.right * SignRow.Shift(_thirsty, who, Vector3.right, reach: SignRow.Apart);
        }

        bool NeedsFlask(PlayerController player)
        {
            return !player.IsDead && player.Life.Health.Fraction < _config.DrinkBelow && player.Flask != null && player.Flask.Charges > 0
                && _lifeSign.Shown == null && (_director == null || !_director.IsDrilling(player));
        }

        PlayerController PlayerAt(int index)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && player.PlayerIndex == index)
                {
                    return player;
                }
            }

            return null;
        }
    }
}
