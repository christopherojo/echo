using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What all tests of the Clockhorn Ram share: a round court round the origin, as large as in the scene, with walls like the scene's.</summary>
    public abstract class RamFightTests
    {
        protected const float Step = 1f / 60f;
        protected const float Radius = 16.7f;

        protected RamConfig _config;
        protected RamCourt _court;
        protected RamBrain _brain;
        protected readonly List<RamHit> _hits = new List<RamHit>();
        protected readonly List<RamEvent> _events = new List<RamEvent>();
        protected int _snowed;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<RamConfig>();
            Another(seed: 5);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <summary>A new court with a new ram in it.</summary>
        protected void Another(int seed)
        {
            _court = new RamCourt(Vector2.zero, Radius, new[] { new Vector2(-9f, -4.6f), new Vector2(9.6f, -5.8f), new Vector2(0.6f, 8f) }, new[] { 2.7f, 2.7f, 2.7f }, new[] { 12f, -14f, 3f });
            _brain = new RamBrain(_config, _court, new Vector2(0f, 22.4f), 9f, seed);
            _hits.Clear();
            _events.Clear();
            _snowed = 0;
        }

        protected static List<BossTarget> Players(params Vector2[] positions) => positions.Select((at, i) => new BossTarget(i, At(at), true)).ToList();
        protected static Vector3 At(Vector2 at) => new Vector3(at.x, 0f, at.y);

        protected void Tick(List<BossTarget> players)
        {
            _hits.AddRange(_brain.Tick(Step, players));
            _events.AddRange(_brain.Events);
            _snowed += _brain.TickSlides(Step, players).Count;
        }

        protected void Until(System.Func<bool> so, System.Func<List<BossTarget>> players, float longest = 40f)
        {
            for (float t = 0f; t < longest; t += Step)
            {
                if (so())
                {
                    return;
                }

                Tick(players());
            }

            Assert.Fail($"It didn't happen in {longest} s ({_brain.Phase}, {_brain.Attack}).");
        }

        protected void Until(System.Func<bool> so, List<BossTarget> players, float longest = 40f) => Until(so, () => players, longest);

        protected void Started(bool together = false)
        {
            _brain.Together = together;
            _brain.HealthLeft = 1f;
            _brain.Begin();
        }

        /// <summary>It is up, and so many avalanches are over.</summary>
        protected void InPart(int part, System.Func<List<BossTarget>> players, bool together = false)
        {
            Started(together);
            _brain.HealthLeft = new[] { 1f, 0.5f, 0.2f }[part];
            Until(() => _brain.Avalanches == part && _brain.Height <= 0f && _brain.Phase != RamPhase.Return && _brain.Phase != RamPhase.Rise, players, 80f);
        }

        /// <summary>Always so many, whatever the dice say.</summary>
        protected void InRows(int of)
        {
            var chances = new float[of];
            chances[of - 1] = 1f;
            _brain.Chain.Set(chances, 0.2f, 0.2f);
        }

        /// <summary>Somebody so far straight before it.</summary>
        protected List<BossTarget> Before(float far = 3f) => Players(_court.Inside(_brain.Position + _brain.Forward * far, 0.4f));
    }
}
