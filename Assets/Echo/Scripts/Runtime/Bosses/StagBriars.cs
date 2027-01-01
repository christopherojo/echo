using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Shows the <see cref="StagThorns"/>: canes that arch up out of the earth and down again, full of pale thorns, with a few leaves. First the
    /// earth heaves and their tips come through, then they shoot up; that is all the warning there is, and nothing is drawn on the
    /// ground. Built in code when they are first needed, a few shapes of each kind.
    /// </summary>
    public sealed class StagBriars
    {
        const int Shapes = 3;

        /// <summary>They shoot up in this time and swing back in this (s). While the earth heaves this much of them is out.</summary>
        const float BurstTime = 0.1f, SettleTime = 0.12f, Tips = 0.13f;

        static readonly Color Bark = new Color(0.27f, 0.2f, 0.19f), BarkLight = new Color(0.46f, 0.38f, 0.26f), Thorn = new Color(0.93f, 0.87f, 0.68f);
        static readonly Color Leaf = new Color(0.42f, 0.56f, 0.24f), LeafDark = new Color(0.2f, 0.34f, 0.19f), Earth = new Color(0.42f, 0.32f, 0.26f);

        readonly StagThorns _thorns;
        readonly StagConfig _config;
        readonly Material _material;
        readonly DustCloud _dust;
        readonly float _floor;
        readonly Transform _root;
        readonly StagBriar[] _made = new StagBriar[StagThorns.Most];
        readonly float[] _age = new float[StagThorns.Most];
        readonly bool[] _torn = new bool[StagThorns.Most];
        readonly Dictionary<ThornKind, Mesh[]> _meshes = new Dictionary<ThornKind, Mesh[]>();
        float _quiet;

        /// <param name="material">Echo/Toon with the colours of the mesh.</param>
        public StagBriars(StagThorns thorns, StagConfig config, Transform parent, Material material, DustCloud dust, float floor)
        {
            _thorns = thorns;
            _config = config;
            _material = material;
            _dust = dust;
            _floor = floor;
            _root = new GameObject("Brambles").transform;
            _root.SetParent(parent, false);
        }

        public void Destroy()
        {
            foreach (Mesh[] shapes in _meshes.Values)
            {
                System.Array.ForEach(shapes, Object.Destroy);
            }
        }

        /// <summary>A sword has met one.</summary>
        internal void Strike(StagBriar bramble, in HitInfo hit)
        {
            Vector3 at = bramble.transform.position;
            if (hit.IsHeavy && _thorns.Cut(new Vector2(at.x, at.z)) > 0)
            {
                BossSounds.Do(lib => lib.RootTear, at, 0.8f, 1.3f);
                return;
            }

            BossSounds.Do(lib => lib.WoodTell, at, 0.5f, 1.5f);
            ShardBurst.Spawn(_material, at + Vector3.up * 0.9f, Vector3.up - hit.Direction, Leaf, LeafDark, 4, 3f, 0.12f);
        }

        /// <summary>Once a frame, after the brain.</summary>
        public void Show(float dt)
        {
            _quiet -= dt;
            for (int i = 0; i < StagThorns.Most; i++)
            {
                StagThorns.Bramble one = _thorns[i];
                if (!one.Used || one.Age < 0f)
                {
                    if (_made[i] != null && _made[i].gameObject.activeSelf)
                    {
                        _made[i].gameObject.SetActive(false);
                    }

                    _age[i] = float.MaxValue;
                    continue;
                }

                if (_made[i] == null)
                {
                    _made[i] = StagBriar.Make(this, _root, _material);
                }

                var at = new Vector3(one.At.x, _floor, one.At.y);
                float was = _age[i];
                if (one.Age < was)
                {
                    // Others were here before.
                    _torn[i] = false;
                    _made[i].Begin(ShapeOf(one.Kind, i), one.Radius, one.Tall);
                }

                _age[i] = one.Age;
                float since = one.Age - one.Warning;
                if (since < 0f)
                {
                    Heave(one, at, dt);
                }
                else if (was - one.Warning < 0f || one.Age < was)
                {
                    Burst(one, at, i);
                }

                if (one.Torn && !_torn[i])
                {
                    _torn[i] = true;
                    ShardBurst.Spawn(_material, at + Vector3.up * one.Tall * 0.5f, Vector3.up, Bark, Thorn, 9, 6f, 0.2f);
                    GreenCore.Spill(_material, at + Vector3.up * one.Tall * 0.4f, Vector3.up, 2, 5f, 0.16f);
                }

                float up = since < 0f ? Tips * Mathf.Clamp01(one.Age / Mathf.Max(0.05f, one.Warning))
                    : since < BurstTime ? Mathf.Lerp(Tips, 1.14f, since / BurstTime)
                    : Mathf.Lerp(1.14f, 1f, (since - BurstTime) / SettleTime);
                up *= one.Torn ? 0f : 1f - Mathf.Clamp01(one.Gone / StagThorns.WitherTime);
                up *= Mathf.Lerp(1f, 0.3f, one.Low);
                _made[i].Show(at, i * 67f + one.At.x * 31f, up, since < 0f ? 4f : 0.5f, one.IsUp && (one.Kind == ThornKind.Hedge || one.Kind == ThornKind.Ring), dt);
            }
        }

        void Heave(in StagThorns.Bramble one, Vector3 at, float dt)
        {
            if (Random.value < dt * 14f)
            {
                _dust.Scuff(at, 0.55f, 1, 0.32f);
            }

            if (_quiet <= 0f)
            {
                _quiet = 0.5f;
                BossSounds.Do(lib => lib.ThornCreep, at, 0.85f, one.Kind == ThornKind.Furrow ? 1.12f : 0.92f);
            }
        }

        void Burst(in StagThorns.Bramble one, Vector3 at, int index)
        {
            ShardBurst.Spawn(_material, at + Vector3.up * 0.15f, Vector3.up, Earth, index % 2 == 0 ? BarkLight : Leaf, 4, 5f, 0.17f);
            CameraShake.Add(0.05f);
            if (index % 3 == 0)
            {
                BossSounds.Do(lib => lib.ThornBurst, at, 0.65f, one.Tall > 1.2f ? 0.88f : 1.08f);
            }
        }

        // ---- What they are made of ------------------------------------------------------------------------------------------------

        Mesh ShapeOf(ThornKind kind, int index)
        {
            // The ring is made of the same as the hedge, and what guards its flanks of the same as what comes up inside a ring.
            kind = kind == ThornKind.Ring ? ThornKind.Hedge : kind == ThornKind.Guard ? ThornKind.Fill : kind;
            if (!_meshes.TryGetValue(kind, out Mesh[] shapes))
            {
                shapes = new Mesh[Shapes];
                for (int i = 0; i < Shapes; i++)
                {
                    shapes[i] = Build(kind, 17 + 31 * i + 101 * (int)kind);
                }

                _meshes[kind] = shapes;
            }

            return shapes[index % Shapes];
        }

        Mesh Build(ThornKind kind, int seed)
        {
            (int canes, float wide, float tall) = kind switch
            {
                ThornKind.Furrow => (4, 0.6f, _config.FurrowTall),
                ThornKind.Hedge => (6, 0.7f, _config.HedgeTall),
                _ => (5, 0.66f, _config.SnareTall * 0.75f),
            };
            var shape = new StagBrambleShape(seed);
            for (int i = 0; i < canes; i++)
            {
                shape.Cane(i * Mathf.PI * 2f / canes, wide, tall * shape.Between(0.78f, 1f), Bark, BarkLight, Thorn);
            }

            // One in the middle, or there is a hole to look through.
            shape.Cane(shape.Between(0f, 6f), wide * 0.3f, tall, Bark, BarkLight, Thorn);
            for (int i = 0; i < canes * 2; i++)
            {
                shape.Leaf(i % 2 == 0 ? Leaf : LeafDark);
            }

            return shape.Make($"Bramble {kind}");
        }
    }
}
