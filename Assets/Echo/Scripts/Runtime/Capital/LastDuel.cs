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
    /// They want different things. The crown leaves its stand and hangs over the hall, whole; the camera looks at the two, each with their side
    /// behind them; a border of light closes round them, and they fight (<see cref="DuelBout"/>). Both begin with the same: all their health, one
    /// flask, every echo. Whoever loses goes the way of every echo and is gone (<see cref="WhoIsLeft"/>). After the players' own movement, so that
    /// a frame's blows are all in.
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
            Over,
        }

        /// <summary>The crown trembles for so long, and then needs so long to its place over the hall, or back (s). The two are taken into the hall unseen after so long (s).</summary>
        const float Trembles = 1.15f, Flies = 1.6f, Unseen = 1.5f;

        /// <summary>It hangs so high over the middle of the floor (m), and so large (times itself). On its way it rises so much higher, over the camera (m).</summary>
        const float Above = 5f, Small = 0.6f, Arc = 6f;

        /// <summary>Whoever has lost lies there for so long before they begin to flicker (s).</summary>
        const float Lies = 0.7f;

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

        [Header("Where the camera looks from: at the crown, and at the two")]
        [SerializeField] Vector3 _crownFrom;
        [SerializeField] Vector3 _twoFrom;
        [SerializeField] Vector3 _twoAt;

        readonly DuelBody[] _bodies = new DuelBody[2];
        readonly int[] _flasks = new int[2];
        readonly float[] _drank = new float[2];
        readonly List<Renderer> _parts = new List<Renderer>();
        readonly List<Material[]> _looks = new List<Material[]>();
        readonly List<PlayerController> _held = new List<PlayerController>();
        DuelBout _bout;
        DuelRing _ring;
        DuelBars _bars;
        Vector3 _stands;
        Quaternion _stood;
        Vector3 _whole;
        float _time;
        float _ended;
        float _way;
        int _west;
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

        /// <summary>Seat of whoever has won, -1 before.</summary>
        public int Winner => _bout != null ? _bout.Winner : -1;

        /// <param name="west">Seat of whoever fights for the throne.</param>
        public void Begin(int west)
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            _west = west;
            _bout = new DuelBout(_config);
            _time = _ended = _way = 0f;
            _placed = _asEcho = _gone = false;
            WhoIsLeft.Only = 0;
            Now = Part.Rises;
            _stands = _crown.position;
            _stood = _crown.rotation;
            _whole = _crown.localScale;

            // What they do to each other here is nobody's to count.
            StageStats.Unbind(_joinManager.Stats);
            _statsAway = true;
            Color throne = players[west].Color, tree = players[1 - west].Color;
            _ring = DuelRing.Create(transform, _light, _middle, _config.DuelRadius, throne, tree);
            _bars = DuelBars.Create(transform, throne, tree);
            _scene.Begin(_config.RiseTime + _config.FacingTime, new ToldScene.Shot(0f, _crownFrom, _stands + Vector3.up * 0.2f, 38f),
                new ToldScene.Shot(_config.RiseTime - 0.3f, _twoFrom, _twoAt, 46f));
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
                case Part.Rises:
                    Rise(players);
                    break;
                case Part.Fights:
                    Fight(players, dt);
                    break;
                case Part.Falls:
                    Fall(players, dt);
                    break;
            }

            Crown(dt);
            _ring.Tick(Now == Part.Fights, players, dt);
            bool barsStay = _placed && (Now == Part.Rises || Now == Part.Fights || Now == Part.Falls && !_gone);
            _bars.Show(barsStay, _bout.Left(_west), _bout.Left(1 - _west), !_bout.IsOver ? -1 : _bout.Winner == _west ? 0 : 1, dt);
        }

        // ---- The crown leaves its stand -------------------------------------------------------------------------------------

        void Rise(IReadOnlyList<PlayerController> players)
        {
            // Somebody was in a hurry: then all of it happens at once.
            bool looks = _scene.Holds && !_scene.WasSkipped;
            if (!_placed && (_time > Unseen || !looks))
            {
                _placed = true;
                for (int i = 0; i < players.Count && i < 2; i++)
                {
                    MakeReady(players[i]);
                    Put(players[i], i);
                }
            }

            _bout.Settle(0f);
            if (_bout.IsOver)
            {
                End(players);
                return;
            }

            if (_scene.Holds || !_placed)
            {
                return;
            }

            for (int i = 0; i < 2; i++)
            {
                _bodies[i] = DuelBody.Give(players[i], i, players[1 - i], _bout, _config);
                Count(players[i], i);
            }

            Now = Part.Fights;
            CameraShake.Add(0.3f);
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _middle);
            SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _middle);
        }

        /// <summary>Nobody has an advantage from the way here: all their health, one flask, every echo.</summary>
        void MakeReady(PlayerController player)
        {
            if (player.IsDead)
            {
                player.ForceReviveFull();
            }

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

        /// <summary>It trembles, rises, and hangs over them while they fight for it; then it goes back to where it stood.</summary>
        void Crown(float dt)
        {
            if (Now == Part.Over)
            {
                return;
            }

            bool up = Now == Part.Rises || Now == Part.Fights;
            if (up && _time < Trembles)
            {
                float t = _time / Trembles;
                _crown.position = _stands + new Vector3(Mathf.Sin(_time * 71f), Mathf.Sin(_time * 53f), Mathf.Sin(_time * 61f)) * (0.05f * t * t);
                return;
            }

            if (up && _way <= 0f)
            {
                SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _stands);
            }

            // It goes back only once whoever lost is gone.
            if (up || _gone)
            {
                _way = Mathf.MoveTowards(_way, up ? 1f : 0f, dt / Flies);
            }

            float way = Mathf.SmoothStep(0f, 1f, _way);
            Vector3 hangs = _middle + Vector3.up * (Above + 0.1f * Mathf.Sin(_time * 1.6f));
            _crown.position = Vector3.Lerp(_stands, hangs, way) + Vector3.up * (Arc * Mathf.Sin(way * Mathf.PI));
            _crown.rotation = Quaternion.AngleAxis((360f + 20f * _time) * way, Vector3.up) * _stood;
            _crown.localScale = _whole * Mathf.Lerp(1f, Small, way);
        }

        /// <summary>Face to face, each on the side of what they fight for.</summary>
        void Put(PlayerController player, int seat)
        {
            float side = seat == _west ? -1f : 1f;
            player.PlaceAt(_middle + Vector3.right * (side * _config.DuelApart * 0.5f));
            player.transform.rotation = Quaternion.LookRotation(Vector3.right * -side);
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
                // Both are down: all of it once more, from the beginning.
                for (int i = 0; i < players.Count && i < 2; i++)
                {
                    MakeReady(players[i]);
                    Count(players[i], i);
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

        void End(IReadOnlyList<PlayerController> players)
        {
            Now = Part.Falls;
            _ended = 0f;
            TakeBodies();
            if (players.Count < 2)
            {
                // Whoever lost has left the game: nobody dies of that.
                _gone = true;
                return;
            }

            PlayerController down = players[1 - _bout.Winner];
            WhoIsLeft.Only = _bout.Winner + 1;
            down.Drain(down.Life.Health.Max * 100f);
            if (!down.IsDead)
            {
                // Nothing hurts them, by the settings or a cheat. Here it is over all the same.
                down.CutShort();
                down.Life.TakeFallDamage(down.Life.Health.Max * 100f);
            }

            // Nobody can help them up, and nothing brings them back.
            down.enabled = false;
            if (down.TryGetComponent(out EchoCaster caster) && caster.Ghost != null)
            {
                caster.Ghost.Dismiss();
                caster.enabled = false;
            }

            foreach (Renderer part in down.GetComponentsInChildren<Renderer>())
            {
                if (part is MeshRenderer || part is SkinnedMeshRenderer)
                {
                    _parts.Add(part);
                    _looks.Add(part.sharedMaterials);
                }
            }

            CameraShake.Add(0.6f);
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
        /// Whoever lost lies there. Then they flicker as every echo does at its end, more and more, and burst: they were one as well. The winner can
        /// only stand and see it.
        /// </summary>
        void Fall(IReadOnlyList<PlayerController> players, float dt)
        {
            _ended += dt;
            foreach (PlayerController player in players)
            {
                Hold(player, Vector2.zero);
            }

            if (!_gone && players.Count > 1)
            {
                float t = Mathf.Clamp01((_ended - Lies) / Mathf.Max(0.1f, _config.DuelBursts - Lies));
                Dress(t > 0.92f || t > 0f && Mathf.PerlinNoise(_ended * 17f, 0.3f) < 0.2f + 0.7f * t);
                if (t >= 1f)
                {
                    Burst(players[1 - _bout.Winner]);
                }

                return;
            }

            _gone = true;
            if (_way <= 0f)
            {
                _crown.SetPositionAndRotation(_stands, _stood);
                _crown.localScale = _whole;
                SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _stands);
                CountAgain();
                Now = Part.Over;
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
            _gone = true;
            Vector3 at = loser.transform.position + Vector3.up * 0.5f;
            foreach (Renderer part in loser.GetComponentsInChildren<Renderer>(true))
            {
                part.enabled = false;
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
