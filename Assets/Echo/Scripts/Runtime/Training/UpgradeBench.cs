using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using Echo.Progression;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Training
{
    /// <summary>
    /// The stone to try upgrades out (N396, N404). It opens a panel: none, some or all of the upgrades, or each by itself, and that
    /// mixture stays while one looks at the others. Each player has their own; when the stage is left everybody has again what they
    /// came with.
    /// </summary>
    public sealed class UpgradeBench : StonePanel
    {
        const int Sets = 4;

        static readonly string[] SetNames = { "None", "Some", "All", "Custom" };

        readonly Dictionary<UpgradeKind, (Image[] Pips, PenText Now)> _rows = new Dictionary<UpgradeKind, (Image[], PenText)>();
        readonly UpgradeChoice[] _choices = new UpgradeChoice[Echo.Session.PlayerDeviceRoster.MaxPlayers];
        SharedProgression _progress;

        static ProgressionConfig Config => JourneyProgression.Current.Config;

        /// <summary>For tests: the cell of one kind.</summary>
        public static int CellOf(UpgradeKind kind) => Sets + (int)kind;

        protected override void OnDestroy()
        {
            base.OnDestroy();

            // Nothing of it goes on the journey.
            _progress?.StopTryingOut();
        }

        /// <summary>What this player has now, by the number of its kind.</summary>
        public int[] PicksOf(int player) => JourneyProgression.Current.UpgradesFor(player).Picks();

        public UpgradeSet SetOf(int player) => ChoiceOf(player).Set;

        /// <summary>Until they have tried something it is what they came with.</summary>
        UpgradeChoice ChoiceOf(int player)
        {
            SharedProgression progress = JourneyProgression.Current;
            if (_choices[player] == null || !progress.TriesOut(player))
            {
                _choices[player] = new UpgradeChoice(Config, progress.OwnPicks(player));
            }

            return _choices[player];
        }

        void Give(PlayerController player, UpgradeChoice choice)
        {
            _progress = JourneyProgression.Current;
            _progress.TryOut(player.PlayerIndex, choice.Picks);
            player.ApplyUpgrades(_progress.UpgradesFor(player.PlayerIndex), grantNew: true);
            SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.5f, pitchJitter: 0f, cooldown: 0.05f, worldPos: player.transform.position);
            Refresh();
        }

        // ---- The panel -----------------------------------------------------------------------------------------------------

        protected override int First => (int)SetOf(Opener);

        protected override bool IsChosen(int cell) => cell < Sets
            ? cell == (int)SetOf(Opener)
            : cell < Sets + PlayerUpgrades.All.Length && JourneyProgression.Current.UpgradesFor(Opener).CountOf((UpgradeKind)(cell - Sets)) > 0;

        protected override void Draw()
        {
            int kinds = PlayerUpgrades.All.Length;
            var cells = new int[kinds + 2];
            System.Array.Fill(cells, 1);
            cells[0] = Sets;
            _rows.Clear();
            Lay("Upgrade Panel", cells, (int[])cells.Clone(), new HashSet<int> { 1, kinds + 1 });
            Refresh();
        }

        protected override void Fill(Cell cell, int index, float width)
        {
            if (index < Sets)
            {
                cell.Words = SymbolNames.Write(cell.Root, SetNames[index], InkUi.Cream, 0f, 0f, width - 14f, 25);
                cell.Press = () =>
                {
                    UpgradeChoice choice = ChoiceOf(Opener);
                    choice.Take((UpgradeSet)index);
                    Give(_joinManager.Players[Opener], choice);
                };
                return;
            }

            if (index >= Sets + PlayerUpgrades.All.Length)
            {
                FillBack(cell, width);
                return;
            }

            // Its sign, its name, a mark for each time it can be chosen, what it gives now, and faint what it gives at most.
            EchoGlyphs glyphs = EchoGlyphs.Load();
            var kind = (UpgradeKind)(index - Sets);
            int most = Config.MostOf(kind);
            InkUi.Picture("Sign", cell.Root, glyphs.GainOf(kind), InkUi.Cream, -width * 0.5f + 30f, 0f, 36f, 36f);
            cell.Words = SymbolNames.Write(cell.Root, UpgradeWords.What(kind), InkUi.Cream, -width * 0.5f + 136f, 0f, 164f, 24);
            var pips = new Image[most];
            for (int i = 0; i < most; i++)
            {
                pips[i] = InkUi.Picture("Mark", cell.Root, glyphs.Diamond, InkUi.Gold, 4f + (i - (most - 1) * 0.5f) * 27f, 0f, 24f, 24f);
            }

            PenText now = SymbolNames.Write(cell.Root, string.Empty, InkUi.Gold, 130f, 0f, 118f, 26);
            SymbolNames.Write(cell.Root, UpgradeWords.Gives(kind, most, Config), new Color(InkUi.Cream.r, InkUi.Cream.g, InkUi.Cream.b, 0.45f), 236f, 0f, 100f, 21);
            _rows[kind] = (pips, now);
            cell.Press = () => StepOf(kind, 1, around: true);
        }

        protected override bool Sideways(Vector2Int step)
        {
            int kind = Cursor - Sets;
            if (step.x == 0 || kind < 0 || kind >= PlayerUpgrades.All.Length)
            {
                return false;
            }

            StepOf((UpgradeKind)kind, step.x > 0 ? 1 : -1, around: false);
            return true;
        }

        /// <param name="around">After the most there is none again: with a press one only goes one way.</param>
        void StepOf(UpgradeKind kind, int by, bool around)
        {
            UpgradeChoice choice = ChoiceOf(Opener);
            if (!choice.Step(kind, by, around))
            {
                Answer(false);
                return;
            }

            Give(_joinManager.Players[Opener], choice);
        }

        void Refresh()
        {
            if (!IsOpen)
            {
                return;
            }

            int[] picks = PicksOf(Opener);
            foreach (KeyValuePair<UpgradeKind, (Image[] Pips, PenText Now)> row in _rows)
            {
                int count = picks[(int)row.Key];
                for (int i = 0; i < row.Value.Pips.Length; i++)
                {
                    InkUi.Fade(row.Value.Pips[i], i < count ? 1f : 0.18f);
                }

                row.Value.Now.text = count > 0 ? UpgradeWords.Gives(row.Key, count, Config) : "-";
            }
        }
    }
}
