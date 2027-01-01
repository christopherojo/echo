using System;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// What echoes have left on a boss, to be seen: a splinter of violet light for each, circling it closer and faster the more there
    /// are. With enough of them they all strike in at once and it stands open. How it opens is the boss's own: it asks
    /// <see cref="IsDue"/>, opens when it can, and calls <see cref="Spend"/>.
    /// </summary>
    public sealed class BossStrain : MonoBehaviour
    {
        const int Most = 24;

        /// <summary>What an echo of the boss itself leaves when one of the players' echoes breaks it.</summary>
        const int ForMemory = 3;

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly Color Light = new Color(0.93f, 0.8f, 1f), Violet = new Color(0.7f, 0.36f, 1f);
        static Mesh _splinter;

        readonly Transform[] _splinters = new Transform[Most];
        readonly Renderer[] _renderers = new Renderer[Most];
        readonly float[] _shown = new float[Most];
        MaterialPropertyBlock _block;
        EchoStrain _strain;
        Transform _middle;
        Func<int> _players;
        float _radius, _angle;

        /// <param name="middle">What they circle: a bone in the middle of its body.</param>
        /// <param name="radius">How far out (m): just outside its body.</param>
        /// <param name="players">How many play now.</param>
        public static BossStrain On(Transform middle, float radius, Func<int> players)
        {
            var strain = new GameObject("Echo Strain").AddComponent<BossStrain>();
            strain.transform.SetParent(middle.root, false);
            strain._middle = middle;
            strain._radius = radius;
            strain._players = players;
            return strain;
        }

        /// <summary>It has had enough: it opens as soon as it can.</summary>
        public bool IsDue => _strain.IsDue(Players);

        /// <summary>How near it is to that (0 to 1).</summary>
        public float Share => Mathf.Clamp01((float)_strain.Points / _strain.Needed(Players));

        int Players => _players != null ? Mathf.Max(1, _players()) : 1;

        void Awake()
        {
            _strain = new EchoStrain(BossChainLink.Load());
            _block = new MaterialPropertyBlock();
            Material light = Resources.Load<Material>("BossMemory");
            for (int i = 0; i < Most; i++)
            {
                var splinter = new GameObject($"Splinter {i + 1}", typeof(MeshFilter), typeof(MeshRenderer));
                splinter.transform.SetParent(transform, false);
                splinter.GetComponent<MeshFilter>().sharedMesh = Splinter();
                var made = splinter.GetComponent<MeshRenderer>();
                made.sharedMaterial = light;
                made.shadowCastingMode = ShadowCastingMode.Off;
                made.receiveShadows = false;
                made.enabled = false;
                _splinters[i] = splinter.transform;
                _renderers[i] = made;
            }
        }

        /// <summary>A blow landed on it. Only those of echoes leave anything; the rest may be handed in too.</summary>
        public void Strike(in HitInfo hit)
        {
            if (hit.IsEcho)
            {
                _strain.Add(EchoStrain.Weight(hit), Players);
            }
        }

        /// <summary>One of its own echoes was broken by one of theirs.</summary>
        public void StrikeMemory() => _strain.Add(ForMemory, Players);

        /// <summary>It opens: they all strike in.</summary>
        public void Spend()
        {
            _strain.Spend();
            Vector3 at = _middle.position;
            ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, Vector3.up, Light, Violet, 40, 9f, 0.2f);
            SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 1f, pitchJitter: 0.02f, cooldown: 0.2f, worldPos: at, rank: SoundRank.Warning);
            CameraShake.Add(0.5f);
        }

        public void Clear()
        {
            _strain.Clear();
            for (int i = 0; i < Most; i++)
            {
                _shown[i] = 0f;
                _renderers[i].enabled = false;
            }
        }

        void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            if (_middle == null || deltaTime <= 0f)
            {
                return;
            }

            _strain.Tick(deltaTime, IsDue);
            float share = Share;
            _angle += Mathf.Lerp(50f, 260f, share * share) * deltaTime;
            float radius = _radius * Mathf.Lerp(1.15f, 0.85f, share) + (IsDue ? Mathf.Sin(Time.time * 40f) * 0.06f : 0f);
            transform.position = _middle.position;
            for (int i = 0; i < Most; i++)
            {
                bool sticks = i < _strain.Points;
                _shown[i] = Mathf.MoveTowards(_shown[i], sticks ? 1f : 0f, deltaTime * (sticks ? 6f : 3f));
                _renderers[i].enabled = _shown[i] > 0.01f;
                if (!_renderers[i].enabled)
                {
                    continue;
                }

                // Two rings, one against the other, so that they stay apart.
                bool outer = i % 2 == 1;
                float angle = (outer ? -_angle * 0.8f : _angle) + i * 137.5f;
                Vector3 out3 = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Vector3 at = out3 * (radius + (outer ? 0.25f : 0f)) + Vector3.up * (Mathf.Sin(angle * Mathf.Deg2Rad * 0.5f + i) * _radius * 0.35f);
                _splinters[i].SetPositionAndRotation(transform.position + at, Quaternion.LookRotation(-out3) * Quaternion.Euler(90f, 0f, 0f));
                _splinters[i].localScale = new Vector3(0.09f, 0.34f, 0.09f) * (_shown[i] * Mathf.Lerp(1f, 1.35f, share));
                _block.SetFloat(FadeId, _shown[i]);
                _renderers[i].SetPropertyBlock(_block);
            }
        }

        static Mesh Splinter()
        {
            if (_splinter != null)
            {
                return _splinter;
            }

            Vector3[] corners = { Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.back, Vector3.down };
            int[] faces = { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4, 5, 1, 2, 5, 2, 3, 5, 3, 4, 5, 4, 1 };
            var points = new Vector3[faces.Length];
            var order = new int[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                points[i] = corners[faces[i]];
                order[i] = i;
            }

            _splinter = new Mesh { name = "Echo Splinter", vertices = points, triangles = order, hideFlags = HideFlags.DontSave };
            _splinter.RecalculateNormals();
            _splinter.RecalculateBounds();
            return _splinter;
        }
    }
}
