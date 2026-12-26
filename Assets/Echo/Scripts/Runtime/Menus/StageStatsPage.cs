using Echo.Bosses;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Echo.Menus
{
    /// <summary>
    /// This stage's numbers whenever one wants them, on the same page that comes at its end (<see cref="StageSummaryPanel"/>).
    /// In the pause menu it is that page; while playing it is only its rows, smaller, with the game going on behind.
    /// It never comes in a boss fight, and a click of the stick has to be held for a moment: pressing the stick hard while
    /// running clicks it too.
    /// </summary>
    public sealed class StageStatsPage : MonoBehaviour
    {
        const float SmallSize = 0.72f;
        const float HoldTime = 0.35f;

        static bool _bossFight;

        PlayerJoinManager _party;
        ResourceRequest _figures;
        StageSummaryPanel _page;
        bool _small;
        Gamepad _held;
        float _heldFor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Listen()
        {
            _bossFight = false;
            BossGround.FightStarted -= BossFightStarts;
            BossGround.FightStarted += BossFightStarts;
            BossGround.FightEnded -= BossFightEnds;
            BossGround.FightEnded += BossFightEnds;
            // Whoever leaves in the middle of a fight has no end of it.
            SceneManager.sceneLoaded -= NewScene;
            SceneManager.sceneLoaded += NewScene;
        }

        static void BossFightStarts() => _bossFight = true;

        static void BossFightEnds() => _bossFight = false;

        static void NewScene(Scene scene, LoadSceneMode mode) => _bossFight &= mode == LoadSceneMode.Additive;

        /// <param name="small">Without the two guards, over the running game.</param>
        /// <returns>Null while there is nothing to tell, and the small one in a boss fight.</returns>
        public static StageStatsPage Open(Transform parent, PlayerJoinManager party, bool small)
        {
            if (party == null || party.Stats == null || small && _bossFight)
            {
                return null;
            }

            StageStatsPage page = InkUi.Child<StageStatsPage>("Stage Stats Page", parent);
            InkUi.Stretch(page);
            page._party = party;
            page._small = small;
            if (small)
            {
                page._held = ClickedStick();
                if (page._held == null)
                {
                    page.Fill(null);
                }
            }
            else
            {
                page._figures = GuardFigures.LoadAsync();
            }

            return page;
        }

        static Gamepad ClickedStick()
        {
            foreach (Gamepad pad in Gamepad.all)
            {
                if (pad.leftStickButton.wasPressedThisFrame)
                {
                    return pad;
                }
            }

            return null;
        }

        void Update()
        {
            if (_small && _bossFight)
            {
                Destroy(gameObject);
                return;
            }

            if (_held != null)
            {
                _heldFor += Time.unscaledDeltaTime;
                if (!_held.leftStickButton.isPressed)
                {
                    Destroy(gameObject);
                    return;
                }

                if (_heldFor >= HoldTime)
                {
                    _held = null;
                    Fill(null);
                }
            }

            if (_page == null && _figures != null && _figures.isDone)
            {
                Fill(_figures.asset as GuardFigures);
                _figures = null;
            }

            if (_page != null)
            {
                _page.Tick(Time.unscaledDeltaTime);
            }
        }

        void Fill(GuardFigures figures)
        {
            string scene = SceneManager.GetActiveScene().name;
            LostParcels finds = LostParcels.Current;
            var finders = new int[finds != null ? finds.Total : 0];
            for (int i = 0; i < finders.Length; i++)
            {
                finders[i] = finds.FinderOf(i);
            }

            SharedProgression grown = JourneyProgression.Current;
            StageStatsSnapshot numbers = _party.Stats.Snapshot(_party.PartyConfig, scene, finders.Length, player => grown.UpgradesFor(player).TotalPicked);
            _page = StageSummaryPanel.Build(transform, numbers, figures, guards: !_small);
            if (_page == null)
            {
                return;
            }

            _page.ShowStage(new StageTally { Scene = scene, Found = finds != null ? finds.Found : 0, Total = finders.Length, Level = grown.Level }, finders);
            if (_small)
            {
                transform.localScale = Vector3.one * SmallSize;
                // Ink under the rows only, instead of the dark over the whole screen.
                _page.transform.Find("Air").gameObject.SetActive(false);
                Color ink = InkUi.Night;
                ink.a = 0.82f;
                InkUi.Picture("Ink", transform, EchoGlyphs.Load().Board, ink, 0f, 20f, 1560f, 1080f).transform.SetAsFirstSibling();
            }
        }
    }
}
