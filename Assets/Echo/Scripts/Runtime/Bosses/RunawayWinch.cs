using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Cablewright's winch in the wind: its cable has run loose and mows round the yard at the height of a knee. Whoever nails
    /// down a pin while they leap over it catches the line, and then the wind winds the rope bridge up. Both things he does in his
    /// fight, the line that mows and the pin that holds, are learned here. The rules are <see cref="WinchRiddle"/>.
    /// </summary>
    public sealed class RunawayWinch : MonoBehaviour, IStageWork, IRiddle
    {
        [SerializeField] LastSpanConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Its drum with the sails; the middle of it on the floor is this object's own place.")]
        [SerializeField] Transform _drum;
        [SerializeField] WrightPinBody[] _pins = new WrightPinBody[0];

        [Tooltip("Where the pins stand, on the floor. The third and the fourth are only there for more than two players.")]
        [SerializeField] Vector3[] _pinsAt = new Vector3[0];

        [Tooltip("Calls whoever has no echo, as long as the winch runs.")]
        [SerializeField] EchoSpring _spring;
        [SerializeField] Material _cableMaterial;
        [SerializeField] Material _debrisMaterial;

        // The coil's radius and height on the drum, a knee's height, and where the haul rope leaves the drum (m).
        const float Coil = 0.78f, CoilHeight = 0.8f, Knee = 0.42f, HeadHeight = 1.34f, Thick = 0.075f;

        // What is left of a line behind the pin that caught it (m).
        const float Rest = 1.3f;
        const int Steps = 26;
        static readonly Color Gold = new Color(1f, 0.84f, 0.45f), Dust = new Color(0.86f, 0.80f, 0.74f), DustShade = new Color(0.56f, 0.50f, 0.52f);

        readonly List<Vector3> _line = new List<Vector3>();
        WrightCable[] _lines;
        DustCloud _dust;
        float _tight, _jerk, _wound, _clock, _dustClock, _heard;

        public WinchRiddle Riddle { get; private set; }
        public IReadOnlyList<WrightPinBody> Pins => _pins;

        /// <summary>Times a line has struck somebody.</summary>
        public int Struck { get; private set; }

        /// <summary>How far the bridge has been wound up (0 to 1).</summary>
        public float Hauled => Riddle.Hauled;

        /// <summary>Where the bridge's rope leaves it.</summary>
        public Vector3 Head => transform.position + Vector3.up * HeadHeight;

        public int Done => Riddle.State == WinchState.Held ? 1 : 0;

        public void SetDone(int done)
        {
            if (done > 0)
            {
                Finish();
            }
        }

        public bool IsSolved => Riddle.State == WinchState.Held;
        public Vector3 Place => transform.position;

        /// <summary>Its lines catch on their pins, and it winds the bridge up.</summary>
        public void Solve()
        {
            if (!IsSolved)
            {
                Riddle.Hold();
                Catch();
            }
        }

        /// <summary>Held at once: somebody is over the bridge already.</summary>
        public void Finish()
        {
            Riddle.Finish();
            _tight = 1f;
        }

        void Awake()
        {
            Riddle = new WinchRiddle(_config, System.Array.ConvertAll(_pinsAt, at => Flat(at - transform.position)));
            _lines = new WrightCable[WinchRiddle.MostLines];
            for (int i = 0; i < _lines.Length; i++)
            {
                _lines[i] = new WrightCable(transform, $"Line {i + 1}", _cableMaterial, Thick);
            }

            _dust = new DustCloud(transform, _debrisMaterial, Dust, DustShade);
        }

        void Start()
        {
            for (int i = 0; i < _pins.Length; i++)
            {
                int which = i;
                _pins[i].Own(hit => Hammered(which, hit));
            }

            if (_spring != null)
            {
                _spring.Needed = player => Riddle.State != WinchState.Held && Mathf.Abs(player.transform.position.y - transform.position.y) < 2f;
            }
        }

        void OnDestroy()
        {
            foreach (WrightCable line in _lines)
            {
                line.Destroy();
            }
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        bool Hammered(int which, HitInfo hit)
        {
            WrightPin pin = Riddle.Pins[which];
            if (pin.State != PinState.Stuck)
            {
                return false;
            }

            bool nailed = pin.Hammer(hit.IsHeavy ? 2 : 1);
            Vector3 at = _pins[which].Eye;
            BossSounds.Do(lib => nailed ? lib.WrightPinFast : lib.WrightPinBlow, at, 0.9f, nailed ? 1f : 0.85f + 0.4f * pin.Depth);
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up - hit.Direction * 0.4f, Gold, Color.white, nailed ? 26 : 6 + Mathf.RoundToInt(9f * pin.Depth), nailed ? 7f : 4f + 1.5f * pin.Depth, nailed ? 0.2f : 0.12f);
            CameraShake.Add(nailed ? 0.4f : 0.12f);
            return true;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            int here = 0, party = _joinManager.Players.Count;
            foreach (PlayerController player in _joinManager.Players)
            {
                here += player != null && !player.IsDead ? 1 : 0;
            }

            WinchState before = Riddle.State;
            Riddle.Tick(dt, here, party);
            Happen(before);
            Strike();
            Turn(dt);
            for (int i = 0; i < _pins.Length; i++)
            {
                _pins[i].Show(i < Riddle.PinsUp);
                if (i >= Riddle.PinsUp)
                {
                    continue;
                }

                Vector3 pull = transform.position - _pinsAt[i];
                pull.y = 0f;
                _pins[i].Stand(_pinsAt[i], pull.normalized, Riddle.Pins[i].Depth, Riddle.Pins[i].State == PinState.Stuck, dt);
                _pins[i].Tick(dt);
            }

            for (int i = 0; i < _lines.Length; i++)
            {
                Draw(i);
            }

            Stir(dt);
            Hum(dt);
        }

        /// <summary>The lines are heard as they go by, and creak while a pin holds them.</summary>
        void Hum(float dt)
        {
            _heard -= dt;
            if (_heard > 0f || Riddle.State == WinchState.Held)
            {
                return;
            }

            bool spins = Riddle.State == WinchState.Spins;
            _heard = spins ? 0.46f : 0.5f;
            Vector3 at = On(0, _config.LineLength * 0.7f);
            BossSounds.Do(lib => spins ? lib.WrightHum : lib.WrightStrain, at, spins ? 0.75f : 1f, spins ? 0.9f : 1f);
        }

        void Happen(WinchState before)
        {
            foreach (int pin in Riddle.Wrenched)
            {
                Jar(pin, 0.45f);
            }

            foreach (int pin in Riddle.Torn)
            {
                Jar(pin, 1f);
                BossSounds.Do(lib => lib.WrightPinTorn, _pins[pin].Eye, 1f);
                ShardBurst.Spawn(_debrisMaterial, _pins[pin].Eye, Vector3.up, DustShade, Dust, 14, 5f, 0.16f);
                CameraShake.Add(0.3f);
            }

            foreach (int pin in Riddle.Caught)
            {
                _jerk = 1f;
                Jar(pin, 1f);
                BossSounds.Do(lib => lib.WrightTaut, _pins[pin].Eye, 1f);
                ShardBurst.Spawn(_debrisMaterial, _pins[pin].Eye, Vector3.up, Gold, Color.white, 18, 6f, 0.16f);
                CameraShake.Add(0.45f);
            }

            if (Riddle.State == WinchState.Held && before != WinchState.Held)
            {
                Catch();
            }
        }

        void Catch()
        {
            _jerk = 1f;
            BossSounds.Do(lib => lib.WrightWinch, transform.position, 1f);
            CameraShake.Add(0.35f);
        }

        void Jar(int pin, float hard)
        {
            Vector3 along = Vector3.Cross(Vector3.up, _pinsAt[pin] - transform.position).normalized;
            _pins[pin].Shake(-along);
            if (hard < 1f)
            {
                BossSounds.Do(lib => lib.WrightPinBlow, _pins[pin].Eye, 0.35f, 0.7f);
            }
        }

        void Strike()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 off = player.transform.position - transform.position;
                if (off.y < -1f || !Riddle.Strikes(player.PlayerIndex, Flat(off), off.y))
                {
                    continue;
                }

                // Along with the line, and outward.
                Vector3 outward = new Vector3(off.x, 0f, off.z).normalized;
                Vector3 way = (Vector3.Cross(outward, Vector3.up) + outward * 0.8f).normalized;
                Struck++;
                float health = player.Life.Health.Current;
                BossSounds.Do(lib => lib.WrightBlow, player.transform.position, 0.8f, 1.2f);
                player.ReceiveHit(new IncomingHit(Mathf.Clamp(health - 1f, 0f, _config.Damage), way, _config.Knockback, throws: true));
            }
        }

        void Turn(float dt)
        {
            bool held = Riddle.State == WinchState.Held;
            _tight = Mathf.MoveTowards(_tight, Riddle.State == WinchState.Spins ? 0f : 1f, dt / 0.12f);
            _jerk = Mathf.MoveTowards(_jerk, Riddle.State == WinchState.Strains ? 0.35f : 0f, 1.6f * dt);
            _clock += dt;
            // Held, the wind still turns it: now it takes the bridge's rope in.
            _wound = held ? 1080f * Mathf.SmoothStep(0f, 1f, Riddle.Hauled) : 0f;
            _drum.localRotation = Quaternion.Euler(0f, -(Riddle.Angle + _wound) + 5f * _jerk * Mathf.Sin(_clock * 55f), 0f);
        }

        /// <summary>A place on a line, so far from the middle of the drum.</summary>
        Vector3 On(int line, float away)
        {
            float angle = Riddle.LineAngle(line, away) * Mathf.Deg2Rad;
            float down = Mathf.SmoothStep(0f, 1f, (away - Coil) / 1.1f);
            float height = Mathf.Lerp(CoilHeight, Knee, down);
            // Its end drags over the stones.
            height = Mathf.Lerp(height, Thick, Mathf.SmoothStep(0f, 1f, (away - _config.LineLength + 1.1f) / 1.1f));
            for (int i = 0; i < Riddle.PinsUp; i++)
            {
                // It leaps over a pin that still stands.
                Vector2 place = Flat(_pinsAt[i] - transform.position);
                float turn = Mathf.DeltaAngle(WinchRiddle.AngleOf(place), angle * Mathf.Rad2Deg) / 7f, off = (away - place.magnitude) / 0.45f;
                height += 0.75f * (1f - _tight) * Mathf.Exp(-turn * turn - off * off);
            }

            height += 0.05f * _jerk * Mathf.Sin(_clock * 70f + away * 2f);
            return transform.position + new Vector3(Mathf.Cos(angle) * away, height, Mathf.Sin(angle) * away);
        }

        void Draw(int line)
        {
            float length = _config.LineLength * Riddle.Grown(line);
            if (length < Coil + 0.4f)
            {
                _lines[line].Hide();
                return;
            }

            int pin = PinOf(line);
            bool caught = Riddle.State != WinchState.Spins && pin >= 0 && Riddle.Pins[pin].State == PinState.Nailed;
            _line.Clear();
            if (!caught)
            {
                for (int i = 0; i <= Steps; i++)
                {
                    _line.Add(On(line, Mathf.Lerp(Coil, length, i / (float)Steps)));
                }

                _lines[line].Show(_line);
                return;
            }

            // Straight to the pin, and what is left of it has whipped round behind it.
            Vector3 eye = _pins[pin].Eye, from = On(line, Coil);
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps;
                Vector3 shake = Vector3.up * (0.05f * _jerk * Mathf.Sin(_clock * 70f + t * 9f) * Mathf.Sin(t * Mathf.PI));
                _line.Add(Vector3.Lerp(On(line, Mathf.Lerp(Coil, (Flat(eye - transform.position)).magnitude, t)), Vector3.Lerp(from, eye, t) + shake, _tight));
            }

            Vector3 outward = eye - from;
            outward.y = 0f;
            outward.Normalize();
            Vector3 on = Vector3.Cross(outward, Vector3.up);
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f;
                Vector3 at = eye + (outward * Mathf.Sin(t * 2.2f) * 0.6f + on * (1f - Mathf.Cos(t * 2.2f)) * 0.6f) * Rest * 0.7f;
                at.y = Mathf.Lerp(eye.y, transform.position.y + Thick, Mathf.SmoothStep(0f, 0.6f, t));
                _line.Add(at);
            }

            _lines[line].Show(_line);
        }

        /// <summary>The pin a line lies toward.</summary>
        int PinOf(int line)
        {
            for (int i = 0; i < Riddle.PinsUp; i++)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(WinchRiddle.AngleOf(Flat(_pinsAt[i] - transform.position)), Riddle.LineAngle(line, 0f))) < 30f)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>All along the lines, so that it is seen from far off how far they reach.</summary>
        void Stir(float dt)
        {
            _dustClock += dt;
            if (_dustClock < 0.05f)
            {
                return;
            }

            _dustClock = 0f;
            for (int line = 0; line < WinchRiddle.MostLines && Riddle.State == WinchState.Spins; line++)
            {
                float length = _config.LineLength * Riddle.Grown(line);
                for (int k = 0; k < 2 && length > 2f; k++)
                {
                    float away = k == 0 ? length : Random.Range(1.6f, length);
                    Vector3 at = On(line, away);
                    at.y = transform.position.y + 0.05f;
                    Vector3 back = Vector3.Cross(Vector3.up, at - transform.position).normalized;
                    _dust.Throw(at, at + back * Random.Range(0.3f, 0.9f) + Vector3.up * 0.14f, k == 0 ? 0.36f : 0.26f, 0.5f);
                }
            }

            for (int i = 0; i < Riddle.PinsUp && Riddle.State == WinchState.Strains; i++)
            {
                if (Riddle.Pins[i].State == PinState.Nailed)
                {
                    _dust.Scuff(_pinsAt[i], 0.35f, 2, 0.36f);
                }
            }
        }
    }
}
