using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Arena;
using Echo.Bosses;
using Echo.Capital;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The experiment with three and four players (docs/gameplay/four-players): so many simulated players fight in one of four places, and what
    /// it came to is written down as a line of JSON. Only with -partyTrials place/players/level/bodies/seed,... for example
    /// -partyTrials Stag/4/Impossible/4/1,Stag/4/Impossible/6/1. Places: Arena, Front, Stag, Hounds. Bodies is <see cref="Difficulty.MostBodies"/>.
    /// -partyOut file (Logs/party.jsonl), -partyGood for players who are only good, -partyFilm from,to (s) for a picture every 0.1 s in between,
    /// -partySilent for players who never agree on a foe, -partyShots for a picture every 12 s, -partyPlain without the camera's and the leash's answers to three and four.
    /// </summary>
    public sealed class PartyTrials : PartyHands
    {
        const float Tick = 1f / 30f;
        const float Limit = 420f;
        const string None = "none";

        static IEnumerable<string> Asked => Given("-partyTrials", None).Split(',');

        static bool Has(string flag) => Array.IndexOf(Environment.GetCommandLineArgs(), flag) >= 0;

        static string Given(string flag, string otherwise)
        {
            string[] all = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(all, flag);
            return at >= 0 && at + 1 < all.Length ? all[at + 1] : otherwise;
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        PairSkill _skill;
        PairHands[] _hands;
        PairBrawler[] _brawlers;
        PairFight _fight;
        PairWays _ways;
        PairNotes _notes;
        WaveArena _arena;
        Enemy[] _all = Array.Empty<Enemy>();
        readonly List<Enemy> _near = new List<Enemy>();
        readonly PairDangers _dangers = new PairDangers();
        Vector3[] _way;
        int[] _on;
        float[] _stuck, _bestTo, _downFor, _health;
        bool[] _down;
        int[] _parries, _downs;
        float _clock, _heldFor;
        Enemy _agreed;
        PartyConfig _party;
        (float Start, float Further) _usual;
        bool _hadNoDisk, _hadDeathPage, _ran;

        // What it came to.
        float _camera, _cameraMost, _spread, _spreadMost, _tall, _tallLeast, _unseen, _frames, _fightFrames, _alone, _striking, _mobbed, _lost;
        int _seed, _agreements, _bodiesMost, _strikingMost, _met, _revived, _downMost;
        readonly HashSet<int> _seen = new HashSet<int>();
        readonly List<string> _phases = new List<string>();
        float[] _hunted, _lostEach;

        public override void TearDown()
        {
            if (_ran)
            {
                _ran = false;
                Time.captureFramerate = 0;
                _ways?.Dispose();
                _notes?.Dispose();
                Difficulty.Level = DifficultyLevel.AsMany;
                Difficulty.MostBodies = Difficulty.UsualBodies;
                if (_party != null)
                {
                    (_party.SoftSeparationStartMany, _party.CameraFurtherForMany) = _usual;
                }

                DeathPage.Enabled = _hadDeathPage;
                GamePause.Resume();
                JourneyProgression.Clear();
                JourneySave.ResetCache();
                JourneySave.DisableDiskIO = _hadNoDisk;
            }

            base.TearDown();
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator Trial([ValueSource(nameof(Asked))] string trial)
        {
            if (trial == None)
            {
                Assert.Ignore("Start Unity with -partyTrials to have three or four simulated players fight.");
            }

            string[] parts = trial.Split('/');
            string place = parts[0];
            int players = int.Parse(parts[1]), seed = int.Parse(parts[4]);
            var level = (DifficultyLevel)Enum.Parse(typeof(DifficultyLevel), parts[2]);
            (_ran, _hadNoDisk) = (true, JourneySave.DisableDiskIO);
            JourneySave.DisableDiskIO = true;
            JourneySave.ResetCache();
            JourneyProgression.Reset();
            LogAssert.ignoreFailingMessages = true;
            Time.captureFramerate = 30;
            UnityEngine.Random.InitState(seed);
            _skill = PairSkill.Of(Has("-partyGood") ? PairLevel.Good : PairLevel.VerySkilled);
            _notes = new PairNotes(Given("-partyOut", "Logs/party.jsonl"), trial.Replace('/', '-') + (Has("-partyPlain") ? "-plain" : ""), true);
            _ways = new PairWays();
            yield return LoadFor(place == "Arena" ? "Arena" : place == "Front" ? "WarFront" : place == "Stag" ? "Greenwood" : "LostValley", players);
            (_hadDeathPage, DeathPage.Enabled) = (DeathPage.Enabled, false);
            Difficulty.Level = level;
            Difficulty.MostBodies = int.Parse(parts[3]);
            _party = Resources.FindObjectsOfTypeAll<PartyConfig>().First();
            _usual = (_party.SoftSeparationStartMany, _party.CameraFurtherForMany);
            if (Has("-partyPlain"))
            {
                (_party.SoftSeparationStartMany, _party.CameraFurtherForMany) = (_party.SoftSeparationStart, 0f);
            }

            // In batch mode the window is narrow: what is measured is a picture as wide as on a television.
            Camera.main.aspect = 16f / 9f;
            _seed = seed;
            (_heldFor, _agreed, _agreements) = (0f, null, 0);
            Prepare(players, seed);
            yield return Come(place);
            string[] film = Given("-partyFilm", "-1,-1").Split(',');
            float filmFrom = float.Parse(film[0]), filmTo = float.Parse(film[1]), pictureAt = 4f;
            string end = null;
            for (_clock = 0f; end == null; _clock += Tick)
            {
                yield return Beat();
                Watch();
                if (_clock >= filmFrom && _clock < filmTo && Mathf.RoundToInt(_clock / Tick) % 3 == 0)
                {
                    _notes.Picture($"film {_clock:000.0}");
                }
                else if (_clock >= pictureAt && Has("-partyShots"))
                {
                    _notes.Picture($"{_clock:000}");
                    pictureAt += 12f;
                }

                end = PartyFight.EveryoneDown(Party.Players) ? "lost" : IsWon() ? "won" : _clock > Limit ? "time" : null;
            }

            if (end == "time")
            {
                _notes.Picture("time is up");
            }

            Tell(trial, place, players, level, seed, end);
        }

        void Prepare(int players, int seed)
        {
            _hands = Enumerable.Range(0, players).Select(i => new PairHands(Hands[i], Devices[i])).ToArray();
            _brawlers = Enumerable.Range(0, players).Select(i => new PairBrawler(_skill, i, seed)).ToArray();
            (_on, _stuck, _bestTo, _downFor, _down) = (new int[players], new float[players], new float[players], new float[players], new bool[players]);
            (_parries, _downs, _hunted, _lostEach) = (new int[players], new int[players], new float[players], new float[players]);
            _health = Party.Players.Select(player => player.Life.Health.Current).ToArray();
            Array.Fill(_bestTo, float.PositiveInfinity);
            _seen.Clear();
            _phases.Clear();
            (_camera, _cameraMost, _spread, _spreadMost, _tall, _tallLeast, _unseen, _frames, _fightFrames, _alone, _striking, _mobbed, _lost) = (0f, 0f, 0f, 0f, 0f, 9999f, 0f, 0f, 0f, 0f, 0f, 0f, 0f);
            (_bodiesMost, _strikingMost, _met, _revived, _downMost) = (0, 0, 0, 0, 0);
            (_fight, _arena, _way) = (null, null, null);
        }

        static Vector3 On(float x, float z, float from) => Physics.Raycast(new Vector3(x, from, z), Vector3.down, out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : new Vector3(x, from, z);

        /// <summary>To where it begins.</summary>
        IEnumerator Come(string place)
        {
            Vector3 Beside(int i) => new Vector3((i % 2 == 0 ? -1.1f : 1.1f), 0f, -2f * (i / 2));
            switch (place)
            {
                case "Arena":
                    _arena = Object.FindAnyObjectByType<WaveArena>();
                    _arena.Begin();
                    break;
                case "Front":
                    // The first stretch of the War Front with guard posts, on foot.
                    _way = new[] { new Vector3(-5f, 4.9f, 106f), new Vector3(5f, 6.2f, 114f), new Vector3(11f, 7.8f, 125f), new Vector3(8f, 9.2f, 136f), new Vector3(0f, 10.4f, 145f), new Vector3(-4f, 10.5f, 153f), new Vector3(-3f, 9.85f, 162f), new Vector3(5f, 7.4f, 171f),
                        new Vector3(14f, 4.85f, 179f), new Vector3(20f, 3f, 188f), new Vector3(19f, 1.87f, 199f), new Vector3(13f, 0f, 216f), new Vector3(13f, 0f, 222f), new Vector3(13f, 0f, 234f), new Vector3(13f, 0f, 244f), new Vector3(13f, 0f, 252f), new Vector3(13f, 0f, 262f), new Vector3(13f, 0f, 268f), new Vector3(11.2f, 0f, 276f) };
                    foreach (MeleeKnot knot in Object.FindObjectsByType<MeleeKnot>(FindObjectsSortMode.None))
                    {
                        // The melee that has to be broken through is no fight.
                        knot.Round.Break();
                    }

                    for (int i = 0; i < Party.Players.Count; i++)
                    {
                        Vector3 at = _way[0] + Beside(i);
                        Put(Player(i), On(at.x, at.z, at.y + 6f));
                    }

                    break;
                case "Stag":
                    var court = Object.FindAnyObjectByType<StagArena>();
                    for (int i = 0; i < Party.Players.Count; i++)
                    {
                        Vector2 at = court.Stag.Court.Middle + new Vector2(Beside(i).x, -court.Stag.Court.Radius + 4f + Beside(i).z * 0.8f);
                        Put(Player(i), new Vector3(at.x, court.Stag.Floor, at.y));
                    }

                    _fight = new PairPlaythroughStag(_skill, _seed * 100 + _brawlers.Length);
                    break;
                default:
                    ValleyHounds hounds = Object.FindAnyObjectByType<HoundsCourt>().Hounds;
                    for (int i = 0; i < Party.Players.Count; i++)
                    {
                        Put(Player(i), hounds.Middle + new Vector3(0f, 0f, -11f) + Beside(i) * 0.8f);
                    }

                    _fight = new PairPlaythroughHounds(_skill, _seed * 100 + _brawlers.Length);
                    break;
            }

            for (float t = 0f; t < 40f && _fight != null && !_fight.Begun; t += Tick)
            {
                foreach (TestControls hands in Hands)
                {
                    hands.Stick = Vector2.up * (t > 1f ? 1f : 0f);
                }

                yield return AllFrame();
            }

            Assert.That(_fight == null || _fight.Begun, Is.True, "The fight begins");
        }

        bool IsWon()
        {
            return _fight != null ? _fight.Won
                : _arena != null ? _arena.State.Phase == EncounterPhase.Cleared
                : _on.Min() >= _way.Length && _near.Count == 0;
        }

        /// <summary>One frame of all of them.</summary>
        IEnumerator Beat()
        {
            if (Time.frameCount % 5 == 0)
            {
                _all = Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None);
            }

            Agree();
            _dangers.Look();
            _fight?.Tick();
            for (int i = 0; i < _hands.Length; i++)
            {
                _hands[i].Drinks = false;
                Play(i);
            }

            foreach (PairHands hand in _hands)
            {
                hand.Send();
            }

            yield return null;
        }

        /// <summary>
        /// Whoever plays together talks. Once they have been so far apart for five seconds that the leash holds them, they agree on one foe, the one
        /// nearest to all of them, and go for it together. Without this two pairs pull against each other for minutes, each at a foe of its own.
        /// </summary>
        void Agree()
        {
            PlayerController[] living = Party.Players.Where(player => !player.IsDead).ToArray();
            if (_arena == null || living.Length < 2 || Has("-partySilent"))
            {
                return;
            }

            float apart = living.Max(one => living.Max(other => (Flat(one.transform.position) - Flat(other.transform.position)).magnitude));
            _heldFor = apart > 20f ? _heldFor + Tick : 0f;
            if (_agreed != null && (_agreed.IsDead || !_agreed.isActiveAndEnabled))
            {
                (_agreed, _heldFor) = (null, 0f);
            }

            if (_agreed == null && _heldFor > 5f && _arena.Alive.Count > 0)
            {
                _agreements++;
                _agreed = _arena.Alive.Where(foe => foe != null && !foe.IsDead).OrderBy(foe => living.Sum(one => (one.transform.position - foe.transform.position).magnitude)).FirstOrDefault();
            }
        }

        void Play(int who)
        {
            PlayerController me = Player(who);
            TestControls body = _hands[who].Body;
            if (me.IsDead)
            {
                _hands[who].Rest();
                return;
            }

            Collect(me);
            bool calm;
            if (_fight != null)
            {
                _fight.Frame(body, me, who, Party.Players.Count);
                calm = !_fight.Threatens;
            }
            else
            {
                calm = _near.Count == 0;
                if (!calm)
                {
                    _brawlers[who].Play(body, me, _near, _dangers);
                    GoRound(who, me, body);
                }
                else
                {
                    body.Held = Act.None;
                    body.Stick = Vector2.zero;
                    Walk(who, me, body);
                }
            }

            if ((body.Held & (Act.Roll | Act.Parry | Act.Jump)) != 0)
            {
                return;
            }

            // Whoever stands nearest helps a fallen one up, as soon as there is room for it, or once they have lain there for long.
            for (int i = 0; i < _hands.Length; i++)
            {
                PlayerController fallen = Player(i);
                if (!fallen.IsDowned || !calm && _downFor[i] < 3f || _brawlers[who].Busy && _fight == null || Nearest(fallen) != who)
                {
                    continue;
                }

                Vector2 to = Flat(fallen.transform.position) - Flat(me.transform.position);
                body.Held = Act.None;
                body.Stick = to.magnitude > me.ReviveRadius * 0.55f ? to.normalized : Vector2.zero;
                return;
            }

            bool far = _near.All(foe => (foe.transform.position - me.transform.position).magnitude > 5f);
            _hands[who].Drinks = me.Flask.Charges > 0 && !me.IsAttacking && me.IsGrounded && (calm || far) && me.Life.Health.Fraction < (_near.Count > 0 || _fight != null ? _skill.Drinks : 0.65f);
        }

        int Nearest(PlayerController fallen)
        {
            return Enumerable.Range(0, _hands.Length).Where(i => !Player(i).IsDead).OrderBy(i => (Player(i).transform.position - fallen.transform.position).sqrMagnitude).DefaultIfEmpty(-1).First();
        }

        /// <summary>On the way to somebody far off, they go round what stands in between.</summary>
        void GoRound(int who, PlayerController me, TestControls body)
        {
            Enemy prey = _brawlers[who].Prey;
            if (_arena == null || prey == null || _brawlers[who].Busy || body.Held != Act.None)
            {
                return;
            }

            Vector3 at = me.transform.position, to = prey.transform.position;
            Vector2 straight = Flat(to) - Flat(at);
            if (straight.magnitude > 3f && Vector2.Dot(body.Stick.normalized, straight.normalized) > 0.95f)
            {
                body.Stick = (Flat(_ways.Next(who, at, to)) - Flat(at)).normalized;
            }
        }

        void Collect(PlayerController me)
        {
            _near.Clear();
            foreach (Enemy foe in _all)
            {
                if (foe != null && !foe.IsDead && foe.isActiveAndEnabled && (_arena != null ? _arena.Alive.Contains(foe) : (foe.transform.position - me.transform.position).magnitude < 14f && Mathf.Abs(foe.transform.position.y - me.transform.position.y) < 4f && foe.Target != null))
                {
                    _near.Add(foe);
                }
            }

            if (_agreed != null && _near.Contains(_agreed))
            {
                _near.RemoveAll(foe => foe != _agreed && (foe.transform.position - me.transform.position).magnitude > 5f);
            }
        }

        void Walk(int who, PlayerController me, TestControls body)
        {
            if (_way == null || _on[who] >= _way.Length)
            {
                return;
            }

            // Nobody runs ahead of the others.
            Vector3 goal = _way[_on[who]], at = me.transform.position;
            Vector2 aside = new Vector2(who % 2 == 0 ? -0.9f : 0.9f, who / 2 * -1.6f), to = Flat(goal) + aside - Flat(at);
            if (to.magnitude < 1.3f)
            {
                if (_on[who] <= _on.Min())
                {
                    _on[who]++;
                    (_bestTo[who], _stuck[who]) = (float.PositiveInfinity, 0f);
                }

                return;
            }

            _stuck[who] = to.magnitude < _bestTo[who] - 0.3f ? 0f : _stuck[who] + Tick;
            _bestTo[who] = Mathf.Min(_bestTo[who], to.magnitude);
            if (_stuck[who] > 8f)
            {
                Put(me, On(goal.x + aside.x, goal.z + aside.y, goal.y + 5f));
                (_bestTo[who], _stuck[who]) = (float.PositiveInfinity, 0f);
                return;
            }

            Vector3 next = _ways.Next(who, at, new Vector3(goal.x + aside.x, goal.y, goal.z + aside.y));
            body.Stick = (Flat(next) - Flat(at)).normalized;
        }

        // ---- What came of it --------------------------------------------------------------------------------------------------

        void Watch()
        {
            Camera camera = Camera.main;
            PlayerController[] living = Party.Players.Where(player => !player.IsDead).ToArray();
            int down = 0;
            for (int i = 0; i < _hands.Length; i++)
            {
                PlayerController player = Player(i);
                float now = player.Life.Health.Current;
                float lost = Mathf.Max(0f, _health[i] - now);
                _lost += lost;
                _lostEach[i] += lost;
                _downs[i] += player.IsDead && !_down[i] ? 1 : 0;
                _revived += !player.IsDead && _down[i] ? 1 : 0;
                _downFor[i] = player.IsDead ? _downFor[i] + Tick : 0f;
                (_health[i], _down[i]) = (now, player.IsDead);
                _parries[i] = player.ParriesLanded;
                down += player.IsDead ? 1 : 0;
            }

            _downMost = Mathf.Max(_downMost, down);
            if (living.Length == 0 || camera == null)
            {
                return;
            }

            // How far the camera is from their middle, how tall somebody is in a picture of 1080 lines, and how far apart they are.
            Vector3 middle = living.Aggregate(Vector3.zero, (sum, player) => sum + player.transform.position) / living.Length;
            float far = Vector3.Dot(middle - camera.transform.position, camera.transform.forward);
            float tall = 1.8f / (2f * far * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad)) * 1080f, apart = 0f;
            foreach (PlayerController one in living)
            {
                foreach (PlayerController other in living)
                {
                    apart = Mathf.Max(apart, (Flat(one.transform.position) - Flat(other.transform.position)).magnitude);
                }
            }

            Vector3 Seen(PlayerController player) => camera.WorldToViewportPoint(player.transform.position + Vector3.up);
            bool unseen = living.Any(player => Seen(player).x < 0f || Seen(player).x > 1f || Seen(player).y < 0f || Seen(player).y > 1f);
            _frames++;
            _camera += far;
            _cameraMost = _clock > 4f ? Mathf.Max(_cameraMost, far) : 0f;
            _tall += tall;
            _tallLeast = _clock > 4f ? Mathf.Min(_tallLeast, tall) : 9999f;
            _spread += apart;
            _spreadMost = Mathf.Max(_spreadMost, apart);
            _unseen += unseen ? 1f : 0f;

            // Who has somebody after them, and how many strike at once.
            Enemy[] foes = _all.Where(foe => foe != null && !foe.IsDead && foe.Target != null).ToArray();
            foreach (Enemy foe in foes)
            {
                _seen.Add(foe.GetInstanceID());
            }

            if (_fight == null && foes.Length == 0)
            {
                return;
            }

            _fightFrames++;
            var after = new int[_hands.Length];
            foreach (Enemy foe in foes)
            {
                after[foe.Target.PlayerIndex]++;
            }

            int striking = foes.Count(foe => foe.Melee != null && foe.Melee.IsAttacking || foe.Ranged != null && foe.Ranged.IsTelegraphing);
            if (_fight is PairPlaythroughStag)
            {
                int target = Object.FindAnyObjectByType<BelfryStag>().Brain.TargetId;
                after[Mathf.Clamp(target, 0, after.Length - 1)]++;
            }
            else if (_fight is PairPlaythroughHounds)
            {
                HoundsBrain brain = Object.FindAnyObjectByType<ValleyHounds>().Brain;
                for (int dog = 0; dog < 2; dog++)
                {
                    int id = brain.Figure == HoundsFigure.Hunt ? brain.Quarry(dog) : brain.TargetId;
                    after[Mathf.Clamp(id, 0, after.Length - 1)]++;
                    striking += brain.Dog(dog).IsDangerous ? 1 : 0;
                }
            }

            for (int i = 0; i < after.Length; i++)
            {
                _hunted[i] += after[i] > 0 ? 1f : 0f;
            }

            _alone += living.Count(player => after[player.PlayerIndex] == 0) / (float)living.Length;
            _mobbed += after.Max() >= 3 ? 1f : 0f;
            _striking += striking;
            _strikingMost = Mathf.Max(_strikingMost, striking);
            _bodiesMost = Mathf.Max(_bodiesMost, foes.Length);
            if (_arena != null && _arena.State.Phase == EncounterPhase.Fighting)
            {
                string wave = $"wave {_arena.State.WaveIndex + 1}";
                if (_phases.Count == 0 || !_phases[_phases.Count - 1].StartsWith(wave))
                {
                    _phases.Add($"{wave} from {_clock:F0}");
                }
            }
        }

        void Tell(string trial, string place, int players, DifficultyLevel level, int seed, string end)
        {
            float frames = Mathf.Max(1f, _frames), fights = Mathf.Max(1f, _fightFrames);
            _notes.Line(("trial", trial), ("plain", Has("-partyPlain")), ("skill", Has("-partyGood") ? "Good" : "VerySkilled"), ("place", place), ("players", players), ("level", level.ToString()), ("bodies", Difficulty.MostBodies), ("seed", seed),
                ("end", end), ("seconds", _clock), ("fighting", _fightFrames * Tick), ("left", _fight != null ? _fight.Left : _arena != null ? 1f - _arena.State.WaveIndex / 4f : 1f - _on.Min() / (float)_way.Length),
                ("downs", _downs), ("downMost", _downMost), ("revived", _revived), ("lost", _lost), ("lostEach", _lostEach), ("parries", _parries),
                ("foes", _seen.Count), ("foesAtOnce", _bodiesMost), ("strikingAtOnce", _striking / fights), ("strikingMost", _strikingMost), ("nobodyAfterThem", _alone / fights), ("threeAfterOne", _mobbed / fights), ("huntedShare", _hunted.Select(one => one / fights).ToArray()),
                ("camera", _camera / frames), ("cameraMost", _cameraMost), ("tallPx", _tall / frames), ("tallLeastPx", _tallLeast), ("apart", _spread / frames), ("apartMost", _spreadMost), ("somebodyUnseen", _unseen / frames),
                ("agreements", _agreements), ("stand", end != "time" ? null : Party.Players.Select(player => $"{player.PlayerIndex + 1} {player.transform.position:F1}{(player.IsDead ? " down" : "")} to {_brawlers[player.PlayerIndex].Prey?.transform.position:F1}")
                    .Concat(_all.Where(foe => foe != null && !foe.IsDead && foe.Target != null).Select(foe => $"{foe.name} {foe.transform.position:F1} after {foe.Target.PlayerIndex + 1}")).ToArray()), ("hits", _fight?.Hits), ("told", _fight?.Told()), ("waves", _phases),
                ("posts", _way == null ? null : Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None).Where(post => post.Arrived).Select(post => $"{post.name} {post.PlannedCount}").ToArray()));
        }
    }
}
