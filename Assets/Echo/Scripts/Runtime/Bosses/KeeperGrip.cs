using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>He holds you both: light like fingers comes out of his open hands, five to each player, and lies round them.</summary>
    public sealed class KeeperGrip
    {
        public const int Most = 4;
        const int Fingers = 5, Points = 30;
        const float Round = 0.62f;

        readonly LineRenderer[,] _fingers = new LineRenderer[Most, Fingers];
        readonly Vector3[] _at = new Vector3[Points];
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly Material _light;

        public KeeperGrip(Transform owner, Material light)
        {
            _light = KeeperLight.Made(light, 0, 0.32f, 0.2f, 0.8f, 0.04f);
            Transform root = new GameObject("Hands Of Light").transform;
            root.SetParent(owner, false);
            for (int who = 0; who < Most; who++)
            {
                for (int i = 0; i < Fingers; i++)
                {
                    _fingers[who, i] = KeeperLight.Line(root, "Finger", _light, i == 0 ? 0.3f : 0.24f, new Keyframe(0f, 0.55f), new Keyframe(0.6f, 1f), new Keyframe(1f, 0.3f));
                    _fingers[who, i].enabled = false;
                }
            }
        }

        public void Dispose() => Object.Destroy(_light);

        public void Hide(int who) => Show(who, Vector3.zero, Vector3.forward, 0f, 0f);

        /// <param name="hand">Where they come from.</param>
        /// <param name="body">The middle of whom they reach for.</param>
        /// <param name="reach">How far they have come (0 to 1: they lie round them).</param>
        /// <param name="strength">How bright they are (0: gone).</param>
        public void Show(int who, Vector3 hand, Vector3 body, float reach, float strength)
        {
            Vector3 back = hand - body;
            back.y = 0f;
            back = back.sqrMagnitude > 0.01f ? back.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, back);
            float far = (hand - body).magnitude;
            for (int i = 0; i < Fingers; i++)
            {
                LineRenderer line = _fingers[who, i];
                if (strength > 0.004f && reach > 0.02f)
                {
                    float spread = (i - 2) * 0.5f, height = Mathf.Lerp(0.55f, -0.65f, i / (Fingers - 1f)), turns = (i % 2 == 0 ? 1f : -1f) * 215f;
                    Vector3 entry = body + back * Round + Vector3.up * height;
                    for (int p = 0; p < Points; p++)
                    {
                        float t = p / (Points - 1f) * reach, waver = 0.07f * Mathf.Sin(Time.time * 6f + i * 1.7f + t * 9f);
                        if (t < 0.62f)
                        {
                            float u = t / 0.62f, bow = Mathf.Sin(u * Mathf.PI) * Mathf.Clamp01(far / 4f);
                            _at[p] = Vector3.Lerp(hand, entry, u) + side * (bow * (spread * 1.5f + waver)) + Vector3.up * (bow * (0.75f - 0.12f * i + waver));
                        }
                        else
                        {
                            float close = (t - 0.62f) / 0.38f;
                            _at[p] = body + Quaternion.Euler(0f, turns * close, 0f) * back * (Round + waver * 0.5f) + Vector3.up * (height * (1f - 0.35f * close));
                        }
                    }

                    line.positionCount = Points;
                    line.SetPositions(_at);
                }

                KeeperLight.Shine(line, _block, KeeperLight.Violet, KeeperLight.Pale, reach > 0.02f ? strength : 0f);
            }
        }
    }
}
