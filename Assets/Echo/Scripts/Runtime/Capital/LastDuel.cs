using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// They want different things. The crown breaks, a half of it for each; the camera looks at the two, each with their side behind them; a
    /// border of light closes round them, and they fight (<see cref="DuelBout"/>). Whoever wins helps the other one up. After the players' own
    /// movement, so that a frame's blows are all in.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class LastDuel : MonoBehaviour
    {
        public enum Part
        {
            None,
            Breaks,
            Fights,
            Helps,
            Over,
        }

        /// <summary>The crown trembles until it breaks; the halves drift apart until they fly (s). The two are taken into the hall unseen after so long (s).</summary>
        const float Trembles = 1.15f, Drifts = 0.7f, Flies = 1.1f, Unseen = 1.5f;

        /// <summary>The halves over the two: so high, and so large (m, times the whole crown). They need so long to become whole again (s).</summary>
        const float Above = 2.75f, Small = 0.42f, Joins = 1.5f;

        static readonly Color Gold = new Color(1f, 0.82f, 0.4f), Violet = new Color(0.7f, 0.48f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalConfig _config;
        [SerializeField] ToldScene _scene;
        [SerializeField] Material _debrisMaterial;

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;

        [Tooltip("The whole crown on its stand, and its western and eastern half in the same place.")]
        [SerializeField] Transform _crown;
        [SerializeField] Transform[] _halves = Array.Empty<Transform>();

        [Tooltip("The middle of the floor they fight on.")]
        [SerializeField] Vector3 _middle;

        [Header("Where the camera looks from: at the crown, and at the two")]
        [SerializeField] Vector3 _crownFrom;
        [SerializeField] Vector3 _twoFrom;
        [SerializeField] Vector3 _twoAt;

        readonly DuelBody[] _bodies = new DuelBody[2];
        readonly int[] _flasks = new int[2];
        readonly float[] _drank = new float[2];
        readonly Vector3[] _from = new Vector3[2];
        readonly List<PlayerController> _held = new List<PlayerController>();
        DuelBout _bout;
        DuelRing _ring;
        DuelBars _bars;
        Vector3 _stands;
        Quaternion _stood;
        Vector3 _whole;
        float _time;
        float _helped;
        int _west;
        bool _broken;
        bool _placed;
        bool _statsAway;

        public Part Now { get; private set; }

        /// <summary>They can hurt each other.</summary>
        public bool IsFighting => Now == Part.Fights;
        public DuelBout Bout => _bout;
        public DuelBars Bars => _bars;
        public Vector3 Middle => _middle;

        /// <summary>Seat of whoever has won, -1 before.</summary>
        public int Winner => _bout != null ? _bout.Winner : -1;

        void Awake()
        {
            foreach (Transform half in _halves)
            {
                half.gameObject.SetActive(false);
            }
        }

        /// <param name="west">Seat of whoever fights for the throne.</param>
        public void Begin(int west)
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            _west = west;
            _bout = new DuelBout(_config);
            _time = _helped = 0f;
            _broken = _placed = false;
            Now = Part.Breaks;
            _stands = _crown.position;
            _stood = _crown.rotation;
            _whole = _crown.localScale;

            // What they do to each other here is nobody's to count.
            StageStats.Unbind(_joinManager.Stats);
            _statsAway = true;
            Color throne = players[west].Color, tree = players[1 - west].Color;
            _ring = DuelRing.Create(transform, _light, _middle, _config.DuelRadius, throne, tree);
            _bars = DuelBars.Create(transform, throne, tree);
            _scene.Begin(_config.BreakTime + _config.FacingTime, new ToldScene.Shot(0f, _crownFrom, _stands + Vector3.up * 0.2f, 38f),
                new ToldScene.Shot(_config.BreakTime - 0.3f, _twoFrom, _twoAt, 46f));
            SoundPlayer.PlayCue(lib => lib.StoneGrind, volume: 0.8f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _stands);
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
            if (players.Count < 2)
            {
                // Somebody has left. Whoever stays decides.
                _bout.Down(1);
            }

            switch (Now)
            {
                case Part.Breaks:
                    Break(players);
                    break;
                case Part.Fights:
                    Fight(players, dt);
                    break;
                case Part.Helps:
                    Help(players, dt);
                    break;
            }

            Halves(players, dt);
            _ring.Tick(Now == Part.Fights, players, dt);
            bool barsStay = _placed && (Now == Part.Breaks || Now == Part.Fights || Now == Part.Helps && _helped < 2.2f);
            _bars.Show(barsStay, _bout.Left(_west), _bout.Left(1 - _west), !_bout.IsOver ? -1 : _bout.Winner == _west ? 0 : 1, dt);
        }

        // ---- The crown breaks -----------------------------------------------------------------------------------------------

        void Break(IReadOnlyList<PlayerController> players)
        {
            // Somebody was in a hurry: then all of it happens at once.
            bool looks = _scene.Holds && !_scene.WasSkipped;
            if (!_broken)
            {
                float t = Mathf.Clamp01(_time / Trembles);
                _crown.position = _stands + new Vector3(Mathf.Sin(_time * 71f), Mathf.Sin(_time * 53f), Mathf.Sin(_time * 61f)) * (0.05f * t * t);
                if (t >= 1f || !looks)
                {
                    Crack();
                }
            }

            if (!_placed && (_time > Unseen || !looks))
            {
                _placed = true;
                for (int i = 0; i < players.Count && i < 2; i++)
                {
                    if (players[i].IsDead)
                    {
                        players[i].ForceReviveFull();
                    }

                    players[i].Life.Health.Restore();
                    Put(players[i], i);
                }
            }

            _bout.Settle(0f);
            if (_bout.IsOver)
            {
                if (!_broken)
                {
                    Crack();
                }

                End(players);
                return;
            }

            if (_scene.Holds || !_broken || !_placed)
            {
                return;
            }

            for (int i = 0; i < 2; i++)
            {
                _bodies[i] = DuelBody.Give(players[i], i, players[1 - i], _bout, _config);
                _flasks[i] = players[i].Flask?.Charges ?? 0;
                _drank[i] = 0f;
            }

            Now = Part.Fights;
            CameraShake.Add(0.3f);
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _middle);
            SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _middle);
        }

        void Crack()
        {
            _broken = true;
            _crown.position = _stands;
            _crown.gameObject.SetActive(false);
            for (int i = 0; i < _halves.Length; i++)
            {
                _halves[i].SetPositionAndRotation(_stands, _stood);
                _halves[i].localScale = _whole;
                _halves[i].gameObject.SetActive(true);
                _from[i] = _stands;
            }

            for (int i = 0; i < 8; i++)
            {
                Vector3 out_ = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                ShardBurst.Spawn(_debrisMaterial, _stands + out_ * 0.7f, out_ + Vector3.up, Gold, Violet, 7, 6f, 0.2f);
            }

            _time = Mathf.Max(_time, Trembles);
            CameraShake.Add(0.8f);
            SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _stands, duckAmbience: true);
        }

        /// <summary>Face to face, each on the side of what they fight for.</summary>
        void Put(PlayerController player, int seat)
        {
            float side = seat == _west ? -1f : 1f;
            player.PlaceAt(_middle + Vector3.right * (side * _config.DuelApart * 0.5f));
            player.transform.rotation = Quaternion.LookRotation(Vector3.right * -side);
        }

        void Halves(IReadOnlyList<PlayerController> players, float dt)
        {
            if (!_broken || Now == Part.Over)
            {
                return;
            }

            float since = _time - Trembles;
            for (int h = 0; h < _halves.Length; h++)
            {
                int seat = h == 0 ? _west : 1 - _west;
                Transform half = _halves[h];
                if (Now == Part.Helps)
                {
                    // It becomes whole again where it stood, whoever has won.
                    float back = Mathf.SmoothStep(0f, 1f, (_helped - 0.4f) / Joins);
                    half.position = Vector3.Lerp(_from[h], _stands, back) + Vector3.up * (2.2f * Mathf.Sin(back * Mathf.PI));
                    half.rotation = Quaternion.AngleAxis(360f * back, Vector3.up) * _stood;
                    half.localScale = _whole * Mathf.Lerp(Small, 1f, back);
                    continue;
                }

                Vector3 apart = _stands + new Vector3(h == 0 ? -0.75f : 0.75f, 0.35f, -0.2f) * Mathf.SmoothStep(0f, 1f, since / Drifts);
                bool has = _placed && seat < players.Count;
                float flies = has ? Mathf.SmoothStep(0f, 1f, (since - Drifts) / Flies) : 0f;
                Vector3 to = has ? players[seat].transform.position + Vector3.up * (Above + 0.08f * Mathf.Sin(_time * 2f + h)) : apart;
                Vector3 wants = Vector3.Lerp(apart, to, flies) + Vector3.up * (1.5f * Mathf.Sin(flies * Mathf.PI));
                half.position = flies >= 1f ? Vector3.Lerp(half.position, wants, 1f - Mathf.Exp(-10f * dt)) : wants;
                half.rotation = Quaternion.AngleAxis(flies * 360f + _time * 25f * flies, Vector3.up) * _stood;
                half.localScale = _whole * Mathf.Lerp(1f, Small, flies);
                _from[h] = half.position;
            }
        }

        // ---- The fight ------------------------------------------------------------------------------------------------------

        void Fight(IReadOnlyList<PlayerController> players, float dt)
        {
            for (int i = 0; i < players.Count && i < 2; i++)
            {
                if (players[i].IsDead)
                {
                    _bout.Down(i);
                    continue;
                }

                Drink(players[i], i, dt);
            }

            if (_bout.Settle(dt))
            {
                // Both in the same moment: up again, and the next blow decides.
                for (int i = 0; i < players.Count && i < 2; i++)
                {
                    players[i].ForceReviveFull();
                    Put(players[i], i);
                }
            }

            for (int i = 0; i < players.Count && i < 2; i++)
            {
                if (!players[i].IsDead)
                {
                    Health health = players[i].Life.Health;
                    health.Set(Mathf.Max(1f, _bout.Left(i) * health.Max));
                }
            }

            if (_bout.IsOver)
            {
                End(players);
            }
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

        void End(IReadOnlyList<PlayerController> players)
        {
            Now = Part.Helps;
            _helped = 0f;
            TakeBodies();
            int loser = 1 - _bout.Winner;
            if (loser < players.Count && !players[loser].IsDead)
            {
                PlayerController down = players[loser];
                down.Drain(down.Life.Health.Max * 100f);
                if (!down.IsDead)
                {
                    // Nothing hurts them, by the settings or a cheat; then they only stop.
                    down.CutShort();
                }
            }

            CameraShake.Add(0.6f);
            SoundPlayer.PlayCue(lib => lib.Reform, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, duckAmbience: true);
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

        /// <summary>The winner goes to the other one and kneels, as they always did for each other.</summary>
        void Help(IReadOnlyList<PlayerController> players, float dt)
        {
            _helped += dt;
            int winner = _bout.Winner, loser = 1 - winner;
            bool lies = loser < players.Count && players[loser].IsDead;
            foreach (PlayerController player in players)
            {
                Hold(player, Vector2.zero);
            }

            if (lies)
            {
                Vector3 way = players[loser].transform.position - players[winner].transform.position;
                way.y = 0f;
                if (_helped > 0.9f && way.magnitude > 1.35f)
                {
                    Hold(players[winner], Stick(way.normalized * 0.75f));
                }

                if (_helped > _config.DuelRise)
                {
                    players[loser].GetUp();
                }
            }

            bool whole = _helped > 0.4f + Joins;
            if (whole && !_crown.gameObject.activeSelf)
            {
                foreach (Transform half in _halves)
                {
                    half.gameObject.SetActive(false);
                }

                _crown.gameObject.SetActive(true);
                ShardBurst.Spawn(_debrisMaterial, _stands, Vector3.up, Gold, Color.white, 16, 4f, 0.14f);
                SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _stands);
            }

            if (whole && !lies)
            {
                CountAgain();
                Now = Part.Over;
            }
        }

        /// <summary>A way in the world as the stick would have to be pushed for it.</summary>
        static Vector2 Stick(Vector3 way)
        {
            Camera view = Camera.main;
            Vector3 seen = view != null ? Quaternion.Euler(0f, -view.transform.eulerAngles.y, 0f) * way : way;
            return new Vector2(seen.x, seen.z);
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

        void CountAgain()
        {
            if (_statsAway)
            {
                _statsAway = false;
                StageStats.Bind(_joinManager.Stats);
            }
        }

        void OnDisable()
        {
            TakeBodies();

            // Once it is over the way out leads them.
            if (Now != Part.Over)
            {
                foreach (PlayerController player in _held)
                {
                    if (player != null && player.InputSource != null)
                    {
                        player.InputSource.Scripted = null;
                    }
                }
            }

            _held.Clear();
        }
    }
}
