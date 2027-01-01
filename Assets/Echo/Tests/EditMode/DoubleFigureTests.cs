using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Editor;
using Echo.Session;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Tests.EditMode
{
    /// <summary>What the double shows for what it does, and that it can stand anywhere.</summary>
    public class DoubleFigureTests
    {
        const string PrefabPath = "Assets/Echo/Prefabs/Bosses/Double.prefab";
        DoubleConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<DoubleConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static IEnumerable<GuardMove> Attacks => Enumerable.Range(0, MoveLedger.Attacks).Select(one => (GuardMove)one);

        static IEnumerable<DoubleRhythm> Rhythms => (DoubleRhythm[])Enum.GetValues(typeof(DoubleRhythm));

        /// <summary>Everything it strikes with: each attack in each rhythm, each end of its combo, held back, and what an echo helps it with.</summary>
        IEnumerable<DoubleStroke> Strokes
        {
            get
            {
                foreach (GuardMove move in Attacks)
                {
                    foreach (DoubleRhythm rhythm in Rhythms)
                    {
                        yield return new DoubleStroke(_config, move, rhythm, 0, 0);
                    }

                    yield return new DoubleStroke(_config, move, DoubleRhythm.Plain, 0, 0, late: true);
                }

                yield return new DoubleStroke(_config, GuardMove.LightCombo, DoubleRhythm.Plain, 0, 0, ending: DoubleEnding.Heavy);
                yield return new DoubleStroke(_config, GuardMove.LightCombo, DoubleRhythm.Plain, 0, 0, ending: DoubleEnding.Fourth);
                yield return new DoubleStroke(_config, GuardMove.ChargedHeavy, DoubleRhythm.Plain, 0, 0, help: DoubleHelp.Struck);
                yield return new DoubleStroke(_config, GuardMove.JumpingHeavy, DoubleRhythm.Plain, 0, 0, help: DoubleHelp.Thrown);
            }
        }

        [Test]
        public void A_blow_meets_at_the_same_moment_of_its_clip_in_every_rhythm()
        {
            foreach (GuardMove move in Attacks)
            {
                float[] times = Rhythms.Select(rhythm =>
                {
                    var stroke = new DoubleStroke(_config, move, rhythm, 0, 0);
                    return DoublePoses.Of(stroke, stroke.Windup, _config).Time;
                }).ToArray();
                Assert.That(times.Max() - times.Min(), Is.LessThan(0.02f), $"{move}: {string.Join(" ", times)}");
            }
        }

        [Test]
        public void No_clip_jumps_while_an_attack_goes_on()
        {
            foreach (DoubleStroke stroke in Strokes)
            {
                DoublePose before = DoublePoses.Of(stroke, 0f, _config);
                for (float t = 1f / 120f; t < stroke.Length; t += 1f / 120f)
                {
                    DoublePose now = DoublePoses.Of(stroke, t, _config);
                    Assert.That(now.Time, Is.GreaterThanOrEqualTo(0f));
                    if (now.Clip == before.Clip)
                    {
                        Assert.That(Mathf.Abs(now.Time - before.Time), Is.LessThan(0.07f), $"{stroke.Move} {stroke.Rhythm} {stroke.Ending} {stroke.Help} at {t:F2}: {now.Clip}");
                    }

                    before = now;
                }
            }
        }

        [Test]
        public void The_model_has_every_clip_it_asks_for_and_long_enough()
        {
            var figure = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)).GetComponentInChildren<DoubleBody>(true).Figure;
            try
            {
                foreach (DoubleStroke stroke in Strokes)
                {
                    for (float t = 0f; t < stroke.Length; t += 0.05f)
                    {
                        DoublePose pose = DoublePoses.Of(stroke, t, _config);
                        AnimationClip clip = figure.Clip(pose.Clip);
                        Assert.That(clip, Is.Not.Null, $"{stroke.Move}: {pose.Clip}");
                        Assert.That(pose.Time, Is.LessThanOrEqualTo(clip.length + 0.12f), $"{stroke.Move} {stroke.Ending} {stroke.Help}: {pose.Clip} at {t:F2}");
                    }
                }

                foreach (string clip in new[] { "Open", "Stance", "Turn", "Roll", "Hit_Chest", "Death01", "Guard_Idle", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop" })
                {
                    Assert.That(figure.Clip(clip), Is.Not.Null, clip);
                }
            }
            finally
            {
                Object.DestroyImmediate(figure.transform.root.gameObject);
            }
        }

        [Test]
        public void The_whole_fight_stands_under_one_object_anywhere()
        {
            var parent = new GameObject("Stage");
            var session = new GameObject("Session", typeof(PlayerJoinManager));
            try
            {
                parent.transform.position = new Vector3(3f, -2f, 9f);
                DoubleFight fight = DoubleBuilder.Place(parent.transform, new Vector3(40f, 7f, 198f), 17f);
                Assert.That(fight.transform.parent, Is.EqualTo(parent.transform));
                Assert.That(fight.transform.position, Is.EqualTo(new Vector3(40f, 7f, 198f)));
                Assert.That(fight.Radius, Is.EqualTo(17f));
                foreach (Transform child in fight.GetComponentsInChildren<Transform>(true))
                {
                    Assert.That(Vector3.Distance(child.position, fight.transform.position), Is.LessThan(17f), child.name);
                }
            }
            finally
            {
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(session);
            }
        }
    }
}
