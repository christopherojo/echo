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

        [Tooltip("What strikes, for the gold star on it.")]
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

        const float BeamWidth = 1.2f;

        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        MaterialPropertyBlock _block;
        ClipPoser _poser;
        RayBody _ray;
        Material _skin, _volume;
        MeshRenderer _beam;
        StarFlash _glint;
        Vector2 _was;
        float _clock;
        float _turned;

        public KeeperPastKind Kind => _kind;

        /// <summary>The light of the Heron's lantern, for tests.</summary>
        public bool Shines => _beam != null && _beam.enabled;

        /// <param name="skin">Echo/KeeperEcho.</param>
        /// <param name="light">Echo/KeeperLight.</param>
        public void Wake(Material skin, Material light, Material glint)
        {
            _block = new MaterialPropertyBlock();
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
                _volume = KeeperLight.Made(light, 2, 0.35f, 0.6f, 0.6f);
                _beam = KeeperLight.Shape(transform, "Its Light", _volume, KeeperLight.Beam);
                _beam.enabled = false;
            }

            if (KeeperPast.IsParryable(_kind))
            {
                _glint = StarFlash.Create(transform.parent, glint, StarHue.Gold);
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
            Destroy(_volume);
            if (_glint != null)
            {
                Destroy(_glint.gameObject);
            }
        }

        /// <param name="middle">Of the floor.</param>
        /// <param name="rim">How far the floor goes from there (m).</param>
        /// <param name="timeToBlow">Until it reaches one of them and can be parried (s, their time), or 0.</param>
        public void Show(KeeperPast past, Vector3 middle, float rim, float timeToBlow, float dt)
        {
            float pace = dt > 0f && _clock > 0f ? (past.At - _was).magnitude / dt : 0f;
            _was = past.At;
            _clock += dt;
            Vector3 at = middle + new Vector3(past.At.x, past.Height, past.At.y);
            float heading = _kind == KeeperPastKind.Heron && past.Strikes ? past.BeamHeading : past.Heading;
            if (_ray == null)
            {
                transform.SetPositionAndRotation(at, Quaternion.Euler(0f, heading, 0f));
            }

            // It flares as it comes, and as it goes to pieces.
            _skin.SetFloat(FadeId, past.Shown);
            _skin.SetFloat(FlaresId, 0.7f * (1f - past.Shown));
            _skin.SetFloat(FloorId, middle.y);
            Move(past, middle, pace, dt);
            if (_beam != null)
            {
                Vector2 way = new Vector2(Mathf.Sin(past.BeamHeading * Mathf.Deg2Rad), Mathf.Cos(past.BeamHeading * Mathf.Deg2Rad));
                float along = Vector2.Dot(past.At, way), far = -along + Mathf.Sqrt(Mathf.Max(0f, along * along + rim * rim - past.At.sqrMagnitude));
                _beam.transform.SetPositionAndRotation(middle + new Vector3(past.At.x, 0f, past.At.y), Quaternion.Euler(0f, past.BeamHeading, 0f));
                _beam.transform.localScale = new Vector3(BeamWidth, 1f, far + 0.8f);
                KeeperLight.Shine(_beam, _block, KeeperLight.Violet, KeeperLight.Pale, past.BeamLight);
            }

            if (_glint != null)
            {
                ParryCue.Show(_glint, _tip != null ? _tip.position : at + transform.forward + Vector3.up, timeToBlow, from: at + Vector3.up);
            }
        }

        void Move(KeeperPast past, Vector3 middle, float pace, float dt)
        {
            float t = past.Time, left = past.BlowAt - t, winds = KeeperPast.Winds(_kind), share = Mathf.Clamp01(1f - left / winds), gone = -left, lasts = KeeperPast.Lasts(_kind);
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
                    Fly(past, middle, left, share, dt);
                    break;
                case KeeperPastKind.Stag:
                    Charge("Scrape", "Brake", left > 0f, ends, share, gone - lasts, dt);
                    break;
                case KeeperPastKind.Ram:
                    Charge("Wind", "Skid", left > 0f, ends, share, gone - lasts, dt);
                    break;
                case KeeperPastKind.Pangolin:
                    Roll(past, left, share, pace, dt);
                    break;
                case KeeperPastKind.Heron:
                    Loop("Idle", 0.15f, dt);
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
                Pose(stops, Mathf.Max(0f, since), 0.06f, dt);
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

        /// <summary>The Ray hangs over them, tips over, goes by low and rises again.</summary>
        void Fly(KeeperPast past, Vector3 middle, float left, float share, float dt)
        {
            float away = past.Strikes || left > 0f ? 0f : past.Time - past.BlowAt - KeeperPast.Lasts(_kind) + 0.4f, dives = left > 0f ? Mathf.SmoothStep(0f, 1f, (share - 0.55f) / 0.45f) : 1f, beats = Mathf.Sin(_clock * 7f);
            var pose = new RayPose
            {
                Position = Flat(middle) + past.At,
                Heading = past.Heading,
                Height = left > 0f ? Mathf.Lerp(2.6f, past.Height + 0.15f, dives) : past.Height + 3f * Mathf.Max(0f, away),
                Pitch = left > 0f ? -16f * Mathf.Sin(dives * Mathf.PI) : 18f * Mathf.Clamp01(away * 3f),
                WingL = (left > 0f ? 26f * (1f - dives) : 2f) + 7f * beats * (1f - 0.7f * dives),
                WingR = (left > 0f ? 26f * (1f - dives) : 2f) + 7f * beats * (1f - 0.7f * dives),
                CurlL = 14f * (1f - dives) - 6f * beats,
                CurlR = 14f * (1f - dives) - 6f * beats,
                Tail = 8f * Mathf.Sin(_clock * 4f),
                TailUp = 10f * (1f - dives),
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
        readonly Material _skin, _light, _glint;
        readonly float _rim;

        public KeeperPasts(Transform middle, KeeperPastBody[] prefabs, Material skin, Material light, Material glint, float rim)
        {
            _middle = middle;
            _prefabs = prefabs;
            _skin = skin;
            _light = light;
            _glint = glint;
            _rim = rim;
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
                    body.Wake(_skin, _light, _glint);
                    _there.Add(past.Number, body);
                }

                float soonest = 0f;
                foreach (BossTarget player in players)
                {
                    float left = player.Alive ? past.TimeToBlow(new Vector2(player.Position.x, player.Position.z)) : 0f;
                    soonest = left > 0f && (soonest <= 0f || left < soonest) ? left : soonest;
                }

                body.Show(past, _middle.position, _rim, soonest > 0f ? real(soonest) : 0f, dt);
            }

            foreach (int number in _over)
            {
                UnityEngine.Object.Destroy(_there[number].gameObject);
                _there.Remove(number);
            }
        }
    }
}
