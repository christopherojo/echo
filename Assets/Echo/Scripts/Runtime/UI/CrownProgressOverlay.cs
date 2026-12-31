using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// The crown put together again, as a picture and without a word: when a part of it is found, the crown shows for a moment as
    /// far as it is whole, the new piece settles into its gap or the new clasp over its break, and the next empty place lights up.
    /// Play goes on under it. It waits while the word for a fallen boss has the screen, and leaves at once if one falls: the two
    /// are never there together. When it is over, the crown pulls the party on (<see cref="CrownPull"/>).
    /// </summary>
    public sealed class CrownProgressOverlay : MonoBehaviour
    {
        /// <summary>Its nine pieces and three clasps.</summary>
        public const int TotalCrownParts = CrownArt.Parts;
        public const float DefaultDisplayDuration = CrownShow.DefaultLength;

        const float Wide = 880f;
        const float High = 550f;
        const float Up = 120f;
        const int Petals = 9;

        public readonly struct BossShardInfo
        {
            public BossShardInfo(int shardNumber, string stageScene, string guardianName)
            {
                ShardNumber = shardNumber;
                StageScene = stageScene;
                GuardianName = guardianName;
            }

            public int ShardNumber { get; }
            public string StageScene { get; }
            public string GuardianName { get; }
        }

        static readonly BossShardInfo[] ShardCatalog =
        {
            new BossShardInfo(1, SceneNames.Awakening, "MILL HARE"),
            new BossShardInfo(2, SceneNames.WarFront, "GUARD-LORD"),
            new BossShardInfo(3, SceneNames.SaltPans, "MIRROR RAY"),
            new BossShardInfo(4, SceneNames.Greenwood, "BELFRY STAG"),
            new BossShardInfo(10, SceneNames.MusterGround, "DRUM CAPTAIN"),
            new BossShardInfo(5, SceneNames.BuriedPass, "CLOCKHORN RAM"),
            new BossShardInfo(6, SceneNames.Ashforge, "KILN PANGOLIN"),
            new BossShardInfo(11, SceneNames.LastSpan, "CABLEWRIGHT"),
            new BossShardInfo(7, SceneNames.Fenlight, "LANTERN HERON"),
            new BossShardInfo(12, SceneNames.FenFerry, "FERRY WARDEN"),
            new BossShardInfo(8, SceneNames.LostValley, "VALLEY HOUNDS"),
            new BossShardInfo(9, SceneNames.OldCapital, "LANTERN KEEPER"),
        };

        static readonly HashSet<int> RecoveredShards = new HashSet<int>();
        static CrownProgressOverlay _current;

        readonly Image[] _petals = new Image[Petals];
        CrownShow _show;
        CanvasGroup _page;
        Image _incoming;
        Image _outline;
        Image _bloom;
        Image _ring;
        Image _next;
        Image _nextGlow;
        Vector2 _place;
        int _shard;
        bool _closing;
        Action _onFinished;

        /// <summary>True from the moment a part is found until the crown has gone again.</summary>
        public static bool IsShowing => _current != null && !_current._closing;

        public static CrownProgressOverlay Current => _current;

        /// <summary>How many parts have been found since the game was started (0..12).</summary>
        public static int RecoveredCount => RecoveredShards.Count;

        /// <summary>All 12 parts in the order of the journey.</summary>
        public static IReadOnlyList<BossShardInfo> AllShards => ShardCatalog;

        public int DisplayedShardNumber => _shard;
        public int DisplayedRecoveredCount { get; private set; }

        /// <summary>The part whose empty place lights up; 0: the crown is whole.</summary>
        public int NextPart { get; private set; }
        public bool HasLockedIn => _show.HasSettled;

        /// <summary>How much of it one can see at this moment, 0 to 1.</summary>
        public float Seen => _page.alpha;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _current = null;
            RecoveredShards.Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single)
            {
                return;
            }

            if (scene.name == SceneNames.MainMenu)
            {
                RecoveredShards.Clear();
            }

            if (_current != null)
            {
                _current._onFinished = null;
                DismissImmediate();
            }
        }

        /// <summary>True if part <paramref name="shardNumber"/> (1..12) has been recovered.</summary>
        public static bool IsShardRecovered(int shardNumber) => RecoveredShards.Contains(shardNumber);

        /// <summary>Resets recovered shard state (for fresh journeys and tests).</summary>
        public static void ResetProgress()
        {
            RecoveredShards.Clear();
            DismissImmediate();
        }

        /// <summary>Whose part <paramref name="shardNumber"/> (1..12) is, and where.</summary>
        public static BossShardInfo InfoForShard(int shardNumber) => ShardCatalog[CrownArt.StepOf(Mathf.Clamp(shardNumber, 1, TotalCrownParts))];

        /// <summary>Looks up the canonical shard metadata for a stage scene name.</summary>
        public static bool TryInfoForScene(string sceneName, out BossShardInfo info)
        {
            if (!string.IsNullOrEmpty(sceneName))
            {
                for (int i = 0; i < ShardCatalog.Length; i++)
                {
                    if (string.Equals(ShardCatalog[i].StageScene, sceneName, StringComparison.Ordinal))
                    {
                        info = ShardCatalog[i];
                        return true;
                    }
                }
            }

            info = ShardCatalog[0];
            return false;
        }

        /// <summary>Remembers that part <paramref name="shardNumber"/> (1..12) was found and shows the crown with it.</summary>
        /// <param name="guardianName">Not shown any more; whose part it was.</param>
        /// <param name="onFinished">When it has gone again, however that came about.</param>
        public static CrownProgressOverlay ShowShardRecovered(int shardNumber, string guardianName = null, float displayDuration = DefaultDisplayDuration, Action onFinished = null)
        {
            DismissImmediate();
            int shard = Mathf.Clamp(shardNumber, 1, TotalCrownParts);
            RecoveredShards.Add(shard);
            var overlay = new GameObject($"Crown ({shard} of {TotalCrownParts})").AddComponent<CrownProgressOverlay>();
            overlay._shard = shard;
            overlay._show = new CrownShow(displayDuration);
            overlay._onFinished = onFinished;
            overlay.Build();
            _current = overlay;
            return overlay;
        }

        /// <summary>The same for the part that belongs to a stage.</summary>
        public static CrownProgressOverlay ShowShardRecoveredForScene(string sceneName, float displayDuration = DefaultDisplayDuration, Action onFinished = null)
        {
            TryInfoForScene(sceneName, out BossShardInfo info);
            return ShowShardRecovered(info.ShardNumber, info.GuardianName, displayDuration, onFinished);
        }

        /// <summary>Takes it off the screen at once.</summary>
        public static void DismissImmediate()
        {
            if (_current != null)
            {
                _current.Close();
            }
        }

        void Close()
        {
            _closing = true;
            if (_current == this)
            {
                _current = null;
            }

            if (Application.isPlaying)
            {
                Destroy(gameObject);
            }
            else
            {
                DestroyImmediate(gameObject);
            }

            Action finished = _onFinished;
            _onFinished = null;
            finished?.Invoke();
        }

        void OnDestroy()
        {
            if (_current == this)
            {
                _current = null;
            }
        }

        void Update()
        {
            if (_closing)
            {
                return;
            }

            bool settled = _show.Tick(Time.unscaledDeltaTime, GamePause.IsPaused || BossVictoryOverlay.IsOnScreen);
            if (settled)
            {
                SoundPlayer.PlayCue(lib => lib.FlaskRefill, volume: 0.7f, pitchJitter: 0f, cooldown: 0.05f);
            }

            Draw();
            if (_show.IsOver)
            {
                PullOn();
                Close();
            }
        }

        /// <summary>From whoever is there to the way out. Where a guard keeps the way, its light flies by itself as soon as it is open.</summary>
        static void PullOn()
        {
            if (FindAnyObjectByType<OnwardLight>() != null)
            {
                return;
            }

            PlayerJoinManager party = FindAnyObjectByType<PlayerJoinManager>();
            if (party == null)
            {
                return;
            }

            foreach (PlayerController player in party.Players)
            {
                if (player != null && !player.IsDead)
                {
                    CrownPull.FromTo(player.transform.position);
                    return;
                }
            }
        }

        void Draw()
        {
            bool shown = !GamePause.IsPaused && !BossVictoryOverlay.IsOnScreen;
            _page.alpha = shown ? _show.Page : 0f;

            // Up out of the hands that found it, turning until it fits, larger while it is near.
            float way = _show.Way;
            float left = 1f - way;
            _incoming.rectTransform.anchoredPosition = Vector2.Lerp(_place, new Vector2(0f, -330f), left);
            _incoming.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (_place.x < 0f ? 24f : -24f) * left);
            _incoming.rectTransform.localScale = Vector3.one * (1f + 0.55f * left + 0.09f * _show.Flash);
            InkUi.Fade(_incoming, Mathf.Clamp01(way * 5f));
            InkUi.Fade(_outline, 0.5f * left);

            float flash = _show.Flash;
            float spread = 1f - flash;
            InkUi.Fade(_bloom, _show.HasSettled ? 0.16f + 0.84f * flash : 0.35f * way);
            _bloom.transform.localScale = Vector3.one * (1f + 0.7f * flash);
            InkUi.Fade(_ring, _show.HasSettled ? 0.8f * flash : 0f);
            _ring.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.7f, spread);
            for (int i = 0; i < Petals; i++)
            {
                float turn = i * Mathf.PI * 2f / Petals + 0.3f;
                float far = Mathf.Lerp(30f, 150f + 34f * (i % 3), spread);
                _petals[i].rectTransform.anchoredPosition = _place + new Vector2(Mathf.Cos(turn) * far, Mathf.Sin(turn) * far - 40f * spread * spread);
                _petals[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg - 90f + 130f * spread);
                InkUi.Fade(_petals[i], _show.HasSettled ? Mathf.Clamp01(flash * 2.2f) : 0f);
            }

            if (_next != null)
            {
                float pulse = 0.72f + 0.28f * Mathf.Sin(_show.Time * 7f);
                InkUi.Fade(_next, Mathf.Lerp(0.3f, 1f, _show.Next * pulse));
                InkUi.Fade(_nextGlow, 0.4f * _show.Next * pulse);
            }
        }

        void Build()
        {
            CrownArt art = CrownArt.Load();
            EchoGlyphs glyphs = EchoGlyphs.Load();
            InkUi.Screen(gameObject, 125);
            _page = gameObject.AddComponent<CanvasGroup>();
            _page.alpha = 0f;
            _page.blocksRaycasts = false;
            _page.interactable = false;

            // A pull of the brush behind it, so that it reads on snow as on night.
            Color night = InkUi.Night;
            night.a = 0.76f;
            InkUi.Picture("Ink", transform, glyphs.Board, night, 0f, Up - 42f, Wide * 1.32f, High * 1.12f);
            night.a = 0.7f;
            InkUi.Picture("Dark", transform, glyphs.Glow, night, 0f, Up - 42f, Wide * 1.9f, High * 1.9f);

            RectTransform crown = InkUi.Child<RectTransform>("Crown", transform);
            InkUi.Place(crown, 0f, Up, Wide, High);
            _place = Vector2.Scale(art.PlaceOf(_shard), new Vector2(Wide, High));
            var there = new bool[TotalCrownParts + 1];
            int next = 0;
            int step = CrownArt.StepOf(_shard);
            for (int i = 0; i < TotalCrownParts; i++)
            {
                // Whoever holds this part has had the ones the journey comes to before it: also after coming back to a saved journey,
                // and also a clasp whose guard still kept none when they were beaten.
                int part = CrownArt.At(i);
                there[part] = i <= step || RecoveredShards.Contains(part);
                DisplayedRecoveredCount += there[part] ? 1 : 0;
                next = next == 0 && !there[part] ? part : next;
            }

            NextPart = next;
            for (int piece = 1; piece <= CrownArt.Pieces; piece++)
            {
                if (piece != _shard && there[piece])
                {
                    Whole($"Piece {piece}", crown, CrownArt.Of(art.Pictures, piece), Color.white);
                }
                else if (piece != _shard && piece != next)
                {
                    Whole($"Gap {piece}", crown, CrownArt.Of(art.Lines, piece), new Color(InkUi.Cream.r, InkUi.Cream.g, InkUi.Cream.b, 0.42f));
                }
            }

            _outline = Whole("Its Gap", crown, CrownArt.Of(art.Lines, _shard), InkUi.Gold);
            if (next > 0)
            {
                Vector2 at = Vector2.Scale(art.PlaceOf(next), new Vector2(Wide, High));
                _nextGlow = InkUi.Picture("Next Light", crown, glyphs.Glow, InkUi.Gold, at.x, at.y, 330f, 330f);
                _next = Whole("Next Gap", crown, CrownArt.Of(art.Lines, next), InkUi.Gold);
            }

            _bloom = InkUi.Picture("Bloom", crown, glyphs.Glow, new Color(1f, 0.86f, 0.55f), _place.x, _place.y, 520f, 520f);
            _incoming = Whole($"Piece {_shard}", crown, CrownArt.Of(art.Pictures, _shard), Color.white);
            // It turns round its own middle, not round the crown's.
            Vector2 share = art.PlaceOf(_shard);
            _incoming.rectTransform.pivot = share + new Vector2(0.5f, 0.5f);
            // The clasps lie over the pieces they hold. Where one is still missing nothing shows it before its turn comes: the band has no gap there.
            for (int clasp = CrownArt.Pieces + 1; clasp <= TotalCrownParts; clasp++)
            {
                if (clasp != _shard && there[clasp])
                {
                    Whole($"Clasp {clasp}", crown, CrownArt.Of(art.Pictures, clasp), Color.white);
                }
            }

            if (CrownArt.IsClasp(_shard))
            {
                _incoming.transform.SetAsLastSibling();
            }

            _ring = InkUi.Picture("Ring", crown, glyphs.Ring, InkUi.Cream, _place.x, _place.y, 300f, 300f);
            for (int i = 0; i < Petals; i++)
            {
                _petals[i] = InkUi.Picture("Petal", crown, glyphs.Petal, i % 3 == 0 ? InkUi.Cream : InkUi.Gold, 0f, 0f, 40f, 40f);
            }

            Draw();
        }

        static Image Whole(string name, Transform crown, Sprite picture, Color color) => InkUi.Picture(name, crown, picture, color, 0f, 0f, Wide, High);
    }
}
