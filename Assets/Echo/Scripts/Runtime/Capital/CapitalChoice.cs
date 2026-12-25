using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The last thing they do (<see cref="LastChoice"/>): the throne on one side, the young tree on the other. Nothing says so, but both
    /// answer whoever comes near. If the two want different things, they fight for it.
    /// </summary>
    public sealed class CapitalChoice : MonoBehaviour
    {
        const int RingPoints = 48;
        const float RingRadius = 1.15f;

        static readonly Color Gold = new Color(1f, 0.82f, 0.4f), Morning = new Color(0.82f, 1f, 0.72f), Violet = new Color(0.7f, 0.48f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalConfig _config;
        [SerializeField] StageTravelConfig _travel;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _ringMaterial;

        [Header("Hold on, let go")]
        [SerializeField] Transform[] _places = Array.Empty<Transform>();
        [SerializeField] ParticleSystem[] _breath = Array.Empty<ParticleSystem>();
        [SerializeField] Light[] _lights = Array.Empty<Light>();
        [SerializeField] float _radius = 4f;

        [Tooltip("Breaks when they want different things.")]
        [SerializeField] GameObject _crown;

        readonly List<LineRenderer> _rings = new List<LineRenderer>();
        readonly List<DuelBody> _bodies = new List<DuelBody>();
        readonly Vector3[] _points = new Vector3[RingPoints + 1];
        LastChoice _choice;
        float _since;
        int _loser = -1;
        bool _gone;

        /// <summary>Null until it is open.</summary>
        public LastChoice Choice => _choice;
        public bool IsDuel => _bodies.Count > 0;
        public Vector3 PlaceOf(Side side) => _places[(int)side - 1].position;

        /// <summary>Which story page tells an ending.</summary>
        public static string PageOf(Side ending) => ending == Side.HoldOn ? "EndHoldOn" : "EndLetGo";

        public void Open()
        {
            _choice ??= new LastChoice(_config, _joinManager.Players.Count);
        }

        void Awake()
        {
            for (int i = 0; i < _breath.Length; i++)
            {
                _lights[i].intensity = 0f;
            }
        }

        void Update()
        {
            if (_choice == null || _gone || GamePause.IsPaused)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            if (!_choice.IsMade)
            {
                if (_rings.Count != players.Count)
                {
                    // Somebody has come or gone: they think it over once more.
                    _choice = new LastChoice(_config, players.Count);
                    Rings(players);
                }

                Stand(players);
                return;
            }

            _since += Time.deltaTime;
            Answer(_choice.Ending == Side.None ? 0.2f : 1f, _choice.Ending);
            if (_choice.Ending == Side.None)
            {
                Duel(players);
                return;
            }

            if (_loser >= 0 && _since > _config.DuelRise && players[_loser].IsDead)
            {
                players[_loser].GetUp();
            }

            if (_since > (_loser >= 0 ? _config.DuelRise + _config.EndAfter : _config.EndAfter))
            {
                _gone = true;
                foreach (LineRenderer ring in _rings)
                {
                    ring.enabled = false;
                }

                StageTravel.Begin(_travel, _joinManager, Menus.SceneNames.MainMenu, PartyHandoff.Current?.Shards ?? 0, ending: PageOf(_choice.Ending));
            }
        }

        // ---- Choosing ----------------------------------------------------------------------------------------------------

        void Stand(IReadOnlyList<PlayerController> players)
        {
            float most = 0f;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                Side was = _choice.Of(i), side = player.IsDead ? Side.None : SideAt(player.transform.position);
                _choice.Stand(i, side, Time.deltaTime);
                if (side != was && side != Side.None)
                {
                    SoundPlayer.PlayCue(lib => side == Side.HoldOn ? lib.BellWest : lib.BellEast, volume: 0.4f, pitchJitter: 0f, cooldown: 0.2f, worldPos: player.transform.position);
                }

                Draw(_rings[i], player, side == Side.None ? 0f : _choice.Share(i));
                most = Mathf.Max(most, _choice.Share(i));
            }

            for (int i = 0; i < _places.Length; i++)
            {
                float share = 0f;
                for (int p = 0; p < players.Count; p++)
                {
                    share = Mathf.Max(share, _choice.Of(p) == (Side)(i + 1) ? _choice.Share(p) : 0f);
                }

                Breathe(i, 0.25f + 0.75f * share);
            }

            if (_choice.IsMade)
            {
                _since = 0f;
                if (_choice.Divides)
                {
                    Break(players);
                }
                else
                {
                    CameraShake.Add(0.25f);
                    SoundPlayer.PlayCue(lib => lib.Reform, volume: 1f, pitchJitter: 0f, cooldown: 0.1f);
                }
            }
        }

        Side SideAt(Vector3 at)
        {
            for (int i = 0; i < _places.Length; i++)
            {
                Vector3 off = at - _places[i].position;
                if (off.x * off.x + off.z * off.z < _radius * _radius && Mathf.Abs(off.y) < 2f)
                {
                    return (Side)(i + 1);
                }
            }

            return Side.None;
        }

        void Answer(float strength, Side side)
        {
            for (int i = 0; i < _places.Length; i++)
            {
                Breathe(i, side == Side.None ? strength : side == (Side)(i + 1) ? 1.6f : 0f);
            }
        }

        void Breathe(int place, float share)
        {
            ParticleSystem.EmissionModule emission = _breath[place].emission;
            emission.rateOverTimeMultiplier = 26f * share;
            _lights[place].intensity = Mathf.MoveTowards(_lights[place].intensity, 5f * share, Time.deltaTime * 6f);
        }

        // ---- The duel ----------------------------------------------------------------------------------------------------

        void Break(IReadOnlyList<PlayerController> players)
        {
            Vector3 at = _crown != null ? _crown.transform.position + Vector3.up : transform.position;
            for (int i = 0; i < 10; i++)
            {
                Vector3 out_ = Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward;
                ShardBurst.Spawn(_debrisMaterial, at + out_ * 1.4f, out_ + Vector3.up, Gold, Violet, 9, 8f, 0.26f);
            }

            if (_crown != null)
            {
                _crown.SetActive(false);
            }

            CameraShake.Add(0.8f);
            SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 1f, pitchJitter: 0f, cooldown: 0.1f);
            for (int i = 0; i < players.Count; i++)
            {
                players[i].Life.Health.Restore();
                Draw(_rings[i], players[i], 0f);
            }

            _bodies.Add(DuelBody.Give(players[0], players[1], _config));
            _bodies.Add(DuelBody.Give(players[1], players[0], _config));
        }

        void Duel(IReadOnlyList<PlayerController> players)
        {
            int down = players.Count < 2 ? 1 : players[0].IsDead ? 0 : players[1].IsDead ? 1 : -1;
            if (down < 0)
            {
                return;
            }

            _choice.Win(1 - down);
            _loser = players.Count < 2 ? -1 : down;
            _since = 0f;
            CameraShake.Add(0.5f);
            SoundPlayer.PlayCue(lib => lib.Reform, volume: 1f, pitchJitter: 0f, cooldown: 0.1f);
            Calm();
        }

        void Calm()
        {
            foreach (DuelBody body in _bodies)
            {
                if (body != null)
                {
                    Destroy(body);
                }
            }

            _bodies.Clear();
        }

        void OnDisable() => Calm();

        // ---- The rings of light --------------------------------------------------------------------------------------------

        void Rings(IReadOnlyList<PlayerController> players)
        {
            foreach (LineRenderer ring in _rings)
            {
                Destroy(ring.gameObject);
            }

            _rings.Clear();
            foreach (PlayerController player in players)
            {
                var ring = new GameObject("Ring of Light").AddComponent<LineRenderer>();
                ring.transform.SetParent(transform, false);
                ring.sharedMaterial = _ringMaterial;
                ring.startWidth = ring.endWidth = 0.16f;
                ring.alignment = LineAlignment.View;
                ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ring.numCapVertices = 3;
                ring.startColor = ring.endColor = Color.Lerp(player.Color, Color.white, 0.35f);
                ring.enabled = false;
                _rings.Add(ring);
            }
        }

        void Draw(LineRenderer ring, PlayerController player, float share)
        {
            ring.enabled = share > 0.01f;
            if (!ring.enabled)
            {
                return;
            }

            int count = Mathf.Max(2, Mathf.CeilToInt(RingPoints * share) + 1);
            for (int i = 0; i < count; i++)
            {
                float angle = 2f * Mathf.PI * share * i / (count - 1);
                _points[i] = player.transform.position + new Vector3(Mathf.Sin(angle) * RingRadius, 0.12f, Mathf.Cos(angle) * RingRadius);
            }

            ring.positionCount = count;
            ring.SetPositions(_points);
        }
    }
}
