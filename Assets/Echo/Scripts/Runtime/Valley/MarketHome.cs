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
    /// With three or four players a guest for each of them never came (<see cref="GuestQueue"/>): each stands for one, and that outline
    /// keeps the colour of their cloak, so one sees who hasn't had their turn.
    /// </summary>
    public sealed class MarketHome : MonoBehaviour, IStageWork, IRiddle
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

        [Tooltip("With three or four players: where the other guests stand, from the first one.")]
        [SerializeField] Vector3[] _others = { new Vector3(-2.7f, 0f, -0.9f), new Vector3(2.7f, 0f, -0.9f), new Vector3(0f, 0f, -3f) };

        sealed class Missed
        {
            public Transform At;
            public Renderer[] Outline;
            public StandRing Ring;
            public float Filled, Seen;
            public PlayerController Guest;
        }

        Missed[] _queue;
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

        /// <summary>The guests of three or four players; the first of them is the one who stands there for everybody.</summary>
        public GuestQueue Queue { get; private set; }
        public Vector3 GuestPlace => _guest.position;
        public Vector3 PlaceOf(int guest) => _guest.position + (guest == 0 ? Vector3.zero : _others[guest - 1]);

        void Awake()
        {
            Work = new GuestWork(_config);
            Queue = new GuestQueue(_config, _others.Length + 1);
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

        public bool IsSolved => Work.Done;
        public Vector3 Place => GuestPlace;

        /// <summary>The bread is baked and given, and nobody more comes.</summary>
        public void Solve()
        {
            if (!Work.Done)
            {
                Work.Finish();
                _came = _called.Length;
                Give();
            }
        }

        void Give()
        {
            _ring.Burst(_guest.position);
            SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.6f, worldPos: _loaf.position);
            CameraShake.Add(0.12f);
            _given = _config.GiveTime;
            _morning.Rest(_home, _baker);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            bool done = Work.Done, goesRound = !done && players.Count > 2;
            PlayerController guest = done ? null : goesRound ? StandForThem(players, dt) : Guest(players, _guest.position);
            if (!goesRound)
            {
                Work.Tick(dt, guest != null, players.Count < 2);
            }

            float share = goesRound ? Queue.Whole : Work.Share;
            if (_baker != null)
            {
                _baker.Watches = guest != null ? guest.transform : null;
            }

            while (_came < _called.Length && share > _came * _config.SecondGroupAt)
            {
                _called[_came++].Call();
            }

            if (Work.Done && !done)
            {
                Give();
            }

            if (_given > 0f && (_given -= dt) <= 0f)
            {
                // Taken, by nobody one can see.
                _steam.Flow(_loaf.position, 0.2f, _loaf.position + Vector3.up * 2.6f, 0.7f, 1.4f, 22, new Color(1f, 0.82f, 0.5f), new Color(1f, 0.95f, 0.85f));
                _loaf.gameObject.SetActive(false);
            }

            ShowQueue(dt, goesRound);
            Show(dt, guest, share, goesRound);
        }

        /// <summary>Three or four: each of them stands for one guest.</summary>
        /// <returns>One who stands there now, for the baker to look at.</returns>
        PlayerController StandForThem(IReadOnlyList<PlayerController> players, float dt)
        {
            _queue ??= Appear();
            PlayerController somebody = null;
            int served = Queue.Tick(dt, players.Count, place =>
            {
                PlayerController at = Guest(players, _queue[place].At.position, Queue.HasStood);
                _queue[place].Guest = at;
                return at != null ? at.PlayerIndex : GuestQueue.Nobody;
            });

            foreach (Missed one in _queue)
            {
                somebody = somebody != null ? somebody : one.Guest;
            }

            if (served != GuestQueue.Nobody)
            {
                _queue[served].Ring.Burst(_queue[served].At.position);
                SoundPlayer.PlayCue(lib => lib.HealthMote, volume: 0.6f, pitchJitter: 0.02f, worldPos: _queue[served].At.position);
            }

            if (Queue.IsDone)
            {
                Work.Finish();
            }

            return somebody;
        }

        /// <summary>The others who never came, each the same outline as the first.</summary>
        Missed[] Appear()
        {
            var queue = new Missed[Queue.Places];
            for (int i = 0; i < queue.Length; i++)
            {
                Transform at = i == 0 ? _guest : Instantiate(_guest.gameObject, PlaceOf(i), _guest.rotation, _guest.parent).transform;
                queue[i] = new Missed
                {
                    At = at, Outline = i == 0 ? _outline : at.GetComponentsInChildren<Renderer>(),
                    Ring = i == 0 ? _ring : new StandRing(transform, _ringMaterial, _config.GuestReach),
                };
            }

            return queue;
        }

        /// <summary>An open place breathes in violet; a filled one takes on a cloak's colour, and keeps it once its bread is given.</summary>
        void ShowQueue(float dt, bool goesRound)
        {
            if (_queue == null)
            {
                return;
            }

            for (int i = 0; i < _queue.Length; i++)
            {
                Missed one = _queue[i];
                bool served = goesRound && Queue.IsServed(i), open = goesRound && Queue.IsOpen(i);
                PlayerController own = served ? Of(Queue.ServedBy(i)) : one.Guest;
                if (i > 0 || goesRound)
                {
                    one.Seen = Mathf.MoveTowards(one.Seen, served ? 0.9f : open ? 0.6f + 0.2f * Mathf.Sin(Time.time * 2.2f + i) : 0f, dt * 2f);
                    one.Filled = Mathf.MoveTowards(one.Filled, own != null ? 1f : 0f, dt * 4f);
                    one.Ring.Tick(dt, open, one.At.position, open ? Queue.Share(i) : 0f);
                    Tint(one.Outline, one.Seen, one.Filled, own != null ? own.Color : Lost);
                }

                one.Guest = null;
            }
        }

        PlayerController Of(int index)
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

        /// <summary>Whoever stands in a guest's place and holds still, but nobody who has had their turn.</summary>
        PlayerController Guest(IReadOnlyList<PlayerController> players, Vector3 place, Func<int, bool> hasStood = null)
        {
            foreach (PlayerController player in players)
            {
                Vector3 off = player.transform.position - place;
                if (!player.IsDead && !player.IsStunned && !player.IsAttacking && !player.IsRolling && Mathf.Abs(off.y) < 1f
                    && new Vector2(off.x, off.z).magnitude < _config.GuestReach && (hasStood == null || !hasStood(player.PlayerIndex)))
                {
                    return player;
                }
            }

            return null;
        }

        void Tint(Renderer[] outline, float seen, float filled, Color own)
        {
            foreach (Renderer part in outline)
            {
                part.enabled = seen > 0.01f;
                part.GetPropertyBlock(_block);
                _block.SetColor(Deep, Color.Lerp(Lost, own, filled));
                _block.SetColor(Bright, Color.Lerp(LostBright, Color.Lerp(own, Color.white, 0.4f), filled));
                _block.SetFloat(Fade, seen);
                part.SetPropertyBlock(_block);
            }
        }

        void Show(float dt, PlayerController guest, float share, bool goesRound)
        {
            float now = Time.time;
            if (!goesRound)
            {
                _ring.Tick(dt, !Work.Done, _guest.position, Work.Done ? 0f : share);

                // The outline takes on the colour of whoever fills it.
                _filled = Mathf.MoveTowards(_filled, guest != null ? 1f : 0f, dt * 4f);
                Tint(_outline, Work.Done ? 0f : Mathf.Lerp(0.55f + 0.2f * Mathf.Sin(now * 2.2f), 0.32f, _filled), _filled, guest != null ? guest.Color : Lost);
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
