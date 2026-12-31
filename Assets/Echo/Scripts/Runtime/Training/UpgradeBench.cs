using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Progression;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Training
{
    /// <summary>
    /// The place to try upgrades out (N396). Three flowers stand in a row, a bud, one half open and one in full bloom: whoever strikes
    /// one has none, some or all of the upgrades from then on, and a light in their colour hangs over it. The stone behind them opens a
    /// panel with every upgrade by itself. Each player has their own; when the stage is left everybody has again what they came with.
    /// </summary>
    public sealed class UpgradeBench : StonePanel
    {
        const int Sets = 4;
        const float LightSize = 0.34f, LightsApart = 0.5f;

        static readonly string[] SetNames = { "None", "Some", "All", "Mine" };

        [Tooltip("The bud, the half open one, the one in full bloom.")]
        [SerializeField] StrikePlate[] _flowers = new StrikePlate[0];

        [Tooltip("So high over a flower hang the lights of whoever has it (m).")]
        [SerializeField] float _lightsAt = 1.95f;

        readonly Dictionary<UpgradeKind, (Image[] Pips, PenText Now)> _rows = new Dictionary<UpgradeKind, (Image[], PenText)>();
        HandLight[] _lights;
        UpgradeSet?[] _sets;
        SharedProgression _progress;

        /// <summary>What the panel shows, for whoever has it open.</summary>
        int[] _shown = new int[0];
        bool _isOwn;

        static ProgressionConfig Config => JourneyProgression.Current.Config;

        /// <summary>For tests: the cell of one kind.</summary>
        public static int CellOf(UpgradeKind kind) => Sets + (int)kind;

        protected override void Awake()
        {
            base.Awake();
            _lights = new HandLight[Echo.Session.PlayerDeviceRoster.MaxPlayers];
            _sets = new UpgradeSet?[_lights.Length];
            for (int i = 0; i < _lights.Length; i++)
            {
                _lights[i] = new HandLight(transform, LightSize);
            }

            foreach (StrikePlate flower in _flowers)
            {
                flower.Struck += OnFlower;
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (StrikePlate flower in _flowers)
            {
                if (flower != null)
                {
                    flower.Struck -= OnFlower;
                }
            }

            // Nothing of it goes on the journey.
            _progress?.StopTryingOut();
        }

        void OnFlower(StrikePlate flower, HitInfo hit)
        {
            PlayerController player = PracticeNear.Of(_joinManager, hit.AttackerIndex);
            if (hit.IsEcho || player == null || player.IsDead)
            {
                return;
            }

            var set = (UpgradeSet)System.Array.IndexOf(_flowers, flower);
            ShardBurst.Spawn(ShardBurst.DefaultMaterial, flower.transform.position + Vector3.up * 1.3f, Vector3.up, PracticeCheer.ColourOf(player.PlayerIndex), InkUi.Gold, 14, 4.6f, 0.13f);
            Give(player, set);
        }

        /// <summary>What this player has now, by the number of its kind.</summary>
        public int[] PicksOf(int player) => JourneyProgression.Current.UpgradesFor(player).Picks();

        /// <summary>Which of the sets that is; null for a mixture.</summary>
        public UpgradeSet? SetOf(int player) => UpgradeSets.Of(PicksOf(player), Config, OwnOf(player));

        static int[] OwnOf(int player) => JourneyProgression.Current.OwnPicks(player);

        public void Give(PlayerController player, UpgradeSet set) => Give(player, UpgradeSets.Picks(set, Config, OwnOf(player.PlayerIndex)));

        void Give(PlayerController player, int[] picks)
        {
            _progress = JourneyProgression.Current;
            _progress.TryOut(player.PlayerIndex, picks);
            _sets[player.PlayerIndex] = SetOf(player.PlayerIndex);
            player.ApplyUpgrades(_progress.UpgradesFor(player.PlayerIndex), grantNew: true);
            SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.5f, pitchJitter: 0f, cooldown: 0.05f, worldPos: player.transform.position);
            Refresh();
        }

        protected override void Update()
        {
            base.Update();
            for (int i = 0; i < _lights.Length; i++)
            {
                PlayerController player = i < _joinManager.Players.Count ? _joinManager.Players[i] : null;
                UpgradeSet? set = player != null ? _sets[i] : null;
                bool shows = set.HasValue && (int)set.Value < _flowers.Length;
                Vector3 over = shows ? _flowers[(int)set.Value].transform.position : transform.position;
                float aside = (i - (_joinManager.Players.Count - 1) * 0.5f) * LightsApart;
                _lights[i].Tick(Time.deltaTime, shows, over + new Vector3(aside, _lightsAt, 0f), shows ? PracticeCheer.ColourOf(i) : (Color?)null);
            }
        }

        // ---- The panel -----------------------------------------------------------------------------------------------------

        protected override int First => (int)(SetOf(Opener) ?? UpgradeSet.None);

        protected override bool IsChosen(int cell) => cell < Sets
            ? cell == (int)UpgradeSet.Own ? _isOwn : _sets[Opener] is UpgradeSet set && cell == (int)set
            : cell < Sets + _shown.Length && _shown[cell - Sets] > 0;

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
                cell.Press = () => Give(_joinManager.Players[Opener], (UpgradeSet)index);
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
            int[] picks = PicksOf(Opener);
            bool full = picks[(int)kind] >= Config.MostOf(kind);
            int[] next = around && full ? UpgradeSets.Step(picks, kind, -picks[(int)kind], Config) : UpgradeSets.Step(picks, kind, by, Config);
            if (next[(int)kind] == picks[(int)kind])
            {
                Answer(false);
                return;
            }

            Give(_joinManager.Players[Opener], next);
        }

        void Refresh()
        {
            if (!IsOpen)
            {
                return;
            }

            int[] picks = _shown = PicksOf(Opener);
            _sets[Opener] = SetOf(Opener);
            _isOwn = System.Linq.Enumerable.SequenceEqual(picks, UpgradeSets.Picks(UpgradeSet.Own, Config, OwnOf(Opener)));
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
