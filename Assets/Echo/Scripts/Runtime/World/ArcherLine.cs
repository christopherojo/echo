using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// The archers of the two armies at the sides of the War Front, who shoot across it at each other (<see cref="VolleyLane"/>).
    /// They bring up their bows and draw, their arrowheads gleam, and the arrows cross the field at chest height: over whoever
    /// rolls, under whoever is high enough in a jump, and a parry knocks them down. The bow and the arrow on its string follow
    /// the archer's hands.
    /// </summary>
    public sealed class ArcherLine : MonoBehaviour
    {
        [Serializable]
        public sealed class Lane
        {
            public float Z = 241.3f;
            public float Depth = 2.4f;
            public float FromX = 2.6f;
            public float ToX = 22f;

            [Tooltip("Before they draw for the first time (s).")]
            public float Wait;

            public Color Army = Color.white;
            public Animator[] Archers = new Animator[0];

            [Tooltip("One for each archer; pointing along Z.")]
            public Transform[] Bows = new Transform[0];

            [Tooltip("The arrow on each string, its nock at its origin, pointing along Z.")]
            public Transform[] Nocked = new Transform[0];

            [Tooltip("The arrow each archer has in the air.")]
            public Transform[] Flying = new Transform[0];
        }

        sealed class Archer
        {
            public ClipPoser Poser;
            public Transform BowHand;
            public Transform StringHand;
            public Transform Shield;
            public Renderer[] Body;
            public LineRenderer String;
            public LineRenderer Streak;
            public float ReleaseHeight;
            public bool Spent;
        }

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>Where the string is tied on, seen from the bow's grip.</summary>
        static readonly Vector3 Tip = new Vector3(0f, 0.74f, -0.17f);

        // The arrows come down (or up) to their height over the field within this far (m).
        const float Settle = 3f;
        const float StreakLength = 1.7f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] WarFrontConfig _config;
        [SerializeField] WarFront _front;
        [SerializeField] Lane[] _lanes = new Lane[0];
        [SerializeField] float _playerRadius = 0.4f;

        [Tooltip("Bow down, an arrow on the string; a loop.")]
        [SerializeField] AnimationClip _rest;

        [Tooltip("The bow comes up and the string goes back. Fitted to the drawing time.")]
        [SerializeField] AnimationClip _draw;

        [Tooltip("The hand flies open and the bow sinks.")]
        [SerializeField] AnimationClip _loose;

        VolleyLane[] _logic;
        Archer[][] _archers;
        StarFlash[] _gleams;
        HashSet<PlayerController>[] _past;
        Material _light;
        Material _glow;
        MaterialPropertyBlock _block;

        public IReadOnlyList<VolleyLane> Lanes => _logic;
        public int HitsDealt { get; private set; }

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _light = Runtime("Echo/Trail", "Bow String");
            _glow = Runtime("Echo/Glow", "Arrow Gleam");
            if (_glow != null)
            {
                StarFlash.SeeThrough(_glow);
            }

            _logic = new VolleyLane[_lanes.Length];
            _archers = new Archer[_lanes.Length][];
            _gleams = new StarFlash[_lanes.Length];
            _past = new HashSet<PlayerController>[_lanes.Length];
            for (int i = 0; i < _lanes.Length; i++)
            {
                Lane lane = _lanes[i];
                _logic[i] = new VolleyLane(lane.Z, lane.Depth, lane.FromX, lane.ToX, lane.Wait);
                _past[i] = new HashSet<PlayerController>();
                _gleams[i] = _glow != null ? StarFlash.Create(transform, _glow, StarHue.Gold) : null;
                _archers[i] = new Archer[lane.Archers.Length];
                for (int k = 0; k < lane.Archers.Length; k++)
                {
                    _archers[i][k] = Prepare(lane, i, k);
                }
            }
        }

        void Start() => Present();

        void OnDestroy()
        {
            foreach (Archer[] row in _archers)
            {
                foreach (Archer archer in row)
                {
                    archer.Poser.Destroy();
                }
            }

            Destroy(_light);
            Destroy(_glow);
        }

        static Material Runtime(string shader, string name)
        {
            Shader found = Shader.Find(shader);
            return found != null ? new Material(found) { name = name, hideFlags = HideFlags.DontSave } : null;
        }

        Archer Prepare(Lane lane, int i, int k)
        {
            Transform body = lane.Archers[k].transform;
            var archer = new Archer
            {
                Poser = new ClipPoser(lane.Archers[k], $"{name} {i} {k}"),
                BowHand = Bone(body, "hand_l"),
                StringHand = Bone(body, "hand_r"),
                Shield = Bone(body, "shield"),
                Body = body.GetComponentsInChildren<Renderer>(),
                String = Line(lane.Bows[k], "String", 0.012f, 0.012f, Color.Lerp(lane.Army, Color.white, 0.5f), 3),
                Streak = Line(lane.Flying[k], "Streak", 0.075f, 0f, lane.Army, 2),
            };
            lane.Flying[k].gameObject.SetActive(false);
            return archer;
        }

        LineRenderer Line(Transform owner, string label, float width, float endWidth, Color color, int points)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(owner, false);
            line.sharedMaterial = _light;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.useWorldSpace = true;
            line.positionCount = points;
            line.startWidth = width;
            line.endWidth = endWidth;
            line.startColor = Color.white;
            line.endColor = endWidth > 0f ? Color.white : new Color(1f, 1f, 1f, 0f);
            _block.Clear();
            _block.SetColor(BaseColorId, color);
            line.SetPropertyBlock(_block);
            return line;
        }

        static Transform Bone(Transform root, string bone)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == bone)
                {
                    return child;
                }
            }

            return null;
        }

        void Update()
        {
            if (WarFront.Waits || _front.Left <= 0f)
            {
                if (_front.Left <= 0f)
                {
                    gameObject.SetActive(false);
                }

                return;
            }

            float rest = Difficulty.Together(_joinManager.Players.Count) ? _config.VolleyRestTogether : _config.VolleyRest;
            for (int i = 0; i < _logic.Length; i++)
            {
                VolleyLane lane = _logic[i];
                bool resting = lane.Drawing <= 0f;
                if (!_front.Ended && lane.Tick(Time.deltaTime, rest, _config.DrawTime, _config.ArrowSpeed))
                {
                    Loose(i);
                }

                if (resting && lane.Drawing > 0f)
                {
                    SoundPlayer.PlayCue(lib => lib.BowDraw, volume: 0.6f * _front.Loudness, pitchJitter: 0.05f, cooldown: 0.08f, worldPos: Middle(i));
                }

                if (!_front.Ended)
                {
                    Meet(i);
                }
            }

            Present();
        }

        Vector3 Middle(int i) => new Vector3(_lanes[i].FromX, _config.ArrowHeight, _lanes[i].Z);

        void Loose(int i)
        {
            _past[i].Clear();
            foreach (Archer archer in _archers[i])
            {
                archer.Spent = false;
                archer.ReleaseHeight = archer.StringHand != null ? archer.StringHand.position.y : _config.ArrowHeight;
            }

            SoundPlayer.PlayCue(lib => lib.BowLoose, volume: 0.85f * _front.Loudness, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: Middle(i));
        }

        /// <summary>Each player meets a volley once: it hits, or it has gone by.</summary>
        void Meet(int i)
        {
            VolleyLane lane = _logic[i];
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead || !lane.Passes(player.transform.position, _playerRadius) || !_past[i].Add(player))
                {
                    continue;
                }

                Vector3 at = player.transform.position;
                if (player.IsRolling || at.y > _config.ArrowClear)
                {
                    continue;
                }

                HitsDealt++;
                Spend(i, at);
                player.ReceiveHit(new IncomingHit(_config.ArrowDamage, new Vector3(lane.Way, 0f, 0f), _config.ArrowKnockback, parryable: true));
            }
        }

        /// <summary>The arrow nearest to this place breaks on whoever stands there.</summary>
        void Spend(int i, Vector3 at)
        {
            Archer nearest = null;
            float best = float.MaxValue;
            for (int k = 0; k < _archers[i].Length; k++)
            {
                float away = Mathf.Abs(_lanes[i].Archers[k].transform.position.z - at.z);
                if (!_archers[i][k].Spent && away < best)
                {
                    best = away;
                    nearest = _archers[i][k];
                }
            }

            if (nearest != null)
            {
                nearest.Spent = true;
            }

            Material debris = ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, at + Vector3.up * _config.ArrowHeight, new Vector3(-_logic[i].Way, 0.5f, 0f), _lanes[i].Army, Color.white, 8, 4.5f, 0.09f);
            }

            SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.6f, pitchJitter: 0.06f, cooldown: 0.04f, worldPos: at);
            CameraShake.Add(0.18f);
        }

        void Present()
        {
            float left = _front.Left;
            for (int i = 0; i < _lanes.Length; i++)
            {
                VolleyLane lane = _logic[i];
                var ahead = new Vector3(lane.Way, 0f, 0f);
                for (int k = 0; k < _archers[i].Length; k++)
                {
                    Archer archer = _archers[i][k];
                    Pose(archer, lane, k);
                    if (archer.BowHand == null || archer.StringHand == null)
                    {
                        continue;
                    }

                    Vector3 grip = archer.BowHand.position;
                    Vector3 nock = archer.StringHand.position;
                    bool loosed = lane.Drawing <= 0f && lane.SinceLoosed < _loose.length;
                    Vector3 aim = loosed ? ahead : (grip - nock).normalized;
                    float raised = lane.Drawing > 0f ? Mathf.Clamp01(lane.Drawing / (_config.DrawTime * 0.35f)) : loosed ? 1f : 0f;
                    Transform bow = _lanes[i].Bows[k];
                    bow.SetPositionAndRotation(grip, Quaternion.LookRotation(Vector3.Slerp(aim, ahead, raised)));
                    _lanes[i].Nocked[k].gameObject.SetActive(!loosed);
                    _lanes[i].Nocked[k].SetPositionAndRotation(nock, Quaternion.LookRotation(aim));

                    Vector3 top = bow.TransformPoint(Tip);
                    Vector3 bottom = bow.TransformPoint(new Vector3(Tip.x, -Tip.y, Tip.z));
                    archer.String.SetPosition(0, top);
                    archer.String.SetPosition(1, loosed ? (top + bottom) * 0.5f : nock);
                    archer.String.SetPosition(2, bottom);
                    archer.String.widthMultiplier = left;

                    Fly(i, k, archer, lane, ahead);
                    if (left < 1f)
                    {
                        Fade(archer.Body, left);
                        Fade(_lanes[i].Bows[k].GetComponentsInChildren<MeshRenderer>(), left);
                        Fade(_lanes[i].Nocked[k].GetComponentsInChildren<MeshRenderer>(), left);
                    }
                }

                Gleam(i, lane);
            }
        }

        void Pose(Archer archer, VolleyLane lane, int k)
        {
            if (lane.Drawing > 0f)
            {
                // Not quite in step, but all of them drawn before the first arrow leaves.
                float late = 0.05f * k;
                archer.Poser.Pose(_draw, _draw.length * Mathf.Clamp01((lane.Drawing - late) / (_config.DrawTime * 0.8f - late)), 0.12f, Time.deltaTime);
            }
            else if (lane.SinceLoosed < _loose.length)
            {
                archer.Poser.Pose(_loose, lane.SinceLoosed);
            }
            else
            {
                archer.Poser.Pose(_rest, Mathf.Repeat(Time.time + 0.7f * k, _rest.length), 0.15f, Time.deltaTime);
            }

            if (archer.Shield != null)
            {
                // The same soldiers as in the ranks; an archer has both hands full.
                archer.Shield.localScale = Vector3.zero;
            }
        }

        void Fly(int i, int k, Archer archer, VolleyLane lane, Vector3 ahead)
        {
            Transform arrow = _lanes[i].Flying[k];
            bool shown = lane.Flying && !archer.Spent && !_front.Ended;
            arrow.gameObject.SetActive(shown);
            if (!shown)
            {
                return;
            }

            float gone = Mathf.Abs(lane.ArrowX - lane.FromX);
            float height = Mathf.Lerp(archer.ReleaseHeight, _config.ArrowHeight, Mathf.SmoothStep(0f, 1f, gone / Settle));
            var tip = new Vector3(lane.ArrowX, height, _lanes[i].Archers[k].transform.position.z);
            arrow.SetPositionAndRotation(tip - ahead * 0.98f, Quaternion.LookRotation(ahead));
            archer.Streak.SetPosition(0, tip - ahead * 0.2f);
            archer.Streak.SetPosition(1, tip - ahead * (0.2f + Mathf.Min(StreakLength, gone)));
        }

        void Gleam(int i, VolleyLane lane)
        {
            if (_gleams[i] == null)
            {
                return;
            }

            // The bows drawn say that arrows will come; the sign says when they are there, on the arrows themselves.
            float comes = TimeToArrow(i, lane, out Vector3 at);
            comes = _front.Ended ? 0f : comes;
            ParryCue.Show(_gleams[i], at, comes);
        }

        /// <summary>Until this volley meets the next player in its way (s); 0 if there is nobody.</summary>
        float TimeToArrow(int i, VolleyLane lane, out Vector3 at)
        {
            float soonest = 0f;
            at = new Vector3(lane.ArrowX, _config.ArrowHeight, lane.Z);
            foreach (PlayerController player in _joinManager.Players)
            {
                if (!lane.Flying || player == null || player.IsDead || _past[i].Contains(player) || lane.IsClearOf(player.transform.position, _playerRadius))
                {
                    continue;
                }

                float comes = ((player.transform.position.x - lane.ArrowX) * lane.Way - _playerRadius) / _config.ArrowSpeed;
                if (comes > 0f && (soonest <= 0f || comes < soonest))
                {
                    soonest = comes;
                    at.z = player.transform.position.z;
                }
            }

            return soonest;
        }

        void Fade(Renderer[] parts, float left)
        {
            _block.Clear();
            _block.SetFloat(FadeId, left);
            foreach (Renderer part in parts)
            {
                part.SetPropertyBlock(_block);
            }
        }
    }
}
