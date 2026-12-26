using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What the great echo sends over the floor: rings that run outward, and the low light under the hand that sweeps.</summary>
    public sealed class KeeperFloorLight
    {
        const int Rings = 5, Points = 72;

        readonly LineRenderer[] _low = new LineRenderer[Rings], _high = new LineRenderer[Rings];
        readonly Vector3[] _at = new Vector3[Points];
        readonly MeshRenderer _palm;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly Material _line, _beam;
        float _bursts = -1f;
        Vector3 _burstAt;

        public KeeperFloorLight(Transform owner, Material light)
        {
            Transform root = new GameObject("Light Over The Floor").transform;
            root.SetParent(owner, false);
            _line = KeeperLight.Made(light, 0, 0.5f, 0.25f, 0.6f, 0f);
            _beam = KeeperLight.Made(light, 2, 0.4f, 0.4f, 0.6f);
            for (int i = 0; i < Rings; i++)
            {
                _low[i] = KeeperLight.Line(root, "Ring", _line, 0.75f);
                _high[i] = KeeperLight.Line(root, "Ring Crest", _line, 0.22f);
                _low[i].loop = _high[i].loop = true;
                _low[i].enabled = _high[i].enabled = false;
            }

            _palm = KeeperLight.Shape(root, "Under The Hand", _beam, KeeperLight.Beam);
            _palm.enabled = false;
        }

        public void Dispose()
        {
            Object.Destroy(_line);
            Object.Destroy(_beam);
        }

        /// <summary>One great ring that hurts nobody: it has burst.</summary>
        public void Burst(Vector3 at)
        {
            _burstAt = at;
            _bursts = 0f;
        }

        public void Clear() => _bursts = -1f;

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

                float strength = Mathf.Clamp01((config.Ring.Reach - ring.Radius) / 3f) * Mathf.Clamp01(ring.Radius / 0.6f);
                Draw(i, middle + new Vector3(ring.At.x, 0f, ring.At.y), ring.Radius, config.RingHeight, strength * 1.5f);
            }

            _bursts = _bursts < 0f || _bursts > 1.6f ? -1f : _bursts + dt;
            Draw(Rings - 1, _burstAt, Mathf.Max(0f, _bursts) * 24f, 1.6f, _bursts < 0f ? 0f : 2f * Mathf.Clamp01(1.2f - _bursts));

            // As low as it is: one sees that it can be jumped. Before it sets out it only gathers at the hand.
            float reaches = Mathf.SmoothStep(0f, 1f, (brain.Time - KeeperMoves.PalmFrom + 0.6f) / 0.5f);
            _palm.transform.SetPositionAndRotation(middle + new Vector3(brain.Position.x, 0.02f, brain.Position.y), Quaternion.Euler(0f, brain.PalmHeading, 0f));
            _palm.transform.localScale = new Vector3(config.PalmHalf * 2f, config.PalmHeight / 2.4f, Mathf.Max(0.1f, config.Palm.Reach * reaches));
            KeeperLight.Shine(_palm, _block, KeeperLight.Violet, KeeperLight.Pale, brain.PalmLight * (brain.Time < KeeperMoves.PalmFrom ? 0.45f : 1.1f));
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
