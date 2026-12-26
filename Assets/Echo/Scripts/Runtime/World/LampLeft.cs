using Echo.Audio;
using Echo.Bosses;
using Echo.Capital;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The Lost Valley, without the friend: a lamp of his by the road, and lights like it far ahead that go out as one comes near. By the
    /// lamp the lake remembers somebody hooded, who walked here with the very same one.
    /// </summary>
    public sealed class LampLeft : MonoBehaviour
    {
        /// <summary>From how near the lamp is noticed, and a light far ahead goes out (m).</summary>
        const float ToLamp = 8f, ToLight = 15f;

        /// <summary>The memory comes and goes in so long (s), and walks so fast (m/s).</summary>
        const float FadeIn = 0.8f, FadeOut = 1.4f, Pace = 1.25f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] WarmLight _lamp;
        [SerializeField] WarmLight[] _ahead = new WarmLight[0];

        [Header("The memory")]
        [SerializeField] NightFigure _hooded;
        [SerializeField] AnimationClip _walk;

        [Tooltip("Hangs from his hand, upright whatever the hand does.")]
        [SerializeField] Transform _carried;
        [SerializeField] Vector3[] _way = new Vector3[0];

        readonly LampGreeting _notes = new LampGreeting();
        float _walked = -1f;
        float _length;

        public WarmLight Lamp => _lamp;

        /// <summary>The memory has come, and it is over.</summary>
        public bool HasBegun => _walked >= 0f;
        public bool IsOver => _walked >= _length;

        void Awake()
        {
            for (int i = 1; i < _way.Length; i++)
            {
                _length += Vector3.Distance(_way[i - 1], _way[i]);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            bool here = IsNear(_lamp.transform.position, ToLamp);
            _lamp.Flare = Mathf.MoveTowards(_lamp.Flare, here ? 1f : 0f, dt);
            foreach (WarmLight light in _ahead)
            {
                if (light.Burns && IsNear(light.transform.position, ToLight))
                {
                    light.PutOut();
                }
            }

            if (here && !HasBegun)
            {
                _walked = 0f;
                _hooded.transform.SetPositionAndRotation(_way[0], Quaternion.LookRotation(Vector3.ProjectOnPlane(_way[1] - _way[0], Vector3.up)));
                _notes.Begin();
            }

            _notes.Tick(dt);
            while (_notes.Sounds(out int note))
            {
                float pitch = LampGreeting.NotePitches[note];
                SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.4f, pitchJitter: 0f, cooldown: 0f, worldPos: _lamp.transform.position, pitch: pitch);
            }

            if (HasBegun && !IsOver)
            {
                Remember(dt);
            }
        }

        void Remember(float dt)
        {
            _walked = Mathf.Min(_length, _walked + Pace * dt);
            float left = _walked;
            int leg = 1;
            while (leg < _way.Length - 1 && left > Vector3.Distance(_way[leg - 1], _way[leg]))
            {
                left -= Vector3.Distance(_way[leg - 1], _way[leg]);
                leg++;
            }

            Vector3 way = _way[leg] - _way[leg - 1];
            Transform walker = _hooded.transform;
            walker.position = _way[leg - 1] + way.normalized * left;
            walker.rotation = Quaternion.RotateTowards(walker.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(way, Vector3.up)), 120f * dt);
            _hooded.Show(Mathf.Min(_walked / (Pace * FadeIn), (_length - _walked) / (Pace * FadeOut)));
            _hooded.Carry(sword: false, lamp: true);
            _hooded.Loop(_walk, dt);
            _carried.rotation = walker.rotation * Quaternion.Euler(6f * Mathf.Sin(Time.time * 5f), 0f, 0f);
        }

        bool IsNear(Vector3 at, float reach) =>
            PartyFight.Anyone(_joinManager.Players, player => new Vector2(player.x - at.x, player.z - at.z).magnitude < reach);
    }
}
