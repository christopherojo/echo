using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// The settings row in which a player picks their cloak: their mask in the colour they wear, and every colour there is as a
    /// crystal, theirs large and lit, the others' faint because they are taken.
    /// </summary>
    public static class CloakRow
    {
        /// <summary>From the first crystal to the last, and from one to the next at most.</summary>
        const float Wide = 220f, Apart = 35f;

        /// <param name="players">How many play now: only their colours are taken.</param>
        public static CycleRow Add(MenuPanel panel, int player, System.Func<int> players)
        {
            CycleRow row = panel.AddCycleRow($"Player {player + 1}", () => CloakColours.NameOf(SettingsService.Current.CloakOf(player)), direction =>
            {
                GameSettings settings = SettingsService.Current.Clone();
                settings.StepCloak(player, direction, players());
                SettingsService.Set(settings);
                // The other rows show what is taken now.
                panel.RefreshCycleRows();
            });

            EchoGlyphs glyphs = EchoGlyphs.Load();
            Transform label = row.transform.Find("Label");
            ((RectTransform)label).offsetMin = new Vector2(48f, 0f);
            Image mask = InkUi.Picture("Mask", row.transform, glyphs.Guard, Color.white, 0f, 0f, 54f, 54f);
            mask.rectTransform.anchorMin = mask.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            mask.rectTransform.anchoredPosition = new Vector2(34f, 0f);

            Transform value = row.transform.Find("Value");
            value.GetComponent<Text>().enabled = false;
            Image light = InkUi.Picture("Light", value, glyphs.Glow, Color.white, 0f, 0f, 92f, 92f);
            var crystals = new Image[CloakColours.Count];
            float step = Mathf.Min(Apart, Wide / (crystals.Length - 1)), size = Mathf.Min(28f, step);
            for (int i = 0; i < crystals.Length; i++)
            {
                crystals[i] = InkUi.Picture(CloakColours.NameOf(i), value, glyphs.Diamond, CloakColours.At(i), (i - (crystals.Length - 1) * 0.5f) * step, 0f, size, size);
            }

            row.Refreshed += Show;
            Show();
            return row;

            bool IsTaken(int cloak)
            {
                bool taken = false;
                for (int other = 0; other < players(); other++)
                {
                    taken |= other != player && SettingsService.Current.CloakOf(other) == cloak;
                }

                return taken;
            }

            void Show()
            {
                int own = SettingsService.Current.CloakOf(player);
                mask.color = Color.Lerp(CloakColours.At(own), InkUi.Cream, 0.2f);
                Color shine = CloakColours.At(own);
                shine.a = 0.75f;
                light.color = shine;
                light.rectTransform.anchoredPosition = crystals[own].rectTransform.anchoredPosition;
                for (int i = 0; i < crystals.Length; i++)
                {
                    crystals[i].rectTransform.sizeDelta = Vector2.one * (i == own ? 50f : size);
                    InkUi.Fade(crystals[i], i == own ? 1f : IsTaken(i) ? 0.16f : 0.85f);
                }
            }
        }
    }
}
