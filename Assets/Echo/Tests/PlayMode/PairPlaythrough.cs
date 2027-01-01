using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Capital;
using Echo.Enemies;
using Echo.Greenwood;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Story;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Two simulated players play the ten stages, through their devices, and what happens to them is written down: a line of JSON for
    /// each fight and for each stage, and a picture now and then. Only with -pairPlaythrough: it takes hours.
    /// -pairOut file (Logs/pair.jsonl), -pairStages Awakening,WarFront (all), -pairLevel VerySkilled or Good (both), -pairSeed 1, -pairNoPictures.
    /// Whatever they can't do is noted, and they are set past it: every stage comes to its end.
    /// </summary>
    public sealed partial class PairPlaythrough : HandsOnTests
    {
        const float Tick = 1f / 30f;

        /// <summary>Only so that a stage ends at all: the longest ones take a good pair a quarter of an hour, and longer after a few lost tries.</summary>
        const float StageLimit = 30f * 60f;
        const float FightLimit = 6f * 60f;
        const float StuckAfter = 12f;
        const float Near = 13f;
        const float PictureEvery = 20f;

        enum Doing
        {
            Walks,
            Fights,
            Solves,
            Waits,
        }

        /// <summary>One thing after another that the way through a stage asks for.</summary>
        sealed class Step
        {
            public string Name;

            /// <summary>Where they walk; or, for a riddle or a boss, where they walk first.</summary>
            public Vector3[] Way = Array.Empty<Vector3>();

            /// <summary>What each does in a frame; null for a walk.</summary>
            public Action<int> Play;
            public Func<bool> Done;

            /// <summary>What a test does instead of a player, when they can't.</summary>
            public Action Skip;
            public float Longest = 90f;
            public PairFight Fight;

            /// <summary>Common foes come first.</summary>
            public bool FoesFirst = true;

            /// <summary>These they let be: they stand where nobody can get to them.</summary>
            public Func<Enemy, bool> OutOfReach;

            /// <summary>A way of its own to a fallen partner, where one can't simply walk; true while it sees to that. Null where there is none.</summary>
            public Func<int, bool> ToFallen;

            /// <summary>They go on pressing while they are held still: that is what it asks for.</summary>
            public bool GoesOn;

            /// <summary>Somebody plays it, but not with the buttons a player has.</summary>
            public bool Shown;
            public bool Skipped;
            public float Time;
        }

        /// <summary>What a fight, or a whole stage, came to.</summary>
        sealed class Tally
        {
            public string Place;
            public string Kind;
            public readonly SortedDictionary<string, int> Foes = new SortedDictionary<string, int>();
            public readonly HashSet<int> Met = new HashSet<int>();
            public int Most;
            public bool Set;
            public float Seconds;
            public float Calm;
            public float Open;
            public float Quiet;
            public float LastHarm;
            public int Wipes;
            public int Revived;
            public float Left = 1f;
            public bool Halfway;
            public readonly float[] Lost = new float[2];
            public readonly int[] Downs = new int[2];
            public readonly int[] Flasks = new int[2];
            public readonly int[] Swings = new int[2];
            public readonly int[] Vain = new int[2];
            public readonly int[] Parries = new int[2];
            public readonly SortedDictionary<string, int> Hits = new SortedDictionary<string, int>();
            public readonly SortedDictionary<string, float> Hurt = new SortedDictionary<string, float>();
            public readonly List<string> Pictures = new List<string>();
        }

        PairSkill _skill;
        PairNotes _notes;
        PairWays _ways;
        PairHands[] _hands;
        PairBrawler[] _brawlers;
        IEnumerator<Step> _steps;
        Step _step;
        Tally _stage;
        Tally _fight;
        string _scene;
        string _level;
        int _seed;
        bool _over;
        bool _ran;
        bool _hadNoDisk;
        bool _written;
        bool _arrived;
        string _end;
        Doing _doing;
        float _clock;
        float _untilPicture;
        float _paged;
        float _pagedInAll;

        // Both are held still by the game; and how long each was, by looks and scenes, without the pages.
        bool _led;
        readonly float[] _heldStill = new float[2];

        // The friend with the lamp: when he greeted them, and when his help was through. -1: never.
        Lamplighter _friend;
        float _greeted;
        float _helped;

        // The last choice. From the moment they fight each other nothing more is counted for the stage.
        CapitalChoice _choice;
        string _chosen;
        bool _dueled;
        readonly float[] _spent = new float[4];
        float _idle;
        float _longestIdle;
        string _longestIdleAt = "";
        int _falls;
        int _upgrades;
        int _sinceFoes;
        System.Random _dice;
        readonly List<Enemy> _foes = new List<Enemy>();
        readonly List<Enemy> _near = new List<Enemy>();
        readonly HashSet<Enemy> _leftAlone = new HashSet<Enemy>();
        readonly List<object> _stuck = new List<object>();
        readonly List<object> _notPlayed = new List<object>();
        readonly List<object> _trouble = new List<object>();
        PairDangers _dangers = new PairDangers();
        Woodcutter[] _cutters = Array.Empty<Woodcutter>();
        CapitalIsle _isle;
        CavePassage _cave;

        // What each of them was a frame ago.
        readonly float[] _health = new float[2];
        readonly bool[] _down = new bool[2];
        readonly int[] _swing = new int[2];
        readonly int[] _dealt = new int[2];
        readonly bool[] _swungNear = new bool[2];
        readonly int[] _charges = new int[2];
        readonly int[] _parries = new int[2];
        readonly int[] _teleports = new int[2];
        readonly float[] _downFor = new float[2];

        // For so long somebody still tries to get away from the foes, to drink (s).
        readonly float[] _withdraws = new float[2];
        readonly Dictionary<Enemy, float> _struckAt = new Dictionary<Enemy, float>();

        static readonly string[] Scenes = { "Awakening", "WarFront", "SaltPans", "Greenwood", "Highmarch", "BuriedPass", "Ashforge", "Fenlight", "LostValley", "OldCapital" };

        static bool Has(string flag) => Array.IndexOf(Environment.GetCommandLineArgs(), flag) >= 0;

        static string Given(string flag, string otherwise)
        {
            string[] all = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(all, flag);
            return at >= 0 && at + 1 < all.Length ? all[at + 1] : otherwise;
        }

        PlayerController Player(int who) => Party.Players[who];
        TestControls Body(int who) => _hands[who].Body;
        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        static string At(Vector3 v) => $"{v.x:F1} {v.y:F1} {v.z:F1}";

        public override void TearDown()
        {
            if (_ran)
            {
                _ran = false;
                PutBack();
            }

            base.TearDown();
        }

        void PutBack()
        {
            if (_stage != null && !_written)
            {
                try
                {
                    Finish("broken off");
                }
                catch (Exception wrong)
                {
                    Debug.LogWarning($"[Pair] The last line could not be written: {wrong.Message}");
                }
            }

            Application.logMessageReceived -= Hear;
            Difficulty.Level = DifficultyLevel.AsMany;
            BossEntrance.Brief = false;
            Time.captureFramerate = 0;
            _ways?.Dispose();
            _notes?.Dispose();
            StoryInterlude.Abandon();
            TestingCheats.Reset();
            GamePause.HoldStage(false);
            GamePause.Resume();
            JourneyProgression.Clear();
            JourneySave.ResetCache();
            JourneySave.DisableDiskIO = _hadNoDisk;
        }

        [UnityTest, Timeout(7200000)]
        public IEnumerator Stage([ValueSource(nameof(Scenes))] string scene, [Values] PairLevel level)
        {
            if (!Has("-pairPlaythrough"))
            {
                Assert.Ignore("Start Unity with -pairPlaythrough to have two simulated players play the stages.");
            }

            string stages = Given("-pairStages", ""), only = Given("-pairLevel", "");
            if (stages != "" && !stages.Split(',').Contains(scene) || only != "" && only != level.ToString())
            {
                Assert.Ignore("Not asked for this time.");
            }

            // Nobody's saved journey is read or written by this.
            (_ran, _hadNoDisk) = (true, JourneySave.DisableDiskIO);
            JourneySave.DisableDiskIO = true;
            JourneySave.ResetCache();
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += Hear;
            StartAnew();
            (_scene, _level) = (scene, level.ToString());
            _seed = int.TryParse(Given("-pairSeed", "1"), out int seed) ? seed : 1;
            _skill = PairSkill.Of(level);
            _dice = new System.Random(_seed * 7919);
            UnityEngine.Random.InitState(_seed);
            _notes = new PairNotes(Given("-pairOut", "Logs/pair.jsonl"), $"{scene}-{level}-{_seed}", !Has("-pairNoPictures"));
            _ways = new PairWays();
            JourneyProgression.Reset();
            TestingCheats.Reset();
            BossChain.Singly = false;
            BossEntrance.Brief = true;
            Difficulty.Level = Enum.TryParse(Given("-pairDifficulty", ""), out DifficultyLevel wanted) ? wanted : DifficultyLevel.AsMany;
            Time.captureFramerate = 30;
            yield return Load(scene);
            DeathPage.Enabled = false;
            Pad.Stick = Vector2.zero;
            // Joining is a held button, and held by the real clock, which doesn't follow the fixed frame rate.
            for (float from = Time.realtimeSinceStartup; Time.realtimeSinceStartup < from + 10f && Party.Players.Count < 2;)
            {
                InputSystem.QueueStateEvent(InputSystem.GetDevice<Gamepad>(), new GamepadState().WithButton(GamepadButton.Start));
                yield return null;
            }

            InputSystem.QueueStateEvent(InputSystem.GetDevice<Gamepad>(), new GamepadState());
            yield return null;

            Assert.That(Party.Players.Count, Is.EqualTo(2), "Without the second player there is nothing to measure.");
            Prepare(scene);
            while (!_over)
            {
                Try(Before);
                foreach (PairHands hand in _hands)
                {
                    if (_paged <= 0f)
                    {
                        hand.Send();
                    }
                }

                yield return null;
                Try(After);
                KeepToTheClock();
            }

            if (!_written)
            {
                Finish(_end);
            }
        }

        /// <summary>
        /// The stage runs as fast as the machine can, but some things in it go by the real clock: the banner over a boss that has fallen,
        /// which holds back everything the boss leaves, and slow motion. While one of them is on, a frame takes as long as it says.
        /// </summary>
        void KeepToTheClock()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (BossVictoryOverlay.IsOnScreen || Time.timeScale > 0f && Time.timeScale < 1f)
            {
                int early = (int)((_frameAt + Tick - now) * 1000.0);
                if (early > 0)
                {
                    System.Threading.Thread.Sleep(early);
                }
            }

            _frameAt = Time.realtimeSinceStartupAsDouble;
        }

        double _frameAt;

        /// <summary>The same object runs all the stages: nothing of the last one may be left in it.</summary>
        void StartAnew()
        {
            (_steps, _step, _stage, _fight, _isle, _cave) = (null, null, null, null, null, null);
            (_over, _written, _arrived, _end, _doing) = (false, false, false, null, Doing.Walks);
            (_clock, _untilPicture, _paged, _pagedInAll, _idle, _longestIdle, _longestIdleAt) = (0f, 0f, 0f, 0f, 0f, 0f, "");
            (_falls, _upgrades, _sinceFoes, _harm) = (0, 0, 0, 0);
            (_friend, _greeted, _helped, _tide) = (null, -1f, -1f, null);
            (_choice, _chosen, _dueled, _led, _ford) = (null, null, false, false, null);
            foreach (Array one in new Array[] { _spent, _health, _down, _swing, _dealt, _swungNear, _charges, _parries, _teleports, _downFor, _withdraws, _on, _best, _since, _back, _fords, _backBest, _jumps, _jumpWay, _asideFor, _lookedAt, _lookedFrom, _tries, _onSpot, _stillFor, _runUp, _runUps, _slides, _overWave, _waves, _waveSeen, _waveOff, _boards, _heldStill, _fetches, _along, _errands, _cuts })
            {
                Array.Clear(one, 0, one.Length);
            }

            foreach (IList one in new IList[] { _foes, _near, _stuck, _notPlayed, _trouble, _crumbs })
            {
                one.Clear();
            }

            _leftAlone.Clear();
            _struckAt.Clear();
            (_dangers, _cutters) = (new PairDangers(), Array.Empty<Woodcutter>());
        }

        void Prepare(string scene)
        {
            _hands = new[] { new PairHands(Keys, InputSystem.GetDevice<Keyboard>()), new PairHands(Pad, InputSystem.GetDevice<Gamepad>()) };
            _brawlers = new[] { new PairBrawler(_skill, 0, _seed), new PairBrawler(_skill, 1, _seed) };
            _stage = new Tally { Place = scene, Kind = "stage" };
            _cutters = Object.FindObjectsByType<Woodcutter>(FindObjectsSortMode.None);
            _isle = Object.FindAnyObjectByType<CapitalIsle>();
            _cave = Object.FindAnyObjectByType<CavePassage>();
            _choice = Object.FindAnyObjectByType<CapitalChoice>();
            _friend = Object.FindAnyObjectByType<Lamplighter>();
            _tide = Object.FindAnyObjectByType<PansTide>();
            _flame = Object.FindAnyObjectByType<Flame>();
            _lagoon = Object.FindAnyObjectByType<Lagoon>();
            _steps = Steps(scene).GetEnumerator();
            for (int i = 0; i < 2; i++)
            {
                PlayerController player = Player(i);
                (_health[i], _swing[i], _charges[i], _parries[i], _teleports[i]) = (player.Life.Health.Current, player.SwingId, player.Flask.Charges, player.ParriesLanded, player.TeleportCount);
                _dealt[i] = Party.Stats.For(player.PlayerIndex).DamageDone;
                _back[i] = -1;
            }

            _stage.Pictures.Add(_notes.Picture("start"));
            _untilPicture = PictureEvery;
        }

        /// <summary>A mistake in here must not end the stage: it is noted, and the step it happened in is over.</summary>
        void Try(Action what)
        {
            try
            {
                what();
            }
            catch (Exception wrong) when (!(wrong is ResultStateException))
            {
                Note(_trouble, $"{wrong.GetType().Name}: {wrong.Message} {wrong.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}");
                if (_step != null && what == Before)
                {
                    _notPlayed.Add($"{_step.Name}: broke down");
                    try
                    {
                        PutBothAtTheEnd(_step);
                        NextStep();
                    }
                    catch (Exception worse)
                    {
                        // The next step can't even be made ready: there is no going on from here.
                        Note(_trouble, $"{worse.GetType().Name} after {_step?.Name}: {worse.Message}");
                        End("broke down");
                    }
                }
            }
        }

        void Hear(string message, string trace, LogType kind)
        {
            // What the way is made from has more to say than there is room for, and all of it is only about a build.
            if (message.StartsWith("RuntimeNavMeshBuilder"))
            {
                return;
            }

            if (kind == LogType.Exception || kind == LogType.Error || kind == LogType.Assert)
            {
                Note(_trouble, $"{message} {trace?.Split('\n').FirstOrDefault()?.Trim()}");
            }
        }

        static void Note(List<object> list, string what)
        {
            if (list.Count < 12 && !list.Contains(what))
            {
                list.Add(what);
            }
        }

        // ---- Before each frame: what they do ---------------------------------------------------------------------------------

        void Before()
        {
            _hands[0].Drinks = _hands[1].Drinks = false;
            if (StageTravel.IsTravelling)
            {
                End("done");
                return;
            }

            if (Pages())
            {
                return;
            }

            if (_clock > StageLimit)
            {
                End("time over");
                return;
            }

            if (_step == null && !NextStep())
            {
                End(_arrived ? "done" : "the way out did not take them");
                return;
            }

            Look();
            _led = Player(0).InputSource?.Scripted != null && Player(1).InputSource?.Scripted != null;
            if (_led && !_step.GoesOn || _isle != null && _isle.Look.Holds)
            {
                _doing = Doing.Waits;
                _hands[0].Rest();
                _hands[1].Rest();
                return;
            }

            PairFight boss = _step.Fight;
            boss?.Tick();
            boss?.Count();
            if (boss != null && boss.Begun && !boss.Won)
            {
                FightBoss(boss);
            }
            else if (_near.Count > 0 && _step.FoesFirst)
            {
                FightFoes();
            }
            else
            {
                GoOn();
            }

            OverTheWave(0);
            OverTheWave(1);
        }

        bool NextStep()
        {
            bool withBoss = _fight != null && _fight.Kind == "boss", beaten = withBoss ? _step.Fight != null && _step.Fight.Won : _near.Count == 0;
            if (withBoss && beaten)
            {
                _fight.Left = 0f;
            }

            EndFight(beaten);
            _ways.Forget();
            _step = _steps.MoveNext() ? _steps.Current : null;
            for (int i = 0; i < 2; i++)
            {
                (_on[i], _since[i], _best[i]) = (_step != null ? Begins(i, _step) : 0, 0f, float.PositiveInfinity);
                if (_errands[i])
                {
                    // Still on the way to a fire that is no longer needed.
                    Returned(i);
                }
            }

            if (_step != null && _step.Shown)
            {
                _notPlayed.Add($"{_step.Name}: worked by the test, not by hand");
            }

            return _step != null;
        }

        void End(string how)
        {
            _over = true;
            _end = how;
        }

        /// <summary>Whatever stands still behind a page: they go on as anybody would, and after a while without its leave.</summary>
        bool Pages()
        {
            bool shown = StoryInterlude.IsShown;
            if (!shown && Time.timeScale > 0f)
            {
                _paged = 0f;
                return false;
            }

            // The stage stands still, so its own time says nothing.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _paged += dt;
            _pagedInAll += dt;
            if (_pagedInAll > 600f)
            {
                End("stood still behind a page");
                return true;
            }

            _doing = Doing.Waits;
            ReadyUp ready = StoryInterlude.Ready;
            bool down = Time.frameCount % 2 == 0;
            for (int i = 0; i < 2; i++)
            {
                _hands[i].Page(ready == null ? shown : i < ready.Seats && !ready.IsReady(i) && down);
            }

            if (_paged > 60f)
            {
                Note(_trouble, $"A page stood for a minute after {_step?.Name}");
                StoryInterlude.Abandon();
                GamePause.HoldStage(false);
                GamePause.Resume();
                _paged = 0f;
            }

            return true;
        }

        void Look()
        {
            _dangers.Look();
            if (_sinceFoes-- <= 0)
            {
                _sinceFoes = 4;
                _foes.Clear();
                foreach (Enemy foe in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
                {
                    if (!_leftAlone.Contains(foe))
                    {
                        _foes.Add(foe);
                    }
                }

            }

            _near.Clear();
            foreach (Enemy foe in _foes)
            {
                if (foe == null || !foe.isActiveAndEnabled || foe.IsDead || !foe.HasArrived || _step.OutOfReach != null && _step.OutOfReach(foe))
                {
                    continue;
                }

                for (int i = 0; i < 2; i++)
                {
                    Vector3 off = foe.transform.position - Player(i).transform.position;
                    if (!Player(i).IsDead && Mathf.Abs(off.y) < 3.5f && Flat(off).magnitude < Near)
                    {
                        _near.Add(foe);
                        break;
                    }
                }

                if (foe.IsSwinging || foe.IsWindingUp)
                {
                    _struckAt[foe] = _clock;
                }
            }

            if (PartyFight.EveryoneDown(Party.Players))
            {
                _near.Clear();
            }
        }

        void FightBoss(PairFight boss)
        {
            _doing = Doing.Fights;
            _step.Time = 0f;
            if (_fight == null || _fight.Kind != "boss")
            {
                EndFight(false);
                BeginFight(boss.Name, "boss");
                _fight.Foes[boss.Name] = 1;
                _fight.Most = 1;
            }

            if (_fight.Seconds > FightLimit)
            {
                _fight.Set = true;
                boss.Limit();
                boss.Beat();
                if (_fight.Seconds > FightLimit + 30f)
                {
                    _notPlayed.Add($"{boss.Name}: could not even be set to beaten");
                    PutBothAtTheEnd(_step);
                    NextStep();
                    return;
                }
            }

            for (int i = 0; i < 2; i++)
            {
                if (!boss.HasCompany || boss.Threatens || !Defends(i, 2.6f))
                {
                    boss.Frame(Body(i), Player(i), i, 2);
                }

                bool far = (Flat(Player(i).transform.position) - boss.At).magnitude > 9f;
                Care(i, !boss.Threatens || far, far);
            }
        }

        void FightFoes()
        {
            _doing = Doing.Fights;
            if (_fight == null || _fight.Kind != "guards")
            {
                EndFight(false);
                BeginFight(PlaceOf(_near[0]), "guards");
            }

            _fight.Quiet = 0f;
            foreach (Enemy foe in _near)
            {
                if (_fight.Met.Add(foe.GetInstanceID()))
                {
                    string kind = foe.Config != null ? foe.Config.name : foe.name.Replace("(Clone)", "");
                    _fight.Foes[kind] = (_fight.Foes.TryGetValue(kind, out int count) ? count : 0) + 1;
                }
            }

            _fight.Most = Mathf.Max(_fight.Most, _near.Count);
            if (_fight.Seconds > FightLimit)
            {
                _fight.Set = true;
                foreach (Enemy foe in _near.ToArray())
                {
                    foe.ReceiveHit(new Echo.Combat.HitInfo(99999f, Echo.Combat.AttackKind.Heavy, -1, Vector3.forward, 0f));
                }
            }
            else if (_fight.Seconds - _fight.LastHarm > 30f)
            {
                // Nobody has been hurt for so long: they can't get at each other.
                _notPlayed.Add($"{_fight.Place}: left alone, nobody could be reached near {At(_near[0].transform.position)} ({_near[0].name})");
                _leftAlone.UnionWith(_near);
                _near.Clear();
                EndFight(false);
                return;
            }

            for (int i = 0; i < 2; i++)
            {
                PlayerController player = Player(i);
                Vector3 me = player.transform.position;
                if (Fords(i) || CarriesLight(i))
                {
                    continue;
                }

                if (_cutters.Any(cutter => cutter != null && cutter.isActiveAndEnabled && _brawlers[i].AsideFrom(Body(i), player, cutter)))
                {
                    continue;
                }

                Enemy next = _near.OrderBy(foe => (foe.transform.position - me).sqrMagnitude).First();
                float far = Flat(next.transform.position - me).magnitude;
                PlayerController other = Player(1 - i);
                _brawlers[i].Covers = other.IsDead || other.IsDrinkingFlask || _withdraws[1 - i] > 0f ? Flat(other.transform.position) : (Vector2?)null;
                _brawlers[i].Play(Body(i), player, _near, _dangers);
                if (Withdraws(i) && !_brawlers[i].Busy)
                {
                    if (far < 6f)
                    {
                        // From whoever is near, the nearest most of all; the other one holds them off.
                        Vector2 away = _near.Aggregate(Vector2.zero, (sum, foe) => sum + Flat(me - foe.transform.position) / Mathf.Max(0.5f, Flat(me - foe.transform.position).sqrMagnitude));
                        Body(i).Held = Act.None;
                        Body(i).Stick = away.sqrMagnitude > 1e-6f ? away.normalized : Vector2.zero;
                    }

                    KeepOnLand(i);
                }
                else if (!player.IsDead && far > 5f && Body(i).Held == Act.None && !_brawlers[i].Busy)
                {
                    // Nobody jumps over a gap into a fight: they wait for them on their own side of it, at least for a while.
                    if (_fight.Seconds - _fight.LastHarm > 10f || _ways.Reaches(me, next.transform.position))
                    {
                        Steer(i, next.transform.position);
                    }
                    else
                    {
                        Body(i).Stick = Vector2.zero;
                    }
                }
                else
                {
                    KeepOnLand(i);
                }

                Care(i, !_near.Any(foe => foe.IsWindingUp && Flat(foe.transform.position - me).magnitude < 6f), far > 5f);
            }
        }

        /// <summary>
        /// Whoever has the light strikes nobody: any blow, roll or parry of theirs throws it away or sets it down. They keep away from
        /// whoever is near, and the other one deals with them. Alone they have to put it down.
        /// </summary>
        bool CarriesLight(int who)
        {
            PlayerController me = Player(who);
            if (_flame == null || _flame.Bearer != me || Player(1 - who).IsDead)
            {
                return false;
            }

            Vector3 at = me.transform.position;
            Vector2 away = _near.Where(foe => foe != null && Flat(foe.transform.position - at).magnitude < 5f)
                .Aggregate(Vector2.zero, (sum, foe) => sum + Flat(at - foe.transform.position) / Mathf.Max(0.5f, Flat(at - foe.transform.position).sqrMagnitude));
            Body(who).Held = Act.None;
            Body(who).Stick = away.sqrMagnitude > 1e-6f ? away.normalized : Vector2.zero;
            KeepOnLand(who);
            return true;
        }

        /// <summary>Somebody is so near that they have to be dealt with first, whatever else there is to do. True when that is what they do.</summary>
        /// <param name="spares">Without striking back.</param>
        bool Defends(int who, float within = 3.4f, bool spares = false)
        {
            PlayerController me = Player(who);
            List<Enemy> close = _near.Where(foe => foe != null && Vector3.Distance(foe.transform.position, me.transform.position) < within).ToList();
            if (close.Count == 0 || me.IsDead)
            {
                return false;
            }

            if (CarriesLight(who))
            {
                return true;
            }

            _brawlers[who].Covers = null;
            _brawlers[who].Spares = spares;
            _brawlers[who].Play(Body(who), me, close, _dangers);
            _brawlers[who].Spares = false;
            KeepOnLand(who);
            return !spares || _brawlers[who].Busy;
        }

        /// <summary>Badly hurt and with a flask in hand: away from them first, for a while, if the other one still stands and doesn't do the same.</summary>
        bool Withdraws(int who)
        {
            PlayerController me = Player(who);
            float health = me.Life.Health.Fraction;
            if (_withdraws[who] > 0f)
            {
                _withdraws[who] = me.IsDead || health > 0.6f || me.Flask.Charges <= 0 ? 0f : _withdraws[who] - Tick;
            }
            else if (!me.IsDead && health < _skill.Drinks && me.Flask.Charges > 0 && !Player(1 - who).IsDead && _withdraws[1 - who] <= 0f && !me.IsAttacking)
            {
                _withdraws[who] = 6f;
            }

            return _withdraws[who] > 0f;
        }

        string PlaceOf(Enemy foe)
        {
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                if (post.Alive.Contains(foe))
                {
                    return post.name;
                }
            }

            return $"near {At(foe.transform.position)}";
        }

        /// <summary>Whoever lies there is helped up, and whoever is badly hurt drinks, as soon as there is room for it.</summary>
        void Care(int who, bool calm, bool far)
        {
            PlayerController me = Player(who), other = Player(1 - who);
            TestControls body = Body(who);
            if (me.IsDead || (body.Held & (Act.Roll | Act.Parry | Act.Jump)) != 0)
            {
                return;
            }

            if (me.IsDrinkingFlask && (calm || far))
            {
                body.Held = Act.None;
                _hands[who].Drinks = true;
                return;
            }

            if (other.IsDowned && (calm || _downFor[1 - who] > 4f))
            {
                body.Held = Act.None;
                body.Stick = Vector2.zero;
                if (_step.ToFallen == null || !_step.ToFallen(who))
                {
                    ToFallen(who);
                }

                return;
            }

            // Between two fights they see to it that they go into the next one whole.
            float health = me.Life.Health.Fraction;
            bool among = _doing == Doing.Fights;
            if (me.Flask.Charges > 0 && !me.IsAttacking && me.IsGrounded && (calm || far) && health < (among ? _skill.Drinks : 0.65f))
            {
                _hands[who].Drinks = true;
            }
        }

        // ---- After each frame: what came of it ---------------------------------------------------------------------------------

        void After()
        {
            if (Time.timeScale <= 0f || _over)
            {
                return;
            }

            _clock += Tick;
            _spent[(int)_doing] += Tick;
            if (_step != null && _doing == Doing.Solves)
            {
                _step.Time += Tick;
            }

            bool busy = _doing == Doing.Fights || _doing == Doing.Solves;
            _idle = busy ? 0f : _idle + Tick;
            if (_idle > _longestIdle)
            {
                (_longestIdle, _longestIdleAt) = (_idle, $"{_step?.Name} {At(Player(0).transform.position)}");
            }

            for (int i = 0; i < 2; i++)
            {
                Watch(i);
            }

            if (_friend != null)
            {
                _greeted = _greeted < 0f && _friend.Phase != VisitPhase.Waits ? _clock : _greeted;
                _helped = _helped < 0f && _friend.HasHelped ? _clock : _helped;
            }

            if (_fight != null && !_led)
            {
                WatchFight();
            }

            if ((_untilPicture -= Tick) <= 0f)
            {
                _untilPicture = PictureEvery;
                _stage.Pictures.Add(_notes.Picture($"{_clock:0000} {_step?.Name}"));
            }

            if (Time.frameCount % 90 == 0)
            {
                for (int i = 0; i < 2; i++)
                {
                    _upgrades += JourneyProgression.Current.TryPick(Player(i).PlayerIndex, _dice.Next(3), out _) ? 1 : 0;
                }
            }
        }

        void Each(Action<Tally> what)
        {
            if (!_dueled)
            {
                what(_stage);
            }

            if (_fight != null)
            {
                what(_fight);
            }
        }

        void Watch(int who)
        {
            PlayerController me = Player(who);
            Vector2? led = me.InputSource?.Scripted;

            // Somebody who holds the button for their sign stands still because they want to.
            bool signs = _choice != null && _choice.Choice != null && !_choice.Choice.IsMade;
            if (_paged <= 0f && led.HasValue && led.Value.sqrMagnitude < 0.01f && !signs)
            {
                _heldStill[who] += Tick;
            }

            float now = me.Life.Health.Current;
            if (now < _health[who] - 0.01f)
            {
                float lost = _health[who] - now;
                string cause = Cause(me);
                Each(tally =>
                {
                    tally.Lost[who] += lost;
                    tally.Hits[cause] = (tally.Hits.TryGetValue(cause, out int times) ? times : 0) + 1;
                    tally.Hurt[cause] = (tally.Hurt.TryGetValue(cause, out float sum) ? sum : 0f) + lost;
                });
            }

            if (me.IsDead && !_down[who])
            {
                Each(tally => tally.Downs[who]++);
                if (Player(1 - who).IsDead)
                {
                    Each(tally => tally.Wipes++);
                }
            }

            if (!me.IsDead && _down[who] && !Player(1 - who).IsDead && me.TeleportCount == _teleports[who])
            {
                Each(tally => tally.Revived++);
            }

            if (_fetches[who] && !Player(1 - who).IsDowned)
            {
                // They are up again: on from where the pair had been.
                _fetches[who] = false;
                if (!me.IsDead && _along[who] != Straight)
                {
                    Returned(who);
                }
            }

            _downFor[who] = me.IsDead ? _downFor[who] + Tick : 0f;
            if (_downFor[who] > 45f)
            {
                // Neither helped up nor brought back.
                Note(_trouble, $"{_step?.Name}: player {who + 1} lay for 45 s at {At(me.transform.position)}, the other one at {At(Player(1 - who).transform.position)}");
                me.ForceReviveFull();
            }

            if (me.SwingId != _swing[who])
            {
                Judge(who, me);
            }

            if (me.Flask.Charges < _charges[who] && now > _health[who])
            {
                Each(tally => tally.Flasks[who]++);
            }

            if (me.ParriesLanded > _parries[who])
            {
                Each(tally => tally.Parries[who]++);
            }

            if (me.TeleportCount != _teleports[who])
            {
                if (_cave != null && _cave.IsPassing)
                {
                    // Through a door, not back to a checkpoint: what they walked on the other side is behind them.
                    _crumbs.Clear();
                    _back[who] = -1;
                    _ways.Forget();
                }
                else
                {
                    _falls += _down[who] ? 0 : 1;
                    Returned(who);
                }
            }

            (_health[who], _down[who], _charges[who], _parries[who], _teleports[who]) = (now, me.IsDead, me.Flask.Charges, me.ParriesLanded, me.TeleportCount);
        }

        /// <summary>A new swing: did the one before it do any harm, though somebody was in reach?</summary>
        void Judge(int who, PlayerController me)
        {
            int dealt = Party.Stats.For(me.PlayerIndex).DamageDone;
            dealt = _step?.Fight != null && _step.Fight.Begun ? _step.Fight.Dealt(who, dealt) : dealt;
            if (_swing[who] != 0 && _swungNear[who])
            {
                Each(tally => tally.Swings[who]++);
                if (dealt == _dealt[who])
                {
                    Each(tally => tally.Vain[who]++);
                }
            }

            PairFight boss = _step?.Fight;
            Vector3 at = me.transform.position;
            _swungNear[who] = boss != null && boss.Begun ? (boss.At - Flat(at)).magnitude < 4f : _near.Any(foe => foe != null && Flat(foe.transform.position - at).magnitude < 2.8f);
            (_swing[who], _dealt[who]) = (me.SwingId, dealt);
        }

        string Cause(PlayerController me)
        {
            if (me.TeleportCount != _teleports[me == Player(0) ? 0 : 1])
            {
                return "fall or flood";
            }

            PairFight boss = _step?.Fight;
            if (boss != null && boss.Begun)
            {
                return boss.Doing;
            }

            Enemy by = _near.Where(foe => foe != null && _struckAt.TryGetValue(foe, out float at) && _clock - at < 0.6f).OrderBy(foe => (foe.transform.position - me.transform.position).sqrMagnitude).FirstOrDefault();
            if (by == null)
            {
                return _near.Count > 0 ? "shot or ground" : "surroundings";
            }

            string kind = by.Config != null ? by.Config.name : by.name;
            return by.Melee != null ? $"{kind} {by.Melee.Attack}" : $"{kind} shot";
        }

        void BeginFight(string place, string kind)
        {
            _fight = new Tally { Place = place, Kind = kind };
            _fight.Pictures.Add(_notes.Picture($"{place} start"));
        }

        void WatchFight()
        {
            PairFight boss = _step?.Fight;
            bool withBoss = _fight.Kind == "boss" && boss != null;
            if (_doing != Doing.Fights)
            {
                // Between two tries at a boss, or the last guard has fallen.
                _fight.Quiet += Tick;
                if (withBoss && boss.Won)
                {
                    _fight.Left = 0f;
                    EndFight(true);
                }
                else if (!withBoss && _fight.Quiet > 2f)
                {
                    EndFight(!PartyFight.EveryoneDown(Party.Players));
                }

                return;
            }

            _fight.Seconds += Tick;
            bool threat = withBoss ? boss.Threatens : _dangers.Any || _near.Any(foe => foe != null && (foe.IsWindingUp || foe.IsSwinging));
            _fight.Calm += threat ? 0f : Tick;
            _fight.Open += (withBoss ? boss.IsOpen : _near.Any(foe => foe != null && PairBrawler.IsOpen(foe))) ? Tick : 0f;
            if (withBoss)
            {
                _fight.Left = Mathf.Min(_fight.Left, boss.Left);
            }

            int dealt = Party.Stats.For(0).DamageDone + Party.Stats.For(1).DamageDone + (int)(_stage.Lost[0] + _stage.Lost[1]);
            if (dealt != _harm)
            {
                (_harm, _fight.LastHarm) = (dealt, _fight.Seconds);
            }

            bool half = withBoss ? boss.Left < 0.5f : _fight.Met.Count > 1 ? _near.Count(foe => foe != null && !foe.IsDead) <= _fight.Met.Count / 2 : _fight.Seconds > 3f;
            if (half && !_fight.Halfway)
            {
                _fight.Halfway = true;
                _fight.Pictures.Add(_notes.Picture($"{_fight.Place} middle"));
            }
        }

        int _harm;

        void EndFight(bool won)
        {
            if (_fight == null)
            {
                return;
            }

            Tally fight = _fight;
            _fight = null;
            if (fight.Seconds < 0.5f && !won)
            {
                return;
            }

            fight.Pictures.Add(_notes.Picture($"{fight.Place} end"));
            object by = fight.Kind == "boss" && _step?.Fight?.Hits is IReadOnlyDictionary<string, int> counted ? counted.ToDictionary(pair => pair.Key, pair => pair.Value) : null;
            float whole = Mathf.Max(0.01f, fight.Seconds);
            _notes.Line(("line", "fight"), ("stage", _scene), ("level", _level), ("seed", _seed), ("at", _clock), ("place", fight.Place), ("kind", fight.Kind), ("foes", fight.Foes), ("most", fight.Most), ("won", won && !fight.Set),
                ("setToBeaten", fight.Set), ("seconds", fight.Seconds), ("left", fight.Kind == "boss" ? fight.Left : (object)null), ("lost", fight.Lost), ("downs", fight.Downs), ("wipes", fight.Wipes), ("helpedUp", fight.Revived), ("flasks", fight.Flasks),
                ("parries", fight.Parries), ("nothingThreatened", fight.Calm / whole), ("somebodyOpen", fight.Open / whole), ("hits", fight.Hits), ("damageBy", fight.Hurt), ("hitsCountedByTheFight", by), ("more", fight.Kind == "boss" ? _step?.Fight?.Told() : null), ("swings", fight.Swings), ("swingsWithoutDamage", fight.Vain),
                ("pictures", fight.Pictures));
        }

        void Finish(string how)
        {
            _written = true;
            EndFight(false);
            _stage.Pictures.Add(_notes.Picture("end"));
            _notes.Line(("line", "stage"), ("stage", _scene), ("level", _level), ("seed", _seed), ("end", how), ("step", _step?.Name), ("seconds", _clock), ("walked", _spent[(int)Doing.Walks]), ("fought", _spent[(int)Doing.Fights]),
                ("riddles", _spent[(int)Doing.Solves]), ("looking", _spent[(int)Doing.Waits]), ("heldStillByPages", _pagedInAll), ("heldStillByLooksAndScenes", _heldStill), ("friendIsThere", _friend != null), ("friendTurnsToThemAt", _greeted < 0f ? null : (object)_greeted),
                ("friendHelpedAt", _helped < 0f ? null : (object)_helped), ("choice", _chosen), ("damageTakenSetting", new[] { TestingCheats.For(0).DamageTaken, TestingCheats.For(1).DamageTaken }), ("longestWithNothingToDo", _longestIdle), ("longestWithNothingToDoAt", _longestIdleAt), ("lost", _stage.Lost), ("downs", _stage.Downs), ("wipes", _stage.Wipes),
                ("helpedUp", _stage.Revived), ("flasks", _stage.Flasks), ("parries", _stage.Parries), ("falls", _falls), ("upgrades", _upgrades), ("hits", _stage.Hits), ("damageBy", _stage.Hurt), ("swings", _stage.Swings),
                ("swingsWithoutDamage", _stage.Vain), ("stuck", _stuck), ("notPlayed", _notPlayed), ("trouble", _trouble), ("pictures", _stage.Pictures));
        }
    }
}
