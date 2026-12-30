using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The stones over the pond. Some stay, some go down a little after somebody has stepped on them, and the last ones lie under the
    /// water until the gong on the bank is struck, which hangs so high that only a blow out of a jump reaches it.
    /// </summary>
    public sealed class SteppingStones : MonoBehaviour
    {
        const float FootReach = 0.35f, TrembleBy = 0.035f, TrembleRate = 24f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;

        [Tooltip("From the near bank to the far one; each has its collider.")]
        [SerializeField] Transform[] _stones = new Transform[0];

        [Tooltip("For each: 0 stays, 1 goes down under whoever steps on it, 2 comes when the gong calls.")]
        [SerializeField] int[] _kinds = new int[0];
        [SerializeField] PracticeTarget _gong;

        [Tooltip("How far a stone goes down (m).")]
        [SerializeField] float _sinks = 1.3f;

        [Tooltip("How wide a stone is, from its middle (m).")]
        [SerializeField] float _radius = 0.8f;

        [Tooltip("The gong glows for whoever is this near to it (m).")]
        [SerializeField] float _gongReach = 7f;

        StoneState[] _states;
        Vector3[] _rests;
        StrikeGlow _glow;

        public int Count => _stones.Length;
        public StoneState State(int stone) => _states[stone];
        public Vector3 TopOf(int stone) => _rests[stone];
        public PracticeTarget Gong => _gong;

        void Awake()
        {
            _states = new StoneState[_stones.Length];
            _rests = new Vector3[_stones.Length];
            for (int i = 0; i < _stones.Length; i++)
            {
                bool called = _kinds[i] == 2;
                _states[i] = new StoneState(called, called ? _config.GongHolds : _config.StoneHolds, _config.StoneSinks, _config.StoneUnder, _config.StoneRises);
                _rests[i] = _stones[i].position;
            }

            _glow = new StrikeGlow(transform, _gong.Body.GetComponentsInChildren<Renderer>(), ShardBurst.DefaultMaterial);
            _gong.Done += OnGong;
            Present();
        }

        void OnDestroy()
        {
            if (_gong != null)
            {
                _gong.Done -= OnGong;
            }
        }

        void OnGong(PracticeTarget gong, int player)
        {
            Vector3? next = null;
            for (int i = 0; i < _stones.Length; i++)
            {
                if (_kinds[i] == 2)
                {
                    _states[i].Call();
                    next ??= _rests[i];
                }
            }

            _glow.Burst(gong.Heart, next);
            SoundPlayer.PlayCue(lib => lib.StoneGrind, volume: 0.7f, worldPos: next ?? gong.Heart);
        }

        bool IsStoodOn(int stone)
        {
            Vector3 top = _stones[stone].position;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead && player.IsGrounded)
                {
                    Vector3 offset = player.transform.position - top;
                    if (Mathf.Abs(offset.y) < FootReach && offset.x * offset.x + offset.z * offset.z < (_radius + 0.3f) * (_radius + 0.3f))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            bool called = true;
            for (int i = 0; i < _stones.Length; i++)
            {
                if (_kinds[i] == 0)
                {
                    continue;
                }

                bool wasUp = _states[i].IsUp;
                _states[i].Tick(dt, _kinds[i] == 1 && IsStoodOn(i));
                if (wasUp && !_states[i].IsUp)
                {
                    SoundPlayer.PlayCue(lib => lib.FoamFall, volume: 0.35f, worldPos: _rests[i]);
                }

                called &= _kinds[i] != 2 || _states[i].Left > 0f;
            }

            Present();
            bool near = !called && PracticeNear.Anybody(_joinManager, _gong.transform.position, _gongReach);
            _glow.Tick(dt, near, _gong.Heart, 0.5f, hurry: false);
        }

        void Present()
        {
            for (int i = 0; i < _stones.Length; i++)
            {
                float down = _states[i].Down, tremble = _states[i].Tremble;
                Vector3 shake = tremble > 0f ? new Vector3(Mathf.Sin(Time.time * TrembleRate), 0f, Mathf.Cos(Time.time * TrembleRate * 1.3f)) * (TrembleBy * tremble) : Vector3.zero;
                _stones[i].position = _rests[i] + Vector3.down * (_sinks * down * down * (3f - 2f * down)) + shake;
            }

            Physics.SyncTransforms();
        }
    }
}
