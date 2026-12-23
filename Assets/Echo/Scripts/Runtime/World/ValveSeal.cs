using Echo.Bosses;
using Echo.Enemies;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The pump mill's valves, out on the low ground: a <see cref="ValveWork"/> in the scene. The water that goes brings out
    /// what lived in it, one post on call after another.
    /// </summary>
    public sealed class ValveSeal : Seal
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SaltPansConfig _config;

        [Tooltip("The two wheels, lying flat. They turn about Y.")]
        [SerializeField] Transform[] _valves = new Transform[ValveWork.Valves];

        [Tooltip("The mill's sails, turning about Z the faster the further the valves are open.")]
        [SerializeField] Transform _sails;

        [Tooltip("Posts on call, spread over the work. The first comes as soon as it begins.")]
        [SerializeField] GuardPost[] _roused = new GuardPost[0];

        [Header("Turning")]
        [Tooltip("Degrees a wheel turns until it is open.")]
        [SerializeField] float _turn = 900f;

        [Tooltip("The sails' speed, idle and at the end (degrees per second).")]
        [SerializeField] Vector2 _sailSpeed = new Vector2(6f, 110f);

        float[] _turned;
        Quaternion[] _rest;
        bool _wiped;

        public ValveWork Work { get; private set; }
        public override bool IsDone => Work.IsDone;
        bool Together => _joinManager.Players.Count > 1;

        public override string Hint
        {
            get
            {
                if (!PartyFight.Anyone(_joinManager.Players, at => Near(at, 0, _config.HintRange) || Near(at, 1, _config.HintRange)))
                {
                    return "";
                }

                float share = Work.Share(Together);
                string words = Together ? "Hold both valves at once" : "Hold each valve open";
                return share <= 0f ? words : $"{words} \u00b7 {Mathf.FloorToInt(share * 100f)}%";
            }
        }

        void Awake()
        {
            Work = new ValveWork(_config);
            _turned = new float[_valves.Length];
            _rest = System.Array.ConvertAll(_valves, valve => valve.localRotation);
        }

        bool Near(Vector3 at, int valve, float range)
        {
            Vector3 offset = at - _valves[valve].position;
            return Mathf.Abs(offset.y) < 3f && new Vector2(offset.x, offset.z).magnitude <= range;
        }

        bool Held(int valve) => PartyFight.Anyone(_joinManager.Players, at => Near(at, valve, _config.ValveRadius));

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (PartyFight.EveryoneDown(_joinManager.Players))
            {
                _wiped = true;
            }
            else if (_wiped)
            {
                _wiped = false;
                Work.Shut();
            }

            Work.Tick(Time.deltaTime, Held(0), Held(1), Together);
            float share = Work.Share(Together);
            if (!IsDone && share > 0f)
            {
                for (int i = 0; i < _roused.Length; i++)
                {
                    if (share * _roused.Length >= i)
                    {
                        _roused[i].Call();
                    }
                }
            }

            for (int i = 0; i < _valves.Length; i++)
            {
                _turned[i] = Mathf.MoveTowards(_turned[i], _turn * Work.Share(i, Together), 220f * Time.deltaTime);
                _valves[i].localRotation = _rest[i] * Quaternion.Euler(0f, _turned[i], 0f);
            }

            _sails.Rotate(0f, 0f, -Mathf.Lerp(_sailSpeed.x, _sailSpeed.y, share) * Time.deltaTime, Space.Self);
        }
    }
}
