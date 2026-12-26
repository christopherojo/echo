using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// The baker holds out bread to a guest who never came. The outline of that guest still stands there; somebody has to stand in it
    /// and keep still while the others keep the enemies off. The oven, the loaf and the outline show how far it is.
    /// </summary>
    public sealed class MarketHome : MonoBehaviour, IStageWork
    {
        static readonly int Deep = Shader.PropertyToID("_Deep"), Bright = Shader.PropertyToID("_Bright"), Fade = Shader.PropertyToID("_Fade");
        static readonly Color Lost = new Color(0.62f, 0.44f, 0.95f), LostBright = new Color(0.9f, 0.8f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] ValleyConfig _config;
        [SerializeField] ValleyMorning _morning;
        [SerializeField] int _home;
        [SerializeField] ValleyPerson _baker;

        [Tooltip("The outline of the guest, standing in their place.")]
        [SerializeField] Transform _guest;
        [SerializeField] Transform _loaf;
        [SerializeField] SmallLight _loafLight;
        [SerializeField] Transform _fire;
        [SerializeField] SmallLight _fireLight;

        [Tooltip("The first comes when somebody first stands there, the others by and by.")]
        [SerializeField] GuardPost[] _called = Array.Empty<GuardPost>();
        [SerializeField] Material _moteMaterial;

        [Tooltip("The ring where somebody has to stand still.")]
        [SerializeField] Material _ringMaterial;

        Renderer[] _outline;
        MaterialPropertyBlock _block;
        LightStream _steam;
        StandRing _ring;
        Vector3 _loafSize, _fireSize;
        float _sinceSteam;
        float _filled;
        int _came;
        float _given;

        public GuestWork Work { get; private set; }
        public Vector3 GuestPlace => _guest.position;

        void Awake()
        {
            Work = new GuestWork(_config);
            _outline = _guest.GetComponentsInChildren<Renderer>();
            _block = new MaterialPropertyBlock();
            _steam = new LightStream(transform, _moteMaterial, 60);
            _ring = new StandRing(transform, _ringMaterial, _config.GuestReach);
            _loafSize = _loaf.localScale;
            _fireSize = _fire.localScale;
        }

        public int Done => Work.Done ? 1 : 0;

        public void SetDone(int done)
        {
            Work.Finish();
            _came = _called.Length;
            _loaf.gameObject.SetActive(false);
            if (_baker != null)
            {
                _baker.BeGone();
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PlayerController guest = Work.Done ? null : Guest(players);
            bool done = Work.Done;
            Work.Tick(dt, guest != null, players.Count < 2);
            if (_baker != null)
            {
                _baker.Watches = guest != null ? guest.transform : null;
            }

            while (_came < _called.Length && Work.Share > _came * _config.SecondGroupAt)
            {
                _called[_came++].Call();
            }

            if (Work.Done && !done)
            {
                _ring.Burst(_guest.position);
                SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.6f, worldPos: _loaf.position);
                CameraShake.Add(0.12f);
                _given = _config.GiveTime;
                _morning.Rest(_home, _baker);
            }

            if (_given > 0f && (_given -= dt) <= 0f)
            {
                // Taken, by nobody one can see.
                _steam.Flow(_loaf.position, 0.2f, _loaf.position + Vector3.up * 2.6f, 0.7f, 1.4f, 22, new Color(1f, 0.82f, 0.5f), new Color(1f, 0.95f, 0.85f));
                _loaf.gameObject.SetActive(false);
            }

            Show(dt, guest);
        }

        /// <summary>Whoever stands in the guest's place and holds still.</summary>
        PlayerController Guest(IReadOnlyList<PlayerController> players)
        {
            foreach (PlayerController player in players)
            {
                Vector3 off = player.transform.position - _guest.position;
                if (!player.IsDead && !player.IsStunned && !player.IsAttacking && !player.IsRolling && Mathf.Abs(off.y) < 1f
                    && new Vector2(off.x, off.z).magnitude < _config.GuestReach)
                {
                    return player;
                }
            }

            return null;
        }

        void Show(float dt, PlayerController guest)
        {
            float share = Work.Share, now = Time.time;
            _ring.Tick(dt, !Work.Done, _guest.position, Work.Done ? 0f : share);

            // The outline takes on the colour of whoever fills it.
            _filled = Mathf.MoveTowards(_filled, guest != null ? 1f : 0f, dt * 4f);
            Color own = guest != null ? guest.Color : Lost;
            float seen = Work.Done ? 0f : Mathf.Lerp(0.55f + 0.2f * Mathf.Sin(now * 2.2f), 0.32f, _filled);
            foreach (Renderer part in _outline)
            {
                part.enabled = seen > 0.01f;
                part.GetPropertyBlock(_block);
                _block.SetColor(Deep, Color.Lerp(Lost, own, _filled));
                _block.SetColor(Bright, Color.Lerp(LostBright, Color.Lerp(own, Color.white, 0.4f), _filled));
                _block.SetFloat(Fade, seen);
                part.SetPropertyBlock(_block);
            }

            float beat = 1f + 0.05f * Mathf.Sin(now * 9f) + 0.04f * Mathf.Sin(now * 14.3f);
            float heat = Work.Done ? 1f : 0.35f + 0.85f * share;
            _fire.localScale = _fireSize * (heat * beat);
            _fireLight.Glow = heat * beat;
            _loaf.localScale = _loafSize * (1f + 0.35f * share);
            _loafLight.Glow = Work.Done ? 0f : share * (0.85f + 0.15f * Mathf.Sin(now * 5f));

            _sinceSteam += dt * share * (guest != null ? 1f : 0.3f);
            if (_sinceSteam > 0.07f && !Work.Done)
            {
                _sinceSteam = 0f;
                _steam.Flow(_loaf.position + Vector3.up * 0.2f, 0.15f, _loaf.position + Vector3.up * (1.2f + 2.2f * share), 0.5f, 1.6f, 1, new Color(1f, 0.82f, 0.5f), new Color(1f, 0.95f, 0.85f));
            }

            _steam.Tick(dt);
        }
    }
}
