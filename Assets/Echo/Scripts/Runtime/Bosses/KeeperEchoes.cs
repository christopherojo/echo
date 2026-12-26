using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Echoes round the hall, more of them with every part: people of the city, and some of the players' own kind. They stand in the ruins all
    /// round, near the edge first and further out later, look on, and lean toward him when he draws. Nothing meets them and they do nothing.
    /// </summary>
    public sealed class KeeperEchoes
    {
        const int All = 30, WarriorEvery = 4;

        /// <summary>How many there are in each part.</summary>
        static readonly int[] In = { 0, 8, 17, All };

        /// <summary>None stands in the south, right before the camera (degrees to either side).</summary>
        const float Before = 38f;

        /// <summary>He dies alone: whoever stands so near to the way he crawls is gone before he gets there (m, s).</summary>
        const float LeavesHim = 2.6f, Leaves = 0.9f;

        static readonly int FadeId = Shader.PropertyToID("_Fade"), FlaresId = Shader.PropertyToID("_Flares"), FloorId = Shader.PropertyToID("_Floor");

        sealed class One
        {
            public DoubleGhost Warrior;
            public MeshRenderer Somebody;
            public Vector3 At;
            public float Shown;
        }

        readonly List<One> _all = new List<One>();
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly Transform _middle;
        readonly float _radius;
        bool _placed;

        /// <param name="skin">Echo/KeeperEcho, as an echo.</param>
        public KeeperEchoes(Transform middle, DoubleGhost warrior, Material skin, float radius)
        {
            _middle = middle;
            _radius = radius;
            Transform root = new GameObject("Echoes Round The Hall").transform;
            root.SetParent(middle, false);
            for (int i = 0; i < All; i++)
            {
                var one = new One();
                if (warrior != null && i % WarriorEvery == 1)
                {
                    one.Warrior = Object.Instantiate(warrior, root);
                    one.Warrior.Hide();
                }
                else
                {
                    one.Somebody = KeeperLight.Shape(root, "Somebody", skin, KeeperLight.Figure);
                    one.Somebody.transform.localScale = Vector3.one * (1f + 0.05f * (i % 5));
                    one.Somebody.enabled = false;
                }

                _all.Add(one);
            }
        }

        /// <summary>Where each of them stands; not before the hall itself is where it belongs.</summary>
        void PlaceAll()
        {
            _placed = true;
            for (int i = 0; i < _all.Count; i++)
            {
                // The golden cut: however many there are, they stand all round.
                float turn = 180f + Before + (360f - 2f * Before) * Mathf.Repeat(i * 0.61803f, 1f), out_ = i < In[1] ? 1.3f : 1.3f + 1.7f * (i % 4);
                _all[i].At = Place(_middle, Quaternion.Euler(0f, turn, 0f) * Vector3.forward, _radius, out_);
            }
        }

        /// <summary>On the ground, and in no pillar; nearer if there is no ground so far out.</summary>
        static Vector3 Place(Transform middle, Vector3 way, float radius, float out_)
        {
            for (float far = out_; far > 0.9f; far -= 0.55f)
            {
                Vector3 at = middle.position + way * (radius + far);
                bool free = KeeperWayOut.Ground(middle, at, out float high);
                at.y += high;
                foreach (Collider one in Physics.OverlapSphere(at + Vector3.up * 1.2f, 0.25f, ~0, QueryTriggerInteraction.Ignore))
                {
                    free &= one.GetComponentInChildren<MeshRenderer>() == null;
                }

                if (free)
                {
                    return at;
                }
            }

            return middle.position + way * (radius + 1f) + Vector3.down * 0.1f;
        }

        /// <summary>How many are seen.</summary>
        public int Shown
        {
            get
            {
                int count = 0;
                foreach (One one in _all)
                {
                    count += one.Shown > 0.05f ? 1 : 0;
                }

                return count;
            }
        }

        public void Clear()
        {
            foreach (One one in _all)
            {
                one.Shown = 0f;
            }

            Draw(Vector3.zero, 0f, 0f);
        }

        /// <param name="to">Where he is.</param>
        public void Show(KeeperBrain brain, Vector3 to, float dt)
        {
            // When he seems to be dead they are gone as well.
            bool there = brain.Stage == KeeperStage.Fight && !brain.LooksDead || brain.Stage == KeeperStage.Falling && !brain.HasBurst;
            int wanted = there ? In[(int)brain.Part] : 0;
            if (wanted > 0 && !_placed)
            {
                PlaceAll();
            }

            for (int i = 0; i < _all.Count; i++)
            {
                // One after the other, so that one sees them come.
                bool leaves = brain.HasMan && IsOnHisWay(brain, _all[i].At);
                float later = leaves || brain.LooksDead ? 1f / Leaves : there ? 0.35f + 0.5f * (i % 5) / 4f : 1.4f;
                _all[i].Shown = Mathf.MoveTowards(_all[i].Shown, i < wanted && !leaves ? 1f : 0f, dt * later);
            }

            Draw(to, brain.Drawing, dt);
        }

        /// <summary>From where he is thrown to, to where his hands lie at last.</summary>
        bool IsOnHisWay(KeeperBrain brain, Vector3 at)
        {
            Vector3 way = Quaternion.Euler(0f, brain.ManHeading, 0f) * Vector3.forward, off = at - _middle.position;
            off.y = 0f;
            float from = brain.LandsAt(Vector2.up).y;
            return (off - way * Mathf.Clamp(Vector3.Dot(off, way), from, from + KeeperMoves.Crawls + 1f)).magnitude < LeavesHim;
        }

        /// <summary>How many are seen so near to this place.</summary>
        public int ShownNear(Vector3 at, float within)
        {
            int count = 0;
            foreach (One one in _all)
            {
                count += one.Shown > 0.05f && Vector3.ProjectOnPlane(one.At - at, Vector3.up).magnitude < within ? 1 : 0;
            }

            return count;
        }

        void Draw(Vector3 to, float drawn, float dt)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                One one = _all[i];
                Vector3 way = to - one.At;
                way.y = 0f;
                float heading = way.sqrMagnitude > 0.01f ? Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg : 0f, sway = Mathf.Sin(Time.time * 0.9f + i * 1.7f);
                Vector3 at = one.At + way.normalized * (0.5f * drawn) + Vector3.up * (0.05f * sway);
                if (one.Warrior != null)
                {
                    one.Warrior.Show(at, heading, KeeperLight.Violet, one.Shown * 0.95f, 0.15f + 0.3f * drawn);
                    if (one.Warrior.IsShown)
                    {
                        one.Warrior.Figure.Go(0f, dt);
                        one.Warrior.Figure.Lean(new Vector2(way.x, way.z), 16f * drawn);
                    }

                    continue;
                }

                one.Somebody.enabled = one.Shown > 0.01f;
                if (!one.Somebody.enabled)
                {
                    continue;
                }

                Quaternion leans = way.sqrMagnitude > 0.01f ? Quaternion.AngleAxis(16f * drawn + 2f * sway, Vector3.Cross(Vector3.up, way.normalized)) : Quaternion.identity;
                one.Somebody.transform.SetPositionAndRotation(at, leans * Quaternion.Euler(0f, heading, 0f));
                _block.SetFloat(FadeId, one.Shown);
                _block.SetFloat(FlaresId, 0.35f * drawn);
                _block.SetFloat(FloorId, one.At.y);
                one.Somebody.SetPropertyBlock(_block);
            }
        }
    }
}
