using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the great echo sends over the floor: rings that run outward, and the low ridge of light that its hand pushes before it. In its
    /// second half the floor itself has cracks of light. All of it lies as low as it is: one sees that it can be jumped.
    /// </summary>
    public sealed class KeeperFloorLight
    {
        const int Rings = 7, Points = 72, Along = 26, Cracks = 9, CrackPoints = 9;

        /// <summary>The ridge itself, and what trails behind it: so many times this long ago the hand was there (s).</summary>
        const int Ridge = 5;
        const float Trails = 0.035f;

        /// <summary>The ridge is so high (m): ankles.</summary>
        const float RidgeHigh = 0.34f;

        readonly LineRenderer[] _low = new LineRenderer[Rings], _high = new LineRenderer[Rings];
        readonly Vector3[] _at = new Vector3[Points];
        readonly LineRenderer[] _ridge = new LineRenderer[Ridge], _cracks = new LineRenderer[Cracks];
        readonly LineRenderer _crest;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly Material _line, _open;
        float _heading, _speed, _cracked;
        bool _sweeps;
        float _bursts = -1f;
        Vector3 _burstAt;

        public KeeperFloorLight(Transform owner, Material light)
        {
            Transform root = new GameObject("Light Over The Floor").transform;
            root.SetParent(owner, false);
            _line = KeeperLight.Made(light, 0, 0.5f, 0.25f, 0.6f, 0f);
            _open = KeeperLight.Made(light, 0, 0.45f, 0.35f, 0.7f, 0.18f);
            for (int i = 0; i < Rings; i++)
            {
                _low[i] = KeeperLight.Line(root, "Ring", _line, 0.75f);
                _high[i] = KeeperLight.Line(root, "Ring Crest", _line, 0.22f);
                _low[i].loop = _high[i].loop = true;
                _low[i].enabled = _high[i].enabled = false;
            }

            for (int i = 0; i < Ridge; i++)
            {
                _ridge[i] = KeeperLight.Line(root, "Before The Hand", _open, i == 0 ? 0.62f : 0.5f - 0.05f * i, new Keyframe(0f, 0.7f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.75f));
                _ridge[i].enabled = false;
            }

            _crest = KeeperLight.Line(root, "Its Crest", _line, 0.13f);
            _crest.enabled = false;
            for (int i = 0; i < Cracks; i++)
            {
                _cracks[i] = KeeperLight.Line(root, "Crack", _open, 0.2f, new Keyframe(0f, 1f), new Keyframe(0.5f, 0.6f), new Keyframe(1f, 0.1f));
                _cracks[i].enabled = false;
            }
        }

        /// <summary>The ridge of light, for tests.</summary>
        public bool Sweeps => _ridge[0].enabled;
        public float SweepHigh => RidgeHigh;

        public void Dispose()
        {
            Object.Destroy(_line);
            Object.Destroy(_open);
        }

        /// <summary>One great ring that hurts nobody: it has burst.</summary>
        public void Burst(Vector3 at)
        {
            _burstAt = at;
            _bursts = 0f;
        }

        public void Clear()
        {
            _bursts = -1f;
            _cracked = 0f;
        }

        public void Show(KeeperBrain brain, LanternKeeperConfig config, Vector3 middle, float dt)
        {
            for (int i = 0; i < Rings - 1; i++)
            {
                KeeperRing ring = i < brain.Rings.Count ? brain.Rings[i] : null;
                if (ring == null)
                {
                    Draw(i, middle, 0f, 0f, 0f);
                    continue;
                }

                float strength = Mathf.Clamp01((ring.Reach - ring.Radius) / 2f) * Mathf.Clamp01(ring.Radius / 0.6f);
                Draw(i, middle + new Vector3(ring.At.x, 0f, ring.At.y), ring.Radius, config.RingHeight, strength * 1.5f);
            }

            _bursts = _bursts < 0f || _bursts > 1.6f ? -1f : _bursts + dt;
            Draw(Rings - 1, _burstAt, Mathf.Max(0f, _bursts) * 24f, 1.6f, _bursts < 0f ? 0f : 2f * Mathf.Clamp01(1.2f - _bursts));

            Sweep(brain, config, middle + new Vector3(brain.Position.x, 0f, brain.Position.y), dt);
            Crack(brain, config, middle, dt);
        }

        /// <summary>
        /// Before it sets out the light runs from the palm out to where it will reach; then all of it comes across, pale at its crest, and what
        /// it has passed glows on for a moment. So one sees from which side it comes, and how low it is.
        /// </summary>
        void Sweep(KeeperBrain brain, LanternKeeperConfig config, Vector3 from, float dt)
        {
            float light = brain.PalmLight, now = brain.PalmHeading;
            _speed = _sweeps && dt > 0f ? Mathf.DeltaAngle(_heading, now) / dt : 0f;
            _sweeps = light > 0f;
            _heading = now;
            float grows = Mathf.SmoothStep(0f, 1f, (brain.Time - KeeperMoves.PalmFrom + 0.7f) / 0.55f), far = config.Palm.Reach * Mathf.Lerp(0.3f, 1f, grows);
            for (int i = 0; i < Ridge; i++)
            {
                Lay(_ridge[i], from, now - _speed * Trails * i, far, RidgeHigh * (i == 0 ? 0.75f : 0.5f - 0.08f * i), light);
                KeeperLight.Shine(_ridge[i], _block, KeeperLight.Violet, i == 0 ? KeeperLight.Pale : KeeperLight.Violet, light * (i == 0 ? 0.8f + 0.6f * grows : (0.6f - 0.12f * i) * Mathf.Clamp01(Mathf.Abs(_speed) / 60f)));
            }

            Lay(_crest, from, now, far, RidgeHigh * 1.35f, light);
            KeeperLight.Shine(_crest, _block, KeeperLight.Pale, Color.white, light * grows * 1.3f);
        }

        void Lay(LineRenderer line, Vector3 from, float heading, float far, float high, float light)
        {
            if (light <= 0.004f)
            {
                return;
            }

            float turn = heading * Mathf.Deg2Rad;
            var way = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));
            for (int i = 0; i < Along; i++)
            {
                float share = i / (Along - 1f);
                _at[i] = from + way * Mathf.Lerp(1.6f, far, share) + Vector3.up * (high * (0.85f + 0.15f * Mathf.Sin(share * 21f + Time.time * 13f)));
            }

            line.positionCount = Along;
            for (int i = 0; i < Along; i++)
            {
                line.SetPosition(i, _at[i]);
            }
        }

        /// <summary>From its roar on: jagged, thin, out from the middle to the rim, and they breathe with it. They hurt nobody.</summary>
        void Crack(KeeperBrain brain, LanternKeeperConfig config, Vector3 middle, float dt)
        {
            bool open = brain.IsRoused && !brain.HasBurst;
            if (open && _cracked <= 0f)
            {
                for (int i = 0; i < Cracks; i++)
                {
                    float turn = (i + 0.35f * Mathf.Sin(i * 7.3f)) * Mathf.PI * 2f / Cracks, far = 11f + 4.5f * Mathf.Sin(i * 3.1f);
                    _cracks[i].positionCount = CrackPoints;
                    for (int k = 0; k < CrackPoints; k++)
                    {
                        float share = k / (CrackPoints - 1f), bends = turn + 0.16f * Mathf.Sin(i * 5.7f + k * 2.3f) * (1f - share * 0.5f);
                        _cracks[i].SetPosition(k, middle + new Vector3(Mathf.Sin(bends), 0f, Mathf.Cos(bends)) * Mathf.Lerp(1.2f + 0.7f * (i % 3), far, share) + Vector3.up * 0.05f);
                    }
                }
            }

            _cracked = Mathf.MoveTowards(_cracked, open ? 1f : 0f, dt * (open ? 2.5f : 1.2f));
            for (int i = 0; i < Cracks; i++)
            {
                KeeperLight.Shine(_cracks[i], _block, KeeperLight.Violet, KeeperLight.Pale, _cracked * (0.42f + 0.14f * Mathf.Sin(Time.time * 2.1f + i)));
            }
        }

        void Draw(int index, Vector3 at, float radius, float high, float strength)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                LineRenderer line = pass == 0 ? _low[index] : _high[index];
                if (strength > 0.004f)
                {
                    for (int i = 0; i < Points; i++)
                    {
                        float turn = i * Mathf.PI * 2f / Points, up = pass == 0 ? 0.12f : high * (0.8f + 0.2f * Mathf.Sin(turn * 9f + Time.time * 7f));
                        _at[i] = at + new Vector3(Mathf.Sin(turn) * radius, up, Mathf.Cos(turn) * radius);
                    }

                    line.positionCount = Points;
                    line.SetPositions(_at);
                }

                KeeperLight.Shine(line, _block, pass == 0 ? KeeperLight.Violet : KeeperLight.Pale, KeeperLight.Pale, strength * (pass == 0 ? 1f : 0.8f));
            }
        }
    }
}
