using Echo.Bosses;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>A column of light on one place: here. The lake shows it as well.</summary>
    public sealed class LightColumn : MonoBehaviour
    {
        MaterialPropertyBlock _block;
        Material _ribbon, _round;
        LineRenderer _wide, _core;
        MeshRenderer _foot;
        float _high, _size;

        /// <summary>How brightly it should shine (0 to 1). It gets there by itself.</summary>
        public float Wanted { get; set; }

        public float Shown { get; private set; }

        /// <param name="light">Echo/KeeperLight.</param>
        public static LightColumn Create(Transform parent, string name, Material light, float high, float size)
        {
            var column = new GameObject(name).AddComponent<LightColumn>();
            column.transform.SetParent(parent, false);
            (column._high, column._size) = (high, size);
            column._block = new MaterialPropertyBlock();
            column._ribbon = KeeperLight.Made(light, 0, 0.35f, 0.45f, 0.2f, 0f);
            column._round = KeeperLight.Made(light, 1, 0.2f, 0f, 0.15f);

            // Full at its foot, nothing at its top.
            var fades = new Gradient();
            fades.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.75f, 0.45f), new GradientAlphaKey(0f, 1f) });
            column._wide = KeeperLight.Line(column.transform, "Column", column._ribbon, size);
            column._core = KeeperLight.Line(column.transform, "Heart", column._ribbon, size * 0.28f);
            column._wide.colorGradient = column._core.colorGradient = fades;
            column._foot = KeeperLight.Halo(column.transform, "Foot", column._round);
            return column;
        }

        void OnDestroy()
        {
            Destroy(_ribbon);
            Destroy(_round);
        }

        /// <summary>Blazes up at once, and falls back to what is wanted.</summary>
        public void Flare() => Shown = 1.8f;

        void LateUpdate()
        {
            Shown = Mathf.MoveTowards(Shown, Wanted, Time.deltaTime * 1.8f);
            Vector3 foot = transform.position;
            float beats = 0.86f + 0.14f * Mathf.Sin(Time.time * 3f);
            foreach (LineRenderer line in new[] { _wide, _core })
            {
                line.positionCount = 2;
                line.SetPosition(0, foot);
                line.SetPosition(1, foot + Vector3.up * _high);
                KeeperLight.Shine(line, _block, KeeperLight.Warm, KeeperLight.WarmPale, Shown * beats * (line == _core ? 1.1f : 0.75f));
            }

            KeeperLight.FaceCamera(_foot.transform, foot + Vector3.up * 0.4f, _size * 2.4f, 0.6f);
            KeeperLight.Shine(_foot, _block, KeeperLight.Warm, KeeperLight.WarmPale, Shown * beats * 0.8f);
        }
    }
}
