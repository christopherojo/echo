using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The third root's job (<see cref="ClutchedHand"/>, <see cref="MirrorWell"/>): one of the two goes into the water and brings down
    /// the pillars that stand only there; above, the finger that held one lets go, and the other breaks the ring under it.
    /// Whoever is in the water keeps standing on the same floor. Only the mirror sees them, and only for them the pillars and gates are there.
    /// </summary>
    public sealed class CapitalHand : MonoBehaviour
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

        [Tooltip("Who comes: at first, after the first finger, after the third.")]
        [SerializeField] GuardPost[] _guards = Array.Empty<GuardPost>();
        [SerializeField] Material _debrisMaterial;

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
        float _sunk;

        public ClutchedHand Hand => _hand ??= new ClutchedHand(_config);
        public MirrorWell Turns => _turns ??= new MirrorWell(_config.TurnTime);
        public Vector3 Well => _well;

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
            foreach (HandPart part in _pillars)
            {
                part.Present(false, 100f);
            }

            foreach (HandPart part in _rings)
            {
                part.Present(false, 100f);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            Hand.Tick(dt);
            foreach (PlayerController player in _joinManager.Players)
            {
                Step(player);
            }

            Pass();
            Present(dt);
        }

        void OnDisable()
        {
            foreach (PlayerController player in new List<PlayerController>(_wet.Keys))
            {
                Show(player, false);
            }
        }

        // ---- Into the water and out of it ------------------------------------------------------------------------------

        void Step(PlayerController player)
        {
            Vector3 off = player.transform.position - _well;
            float far = new Vector2(off.x, off.z).magnitude;
            bool inside = !Hand.IsOpen && !player.IsDead && far < _radius && Mathf.Abs(off.y) < 1.2f;
            if (Turns.Step(player.PlayerIndex, inside, Time.deltaTime))
            {
                Splash(player.transform.position);
            }

            if (Turns.Below == player.PlayerIndex && (player.IsDead || far > _far || Hand.IsOpen))
            {
                Turns.Rise();
                Splash(player.transform.position);
            }

            bool below = Turns.Below == player.PlayerIndex;
            if (below != _wet.ContainsKey(player))
            {
                Show(player, below);
            }
        }

        /// <summary>Only the mirror sees whoever is in the water.</summary>
        void Show(PlayerController player, bool below)
        {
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
            if (!(inTheWater ? Hand.StrikePillar(index) : Hand.StrikeRing(index)))
            {
                return false;
            }

            Vector3 at = part.Heart;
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
                SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.9f, pitchJitter: 0.06f, cooldown: 0.05f, worldPos: at);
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
            }

            if (Hand.IsOpen)
            {
                SoundPlayer.PlayCue(lib => lib.RootTear, volume: 1f, pitchJitter: 0f, cooldown: 0.2f);
                _isle.LoosenNext();
            }
            else if (finger == 0 || finger == 2)
            {
                GuardPost post = _guards[finger == 0 ? 1 : 2];
                post.Call();
            }
        }

        // ---- What one sees ---------------------------------------------------------------------------------------------

        void Present(float dt)
        {
            bool alone = _joinManager.Players.Count < 2;
            for (int i = 0; i < _pillars.Length; i++)
            {
                bool stands = Hand.Stands(i);
                _pillars[i].Present(stands && i == Hand.Turn && !Hand.IsOpen, dt);
                _rings[i].Present(Hand.IsBare(i), dt);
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

                float curl = Hand.Curl(i);
                Vector3 across = _fingers[i].position - _well;
                across.y = 0f;
                float bend = Mathf.SmoothStep(0f, 1f, curl) + 0.06f * Mathf.Sin(Mathf.Min(1f, curl) * Mathf.PI * 3f) * (1f - curl);
                _fingers[i].rotation = Quaternion.AngleAxis(_lift * bend, Vector3.Cross(Vector3.up, across.normalized)) * _rest[i];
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
    }
}
