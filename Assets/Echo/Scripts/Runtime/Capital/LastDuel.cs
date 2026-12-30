using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// They want different things. The crown leaves its stand and hangs over the hall, whole; the camera looks at the two sides in their rows, each
    /// with what it wants behind it; a border of light closes round them, and they fight: one against one, two, or three, or two against two
    /// (<see cref="DuelBout"/>). All begin with the same: all their health, one flask, every echo. Whoever goes down stays down. Those who lose go
    /// the way of every echo and are gone (<see cref="WhoIsLeft"/>). If the tree has won, those of its side who went down get up again.
    /// Only one can be king: if the throne has won and several still stand, or if everybody wanted it, the crown sinks down between them, the lights
    /// of the sides go out, each stands in the colour of their own cloak, and they fight each other, everybody against everybody, until one is left.
    /// After the players' own movement, so that a frame's blows are all in.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class LastDuel : MonoBehaviour
    {
        public enum Part
        {
            None,
            Rises,
            Fights,
            Falls,

            /// <summary>The crown sinks down between those who will fight each other for it.</summary>
            Sinks,
            Over,
        }

        /// <summary>The crown trembles for so long, and then needs so long to its place over the hall, or back (s). The two are taken into the hall unseen after so long (s).</summary>
        const float Trembles = 1.15f, Flies = 1.6f, Unseen = 1.5f;

        /// <summary>The same if the crown hangs there already, for the camera has less far to go (s).</summary>
        const float UnseenBelow = 1.05f;

        /// <summary>It hangs so high over the middle of the floor (m), and so large (times itself). On its way it rises so much higher, over the camera (m).</summary>
        const float Above = 5f, Small = 0.6f, Arc = 6f;

        /// <summary>Between them it comes down so near to the floor (m) in so long (s), and it needs so long to rise again (s).</summary>
        const float Low = 1.5f, SinksIn = 1.5f, RisesIn = 1.4f;

        /// <summary>When it has been sinking for so long, everybody's own light comes on (s).</summary>
        const float OwnLight = 1.1f;

        /// <summary>It hangs so high over the head of whoever is king (m), so large, and flies there in an arc of this height (m).</summary>
        const float OverHead = 2.3f, KingSize = 0.3f, KingArc = 1.6f;

        /// <summary>Whoever has lost lies there for so long before they begin to flicker (s). Several burst one after the other, so far apart (s).</summary>
        const float Lies = 0.7f, Apart = 0.35f;

        /// <summary>After the last of the other side has burst it is quiet for so long before the crown comes down (s).</summary>
        const float Quiet = 0.6f;

        /// <summary>How wide the picture of the two sides is, and how much wider for each further one in the longer row, or in the circle (degrees).</summary>
        const float Wide = 46f, WiderEach = 4f;

        /// <summary>Where the camera looks at the hanging crown from, seen from the middle of the floor: from below, so that nobody is in the picture (m).</summary>
        static readonly Vector3 FromBelow = new Vector3(0f, 1.8f, -5.5f);

        static readonly Color Violet = new Color(0.7f, 0.48f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalConfig _config;
        [SerializeField] ToldScene _scene;
        [SerializeField] Material _debrisMaterial;

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;

        [Tooltip("The violet look of an echo: what is left of whoever loses.")]
        [SerializeField] Material _echo;

        [Tooltip("The crown on its stand. It stays whole.")]
        [SerializeField] Transform _crown;

        [Tooltip("The middle of the floor they fight on.")]
        [SerializeField] Vector3 _middle;

        [Header("Where the camera looks from: at the crown, and at the two sides")]
        [SerializeField] Vector3 _crownFrom;
        [SerializeField] Vector3 _twoFrom;
        [SerializeField] Vector3 _twoAt;

        readonly DuelBody[] _bodies = new DuelBody[PlayerDeviceRoster.MaxPlayers];
        readonly int[] _flasks = new int[PlayerDeviceRoster.MaxPlayers];
        readonly float[] _drank = new float[PlayerDeviceRoster.MaxPlayers];

        /// <summary>They have gone down while the others fight on, or have no part in it any more.</summary>
        readonly bool[] _lies = new bool[PlayerDeviceRoster.MaxPlayers];

        /// <summary>Nothing is left of them.</summary>
        readonly bool[] _burstSeats = new bool[PlayerDeviceRoster.MaxPlayers];
        readonly List<SideLight> _lights = new List<SideLight>();
        readonly List<Color> _colors = new List<Color>();
        readonly List<PlayerController> _losers = new List<PlayerController>();
        readonly List<Renderer> _parts = new List<Renderer>();
        readonly List<Material[]> _looks = new List<Material[]>();
        readonly List<PlayerController> _held = new List<PlayerController>();

        /// <summary>What was seen of those who have burst.</summary>
        readonly List<Renderer>[] _hidden = { new List<Renderer>(), new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
        DuelBout _bout;
        DuelRing _ring;
        DuelBars _bars;
        DuelCrown _flies;
        float _time;
        float _ended;
        float _goneFor;

        /// <summary>From when on nobody sees where they stand, and from when on the crown sinks (s).</summary>
        float _unseen;
        float _sinksFrom;
        int _burst;
        int _king = -1;
        bool _sinks;
        bool _shines;
        bool _asEcho;
        bool _gone;
        bool _placed;
        bool _statsAway;

        public Part Now { get; private set; }

        /// <summary>They can hurt each other.</summary>
        public bool IsFighting => Now == Part.Fights;
        public DuelBout Bout => _bout;
        public DuelBars Bars => _bars;
        public Vector3 Middle => _middle;

        /// <summary>Where the crown is, for tests.</summary>
        public Vector3 CrownAt => _crown.position;

        /// <summary>The side that has won, None before. While they fight for the crown nobody has won yet.</summary>
        public Side Winner => _bout != null ? _bout.Winner : Side.None;

        /// <summary>The seat of whoever will sit on the throne; -1 as long as several might, and if the tree has won.</summary>
        public int King => _bout != null && _bout.EachForThemselves ? _bout.King : _king;

        /// <summary>Nobody has to fight any more: the tree has won, or there is a king.</summary>
        public bool IsDecided => Winner == Side.LetGo || King >= 0;

        /// <summary>The light round somebody's feet; null while there are only two sides of one each, for each of them is a side of their own.</summary>
        public SideLight LightOf(int seat) => seat < _lights.Count ? _lights[seat] : null;

        /// <param name="sides">What each of them wants, by their seats. They don't all want the same.</param>
        public void Begin(IReadOnlyList<Side> sides)
        {
            Prepare();
            _bout = new DuelBout(_config, sides);
            Array.Clear(_lies, 0, _lies.Length);
            Now = Part.Rises;
            MakeLights();
            float wide = Wide + WiderEach * (Mathf.Max(_bout.CountOf(Side.HoldOn), _bout.CountOf(Side.LetGo)) - 1);
            _scene.Begin(_config.RiseTime + _config.FacingTime, AtTheStand(), new ToldScene.Shot(_config.RiseTime - 0.3f, _twoFrom, _twoAt, wide));
            SoundPlayer.PlayCue(lib => lib.StoneGrind, volume: 0.8f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _flies.Home);
        }

        /// <summary>All of them want the throne: there are no sides, and they fight each other for the crown at once.</summary>
        public void BeginForCrown()
        {
            Prepare();
            var stands = new bool[Mathf.Min(_joinManager.Players.Count, PlayerDeviceRoster.MaxPlayers)];
            Array.Fill(stands, true);
            GoForTheCrown(stands);
        }

        void Prepare()
        {
            _flies = new DuelCrown(_crown);
            _king = -1;
            _burst = 0;
            _time = _ended = _goneFor = 0f;
            _placed = _asEcho = _gone = _sinks = _shines = false;
            Array.Clear(_burstSeats, 0, _burstSeats.Length);
            WhoIsLeft.Only = 0;

            // What they do to each other here is nobody's to count.
            StageStats.Unbind(_joinManager.Stats);
            _statsAway = true;
            _colors.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                _colors.Add(player.Color);
            }
        }

        /// <summary>The border, the bars, and the light round everybody's feet.</summary>
        void MakeLights()
        {
            foreach (SideLight light in _lights)
            {
                Destroy(light.gameObject);
            }

            _lights.Clear();
            if (_ring != null)
            {
                Destroy(_ring.gameObject);
                Destroy(_bars.gameObject);
            }

            var border = new List<Color>();
            var middles = new List<float>();
            for (int i = 0; i < _bout.Count; i++)
            {
                if (_bout.EachForThemselves)
                {
                    _lights.Add(SideLight.Create(transform, _light, Side.HoldOn, _colors[i]));
                    if (_bout.TakesPart(i))
                    {
                        Vector3 at = PlaceOf(_config, _bout, i);
                        border.Add(_colors[i]);
                        middles.Add(Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg);
                    }
                }
                else if (_bout.Count > 2)
                {
                    _lights.Add(SideLight.Create(transform, _light, _bout.SideOf(i)));
                }
            }

            if (!_bout.EachForThemselves)
            {
                border.AddRange(new[] { ColorOf(Side.HoldOn), ColorOf(Side.LetGo) });
                middles.AddRange(new[] { 270f, 90f });
            }

            _ring = DuelRing.Create(transform, _light, _middle, _config.DuelRadius, border.ToArray(), middles.ToArray());
            _bars = DuelBars.Create(transform, _bout, _colors);
        }

        ToldScene.Shot AtTheStand() => new ToldScene.Shot(0f, _crownFrom, _flies.Home + Vector3.up * 0.2f, 38f);

        /// <summary>One against one, a side is whoever fights for it. More than two need a light for it that is nobody's own.</summary>
        Color ColorOf(Side side)
        {
            for (int i = 0; i < _bout.Count && _bout.Count == 2; i++)
            {
                if (_bout.SideOf(i) == side)
                {
                    return _colors[i];
                }
            }

            return SideLight.Of(side);
        }

        void Update()
        {
            if (Now == Part.None || GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            _time += dt;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = players.Count; i < _bout.Count; i++)
            {
                // Somebody has left. Their side goes on without them, and if nobody of it is there any more the other one decides.
                _bout.Leave(i);
            }

            switch (Now)
            {
                case Part.Rises:
                    Rise(players);
                    break;
                case Part.Fights:
                    Fight(players, dt);
                    break;
                case Part.Falls:
                    Fall(players, dt);
                    break;
                case Part.Sinks:
                    Sink(players);
                    break;
            }

            Crown(players, dt);
            _ring.Tick(Now == Part.Fights, players, dt);
            bool barsStay = Shines && (Now == Part.Rises || Now == Part.Sinks || Now == Part.Fights || Now == Part.Falls && !_gone);
            _bars.Show(barsStay, _bout, dt);
            for (int i = 0; i < _lights.Count; i++)
            {
                // From when they face each other until it is decided, or they go down.
                bool stands = Shines && Now != Part.Over && !_gone && i < players.Count && _bout.TakesPart(i) && !players[i].IsDead, choose = _bout.FoesOf(i) > 1;
                int turn = _bout.TurnOn(i);
                _lights[i].Tick(stands, i < players.Count ? Ground(players[i].transform.position) : _middle, turn >= 0 ? _colors[turn] : Color.white, turn >= 0 && choose ? _bout.TurnLeft(i) : 0f, dt);
            }
        }

        /// <summary>One sees who fights whom: the sides as soon as they face each other, everybody's own light when the crown is down between them.</summary>
        bool Shines => _placed && (!_bout.EachForThemselves || _shines);

        /// <summary>The floor of the hall is level.</summary>
        Vector3 Ground(Vector3 at) => new Vector3(at.x, _middle.y, at.z);

        // ---- The crown leaves its stand -------------------------------------------------------------------------------------

        void Rise(IReadOnlyList<PlayerController> players)
        {
            // Somebody was in a hurry: then all of it happens at once.
            bool looks = _scene.Holds && !_scene.WasSkipped;
            if (!_placed && (_time > Unseen || !looks))
            {
                _placed = true;
                for (int i = 0; i < Here(players); i++)
                {
                    MakeReady(players[i]);
                    Put(players[i], i);
                }
            }

            _bout.Settle(0f);
            if (_bout.IsOver)
            {
                End(players);
            }
            else if (!_scene.Holds && _placed)
            {
                BeginFight(players);
            }
        }

        /// <summary>From now on they can hurt each other.</summary>
        void BeginFight(IReadOnlyList<PlayerController> players)
        {
            for (int i = 0; i < Here(players); i++)
            {
                if (_bout.TakesPart(i))
                {
                    _bodies[i] = DuelBody.Give(players, i, _bout, _config);
                    Count(players[i], i);
                }
            }

            Now = Part.Fights;
            CameraShake.Add(0.3f);
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _middle);
            SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _middle);
        }

        /// <summary>So many of those who fight are here.</summary>
        int Here(IReadOnlyList<PlayerController> players) => Mathf.Min(players.Count, _bout.Count);

        /// <summary>Nobody has an advantage from the way here: all their health, one flask, every echo.</summary>
        void MakeReady(PlayerController player)
        {
            GetUp(player);
            player.Life.Health.Restore();
            if (player.Flask != null)
            {
                player.Flask.Interrupt();
                player.Flask.SetCharges(_config.DuelFlasks);
                JourneyFlasks.Set(player.PlayerIndex, player.Flask.Charges);
            }

            if (player.TryGetComponent(out EchoCaster caster))
            {
                caster.Charges.Fill();
            }
        }

        Vector3 Hangs => _middle + Vector3.up * Above;

        /// <summary>
        /// It trembles, rises, and hangs over them while they fight; then it goes back to where it stood. If they fight for the crown itself it comes
        /// down between them first, and at last hangs over the head of whoever has it.
        /// </summary>
        void Crown(IReadOnlyList<PlayerController> players, float dt)
        {
            if (Now == Part.Over)
            {
                return;
            }

            bool begins = Now == Part.Rises || Now == Part.Sinks;
            if (begins && _flies.IsHome)
            {
                if (_time < Trembles)
                {
                    _flies.Tremble(_time / Trembles, _time);
                    return;
                }

                SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _flies.Home);
                _flies.Go(Hangs, Small, Arc, Flies);
            }

            if (Now == Part.Fights && _bout.CrownDown > 0f)
            {
                // Nobody can win it: it comes down to them once more.
                _flies.Follow(Vector3.Lerp(Hangs, _middle + Vector3.up * Low, Mathf.SmoothStep(0f, 1f, _bout.CrownDown)));
            }

            if (_gone && _bout.EachForThemselves && King >= 0 && King < players.Count)
            {
                _flies.Follow(OverHeadOf(players[King]));
            }

            _flies.Tick(dt);
        }

        static Vector3 OverHeadOf(PlayerController king) => king.transform.position + Vector3.up * OverHead;

        // ---- Only one can be king -------------------------------------------------------------------------------------------

        /// <summary>The lights of the sides are out. The camera looks at the crown, and then at all of them, with the crown sinking down between them.</summary>
        /// <param name="stands">Who still stands for the throne, by their seats.</param>
        void GoForTheCrown(bool[] stands)
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            _bout = DuelBout.ForTheCrown(_config, stands);
            _losers.Clear();
            _parts.Clear();
            _looks.Clear();
            _burst = 0;
            _time = _ended = _goneFor = 0f;
            _placed = _asEcho = _gone = _sinks = _shines = false;
            for (int i = 0; i < _bout.Count; i++)
            {
                _lies[i] = !stands[i];
                if (_lies[i] && i < players.Count)
                {
                    // Nobody stumbles over whoever has no part in it, and the camera doesn't look for those of whom nothing is left.
                    players[i].GetComponent<CharacterController>().enabled = false;
                    if (_burstSeats[i])
                    {
                        players[i].PlaceAt(_middle);
                    }
                }
            }

            _bout.Settle(0f);
            if (_bout.IsOver)
            {
                // Only one of them is still in the game.
                End(players);
                return;
            }

            MakeLights();
            Now = Part.Sinks;
            bool hangs = !_flies.IsHome;
            (_unseen, _sinksFrom) = hangs ? (UnseenBelow, _config.CrownSeen) : (Unseen, _config.RiseTime);
            float wide = Wide + WiderEach * (_bout.CountOf(Side.HoldOn) - 2);
            _scene.Begin(_sinksFrom + _config.CrownSinks, hangs ? new ToldScene.Shot(0f, _middle + FromBelow, Hangs + Vector3.up * 0.2f, 34f) : AtTheStand(),
                new ToldScene.Shot(_sinksFrom - 0.3f, _twoFrom, _twoAt, wide));
            SoundPlayer.PlayCue(lib => lib.StoneGrind, volume: 0.8f, pitchJitter: 0f, cooldown: 0.1f, worldPos: hangs ? Hangs : _flies.Home);
        }

        void Sink(IReadOnlyList<PlayerController> players)
        {
            bool looks = _scene.Holds && !_scene.WasSkipped;
            if (!_placed && (_time > _unseen || !looks))
            {
                _placed = true;
                for (int i = 0; i < Here(players); i++)
                {
                    if (_bout.TakesPart(i))
                    {
                        MakeReady(players[i]);
                        Put(players[i], i);
                    }
                }
            }

            if (!_sinks && _time >= _sinksFrom && _time > Trembles && _flies.HasArrived && !_flies.IsHome)
            {
                _sinks = true;
                _flies.Go(_middle + Vector3.up * Low, Small, 0f, SinksIn);
            }

            if (!_shines && _placed && (_time > _sinksFrom + OwnLight || !looks))
            {
                // Now each of them stands in their own colour, and there is nobody beside them.
                _shines = true;
                CameraShake.Add(0.3f);
                SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _middle);
            }

            _bout.Settle(0f);
            if (_bout.IsOver)
            {
                End(players);
                return;
            }

            if (!_scene.Holds && _placed)
            {
                Release();
                _flies.Go(Hangs, Small, 0f, RisesIn);
                BeginFight(players);
                return;
            }

            foreach (PlayerController player in players)
            {
                Hold(player, Vector2.zero);
            }
        }

        /// <summary>Face to face, each on the side of what they fight for, or in a circle round the crown.</summary>
        void Put(PlayerController player, int seat)
        {
            Vector3 at = PlaceOf(_config, _bout, seat);
            player.PlaceAt(_middle + at);
            player.transform.rotation = Quaternion.LookRotation(_bout.EachForThemselves ? -at : Vector3.right * (_bout.SideOf(seat) == Side.HoldOn ? 1f : -1f));
        }

        /// <summary>
        /// Where somebody stands when it begins, from the middle: a side of several stands in a row, player 1 nearest to the camera. If they fight for
        /// the crown they stand in a circle, each as far from the next as two would be, and where their corner of the screen is.
        /// </summary>
        public static Vector3 PlaceOf(CapitalConfig config, DuelBout bout, int seat)
        {
            if (bout.EachForThemselves)
            {
                int count = bout.CountOf(Side.HoldOn), order = 0;
                for (int i = 0; i < seat; i++)
                {
                    order += bout.TakesPart(i) ? 1 : 0;
                }

                // Two: west and east. Three: the third nearest to the camera. Four: the first two at the back, the others in front of them.
                float turn = (count == 2 ? new[] { 270f, 90f } : count == 3 ? new[] { 300f, 60f, 180f } : new[] { 315f, 45f, 225f, 135f })[order];
                return Quaternion.Euler(0f, turn, 0f) * Vector3.forward * (config.DuelApart * 0.5f / Mathf.Sin(Mathf.PI / count));
            }

            Side side = bout.SideOf(seat);
            int row = bout.CountOf(side), place = 0;
            for (int i = 0; i < seat; i++)
            {
                place += bout.SideOf(i) == side ? 1 : 0;
            }

            float away = config.DuelApart * 0.5f + (row - 1 - place) * config.DuelRow.x;
            return new Vector3(side == Side.HoldOn ? -away : away, 0f, (place - (row - 1) * 0.5f) * config.DuelRow.y);
        }

        // ---- The fight ------------------------------------------------------------------------------------------------------

        void Fight(IReadOnlyList<PlayerController> players, float dt)
        {
            for (int i = 0; i < Here(players); i++)
            {
                if (_lies[i])
                {
                    continue;
                }

                if (players[i].IsDead)
                {
                    _bout.Down(i);
                    continue;
                }

                Drink(players[i], i, dt);
            }

            if (_bout.Settle(dt))
            {
                // Everybody is down: all of it once more, from the beginning.
                for (int i = 0; i < Here(players); i++)
                {
                    _lies[i] = !_bout.TakesPart(i);
                    if (_lies[i])
                    {
                        continue;
                    }

                    MakeReady(players[i]);
                    Count(players[i], i);
                    Put(players[i], i);
                }
            }

            for (int i = 0; i < Here(players); i++)
            {
                if (_lies[i])
                {
                    continue;
                }

                if (!_bout.IsOver && !_bout.Stands(i))
                {
                    _lies[i] = true;
                    LayDown(players[i]);
                    CameraShake.Add(0.4f);
                }
                else if (!players[i].IsDead)
                {
                    Health health = players[i].Life.Health;
                    health.Set(Mathf.Max(1f, _bout.Left(i) * health.Max));
                }
            }

            if (!_bout.IsOver && _bout.CrownDown >= 1f)
            {
                _bout.Take(NearestToCrown(players));
            }

            if (_bout.IsOver)
            {
                End(players);
            }
        }

        /// <summary>Whoever stands nearest to the middle, where the crown has come down; of two who are equally near, whoever has more left.</summary>
        int NearestToCrown(IReadOnlyList<PlayerController> players)
        {
            int nearest = -1;
            float least = float.MaxValue;
            for (int i = 0; i < Here(players); i++)
            {
                if (_bout.Stands(i))
                {
                    float off = (Ground(players[i].transform.position) - _middle).magnitude - 0.1f * _bout.Left(i);
                    if (off < least)
                    {
                        (nearest, least) = (i, off);
                    }
                }
            }

            return Mathf.Max(0, nearest);
        }

        /// <summary>From here on what is gone from the flasks was drunk in the duel.</summary>
        void Count(PlayerController player, int seat)
        {
            _flasks[seat] = player.Flask?.Charges ?? 0;
            _drank[seat] = 0f;
        }

        /// <summary>A flask still helps. Nothing else that fills them up does, or it might never end.</summary>
        void Drink(PlayerController player, int seat, float dt)
        {
            int left = player.Flask?.Charges ?? 0;
            _drank[seat] = left < _flasks[seat] ? 1.5f : Mathf.Max(0f, _drank[seat] - dt);
            _flasks[seat] = left;
            float more = player.Life.Health.Fraction - _bout.Left(seat);
            if (_drank[seat] > 0f && more > 0.03f)
            {
                _bout.Heal(seat, more);
            }
        }

        /// <summary>
        /// Somebody has won. If it is the tree, everybody who wanted it stays. The throne has room for one: if only one of its side still stands that is
        /// the king, and those who fell for it go as well. If several stand, those of the other side go first.
        /// </summary>
        void End(IReadOnlyList<PlayerController> players)
        {
            Now = Part.Falls;
            _ended = _goneFor = 0f;
            TakeBodies();
            var stand = new List<int>();
            var stay = new List<int>();
            for (int i = 0; i < Here(players); i++)
            {
                if (_bout.HasWon(i))
                {
                    stay.Add(i);
                    if (_bout.Stands(i))
                    {
                        stand.Add(i);
                    }
                }
            }

            if (_bout.Winner == Side.HoldOn)
            {
                if (!_bout.EachForThemselves && stand.Count == 1)
                {
                    _king = stand[0];
                }

                if (King >= 0)
                {
                    stay = new List<int> { King };
                    Appear(players[King], King);
                }
            }

            bool lost = false;
            for (int i = 0; i < Here(players); i++)
            {
                lost |= _burstSeats[i];
                if (stay.Contains(i) || _burstSeats[i])
                {
                    continue;
                }

                _losers.Add(players[i]);
                LayDown(players[i]);
                foreach (Renderer part in players[i].GetComponentsInChildren<Renderer>())
                {
                    if (part is MeshRenderer || part is SkinnedMeshRenderer)
                    {
                        _parts.Add(part);
                        _looks.Add(part.sharedMaterials);
                    }
                }
            }

            if (_losers.Count == 0 && !lost)
            {
                // Whoever lost has left the game: nobody dies of that.
                return;
            }

            WhoIsLeft.Only = WhoIsLeft.Of(stay);
            CameraShake.Add(0.6f);
        }

        /// <summary>All who fought for the crown have left the game, and it falls to somebody of whom nothing was left: then they are there again.</summary>
        void Appear(PlayerController king, int seat)
        {
            if (_burstSeats[seat])
            {
                _burstSeats[seat] = false;
                foreach (Renderer part in _hidden[seat])
                {
                    if (part != null)
                    {
                        part.enabled = true;
                    }
                }
            }

            if (king.IsDead || !king.enabled)
            {
                GetUp(king);
            }
        }

        /// <summary>They go down and stay down: nobody can help them up, and nothing brings them back but <see cref="GetUp"/>.</summary>
        static void LayDown(PlayerController down)
        {
            down.Drain(down.Life.Health.Max * 100f);
            if (!down.IsDead)
            {
                // Nothing hurts them, by the settings or a cheat. Here it is over all the same.
                down.CutShort();
                down.Life.TakeFallDamage(down.Life.Health.Max * 100f);
            }

            // Nor does anything say that somebody could.
            down.Life.CountHelpsAnew();
            down.Life.BeginAutoRespawn();
            down.enabled = false;
            if (down.TryGetComponent(out EchoCaster caster) && caster.Ghost != null)
            {
                caster.Ghost.Dismiss();
                caster.enabled = false;
            }
        }

        static void GetUp(PlayerController player)
        {
            player.enabled = true;
            if (player.TryGetComponent(out EchoCaster caster))
            {
                caster.enabled = true;
            }

            if (player.IsDead)
            {
                player.ForceReviveFull();
            }
        }

        void TakeBodies()
        {
            foreach (DuelBody body in _bodies)
            {
                if (body != null)
                {
                    Destroy(body);
                }
            }
        }

        // ---- Afterwards -----------------------------------------------------------------------------------------------------

        /// <summary>
        /// Whoever lost lies there. Then they flicker as every echo does at its end, more and more, and burst: they were one as well. The others can
        /// only stand and see it. For the tree those of them who had gone down get up again; for the throne those who still stand fight for the crown,
        /// or whoever has won it wears it.
        /// </summary>
        void Fall(IReadOnlyList<PlayerController> players, float dt)
        {
            _ended += dt;
            foreach (PlayerController player in players)
            {
                Hold(player, Vector2.zero);
            }

            if (_burst < _losers.Count)
            {
                float t = Mathf.Clamp01((_ended - Lies) / Mathf.Max(0.1f, _config.DuelBursts - Lies));
                Dress(t > 0.92f || t > 0f && Mathf.PerlinNoise(_ended * 17f, 0.3f) < 0.2f + 0.7f * t);
                if (_ended >= _config.DuelBursts + _burst * Apart)
                {
                    Burst(_losers[_burst++]);
                }

                return;
            }

            if (!_gone)
            {
                _gone = true;
                AllGone(players);
            }

            _goneFor += dt;
            if (!IsDecided)
            {
                if (_goneFor > Quiet)
                {
                    var stands = new bool[_bout.Count];
                    for (int i = 0; i < Here(players); i++)
                    {
                        stands[i] = _bout.SideOf(i) == Side.HoldOn && !_lies[i] && !players[i].IsDead;
                    }

                    GoForTheCrown(stands);
                }

                return;
            }

            if (_flies.HasArrived)
            {
                SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _crown.position);
                CountAgain();
                Now = Part.Over;
            }
        }

        /// <summary>The last of those who lost has burst.</summary>
        void AllGone(IReadOnlyList<PlayerController> players)
        {
            Dress(false);
            if (!IsDecided)
            {
                return;
            }

            if (_bout.EachForThemselves)
            {
                _flies.Go(OverHeadOf(players[Mathf.Min(King, players.Count - 1)]), KingSize, KingArc, Flies);
                return;
            }

            _flies.GoHome(Arc, Flies);
            for (int i = 0; i < Here(players); i++)
            {
                if (Winner == Side.LetGo && _bout.SideOf(i) == Side.LetGo && (_lies[i] || players[i].IsDead))
                {
                    _lies[i] = false;
                    GetUp(players[i]);
                    ShardBurst.Spawn(_debrisMaterial, players[i].transform.position + Vector3.up * 0.8f, Vector3.up, players[i].Color, Color.white, 10, 3.6f, 0.1f);
                }
            }
        }

        /// <summary>The look of an echo, or their own.</summary>
        void Dress(bool asEcho)
        {
            if (_asEcho == asEcho)
            {
                return;
            }

            _asEcho = asEcho;
            for (int i = 0; i < _parts.Count; i++)
            {
                if (_parts[i] == null)
                {
                    continue;
                }

                var look = (Material[])_looks[i].Clone();
                if (asEcho)
                {
                    Array.Fill(look, _echo);
                }

                _parts[i].sharedMaterials = look;
            }
        }

        void Burst(PlayerController loser)
        {
            if (loser == null)
            {
                return; // They have left while they lay there.
            }

            Vector3 at = loser.transform.position + Vector3.up * 0.5f;
            int seat = loser.PlayerIndex;
            _burstSeats[seat] = true;
            _hidden[seat].Clear();
            foreach (Renderer part in loser.GetComponentsInChildren<Renderer>(true))
            {
                if (part.enabled)
                {
                    _hidden[seat].Add(part);
                    part.enabled = false;
                }
            }

            for (int i = 0; i < 6; i++)
            {
                Vector3 out_ = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                ShardBurst.Spawn(_debrisMaterial, at + out_ * 0.3f, out_ + Vector3.up * 1.3f, i % 2 == 0 ? Violet : loser.Color, Color.white, 9, 6f, 0.17f);
            }

            CameraShake.Add(0.7f);
            SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: at, duckAmbience: true);
        }

        void Hold(PlayerController player, Vector2 stick)
        {
            if (player == null || player.InputSource == null)
            {
                return;
            }

            player.InputSource.Scripted = stick;
            if (!_held.Contains(player))
            {
                _held.Add(player);
            }
        }

        void Release()
        {
            foreach (PlayerController player in _held)
            {
                if (player != null && player.InputSource != null)
                {
                    player.InputSource.Scripted = null;
                }
            }

            _held.Clear();
        }

        void CountAgain()
        {
            if (_statsAway)
            {
                _statsAway = false;
                StageStats.Bind(_joinManager.Stats);
            }
        }

        /// <summary>The next journey begins with everybody again.</summary>
        void OnDestroy() => WhoIsLeft.Only = 0;

        void OnDisable()
        {
            TakeBodies();

            // Once it is over the way out leads them.
            if (Now != Part.Over)
            {
                Release();
            }

            _held.Clear();
        }
    }
}
