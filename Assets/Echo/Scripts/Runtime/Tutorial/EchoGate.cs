using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// A grate that asks for the echo: a disc for it, under a diamond, and one for the living, under a sword
    /// (<see cref="BlowMark"/>), too far apart for one blade. A disc that takes its blow rings and lights its eye in the grate in the
    /// striker's colour, then slowly goes out. Whoever makes
    /// both ring at once sees their own bolt fall; with the last bolt the grate sinks.
    /// </summary>
    public sealed class EchoGate : MonoBehaviour, IStageWork, IRiddle
    {
        const float SinkTime = 1.1f;
        const float SinkDepth = 2.5f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        const float MarksHigh = 1.15f, MarkSize = 0.85f;

        /// <summary>Of a disc that is silent: nobody's colour.</summary>
        static readonly Color Silent = new Color(0.95f, 0.9f, 0.78f);

        [SerializeField] TutorialConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("The echo's, then the living one's; each hangs in a holder of its own that sways.")]
        [SerializeField] Renderer[] _discs = new Renderer[2];

        [Tooltip("Their eyes in the grate, in the same order.")]
        [SerializeField] Renderer[] _eyes = new Renderer[2];
        [SerializeField] Transform _grate;
        [SerializeField] Collider _blocker;

        [Tooltip("One for each player, across the grate.")]
        [SerializeField] LessonBolts _bolts;

        [Tooltip("Between the two discs, looking at them: where the remembered guard shows it.")]
        [SerializeField] Transform _lesson;

        readonly float[] _struck = new float[2];
        readonly float[] _refused = new float[2];
        readonly int[] _struckBy = { PupilParts.Nobody, PupilParts.Nobody };
        readonly BlowMark[] _marks = new BlowMark[2];
        readonly List<int> _players = new List<int>(PlayerDeviceRoster.MaxPlayers);
        Predicate<int> _hasDone;
        EchoGateState _state;
        MaterialPropertyBlock _block;
        float _sunk;

        public EchoGateState State => _state ??= new EchoGateState(_config != null ? _config.EchoGateWindow : 1.6f);
        public bool IsOpen => State.IsOpen;
        public Transform Lesson => _lesson;

        /// <summary>When a living blade or an echo last met one of them (scaled time); long ago until then.</summary>
        public float LastStruck { get; private set; } = float.NegativeInfinity;

        public Vector3 DiscAt(int disc) => _discs[disc].transform.parent.position;

        public LessonBolts Bolts => _bolts;

        public int Done => IsOpen ? 1 : 0;

        public void SetDone(int done)
        {
            State.Finish();
            _blocker.enabled = false;
            _sunk = 1f;
            _grate.gameObject.SetActive(false);
            if (_bolts != null)
            {
                _bolts.BeGone();
            }
        }

        public bool IsSolved => IsOpen;
        public Vector3 Place => transform.position;

        /// <summary>Both eyes light up, and the grate sinks.</summary>
        public void Solve()
        {
            if (!IsOpen)
            {
                State.Finish();
                Open();
            }
        }

        /// <param name="player">Whose blade or echo it was.</param>
        public void Strike(int disc, bool byEcho, int player = PupilParts.Nobody)
        {
            if (IsOpen)
            {
                return;
            }

            LastStruck = Time.time;
            if (!State.Strike(disc, byEcho, player))
            {
                // The wrong hand: a dull knock, and it sways.
                _refused[disc] = 1f;
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.45f, pitchJitter: 0.04f, worldPos: DiscAt(disc));
                return;
            }

            _struckBy[disc] = player;
            Ring(disc, 1f);
            if (IsOpen)
            {
                Open();
            }
        }

        void Open()
        {
            CameraShake.Add(0.3f);
            SoundPlayer.PlayCue(lib => lib.Winch, worldPos: _grate.position);
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, worldPos: _grate.position);
            _blocker.enabled = false;
        }

        void PresentBolts(float deltaTime)
        {
            _players.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null)
                {
                    _players.Add(player.PlayerIndex);
                }
            }

            if (State.SetPupils(_players))
            {
                Open();
            }

            _hasDone ??= State.HasDone;
            if (_bolts != null)
            {
                _bolts.Present(_players, _hasDone, deltaTime);
            }
        }

        /// <summary>A disc rings in the colour of whoever struck it, so that one sees whose it is.</summary>
        Color LightOf(int disc, float ringing)
        {
            return _struckBy[disc] < 0 || ringing <= 0f ? Silent : Color.Lerp(Silent, CloakColours.For(_struckBy[disc]), 0.8f);
        }

        /// <summary>The remembered guard's blow, or his echo's: it shows what the disc does, and opens nothing.</summary>
        public void Remember(int disc, bool byEcho)
        {
            if (IsOpen)
            {
                return;
            }

            if (EchoGateState.Takes(disc, byEcho))
            {
                Ring(disc, 0.4f);
            }
            else
            {
                _refused[disc] = 1f;
            }
        }

        void Ring(int disc, float loud)
        {
            _struck[disc] = 1f;
            Vector3 at = DiscAt(disc);
            if (disc == EchoGateState.Echoed)
            {
                SoundPlayer.PlayCue(lib => lib.BellWest, volume: loud, pitchJitter: 0f, worldPos: at);
            }
            else
            {
                SoundPlayer.PlayCue(lib => lib.BellEast, volume: loud, pitchJitter: 0f, worldPos: at);
            }

            int count = Mathf.RoundToInt(6f + 14f * loud);
            ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, -transform.forward + Vector3.up * 0.4f, LightOf(disc, 1f), Color.white, count, 4f, 0.1f);
        }

        void Update()
        {
            float delta = Time.deltaTime;
            State.Tick(delta);
            if (_joinManager != null)
            {
                PresentBolts(delta);
            }

            _block ??= new MaterialPropertyBlock();
            for (int i = 0; i < _discs.Length; i++)
            {
                _struck[i] = Mathf.MoveTowards(_struck[i], 0f, delta * 1.8f);
                _refused[i] = Mathf.MoveTowards(_refused[i], 0f, delta * 2.6f);
                float ringing = State.Ringing(i);
                float breath = 0.65f + 0.12f * Mathf.Sin(Time.time * 2.2f + i * 1.6f);
                float bright = Mathf.Max(breath, Mathf.Max(ringing > 0f ? 0.8f + 1.2f * ringing : 0f, 2.4f * _struck[i]));
                Shine(_discs[i], LightOf(i, ringing), bright * (1f - 0.6f * _refused[i]));
                float sway = _struck[i] + _refused[i];
                _discs[i].transform.parent.localRotation = Quaternion.Euler(Mathf.Sin(sway * 30f) * 9f * sway, 0f, 0f);
                Shine(_eyes[i], LightOf(i, ringing), ringing > 0f ? 0.7f + 1.5f * ringing : 0.04f);
                _marks[i] ??= new BlowMark(_discs[i].transform.parent.parent, MarkSize);
                _marks[i].Tick(delta, !IsOpen, DiscAt(i) + Vector3.up * MarksHigh, i == EchoGateState.Echoed, BlowMark.Of(_struckBy[i], ringing), IsOpen ? 0f : ringing);
            }

            if (IsOpen && _sunk < 1f)
            {
                _sunk = Mathf.MoveTowards(_sunk, 1f, delta / SinkTime);
                _grate.localPosition = Vector3.down * (SinkDepth * _sunk * _sunk);
                if (_sunk >= 1f)
                {
                    _grate.gameObject.SetActive(false);
                }
            }
        }

        void Shine(Renderer one, Color color, float strength)
        {
            _block.SetColor(BaseColorId, color);
            _block.SetFloat(StrengthId, strength);
            one.SetPropertyBlock(_block);
        }
    }
}
