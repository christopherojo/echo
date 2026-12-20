using Echo.Arena;
using Echo.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Arena encounter HUD: a status line at the top, a big banner between waves and at the end, and the boss's health
    /// and guard bars at the bottom while it is alive. Placeholder UI built in code.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class ArenaHud : MonoBehaviour
    {
        const string BossName = "The Bulwark";

        [SerializeField] WaveArena _arena;

        Font _font;
        Text _status;
        Text _banner;
        RectTransform _bossRoot;
        RectTransform _bossHealthFill;
        RectTransform _bossPoiseFill;
        Text _bossLabel;

        public string StatusText => _status != null ? _status.text : string.Empty;
        public string BannerText => _banner != null && _banner.gameObject.activeSelf ? _banner.text : string.Empty;
        public bool BossBarVisible => _bossRoot != null && _bossRoot.gameObject.activeSelf;

        void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _status = CreateText("Arena Status", new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(900f, 40f), 28);
            _banner = CreateText("Arena Banner", new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1200f, 120f), 72);
            CreateBossBar();
        }

        void LateUpdate()
        {
            if (_arena == null || _arena.State == null)
            {
                return;
            }

            EncounterState state = _arena.State;
            string wave = $"Wave {state.WaveIndex + 1}/{state.WaveCount}";
            string banner = null;
            switch (state.Phase)
            {
                case EncounterPhase.Waiting:
                    _status.text = "Step into the circle to the north to start the arena";
                    break;
                case EncounterPhase.Intermission:
                    _status.text = wave;
                    banner = state.CurrentWave.Boss ? $"{BossName} approaches" : $"Wave {state.WaveIndex + 1}";
                    break;
                case EncounterPhase.Fighting:
                    _status.text = $"{wave}  -  {_arena.Alive.Count} left";
                    break;
                case EncounterPhase.Cleared:
                    _status.text = string.Empty;
                    banner = "Arena cleared!";
                    break;
                case EncounterPhase.Failed:
                    _status.text = string.Empty;
                    banner = "Defeated";
                    break;
            }

            _banner.gameObject.SetActive(banner != null);
            if (banner != null)
            {
                _banner.text = banner;
            }

            Enemy boss = _arena.ActiveBoss;
            _bossRoot.gameObject.SetActive(boss != null);
            if (boss != null)
            {
                SetFill(_bossHealthFill, boss.Health.Fraction);
                var config = (BossConfig)boss.Config;
                SetFill(_bossPoiseFill, boss.Boss.Poise / config.Poise);
                _bossLabel.text = boss.Boss.IsStunned ? $"{BossName}  -  STAGGERED" : boss.Boss.IsPhaseTwo ? $"{BossName}  -  ENRAGED" : BossName;
            }
        }

        static void SetFill(RectTransform fill, float fraction)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        }

        void CreateBossBar()
        {
            _bossRoot = new GameObject("Boss Bar", typeof(RectTransform)).GetComponent<RectTransform>();
            _bossRoot.SetParent(transform, false);
            _bossRoot.anchorMin = _bossRoot.anchorMax = _bossRoot.pivot = new Vector2(0.5f, 0f);
            _bossRoot.anchoredPosition = new Vector2(0f, 60f);
            _bossRoot.sizeDelta = new Vector2(900f, 30f);

            Image back = CreateImage("Back", _bossRoot, new Color(0f, 0f, 0f, 0.6f));
            _bossHealthFill = CreateImage("Health", _bossRoot, new Color(0.85f, 0.25f, 0.2f)).rectTransform;
            _bossHealthFill.offsetMin = new Vector2(3f, 3f);
            _bossHealthFill.offsetMax = new Vector2(-3f, -3f);

            // Guard: thin bar under the health bar; empty means a stagger.
            RectTransform poiseBack = CreateImage("Guard Back", _bossRoot, new Color(0f, 0f, 0f, 0.6f)).rectTransform;
            poiseBack.anchorMin = new Vector2(0f, 0f);
            poiseBack.anchorMax = new Vector2(1f, 0f);
            poiseBack.pivot = new Vector2(0.5f, 1f);
            poiseBack.sizeDelta = new Vector2(0f, 10f);
            poiseBack.anchoredPosition = new Vector2(0f, -4f);
            _bossPoiseFill = CreateImage("Guard", poiseBack, new Color(1f, 0.85f, 0.35f)).rectTransform;
            back.raycastTarget = false;

            _bossLabel = new GameObject("Name", typeof(RectTransform)).AddComponent<Text>();
            _bossLabel.rectTransform.SetParent(_bossRoot, false);
            _bossLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            _bossLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            _bossLabel.rectTransform.pivot = new Vector2(0.5f, 0f);
            _bossLabel.rectTransform.sizeDelta = new Vector2(0f, 34f);
            StyleText(_bossLabel, 26, TextAnchor.LowerCenter);
            _bossRoot.gameObject.SetActive(false);
        }

        Text CreateText(string name, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            text.rectTransform.SetParent(transform, false);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = anchor;
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = size;
            StyleText(text, fontSize, TextAnchor.MiddleCenter);
            return text;
        }

        void StyleText(Text text, int fontSize, TextAnchor alignment)
        {
            text.font = _font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
        }

        static Image CreateImage(string name, RectTransform parent, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
