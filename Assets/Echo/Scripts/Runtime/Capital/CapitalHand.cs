using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.Tutorial;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The third root's job (<see cref="ClutchedHand"/>, <see cref="MirrorWell"/>): one of the two goes into the water and brings down
    /// the pillars that stand only there; above, the finger that held one lets go, and the other breaks the ring under it.
    /// Whoever is in the water keeps standing on the same floor. Only the mirror sees them, and only for them the pillars and gates are there.
    /// Above, their outline of light goes where they go. A column of light stands on what has to be done next.
    /// Each finger that has let go calls a group of its own, larger and more mixed than the last, and the hand holds what is next until
    /// they have nearly beaten it (N254). With three or four players the finger lets go only while the others keep it up, one or two of
    /// them beside the ring (<see cref="HandSpots"/>): one is in the water, one strikes, and nobody looks on.
    /// </summary>
    public sealed class CapitalHand : MonoBehaviour, IStageWork, IRiddle
    {
        static readonly Color Pale = new Color(0.86f, 0.74f, 1f), Gold = new Color(1f, 0.82f, 0.45f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalConfig _config;
        [SerializeField] CapitalIsle _isle;

        [Tooltip("The well's middle and radius (m); whoever goes this far from it comes out of the water.")]
        [SerializeField] Vector3 _well;
        [SerializeField] float _radius = 1.7f;
        [SerializeField] float _far = 15.5f;

        [Tooltip("In their order: the pillars in the water, the rings above, the fingers with the angle they lift to, and the gates.")]
        [SerializeField] HandPart[] _pillars = Array.Empty<HandPart>();
        [SerializeField] HandPart[] _rings = Array.Empty<HandPart>();
        [SerializeField] Transform[] _fingers = Array.Empty<Transform>();
        [SerializeField] float _lift = 140f;

        [Tooltip("Opens once so many fingers have let go.")]
        [SerializeField] Gate[] _gates = Array.Empty<Gate>();

        [Tooltip("What sinks into the lake at the end.")]
        [SerializeField] Transform _whole;

        [Tooltip("Who comes: at first, and after each finger but the last.")]
        [SerializeField] GuardPost[] _guards = Array.Empty<GuardPost>();
        [SerializeField] Material _debrisMaterial;

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;

        [Tooltip("Somebody this near to the well is at it: its lights burn (m). This near, the camera looks into the water once.")]
        [SerializeField] float _near = 24f;
        [SerializeField] float _looks = 9f;

        /// <summary>
        /// Whoever is in the water and has nothing left to do there sees after so long, and then every so often, how one breaks out of it (s).
        /// Their outline leaps so high (m) in so long (s).
        /// </summary>
        const float ShowsAfter = 2.5f, ShowsEvery = 3.6f, HopTime = 0.7f, HopHigh = 1.7f;

        [Serializable]
        public struct Gate
        {
            public Transform Bars;
            public int After;
        }

        readonly Dictionary<PlayerController, List<(GameObject part, int layer)>> _wet = new Dictionary<PlayerController, List<(GameObject, int)>>();
        readonly Collider[] _touched = new Collider[24];
        MirrorWell _turns;
        ClutchedHand _hand;
        Collider[][] _below;
        Collider[] _fingerBodies;
        Quaternion[] _rest;
        float[] _fallen;
        readonly MeshRenderer[] _outlines = new MeshRenderer[PlayerDeviceRoster.MaxPlayers];
        readonly float[] _flares = new float[PlayerDeviceRoster.MaxPlayers];
        MaterialPropertyBlock _block;
        Material _outline;
        LightColumn _overWell, _overPart;
        LightWay _leads;
        MoveSign _sign;
        float[] _winced;
        float[] _curls;
        float _sunk, _idle, _calledFor;
        int _wave = -1;
        bool _looked, _hopped;
        HandSpots _keep;
        readonly Vector3[] _keepAt = new Vector3[PlayerDeviceRoster.MaxPlayers];

        /// <summary>Called, and not there after so long (s): then nobody waits for them. With two, so many may be left when the hand gives the next one free.</summary>
        const float ComeWithin = 9f;
        const int LeftOver = 1;

        public ClutchedHand Hand => _hand ??= new ClutchedHand(_config);

        /// <summary>Those whom the last finger called are still at it: the next pillar is dark until they are nearly beaten.</summary>
        public bool IsGuarded => _wave >= 0;
        /// <summary>Who keeps the finger up, with three or four players, and where.</summary>
        public HandSpots Keepers => _keep;
        public Vector3 KeeperAt(int hand) => _keepAt[hand];
        public MirrorWell Turns => _turns ??= new MirrorWell(_config.TurnTime);
        public Vector3 Well => _well;

        /// <summary>How brightly the column over the well shines, and the one over the pillar or ring whose turn it is.</summary>
        public float WellShines => _overWell.Shown;
        public float PartShines => _overPart.Shown;
        public Vector3 PartShown => _overPart.transform.position;

        /// <summary>One sees above where somebody is who went into the water.</summary>
        public bool ShowsOutline(int player) => _outlines[player].enabled;

        public Vector3 PillarAt(int index) => _pillars[index].transform.position;

        public Vector3 RingAt(int index) => _rings[index].transform.position;

        void Awake()
        {
            _below = new Collider[_pillars.Length + _gates.Length][];
            for (int i = 0; i < _below.Length; i++)
            {
                _below[i] = (i < _pillars.Length ? _pillars[i].transform : _gates[i - _pillars.Length].Bars).GetComponentsInChildren<Collider>(true);
            }

            _fingerBodies = Array.ConvertAll(_fingers, finger => finger.GetComponentInChildren<Collider>());
            _rest = Array.ConvertAll(_fingers, finger => finger.rotation);
            _fallen = new float[_pillars.Length];
            _winced = new float[_fingers.Length];
            _curls = new float[_fingers.Length];
            foreach (HandPart part in _pillars)
            {
                part.Present(false);
            }

            foreach (HandPart part in _rings)
            {
                part.Present(false);
            }

            _block = new MaterialPropertyBlock();
            _outline = KeeperLight.Made(_light, 3, 0.3f, 0.2f, 0.45f);
            for (int i = 0; i < _outlines.Length; i++)
            {
                _outlines[i] = KeeperLight.Shape(transform, $"Outline {i}", _outline, KeeperLight.Figure);
                _outlines[i].gameObject.layer = CapitalLayers.NotMirrored;
                _outlines[i].enabled = false;
            }

            _overWell = LightColumn.Create(transform, "Over the Well", _light, 7f, 1.7f);
            _overWell.transform.position = _well;
            _overPart = LightColumn.Create(transform, "Over What Is Next", _light, 11f, 1.9f);
            _leads = LightWay.Create(transform, "To What Is Next", _light, 1.9f, 4.5f, 0.8f);
            _keep = new HandSpots(transform, _config.FingerReach);
        }

        void OnDestroy() => Destroy(_outline);

        public int Done => Hand.IsOpen ? 1 : 0;

        /// <summary>The hand has sunk into the lake, and the well is only water.</summary>
        public void SetDone(int done)
        {
            Hand.Finish();
            _looked = true;
            _sunk = 1f;
            _whole.gameObject.SetActive(false);
            for (int i = 0; i < _pillars.Length; i++)
            {
                _fallen[i] = 1f;
                _pillars[i].gameObject.SetActive(false);
                _rings[i].gameObject.SetActive(false);
                _fingerBodies[i].enabled = false;
            }

            foreach (Gate gate in _gates)
            {
                gate.Bars.localScale = new Vector3(gate.Bars.localScale.x, 0.01f, 1f);
                gate.Bars.gameObject.SetActive(false);
            }
        }

        public bool IsSolved => Hand.IsOpen;
        public Vector3 Place => _well;

        /// <summary>All of it lets go at once: the pillars in the water fall, the fingers curl up, and whoever is down there comes up.</summary>
        public void Solve()
        {
            if (Hand.IsOpen)
            {
                return;
            }

            Hand.Finish();
            _looked = true;
            CameraShake.Add(0.4f);
            SoundPlayer.PlayCue(lib => lib.RootTear, volume: 1f, pitchJitter: 0f, cooldown: 0.2f, worldPos: _well);
            _isle.LoosenNext();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            Keep(dt);
            Hand.Tick(dt, _keep.AreAllHeld);
            Watch(dt);
            foreach (PlayerController player in _joinManager.Players)
            {
                Step(player);
            }

            Pass();
            Present(dt);
            Signs(dt);
        }

        void OnDisable()
        {
            foreach (PlayerController player in new List<PlayerController>(_wet.Keys))
            {
                Show(player, false);
            }

            foreach (MeshRenderer outline in _outlines)
            {
                if (outline != null)
                {
                    outline.enabled = false;
                }
            }
        }

        /// <summary>The pillar has fallen: now the others are wanted on both sides of the ring, or the finger comes down on it again.</summary>
        void Keep(float dt)
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            bool wanted = !Hand.IsOpen && !Hand.Stands(Hand.Turn);
            if (wanted)
            {
                Vector3 ring = _rings[Hand.Turn].transform.position, out_ = ring - _well;
                out_.y = 0f;
                Vector3 across = Vector3.Cross(Vector3.up, out_.normalized) * _config.FingerBeside;
                for (int i = 0; i < _keepAt.Length; i++)
                {
                    // One on each side of it, and should there ever be more, further out.
                    _keepAt[i] = new Vector3(ring.x, _well.y, ring.z) + across * ((i % 2 == 0 ? 1f : -1f) * (1 + i / 2));
                }
            }

            // Whoever is in the water isn't there for the finger.
            _keep.Tick(dt, wanted ? HandPlaces.LeftOver(HandPlaces.Standing(players), _config.FingerHands) : 0, _keepAt, players, player => player.PlayerIndex != Turns.Below);
        }

        // ---- Into the water and out of it ------------------------------------------------------------------------------

        void Step(PlayerController player)
        {
            Vector3 off = player.transform.position - _well;
            float far = new Vector2(off.x, off.z).magnitude;
            bool inside = !Hand.IsOpen && !player.IsDead && far < _radius && Mathf.Abs(off.y) < 1.2f;
            if (Turns.Step(player.PlayerIndex, inside, Time.deltaTime))
            {
                Turned(player);
            }

            if (player.PlungeLandedThisTick && Turns.BreakOut(player.PlayerIndex))
            {
                Turned(player);
                CameraShake.Add(0.35f);
                SoundPlayer.PlayCue(lib => lib.ShellShatter, volume: 0.8f, pitchJitter: 0.04f, cooldown: 0.1f, worldPos: player.transform.position);
                ShardBurst.Spawn(_debrisMaterial, player.transform.position + Vector3.up * 0.1f, Vector3.up, Color.white, Pale, 34, 7f, 0.2f);
                _sign?.Done();
            }

            if (Turns.Below == player.PlayerIndex && (player.IsDead || far > _far || Hand.IsOpen))
            {
                Turns.Rise();
                Turned(player);
            }

            bool below = Turns.Below == player.PlayerIndex;
            if (below != _wet.ContainsKey(player))
            {
                Show(player, below);
            }
        }

        /// <summary>Down or up: nobody may think that somebody has only vanished.</summary>
        void Turned(PlayerController player)
        {
            Splash(player.transform.position);
            _idle = 0f;
            _overWell.Flare();
            ShardBurst.Spawn(_debrisMaterial, player.transform.position + Vector3.up * 0.1f, Vector3.up, Pale, Color.white, 26, 6f, 0.14f);
        }

        /// <summary>Only the mirror sees whoever is in the water.</summary>
        void Show(PlayerController player, bool below)
        {
            _flares[player.PlayerIndex] = 1f;
            if (below)
            {
                var parts = new List<(GameObject, int)>();
                foreach (Renderer part in player.GetComponentsInChildren<Renderer>(true))
                {
                    parts.Add((part.gameObject, part.gameObject.layer));
                    part.gameObject.layer = CapitalLayers.OnlyMirrored;
                }

                _wet[player] = parts;
                return;
            }

            foreach ((GameObject part, int layer) in _wet[player])
            {
                if (part != null)
                {
                    part.layer = layer;
                }
            }

            _wet.Remove(player);
        }

        void Splash(Vector3 at)
        {
            SoundPlayer.PlayCue(lib => lib.Surge, volume: 0.7f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
            CameraShake.Add(0.15f);
            for (int i = 0; i < 8; i++)
            {
                Vector3 out_ = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                ShardBurst.Spawn(_debrisMaterial, at + out_ * 0.6f + Vector3.up * 0.1f, out_ * 0.5f + Vector3.up, Pale, Gold, 4, 4.4f, 0.12f);
            }
        }

        /// <summary>Pillars and gates are there for the one in the water, and the lying fingers for the one above.</summary>
        void Pass()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                var body = player.GetComponent<CharacterController>();
                bool below = Turns.Below == player.PlayerIndex;
                Night(body, !below);
                int touched = below ? 0 : Physics.OverlapSphereNonAlloc(player.transform.position + Vector3.up * 0.7f, 0.5f, _touched, ~0, QueryTriggerInteraction.Ignore);
                foreach (Collider finger in _fingerBodies)
                {
                    // Somebody who comes up out of the water inside a finger may leave it.
                    bool inIt = Array.IndexOf(_touched, finger, 0, touched) >= 0 && Physics.GetIgnoreCollision(body, finger);
                    Physics.IgnoreCollision(body, finger, below || inIt);
                }
            }

            foreach (GuardPost post in _guards)
            {
                foreach (Enemy enemy in post.Alive)
                {
                    if (enemy != null && enemy.TryGetComponent(out CharacterController body))
                    {
                        Night(body, true);
                    }
                }
            }
        }

        void Night(Collider body, bool pass)
        {
            foreach (Collider[] solid in _below)
            {
                foreach (Collider part in solid)
                {
                    if (part.enabled && part.gameObject.activeInHierarchy)
                    {
                        Physics.IgnoreCollision(body, part, pass);
                    }
                }
            }
        }

        // ---- Blows -----------------------------------------------------------------------------------------------------

        internal bool Struck(HandPart part, int index, bool inTheWater, in HitInfo hit)
        {
            if (inTheWater != (hit.AttackerIndex == Turns.Below))
            {
                return false; // it isn't there for them
            }

            int turn = Hand.Turn;
            if (IsGuarded)
            {
                return false; // first those who came for the last one
            }

            if (!(inTheWater ? Hand.StrikePillar(index) : Hand.StrikeRing(index)))
            {
                return false;
            }

            Vector3 at = part.Heart;
            _winced[index] = 1f; // the finger over it feels it
            CameraShake.Add(0.2f);
            ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up, Pale, Gold, 14, 5f, 0.18f);
            if (inTheWater && Hand.PillarLeft == 0)
            {
                CameraShake.Add(0.4f);
                SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.9f, pitchJitter: 0.04f, cooldown: 0.1f, worldPos: at);
                ShardBurst.Spawn(_debrisMaterial, at + Vector3.up, Vector3.up, Pale, Gold, 30, 7f, 0.3f);
            }
            else if (Hand.Turn != turn)
            {
                Broken(index, at);
            }
            else
            {
                SwordSounds.Hit(hit, at);
            }

            return true;
        }

        void Broken(int finger, Vector3 at)
        {
            CameraShake.Add(0.4f);
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: at);
            for (int i = 0; i < 10; i++)
            {
                Vector3 out_ = Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward;
                ShardBurst.Spawn(_debrisMaterial, at + out_, out_ + Vector3.up, Gold, Pale, 5, 5f, 0.2f);
                GreenCore.Spill(_debrisMaterial, at + out_, out_ + Vector3.up, 1, 5f, 0.18f);
            }

            if (Hand.IsOpen)
            {
                SoundPlayer.PlayCue(lib => lib.RootTear, volume: 1f, pitchJitter: 0f, cooldown: 0.2f);
                _isle.LoosenNext();
            }
            else if (finger + 1 < _guards.Length)
            {
                _wave = finger + 1;
                _calledFor = 0f;
                _guards[_wave].CallAgain();
            }
        }

        // ---- Who comes for each finger ---------------------------------------------------------------------------------

        void Watch(float dt)
        {
            if (_wave < 0)
            {
                return;
            }

            GuardPost post = _wave < _guards.Length ? _guards[_wave] : null;
            if (post == null || !post.isActiveAndEnabled || post.Cleared || Hand.IsOpen)
            {
                _wave = -1;
                return;
            }

            if (!post.IsCalled && !PartyFight.EveryoneDown(_joinManager.Players))
            {
                // Everybody was down, and they went away with that: they come again.
                post.Call();
            }

            int standing = 0;
            foreach (Enemy guest in post.Alive)
            {
                standing += guest != null && !guest.IsDead ? 1 : 0;
            }

            _calledFor = post.Arrived || !Quiet() ? 0f : _calledFor + dt;
            bool nearly = post.Arrived && post.ReserveCount == 0 && standing <= (_joinManager.Players.Count > 1 ? LeftOver : 0);
            if (nearly || _calledFor > ComeWithin)
            {
                _wave = -1;
            }
        }

        // ---- What one sees ---------------------------------------------------------------------------------------------

        void Present(float dt)
        {
            bool alone = _joinManager.Players.Count < 2;
            for (int i = 0; i < _pillars.Length; i++)
            {
                bool stands = Hand.Stands(i);
                _pillars[i].Present(stands && i == Hand.Turn && !Hand.IsOpen && !IsGuarded);
                _rings[i].Present(Hand.IsBare(i));
                _rings[i].gameObject.SetActive(i >= Hand.Turn);
                if (!stands && _fallen[i] < 1f)
                {
                    // It leans outward and goes under: it has never stood there.
                    _fallen[i] = Mathf.Min(1f, _fallen[i] + dt / 1.1f);
                    float fall = _fallen[i] * _fallen[i];
                    Transform pillar = _pillars[i].transform;
                    Vector3 out_ = pillar.position - _well;
                    out_.y = 0f;
                    pillar.rotation = Quaternion.AngleAxis(50f * fall, Vector3.Cross(Vector3.up, out_.normalized));
                    pillar.position = new Vector3(pillar.position.x, _well.y - 9f * fall, pillar.position.z);
                    if (_fallen[i] >= 1f)
                    {
                        pillar.gameObject.SetActive(false);
                    }
                }

                // Each lets go before it is the next one's turn; only when the whole hand opens at once do several have to come up from where they are.
                float curl = _curls[i] = Hand.IsOpen ? Mathf.MoveTowards(_curls[i], 1f, dt / Mathf.Max(0.05f, _config.FingerTime)) : Hand.Curl(i);
                Vector3 across = _fingers[i].position - _well;
                across.y = 0f;
                float bend = Mathf.SmoothStep(0f, 1f, curl) + 0.06f * Mathf.Sin(Mathf.Min(1f, curl) * Mathf.PI * 3f) * (1f - curl);
                // The one whose turn it is clutches and trembles, and twitches when what it holds is struck.
                _winced[i] = Mathf.MoveTowards(_winced[i], 0f, dt / 0.5f);
                float holds = i == Hand.Turn && curl <= 0f ? 0.35f + 0.35f * Mathf.Sin(Time.time * 5.4f) : 0f;
                float twitch = holds + _winced[i] * (4.5f + 2f * Mathf.Sin(Time.time * 47f));
                _fingers[i].rotation = Quaternion.AngleAxis(_lift * bend + twitch, Vector3.Cross(Vector3.up, across.normalized)) * _rest[i];
                if (_fingerBodies[i].enabled && !stands)
                {
                    _fingerBodies[i].enabled = false;
                }
            }

            foreach (Gate gate in _gates)
            {
                bool shut = !alone && Hand.Turn < gate.After;
                float high = Mathf.MoveTowards(gate.Bars.localScale.y, shut ? 1f : 0.01f, dt * 1.8f);
                gate.Bars.localScale = new Vector3(gate.Bars.localScale.x, high, 1f);
                gate.Bars.gameObject.SetActive(high > 0.02f);
            }

            if (Hand.IsOpen && _sunk < 1f)
            {
                _sunk = Mathf.Min(1f, _sunk + dt / 5f);
                _whole.localPosition = Vector3.down * (14f * _sunk * _sunk);
                if (_sunk >= 1f)
                {
                    _whole.gameObject.SetActive(false);
                }
            }
        }

        // ---- What is next ----------------------------------------------------------------------------------------------

        /// <summary>
        /// One sign for each step. Nobody in the water: over the well. Somebody in it: over the pillar there, and lights run to it from the
        /// well. The finger has let go: over the ring under it. Alone one has to come up for that, so it is shown how at once.
        /// </summary>
        void Signs(float dt)
        {
            float nearest = float.MaxValue;
            foreach (PlayerController player in _joinManager.Players)
            {
                nearest = player.IsDead ? nearest : Mathf.Min(nearest, (player.transform.position - _well).magnitude);
            }

            if (!_looked && !Hand.IsOpen && nearest < _looks)
            {
                // Not while anybody is after them: they stand still for it. Whoever has gone in already knows.
                _looked = Turns.Below >= 0;
                if (!_looked && Quiet())
                {
                    _looked = true;
                    _isle.Look.Then(_well + new Vector3(0f, 12f, -13f), _well + new Vector3(0f, -2f, 7f), 46f, 3f);
                }
            }

            bool here = nearest < _near && !Hand.IsOpen, below = Turns.Below >= 0;
            int turn = Mathf.Min(Hand.Turn, ClutchedHand.Fingers - 1);
            bool guarded = IsGuarded, stands = here && Hand.Stands(turn) && !guarded, bare = here && Hand.IsBare(turn);
            _overWell.Wanted = stands && !below ? 1f : 0f;
            Vector3 pillar = _pillars[turn].transform.position, ring = _rings[turn].transform.position;
            pillar.y = _well.y;
            if (stands || bare)
            {
                _overPart.transform.position = stands ? pillar : ring;
            }

            _overPart.Wanted = bare ? 1f : stands && below ? 1f : 0f;
            Vector3 raised = Vector3.up * 0.35f;
            if (stands)
            {
                _leads.Lead(new[] { _well + raised, pillar + raised });
            }
            else if (here)
            {
                _leads.Lead(new[] { pillar + raised, (pillar + ring) * 0.5f + Vector3.up * 1.8f, ring + raised });
            }

            // While they fight nothing leads on, and whoever is still in the water sees how one gets out to help.
            _leads.Wanted = here && !guarded && (below || !stands) ? 1f : 0f;
            Outlines(dt, here && below && (guarded || !Hand.Stands(turn)));
        }

        bool Quiet()
        {
            foreach (GuardPost post in _guards)
            {
                foreach (Enemy guest in post.Alive)
                {
                    if (guest != null && !guest.IsDead)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>Where somebody is who can only be seen in the water: their light above. With nothing left to do there it shows them the way out.</summary>
        void Outlines(float dt, bool idle)
        {
            _idle = idle ? _idle + dt : 0f;
            float shows = _idle - ShowsAfter, hop = shows < 0f ? 1f : Mathf.Repeat(shows, ShowsEvery) / HopTime;
            PlayerController under = null;
            for (int i = 0; i < _outlines.Length; i++)
            {
                _flares[i] = Mathf.MoveTowards(_flares[i], 0f, dt / 0.8f);
                PlayerController player = i < _joinManager.Players.Count ? _joinManager.Players[i] : null;
                bool below = player != null && Turns.Below == i;
                if (player == null || !below && _flares[i] <= 0f)
                {
                    _outlines[i].enabled = false;
                    continue;
                }

                under = below ? player : under;
                float high = below && hop < 1f ? 4f * HopHigh * hop * (1f - hop) : 0f;
                _outlines[i].transform.SetPositionAndRotation(player.transform.position + Vector3.up * high, player.transform.rotation);
                _outlines[i].transform.localScale = Vector3.one * (1.12f + 0.5f * _flares[i]);
                float shown = (below ? 0.95f + 0.1f * Mathf.Sin(Time.time * 2.6f) : 0f) + 2f * _flares[i];
                KeeperLight.Shine(_outlines[i], _block, Color.Lerp(player.Color, KeeperLight.Violet, 0.25f), KeeperLight.Pale, shown);
            }

            if (under != null && shows >= 0f)
            {
                if (hop < 1f)
                {
                    _hopped = true;
                }
                else if (_hopped)
                {
                    // It comes down hard, and the water gives.
                    _hopped = false;
                    Vector3 at = under.transform.position;
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.08f, Vector3.up, Pale, Color.white, 16, 4.5f, 0.12f);
                    SoundPlayer.PlayCue(lib => lib.Surge, volume: 0.3f, pitchJitter: 0.05f, cooldown: 0.2f, worldPos: at);
                }

                _sign ??= MoveSign.Create(transform);
                PadInHand pad = HudCorner.InHand(under.InputSource);
                _sign.PadOf = under.PlayerIndex;
                _sign.Show(PlayerAbility.PlungingSmash, !pad, pad);
            }
            else if (_sign != null && _sign.Shown.HasValue)
            {
                _sign.Hide();
            }
        }
    }
}
