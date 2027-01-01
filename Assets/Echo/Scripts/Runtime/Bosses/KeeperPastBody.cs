using System;
using System.Collections.Generic;
using Echo.Combat;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// An echo of a boss they have beaten, as one sees it (<see cref="KeeperPast"/>): that boss's own model and its own clips, all of light. It
    /// has no collider and no mind.
    /// </summary>
    public sealed class KeeperPastBody : MonoBehaviour
    {
        [SerializeField] KeeperPastKind _kind;

        [Tooltip("The model. The Ray has no clips: its bones are held by RayBody.")]
        [SerializeField] GameObject _model;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];

        [Tooltip("What strikes, for the gold star on it. The Heron's bill is found by itself.")]
        [SerializeField] Transform _tip;

        [Tooltip("The Pangolin rolled up, and how large the ball is (m).")]
        [SerializeField] GameObject _ball;
        [SerializeField, Min(0f)] float _ballRadius;

        [Tooltip("How large it is drawn, for the light that comes off it.")]
        [SerializeField, Min(0.1f)] float _size = 1f;

        static readonly int ShareId = Shader.PropertyToID("_Share"), FadeId = Shader.PropertyToID("_Fade"), FloorId = Shader.PropertyToID("_Floor"), SizeId = Shader.PropertyToID("_Size"), FlaresId = Shader.PropertyToID("_Flares"),
            ClearId = Shader.PropertyToID("_Clear"), DeepId = Shader.PropertyToID("_Deep"), BrightId = Shader.PropertyToID("_Bright"), RimId = Shader.PropertyToID("_Rim");

        /// <summary>Where the hook goes straight ahead of the Guard-lord in her clip, and where the hound's teeth close in its own (s).</summary>
        const float HookPasses = 0.7667f, TeethClose = 16 / 30f;

        /// <summary>The Heron's bill, from where its bone begins to its end (m, as its file is drawn).</summary>
        const float BillLong = 2.55f;

        /// <summary>An echo of a player meets it so far round its middle, and so high (m).</summary>
        const float StruckWide = 1.1f, StruckHigh = 2.6f;

        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        ClipPoser _poser;
        RayBody _ray;
        Material _skin;
        StarFlash _glint, _heavy;
        MemoryBody _struck;
        Transform _bill;
        Vector2 _was;
        float _wasHigh;
        float _clock;
        float _turned;

        public KeeperPastKind Kind => _kind;

        /// <param name="skin">Echo/KeeperEcho.</param>
        /// <param name="struck">Told when an echo of a player has struck it. Swords go through.</param>
        public void Wake(Material skin, Material glint, Action struck)
        {
            _struck = MemoryBody.On(transform, StruckWide, StruckHigh, struck);
            _skin = new Material(skin) { hideFlags = HideFlags.DontSave };
            _skin.SetFloat(ShareId, 1f);
            // Deeper and more solid than the great one: on the pale floor they have to see at once what comes.
            _skin.SetFloat(ClearId, 0.86f);
            _skin.SetColor(DeepId, new Color(0.13f, 0.03f, 0.4f));
            _skin.SetColor(BrightId, new Color(0.36f, 0.14f, 0.86f));
            _skin.SetColor(RimId, new Color(0.8f, 0.5f, 1.6f));
            _skin.SetFloat(SizeId, _size);
            foreach (Renderer one in GetComponentsInChildren<Renderer>(true))
            {
                var all = new Material[one.sharedMaterials.Length];
                Array.Fill(all, _skin);
                one.sharedMaterials = all;
            }

            foreach (AnimationClip clip in _clips)
            {
                _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            if (_kind == KeeperPastKind.Ray)
            {
                _ray = new RayBody(_model.transform);
            }
            else if (_model.TryGetComponent(out Animator animator))
            {
                _poser = new ClipPoser(animator, name);
            }

            if (_kind == KeeperPastKind.Heron)
            {
                _bill = Array.Find(_model.GetComponentsInChildren<Transform>(true), one => one.name == "bill");
            }

            // Gold where a blade holds it, the other sign where its whole body comes: never both.
            if (KeeperPast.IsParryable(_kind))
            {
                _glint = StarFlash.Create(transform.parent, glint, StarHue.Gold);
            }
            else
            {
                _heavy = StarFlash.Create(transform.parent, glint, StarHue.Ember);
            }

            if (_ball != null)
            {
                _ball.SetActive(false);
            }
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            Destroy(_skin);
            foreach (StarFlash sign in new[] { _glint, _heavy })
            {
                if (sign != null)
                {
                    Destroy(sign.gameObject);
                }
            }
        }

        /// <param name="middle">Of the floor.</param>
        /// <param name="timeToBlow">Until it reaches one of them (s, their time), or 0: a blow to parry, or a body to get out of the way of.</param>
        public void Show(KeeperPast past, Vector3 middle, float timeToBlow, float dt)
        {
            float pace = dt > 0f && _clock > 0f ? (past.At - _was).magnitude / dt : 0f;
            _was = past.At;
            _clock += dt;
            Vector3 at = middle + new Vector3(past.At.x, past.Height, past.At.y);
            Quaternion looks = Quaternion.Euler(0f, past.Heading, 0f);
            if (_ray == null)
            {
                transform.SetPositionAndRotation(at, looks);
            }

            // The Ray's bones are placed one by one: what can be struck of it goes with them.
            _struck.transform.position = at;
            _struck.IsThere = past.Shown > 0.4f && !past.IsSpent;

            // It flares as it comes, and as it goes to pieces.
            _skin.SetFloat(FadeId, past.Shown);
            _skin.SetFloat(FlaresId, 0.7f * (1f - past.Shown));
            _skin.SetFloat(FloorId, middle.y);
            Move(past, middle, pace, dt);
            Vector3 ahead = looks * Vector3.forward;
            if (_glint != null)
            {
                Vector3 tip = _bill != null ? _bill.position + _bill.up * (BillLong * _size) : _tip != null ? _tip.position : at + ahead + Vector3.up;
                ParryCue.Show(_glint, tip, timeToBlow, from: _bill != null ? _bill.position : at + Vector3.up);
            }
            else
            {
                // On its breast, or before the ball.
                ParryCue.ShowHeavy(_heavy, at + ahead * 0.9f + Vector3.up * 1.2f, timeToBlow);
            }
        }

        void Move(KeeperPast past, Vector3 middle, float pace, float dt)
        {
            float t = past.Time, left = past.BlowAt - t, winds = KeeperPast.Winds(_kind), share = Mathf.Clamp01(1f - left / winds), gone = -left, lasts = past.Takes;
            bool ends = !past.Strikes && gone > 0f;
            switch (_kind)
            {
                case KeeperPastKind.Hare:
                    if (left > 0f)
                    {
                        Stretch("Tell", share, 0.1f, dt);
                    }
                    else if (gone < lasts && !past.Broken)
                    {
                        Stretch("Leap", gone / lasts, 0.05f, dt);
                    }
                    else
                    {
                        Pose("Recover", gone - lasts, 0.05f, dt);
                    }

                    break;
                case KeeperPastKind.GuardLord:
                    if (left > HookPasses)
                    {
                        Loop(pace > 0.4f ? "Walk" : "Guard", 0.12f, dt);
                    }
                    else
                    {
                        Pose("Reap", HookPasses - left, 0.1f, dt);
                    }

                    break;
                case KeeperPastKind.Ray:
                    Skip(past, middle, left, share, dt);
                    break;
                case KeeperPastKind.Stag:
                    Charge("Scrape", "Brake", left > 0f, ends, share, past.Fades, dt);
                    break;
                case KeeperPastKind.Ram:
                    Charge("Wind", "Skid", left > 0f, ends, share, past.Fades, dt);
                    break;
                case KeeperPastKind.Pangolin:
                    Roll(past, left, share, pace, dt);
                    break;
                case KeeperPastKind.Heron:
                    // As in its own fight: the hop, the bill drawn far back, down, and out again.
                    Pose("Spear", left > 0f ? LanternHeron.SpearTime(Mathf.Max(0f, winds - left), left, true) : LanternHeron.AfterSpear(gone), 0.07f, dt);
                    break;
                case KeeperPastKind.Hound:
                    if (left > TeethClose)
                    {
                        Loop(pace > 1f ? "Run" : "Stare", 0.08f, dt);
                    }
                    else
                    {
                        Pose("Bite", TeethClose - left, 0.08f, dt);
                    }

                    break;
            }
        }

        /// <summary>It lowers its head, runs, and catches itself.</summary>
        void Charge(string winds, string stops, bool before, bool ends, float share, float since, float dt)
        {
            if (before)
            {
                Stretch(winds, share, 0.1f, dt);
            }
            else if (ends)
            {
                Pose(stops, since, 0.06f, dt);
            }
            else
            {
                Loop("Drive", 0.06f, dt);
            }
        }

        void Roll(KeeperPast past, float left, float share, float pace, float dt)
        {
            bool rolls = left <= 0f && _ball != null;
            if (_ball != null && _ball.activeSelf != rolls)
            {
                _ball.SetActive(rolls);
                _model.SetActive(!rolls);
            }

            if (!rolls)
            {
                Stretch("Curl", share, 0.1f, dt);
                return;
            }

            _turned += pace * dt / Mathf.Max(0.1f, _ballRadius) * Mathf.Rad2Deg;
            _ball.transform.localPosition = Vector3.up * _ballRadius;
            _ball.transform.localRotation = Quaternion.Euler(_turned, 0f, 0f);
        }

        /// <summary>The Ray folds its wings up while it hangs there, comes down, and skips over the floor like a flat stone (<see cref="RayFlight"/>).</summary>
        void Skip(KeeperPast past, Vector3 middle, float left, float share, float dt)
        {
            float high = past.Height / KeeperPast.SkipHigh, rises = past.Height > _wasHigh ? 1f : -1f;
            _wasHigh = past.Height;
            bool hangs = left > 0f;
            float folds = hangs ? Mathf.SmoothStep(0f, 1f, share / 0.7f) : 1f, dives = hangs ? Mathf.SmoothStep(0f, 1f, (share - 0.55f) / 0.45f) : 1f, beats = 7f * Mathf.Sin(_clock * 7f) * (1f - folds);
            float wing = Mathf.Lerp(20f, 52f, folds) - (hangs ? 0f : 16f * high) + beats, curl = Mathf.Lerp(14f, -26f, folds) - beats;
            var pose = new RayPose
            {
                Position = Flat(middle) + past.At,
                Heading = past.Heading,
                Height = hangs ? Mathf.Lerp(1.8f, 0f, dives) : past.Height,
                Pitch = hangs ? -12f * Mathf.Sin(dives * Mathf.PI) : 14f * rises * (1f - high),
                WingL = wing,
                WingR = wing,
                CurlL = curl,
                CurlR = curl,
                Tail = 8f * Mathf.Sin(_clock * 4f) * (1f - dives),
                TailUp = hangs ? 0f : 14f * high,
            };
            _ray.Show(pose, middle.y, 0f, 0f, 1f, dt);
        }

        static Vector2 Flat(Vector3 at) => new Vector2(at.x, at.z);

        void Pose(string name, float time, float fade, float dt)
        {
            if (_poser != null && _byName.TryGetValue(name, out AnimationClip clip))
            {
                _poser.Pose(clip, Mathf.Min(time, clip.length), fade, dt);
            }
        }

        /// <summary>The whole clip over that time.</summary>
        void Stretch(string name, float share, float fade, float dt)
        {
            if (_byName.TryGetValue(name, out AnimationClip clip))
            {
                Pose(name, share * clip.length, fade, dt);
            }
        }

        void Loop(string name, float fade, float dt)
        {
            if (_byName.TryGetValue(name, out AnimationClip clip))
            {
                Pose(name, _clock % clip.length, fade, dt);
            }
        }
    }

    /// <summary>All echoes of beaten bosses that are there now: makes them, shows them, and takes them away.</summary>
    public sealed class KeeperPasts
    {
        readonly Dictionary<int, KeeperPastBody> _there = new Dictionary<int, KeeperPastBody>();
        readonly List<int> _over = new List<int>();
        readonly Transform _middle;
        readonly KeeperPastBody[] _prefabs;
        readonly Material _skin, _glint;
        readonly Action<int> _struck;

        /// <param name="struck">Told which of them an echo of a player has struck (its number).</param>
        public KeeperPasts(Transform middle, KeeperPastBody[] prefabs, Material skin, Material glint, Action<int> struck)
        {
            _middle = middle;
            _struck = struck;
            _prefabs = prefabs;
            _skin = skin;
            _glint = glint;
        }

        public IReadOnlyDictionary<int, KeeperPastBody> There => _there;

        public void Clear()
        {
            foreach (KeeperPastBody one in _there.Values)
            {
                UnityEngine.Object.Destroy(one.gameObject);
            }

            _there.Clear();
        }

        /// <param name="real">What so long on his clock takes for everybody else (s).</param>
        public void Show(KeeperBrain brain, IReadOnlyList<BossTarget> players, Func<float, float> real, float dt)
        {
            _over.Clear();
            _over.AddRange(_there.Keys);
            foreach (KeeperPast past in brain.Pasts)
            {
                _over.Remove(past.Number);
                if (!_there.TryGetValue(past.Number, out KeeperPastBody body))
                {
                    KeeperPastBody prefab = Array.Find(_prefabs, one => one != null && one.Kind == past.Kind);
                    if (prefab == null)
                    {
                        continue;
                    }

                    body = UnityEngine.Object.Instantiate(prefab, _middle);
                    body.name = "Echo Of The " + past.Kind;
                    int number = past.Number;
                    body.Wake(_skin, _glint, () => _struck(number));
                    _there.Add(past.Number, body);
                }

                float soonest = 0f;
                foreach (BossTarget player in players)
                {
                    var at = new Vector2(player.Position.x, player.Position.z);
                    float left = !player.Alive ? 0f : past.CanBeParried ? past.TimeToBlow(at, player.Id) : past.TimeToMeet(player.Id, at);
                    soonest = left > 0f && (soonest <= 0f || left < soonest) ? left : soonest;
                }

                body.Show(past, _middle.position, soonest > 0f ? real(soonest) : 0f, dt);
            }

            foreach (int gone in _over)
            {
                UnityEngine.Object.Destroy(_there[gone].gameObject);
                _there.Remove(gone);
            }
        }
    }
}
