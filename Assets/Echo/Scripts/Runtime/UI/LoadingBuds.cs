using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>Everybody is ready and the stage still loads: a blossom whose petals light up one after the other.</summary>
    public sealed class LoadingBuds : MonoBehaviour
    {
        const int Petals = 5;

        readonly Image[] _petals = new Image[Petals];
        CanvasGroup _group;
        float _time;

        public static LoadingBuds Create(Transform parent)
        {
            LoadingBuds buds = InkUi.Child<LoadingBuds>("Loading", parent);
            InkUi.Place(buds, 0f, -440f, 100f, 100f);
            EchoGlyphs glyphs = EchoGlyphs.Load();
            buds._group = buds.gameObject.AddComponent<CanvasGroup>();
            Color night = InkUi.Night;
            night.a = 0.6f;
            InkUi.Picture("Blot", buds.transform, glyphs.Blot, night, 0f, 0f, 130f, 130f);
            for (int i = 0; i < Petals; i++)
            {
                buds._petals[i] = InkUi.Picture("Petal", buds.transform, glyphs.Petal, InkUi.Gold, 0f, 0f, 92f, 92f);
                buds._petals[i].transform.localRotation = Quaternion.Euler(0f, 0f, -72f * i);
            }

            buds.Tick(0f);
            return buds;
        }

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            _group.alpha = InkUi.Part(_time, 0.15f, 0.3f);
            for (int i = 0; i < Petals; i++)
            {
                float behind = Mathf.Repeat(_time * 1.1f - (float)i / Petals, 1f);
                InkUi.Fade(_petals[i], Mathf.Lerp(1f, 0.16f, InkUi.InOut(behind)));
            }
        }
    }
}
