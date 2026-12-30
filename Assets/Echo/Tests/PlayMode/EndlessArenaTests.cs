using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Arena;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>The endless fight in the combat arena, from the first step onto the stone to the page and back.</summary>
    public class EndlessArenaTests : PartyHands
    {
        const string ScenePath = "Assets/Echo/Scenes/CombatArena.unity";
        const float FloorRadius = 14f;

        EndlessArena _arena;
        string _records;
        int _frame;

        public override void Setup()
        {
            base.Setup();
            _records = Path.Combine(Application.temporaryCachePath, $"arena-play-{Guid.NewGuid():N}.json");
            ArenaRecords.CustomPath = _records;
        }

        public override void TearDown()
        {
            Time.captureFramerate = 0;
            if (_arena != null)
            {
                // A run that still goes on is written down when it ends: before the player's own file is in use again.
                Object.DestroyImmediate(_arena.gameObject);
            }

            ArenaRecords.CustomPath = null;
            if (File.Exists(_records))
            {
                File.Delete(_records);
            }

            base.TearDown();
        }

        IEnumerator Enter(int players)
        {
            if (!File.Exists(ScenePath))
            {
                Assert.Ignore("The combat arena hasn't been built yet.");
            }

            JourneyProgression.Reset();
            Time.captureFramerate = 60;
            yield return LoadFor(ScenePath, players);
            _arena = Object.FindAnyObjectByType<EndlessArena>();
            Assert.That(_arena, Is.Not.Null);
            _frame = 0;
        }

        EndlessState Run => _arena.State;

        static void Unhurt(bool unhurt) => TestingCheats.ForBoth(one => one.Invincible = unhurt);

        IEnumerator UntilWave(int wave, float most = 20f) =>
            AllUntil(() => Run.Phase == EndlessPhase.Fighting && Run.Reached >= wave, most, $"Wave {wave} comes");

        /// <summary>Blows of every kind from all sides: whoever guards themselves is open to one of them some time.</summary>
        void Strike(IEnumerable<IHittable> at, float damage)
        {
            if (++_frame % 5 != 0)
            {
                return;
            }

            int turn = _frame / 5;
            AttackKind[] kinds = { AttackKind.Light, AttackKind.AerialHeavy, AttackKind.Heavy };
            var hit = new HitInfo(damage, kinds[turn % kinds.Length], turn % 3, Quaternion.Euler(0f, turn * 135f, 0f) * Vector3.forward, 0f, attackerIndex: 0, isEcho: true);
            foreach (IHittable one in at)
            {
                one.ReceiveHit(hit);
            }
        }

        Enemy[] Standing() => _arena.Foes.Where(foe => foe != null && !foe.IsDead).ToArray();

        IEnumerator BeatWave(float most = 90f)
        {
            int wave = Run.Reached;
            yield return AllUntil(() =>
            {
                Strike(Standing().Where(foe => foe.HasArrived), 100000f);
                return Run.Phase != EndlessPhase.Fighting;
            }, most, $"Wave {wave} can be beaten");
            Assert.That(Run.Phase, Is.EqualTo(EndlessPhase.Breath));
        }

        IEnumerator EveryoneFalls()
        {
            Unhurt(false);
            yield return AllUntil(() =>
            {
                foreach (PlayerController player in Party.Players)
                {
                    if (!player.IsDead)
                    {
                        player.ReceiveHit(new IncomingHit(100000f, Vector3.forward, 0f));
                    }
                }

                return Run.Phase == EndlessPhase.Fallen;
            }, 10f, "All of them are down");
        }

        /// <summary>The page goes by the real clock, the test by a clock of its own.</summary>
        IEnumerator WaveThePageOn()
        {
            int frame = 0;
            yield return AllUntil(() =>
            {
                Hands[0].Held = ++frame / 10 % 2 == 0 ? Act.Light : Act.None;
                return !_arena.Page.IsOpen;
            }, 300f, "Any button leads on");
            Hands[0].Held = Act.None;
        }

        /// <summary>A seed that brings this boss first.</summary>
        int SeedFor(string title)
        {
            IReadOnlyList<IBossGuest> all = Object.FindAnyObjectByType<BossGuests>().All;
            for (int seed = 1; seed < 5000; seed++)
            {
                if (all[new EndlessPlan(_arena.Config, Array.Empty<FoeList.Foe>(), all.Count, seed).BossOf(_arena.Config.BossEvery)].Title == title)
                {
                    return seed;
                }
            }

            Assert.Fail($"{title} never comes first");
            return 0;
        }

        // ---- The course --------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(300000)]
        public IEnumerator SomebodyOnTheStone_BeginsIt_AndWaveFollowsWave()
        {
            yield return Enter(2);
            Unhurt(true);
            yield return AllFor(2f);
            Assert.That(Run.Phase, Is.EqualTo(EndlessPhase.Waiting), "Nobody stands on it yet");
            Assert.That(_arena.Hud.IsShown, Is.False);

            Player(0).PlaceAt(Vector3.zero);
            yield return AllUntil(() => Run.Phase == EndlessPhase.Breath, _arena.Config.StandTime + 1f, "It begins");
            int sent = 0;
            for (int wave = 1; wave <= 3; wave++)
            {
                yield return UntilWave(wave);
                sent += _arena.Coming.Foes.Count;
                yield return AllFrame();
                Assert.That(_arena.Hud.IsShown && _arena.Hud.Announces, Is.True, "The new number is shown large");
                Assert.That(_arena.Hud.Wave, Is.EqualTo(wave));
                yield return BeatWave();
                Assert.That(Run.Foes, Is.EqualTo(sent), "Each is counted once");
                Assert.That(Standing(), Is.Empty);
            }

            yield return AllUntil(() => _arena.Stones.IsStill, 5f, "The ground lies still before anybody comes");
            Assert.That(Run.Phase, Is.EqualTo(EndlessPhase.Breath));
            Assert.That(Enumerable.Range(0, _arena.Stones.Count).Any(i => _arena.Stones.Height(i) > 0.3f), Is.True, "And it is another ground than before");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator NeverMoreThanFive_AndNoMoreThanTwoWhoShoot_WithFourInALateWave()
        {
            yield return Enter(4);
            Unhurt(true);
            _arena.Begin(24, seed: 3);
            yield return UntilWave(24);
            int most = 0;
            float strikes = 0f;
            yield return AllUntil(() =>
            {
                Enemy[] here = Standing();
                most = Mathf.Max(most, here.Length);
                Assert.That(here.Length, Is.LessThanOrEqualTo(5));
                Assert.That(Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Count(foe => !foe.IsDead), Is.LessThanOrEqualTo(5), "Nor does anybody else stand about");
                Assert.That(here.Count(foe => _arena.Coming.Foes.First(kind => kind.Prefab.name == foe.name).Shoots), Is.LessThanOrEqualTo(2));
                strikes += Time.deltaTime;
                if (strikes > 1f && here.Length > 0)
                {
                    // One falls after the other, as for players who are good at it.
                    Strike(here.Where(foe => foe.HasArrived).Take(1), 100000f);
                    strikes = Standing().Length < here.Length ? 0f : strikes;
                }

                return Run.Phase != EndlessPhase.Fighting;
            }, 200f, "The wave comes to its end");
            Assert.That(most, Is.GreaterThanOrEqualTo(4), "Nobody of four merely looks on");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator WhoeverFell_StandsUpBetweenTheWaves()
        {
            yield return Enter(2);
            TestingCheats.For(0).Invincible = true;
            _arena.Begin();
            yield return UntilWave(1);
            Player(1).PlaceAt(new Vector3(0f, 0f, -9f));
            Player(0).PlaceAt(new Vector3(0f, 0f, 8f));
            yield return AllUntil(() =>
            {
                if (!Player(1).IsDead)
                {
                    Player(1).ReceiveHit(new IncomingHit(100000f, Vector3.forward, 0f));
                }

                return Player(1).IsDead;
            }, 5f, "Player 2 falls");
            yield return BeatWave();
            yield return AllUntil(() => !Player(1).IsDead, 1f, "They stand again");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Paused_NothingGoesOn()
        {
            yield return Enter(2);
            _arena.Begin();
            yield return AllFor(0.5f);
            float time = Run.Time;
            GamePause.Pause();
            for (int i = 0; i < 120; i++)
            {
                yield return null;
            }

            Assert.That(Run.Time, Is.EqualTo(time));
            GamePause.Resume();
            yield return AllFor(0.2f);
            Assert.That(Run.Time, Is.GreaterThan(time));
        }

        // ---- The ground --------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(300000)]
        public IEnumerator TheStones_LiftWhoeverIsOnThem_AndShutNobodyIn()
        {
            const int stone = 1;
            yield return Enter(2);
            Vector3 place = _arena.Stones.Stone(stone).position;
            float half = _arena.Stones.Stone(stone).GetComponentInChildren<Collider>().bounds.extents.x;
            foreach (IReadOnlyList<float> heights in EndlessStonePlan.Arrangements.Where(one => one[stone] > 0f))
            {
                Player(0).PlaceAt(place);
                Player(1).PlaceAt(place + Vector3.right * (half + 0.15f));
                yield return AllFor(0.3f);
                _arena.Stones.Arrange(heights);
                Assert.That(_arena.Stones.IsStill, Is.False);
                yield return AllUntil(() => _arena.Stones.IsStill, 5f, "They come to rest");
                yield return AllFor(0.2f);
                Assert.That(Player(0).transform.position.y, Is.EqualTo(place.y + heights[stone]).Within(0.25f), "Whoever stands on it rides up");
                Assert.That(Player(0).IsGrounded, Is.True);

                Vector3 beside = Player(1).transform.position;
                Assert.That(beside.y, Is.LessThan(place.y + 0.4f), "Whoever stands beside it stays on the floor");
                Assert.That(beside.x - place.x, Is.GreaterThan(half), "And not in it");
                Hands[1].Stick = Vector2.right;
                yield return AllFor(0.4f);
                Hands[1].Stick = Vector2.zero;
                Assert.That(Player(1).transform.position.x - beside.x, Is.GreaterThan(1f), "And can go");

                _arena.Stones.Arrange(EndlessStonePlan.Flat);
                yield return AllUntil(() => _arena.Stones.IsStill, 5f, "They sink");
                yield return AllFor(0.3f);
                Assert.That(Player(0).transform.position.y, Is.EqualTo(place.y).Within(0.25f), "And back down");
            }
        }

        // ---- A boss ------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(900000)]
        public IEnumerator ABoss_ComesOnAFlatShutFloor_AndWhenItFalls_ItGoesOn([Values("Mill Hare", "Belfry Stag")] string title)
        {
            yield return Enter(2);
            Unhurt(true);
            Player(1).PlaceAt(new Vector3(0f, 0f, -20f)); // up in the hollow, off the floor
            int boss = _arena.Config.BossEvery;
            _arena.Begin(boss, SeedFor(title));
            yield return UntilWave(boss);
            Assert.That(_arena.Boss.Title, Is.EqualTo(title));
            Assert.That(_arena.Rail.IsShut, Is.True);
            Assert.That(Party.Players.All(player => _arena.Rail.IsInside(player.transform.position)), Is.True, "Nobody stands outside");
            Assert.That(Party.Players.All(player => player.IsShutIn), Is.True);
            Assert.That(Enumerable.Range(0, _arena.Stones.Count).Select(_arena.Stones.Height), Is.All.EqualTo(0f));

            var guest = (BossGuest)_arena.Boss;
            yield return AllUntil(() =>
            {
                if (guest.Stage == GuestStage.Fighting)
                {
                    Strike(guest.Rig.GetComponentsInChildren<IHittable>(), 120f);
                }

                return Run.Bosses == 1;
            }, 240f, $"{title} can be beaten");
            Assert.That(_arena.Rail.IsShut, Is.False);
            yield return AllUntil(() => Run.Phase == EndlessPhase.Breath, 14f, "Its fall is over");
            Assert.That(guest.IsHere, Is.False);
            Assert.That(Party.Players.Any(player => player.IsShutIn), Is.False);
            yield return UntilWave(boss + 1);
            Assert.That(_arena.Boss, Is.Null);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator WithFour_TheWholeFightWithABossIsInView()
        {
            yield return Enter(4);
            Unhurt(true);
            _arena.Begin(_arena.Config.BossEvery, SeedFor("Mill Hare"));
            yield return UntilWave(_arena.Config.BossEvery);
            const float far = 0.62f * FloorRadius;
            Vector3[] corners = { new Vector3(-far, 0f, -far), new Vector3(far, 0f, -far), new Vector3(far, 0f, far), new Vector3(-far, 0f, far) };
            for (float t = 0f; t < 5f; t += Time.deltaTime)
            {
                for (int i = 0; i < 4; i++)
                {
                    if ((Player(i).transform.position - corners[i]).magnitude > 2f)
                    {
                        Player(i).PlaceAt(corners[i]);
                    }
                }

                yield return AllFrame();
            }

            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            foreach (Transform one in Party.Players.Select(player => player.transform).Append(_arena.Boss.Body))
            {
                Vector3 seen = camera.WorldToViewportPoint(one.position + Vector3.up * 0.8f);
                Assert.That(seen.z > 0f && seen.x > 0f && seen.x < 1f && seen.y > 0f && seen.y < 1f, Is.True, $"{one.name} at {one.position} is seen at {seen}");
            }
        }

        // ---- The end -----------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(300000)]
        public IEnumerator AllDown_ThePageComes_ThenTheStart_AndTheBestIsKept()
        {
            yield return Enter(2);
            ArenaRecords.Report(2, new ArenaRecord(1, 1, 0), out _);
            Unhurt(true);
            _arena.Begin();
            yield return UntilWave(1);
            yield return BeatWave();
            yield return UntilWave(2);
            yield return EveryoneFalls();
            yield return AllUntil(() => _arena.Page.IsOpen, _arena.Config.PageAfter + 1f, "The page comes");
            EndlessResult result = _arena.Page.Result;
            Assert.That(result.Run.Wave, Is.EqualTo(2));
            Assert.That(result.Run.Foes, Is.GreaterThan(1));
            Assert.That(result.Best.Wave, Is.EqualTo(1), "What was the best until now stands beside it");
            Assert.That(result.BeatsBest, Is.True);
            Assert.That(result.Shares.Select(share => share.Player), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(result.Shares.Sum(share => share.Beaten), Is.GreaterThan(0));
            yield return AllFor(4f);
            Assert.That(Party.Players.All(player => player.IsDead), Is.True, "Nobody gets up behind the page");
            Assert.That(Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Where(foe => !foe.IsDead), Is.Empty, "And whoever won has gone");

            yield return WaveThePageOn();
            yield return AllFor(0.5f);
            Assert.That(Run.Phase, Is.EqualTo(EndlessPhase.Waiting));
            foreach (PlayerController player in Party.Players)
            {
                Assert.That(player.IsDead, Is.False);
                Assert.That(player.Life.Health.Fraction, Is.EqualTo(1f).Within(0.001f));
                Assert.That(player.transform.position.z, Is.LessThan(-15f), "Back at the start");
            }

            Assert.That((Player(0).transform.position - Player(1).transform.position).magnitude, Is.GreaterThan(0.7f), "Side by side");
            Assert.That(_arena.Stones.IsStill && Enumerable.Range(0, _arena.Stones.Count).All(i => _arena.Stones.Height(i) == 0f), Is.True);
            Assert.That(_arena.Carving.Shown, Is.EqualTo(2), "The stone shows the new best");
            ArenaRecords.Reload();
            Assert.That(ArenaRecords.For(2).Wave, Is.EqualTo(2), "In its file too");
            Assert.That(ArenaRecords.For(1).IsNone, Is.True);

            _arena.Begin();
            yield return UntilWave(1);
            Assert.That(Run.Foes, Is.Zero, "The next one begins anew");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BegunWithALaterWave_NothingIsKept()
        {
            yield return Enter(1);
            _arena.Begin(12, seed: 5);
            yield return UntilWave(12);
            yield return EveryoneFalls();
            yield return AllUntil(() => _arena.Page.IsOpen, 5f, "The page comes");
            Assert.That(_arena.Page.Result.BeatsBest, Is.False);
            Assert.That(ArenaRecords.For(1).IsNone, Is.True);
        }

        // ---- Who plays ---------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(300000)]
        public IEnumerator SomebodyLeavesInTheMiddle_AndTheOthersFightOn()
        {
            yield return Enter(3);
            Unhurt(true);
            _arena.Begin();
            yield return UntilWave(1);
            yield return Hold((Gamepad)Devices[2], GamepadButton.Select, () => Party.Players.Count < 3);
            Assert.That(Party.Players.Count, Is.EqualTo(2));
            yield return BeatWave();
            yield return UntilWave(2);
            yield return EveryoneFalls();
            yield return AllUntil(() => _arena.Page.IsOpen, 5f, "The page comes");
            Assert.That(_arena.Page.Result.Shares.Count, Is.EqualTo(3), "They were there too");
            Assert.That(ArenaRecords.For(3).Wave, Is.EqualTo(2), "It counts as a run of three");
            Assert.That(ArenaRecords.For(2).IsNone, Is.True);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator SomebodyJoinsInTheMiddle_AndTheNextWaveIsForTwo()
        {
            yield return Enter(1);
            Unhurt(true);
            _arena.Begin(8, seed: 11);
            yield return UntilWave(8);
            Assert.That(_arena.Coming.AtOnce, Is.LessThanOrEqualTo(_arena.Config.AloneAtOnce));
            yield return OneMore();
            yield return BeatWave();
            Assert.That(_arena.Coming.AtOnce, Is.GreaterThan(_arena.Config.AloneAtOnce));
            Assert.That(Run.Party, Is.EqualTo(2));
        }

        // ---- What is drawn over it -----------------------------------------------------------------------------------------

        static readonly Vector2[] Screens = { new Vector2(1600f, 900f), new Vector2(1920f, 1080f), new Vector2(1728f, 1080f), new Vector2(1280f, 800f), new Vector2(2560f, 1080f), new Vector2(3440f, 1440f) };

        /// <summary>The ink round a boss's bar reaches further than the bar (in the HUD's own units).</summary>
        const float BarInk = 60f;

        [UnityTest, Timeout(120000)]
        public IEnumerator WhatItWritesOnTheScreen_CoversNobodysCorner_NorTheBossesBars()
        {
            yield return Enter(4);
            Unhurt(true);
            _arena.Begin(_arena.Config.BossEvery, SeedFor("Mill Hare"));
            yield return UntilWave(_arena.Config.BossEvery);
            yield return AllFor(0.6f);
            Assert.That(_arena.Hud.Announces, Is.True);

            Canvas canvas = _arena.Hud.GetComponentInParent<Canvas>().rootCanvas;
            var scaler = canvas.GetComponent<CanvasScaler>();
            RectTransform[] all = canvas.GetComponentsInChildren<RectTransform>(true);
            RectTransform[] own = all.Where(one => one.name == "Endless Count" || one.name == "Endless New Wave").ToArray();
            RectTransform[] corners = all.Where(one => one.gameObject.activeInHierarchy && new[] { "Health Bar P", "Choices P", "Chosen P", "Party Level" }.Any(one.name.StartsWith)).ToArray();
            RectTransform[] bars = all.Where(one => one.parent == canvas.transform && one.name.EndsWith(" Bar") && one.anchorMin.y == 0f).ToArray();
            Assert.That(own.Length, Is.EqualTo(2));
            Assert.That(corners.Count(one => one.name.StartsWith("Health Bar P")), Is.EqualTo(4));
            Assert.That(corners.Any(one => one.name == "Party Level"), Is.True);
            Assert.That(bars, Is.Not.Empty);
            foreach (Vector2 screen in Screens)
            {
                Vector2 by = screen / scaler.referenceResolution;
                float scale = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(by.x, 2f), Mathf.Log(by.y, 2f), scaler.matchWidthOrHeight));
                (string Name, Rect At)[] ours = own.SelectMany(one => Drawn(one, screen, scale)).ToArray();
                Assert.That(ours.Length, Is.GreaterThan(8));
                (string Name, Rect At)[] others = corners.SelectMany(one => Drawn(one, screen, scale))
                    .Concat(bars.Select(bar => (bar.name, Placed(bar, new Rect(bar.rect.min - Vector2.one * BarInk, bar.rect.size + Vector2.one * (2f * BarInk)), screen, scale)))).ToArray();
                foreach ((string name, Rect at) in ours)
                {
                    foreach ((string theirs, Rect there) in others)
                    {
                        Assert.That(at.Overlaps(there), Is.False, $"{screen.x} by {screen.y}: {name} {at} lies over {theirs} {there}");
                    }
                }
            }
        }

        /// <summary>A rectangle of something that hangs on the HUD, in pixels from the middle of the screen.</summary>
        static Rect Placed(RectTransform root, Rect at, Vector2 screen, float scale)
        {
            Vector2 place = Vector2.Scale(root.anchorMin - Vector2.one * 0.5f, screen) + root.anchoredPosition * scale;
            return new Rect(at.min * scale + place, at.size * scale);
        }

        /// <summary>All that is seen of it: as <see cref="ScreenRoom"/> looks at the bars of a duel.</summary>
        static IEnumerable<(string Name, Rect At)> Drawn(RectTransform root, Vector2 screen, float scale)
        {
            foreach (Graphic one in root.GetComponentsInChildren<Graphic>())
            {
                float alpha = one.GetComponentsInParent<CanvasGroup>().Aggregate(one.color.a, (seen, group) => seen * group.alpha);
                if (!one.isActiveAndEnabled || alpha < 0.02f || one is Image image && image.sprite == null)
                {
                    continue;
                }

                RectTransform part = one.rectTransform;
                Vector2 middle = root.InverseTransformPoint(part.TransformPoint(part.rect.center)), grown = part.lossyScale / root.lossyScale.x;
                Vector2 size = Vector2.Scale(part.rect.size, new Vector2(Mathf.Abs(grown.x), Mathf.Abs(grown.y)));
                if (one.name.EndsWith("Light") || one.name == "Glow")
                {
                    size *= 0.7f; // a light has faded out before the edge of its picture
                }

                if (size.x > 0f && size.y > 0f)
                {
                    yield return (one.name, Placed(root, new Rect(middle - size * 0.5f, size), screen, scale));
                }
            }
        }
    }
}
