using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Little flames in a ring round something that can be struck out: as many as it still takes. One that goes out flares white and is gone.
    /// </summary>
    public sealed class KeeperFlames
    {
        readonly MeshRenderer[] _flames;
        readonly float[] _burns, _flare;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        /// <param name="light">A round light (<see cref="KeeperLight.Made"/>, shape 1).</param>
        public KeeperFlames(Transform parent, Material light, int most)
        {
            _flames = new MeshRenderer[most];
            _burns = new float[most];
            _flare = new float[most];
            for (int i = 0; i < most; i++)
            {
                _flames[i] = KeeperLight.Halo(parent, "Flame", light);
                _flames[i].enabled = false;
            }
        }

        /// <param name="left">So many burn.</param>
        /// <param name="of">So many there were: their places in the ring.</param>
        /// <param name="struck">Those that are missing were struck out, and don't just fade.</param>
        public void Show(Vector3 middle, int left, int of, float radius, float size, bool struck, float dt)
        {
            for (int i = 0; i < _flames.Length; i++)
            {
                bool burns = i < left;
                if (!burns && _burns[i] > 0.5f && struck)
                {
                    _flare[i] = 1f;
                }

                _burns[i] = burns ? Mathf.MoveTowards(_burns[i], 1f, dt * 4f) : struck ? 0f : Mathf.MoveTowards(_burns[i], 0f, dt * 5f);
                _flare[i] = Mathf.MoveTowards(_flare[i], 0f, dt / 0.35f);
                float strength = _burns[i] * (1.5f + 0.3f * Mathf.Sin(Time.time * 11f + i * 2.3f)) + _flare[i] * 3f;
                if (strength > 0.004f)
                {
                    float turn = (i / (float)Mathf.Max(1, of) + Time.time * 0.12f) * Mathf.PI * 2f;
                    Vector3 at = middle + new Vector3(Mathf.Cos(turn), 0.07f * Mathf.Sin(Time.time * 3f + i), Mathf.Sin(turn)) * radius;
                    float wide = size * (1f + 1.6f * _flare[i]);
                    KeeperLight.FaceCamera(_flames[i].transform, at, wide);
                    _flames[i].transform.localScale = new Vector3(wide * 0.75f, wide * 1.35f, 1f);
                }

                KeeperLight.Shine(_flames[i], _block, Color.Lerp(KeeperLight.Violet, Color.white, _flare[i]), KeeperLight.Pale, strength);
            }
        }
    }
}
