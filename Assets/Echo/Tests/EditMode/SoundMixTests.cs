using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Editor;
using Echo.Enemies;
using Echo.Menus;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>How the sounds make room for each other, and that whoever strikes has a voice of its own.</summary>
    public class SoundMixTests
    {
        const float Step = 0.01f;

        static float After(DuckCurve curve, float seconds)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Step)
            {
                curve.Tick(Step);
            }

            return curve.Gain;
        }

        // ---- Stepping back -------------------------------------------------------------------------------------

        [Test]
        public void DuckCurve_GoesDown_StaysThere_AndComesBack()
        {
            var curve = new DuckCurve();
            Assert.That(curve.Gain, Is.EqualTo(1f));
            curve.Press(new DuckShape(0.5f, 0.1f, 0.3f, 0.4f));
            Assert.That(After(curve, 0.05f), Is.EqualTo(0.75f).Within(0.03f));
            Assert.That(After(curve, 0.05f), Is.EqualTo(0.5f).Within(0.03f));
            Assert.That(After(curve, 0.25f), Is.EqualTo(0.5f).Within(0.001f), "It holds.");
            Assert.That(After(curve, 0.25f), Is.EqualTo(0.75f).Within(0.08f));
            Assert.That(After(curve, 0.4f), Is.EqualTo(1f), "All of it is back.");
        }

        [Test]
        public void DuckCurve_AShallowerMoment_NeverLiftsADeeperOne()
        {
            var curve = new DuckCurve();
            curve.Press(new DuckShape(0.8f, 0f, 0.5f, 0.4f));
            After(curve, 0.1f);
            curve.Press(new DuckShape(0.2f, 0f, 0.1f, 0.1f));
            Assert.That(After(curve, 0.2f), Is.EqualTo(0.2f).Within(0.001f));
        }

        [Test]
        public void DuckCurve_ADeeperMoment_TakesOver_WithoutAJumpUp()
        {
            var curve = new DuckCurve();
            curve.Press(new DuckShape(0.3f, 0.05f, 0.3f, 0.4f));
            float before = After(curve, 0.1f);
            curve.Press(new DuckShape(0.6f, 0.1f, 0.2f, 0.4f));
            for (int i = 0; i < 10; i++)
            {
                curve.Tick(Step);
                Assert.That(curve.Gain, Is.LessThanOrEqualTo(before + 1e-4f));
                before = curve.Gain;
            }

            Assert.That(curve.Gain, Is.EqualTo(0.4f).Within(0.02f));
        }

        [Test]
        public void DuckCurve_NothingToDo_ChangesNothing()
        {
            var curve = new DuckCurve();
            curve.Press(default);
            Assert.That(After(curve, 0.5f), Is.EqualTo(1f));
        }

        // ---- Who gets a voice ----------------------------------------------------------------------------------

        static VoiceSlot Voice(SoundRank rank, float since) => new VoiceSlot { Plays = true, Rank = rank, Since = since };

        [Test]
        public void VoiceChooser_TakesAFreeVoiceFirst()
        {
            var voices = new List<VoiceSlot> { Voice(SoundRank.Small, 0f), default, Voice(SoundRank.Usual, 1f) };
            Assert.That(VoiceChooser.Choose(voices, SoundRank.Small), Is.EqualTo(1));
        }

        [Test]
        public void VoiceChooser_TheOldestOfTheLeastImportant_MakesRoom()
        {
            var voices = new List<VoiceSlot> { Voice(SoundRank.BossWarning, 0f), Voice(SoundRank.Small, 3f), Voice(SoundRank.Usual, 1f), Voice(SoundRank.Small, 2f) };
            Assert.That(VoiceChooser.Choose(voices, SoundRank.Usual), Is.EqualTo(3));
        }

        [Test]
        public void VoiceChooser_AFootstep_NeverSilencesAWarning()
        {
            var voices = new List<VoiceSlot> { Voice(SoundRank.Warning, 0f), Voice(SoundRank.BossWarning, 0f) };
            Assert.That(VoiceChooser.Choose(voices, SoundRank.Small), Is.EqualTo(-1));
            Assert.That(VoiceChooser.Choose(voices, SoundRank.BossWarning), Is.EqualTo(0));
        }

        [Test]
        public void CueLimiter_KnowsWhatWasHeardJustNow()
        {
            var limiter = new CueLimiter(defaultCooldown: 0.04f, maxVoicesPerCue: 3);
            Assert.That(limiter.IsCooling(5, 0f), Is.False);
            Assert.That(limiter.TryAcquire(5, 1f, 0.5f), Is.True);
            Assert.That(limiter.IsCooling(5, 1.02f), Is.True);
            Assert.That(limiter.IsCooling(5, 1.05f), Is.False);
            Assert.That(limiter.IsCooling(5, 1.05f, 0.1f), Is.True);
        }

        // ---- The ceiling ---------------------------------------------------------------------------------------

        [Test]
        public void PeakLimiter_LeavesQuietSoundAsItIs_OnlyLater()
        {
            const int rate = 1000;
            var limiter = new PeakLimiter(rate, 1, 0.8f, 0.01f, 0.1f);
            var samples = new float[200];
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = 0.5f * Mathf.Sin(i * 0.3f);
            }

            var before = (float[])samples.Clone();
            limiter.Process(samples);
            for (int i = 10; i < samples.Length; i++)
            {
                Assert.That(samples[i], Is.EqualTo(before[i - 10]).Within(1e-5f));
            }
        }

        [Test]
        public void PeakLimiter_LetsNothingOverTheCeiling_AndComesBack()
        {
            const int rate = 8000;
            var limiter = new PeakLimiter(rate, 2, 0.8f, 0.005f, 0.05f);
            var samples = new float[2 * rate];
            for (int i = 0; i < rate; i++)
            {
                float loud = i > 1000 && i < 2000 ? 2.4f : 0.4f;
                samples[2 * i] = loud * Mathf.Sin(i * 0.5f);
                samples[2 * i + 1] = 0.5f * samples[2 * i];
            }

            for (int first = 0; first < samples.Length; first += 512)
            {
                var block = new float[Mathf.Min(512, samples.Length - first)];
                Array.Copy(samples, first, block, 0, block.Length);
                limiter.Process(block);
                for (int i = 0; i + 1 < block.Length; i += 2)
                {
                    Assert.That(Mathf.Abs(block[i]), Is.LessThanOrEqualTo(0.8f + 1e-5f));
                    Assert.That(block[i + 1], Is.EqualTo(0.5f * block[i]).Within(1e-4f), "Both sides are turned down alike, or the picture would lean.");
                }
            }

            Assert.That(limiter.Gain, Is.GreaterThan(0.98f));
        }

        // ---- The last fight, and stages that share a piece --------------------------------------------------------

        [Test]
        public void TheLastFight_HasItsOwnPiece()
        {
            Assert.That(MusicState.BossTrackForScene(SceneNames.OldCapital), Is.EqualTo(MusicTrack.LastFight));
            Assert.That(MusicState.BossTrackForScene(SceneNames.Greenwood), Is.EqualTo(MusicTrack.Boss));
            var state = new MusicState { BossTrack = MusicTrack.LastFight };
            state.SetBiomeTrack(MusicTrack.Dusk, immediate: true);
            state.SetBossFight(true);
            Assert.That(state.ToTrack, Is.EqualTo(MusicTrack.LastFight));
            state.SetBossFight(false);
            Assert.That(state.ToTrack, Is.EqualTo(MusicTrack.Dusk));
        }

        [Test]
        public void StagesThatShareAPiece_BeginItInDifferentParts()
        {
            string[] scenes =
            {
                SceneNames.Awakening, SceneNames.LostValley, SceneNames.Highmarch, SceneNames.BuriedPass, SceneNames.Ashforge, SceneNames.Greenwood,
                SceneNames.WarFront, SceneNames.SaltPans, SceneNames.TideLock, SceneNames.Fenlight, SceneNames.OldCapital, SceneNames.LastSpan, SceneNames.FenFerry,
                SceneNames.TangledMile,
            };
            var begun = new HashSet<(MusicTrack, int)>();
            foreach (string scene in scenes)
            {
                int part = MusicState.PartForScene(scene, bossFight: false);
                Assert.That(part, Is.InRange(0, 2), scene);
                Assert.That(begun.Add((MusicState.TrackForScene(scene), part)), Is.True, $"{scene} begins like another stage.");
            }
        }

        // ---- Voices --------------------------------------------------------------------------------------------

        static AudioLibrary Library() => AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioLibraryBuilder.LibraryAssetPath);

        [Test]
        public void EveryEnemyVoice_WarnsAndStrikesWithItsOwnClip()
        {
            AudioLibrary library = Library();
            var tells = new HashSet<AudioClip>();
            foreach (EnemyVoice voice in Enum.GetValues(typeof(EnemyVoice)))
            {
                AudioClip tell = EnemySounds.Tell(library, voice);
                Assert.That(tell, Is.Not.Null, $"{voice}");
                Assert.That(tells.Add(tell), Is.True, $"{voice} warns like another.");
                Assert.That(EnemySounds.Strike(library, voice, cut: false), Is.Not.Null, $"{voice}");
                Assert.That(EnemySounds.Strike(library, voice, cut: true), Is.Not.Null, $"{voice}");
            }
        }

        [Test]
        public void WhatIsHeardAllTheTime_HasSeveralTakes()
        {
            AudioLibrary library = Library();
            foreach (AudioClip clip in new[] { library.Light1, library.Light2, library.Finisher, library.Heavy, library.BladeHit, library.HitHeavy, library.Parry, library.HurtLight })
            {
                AudioClip[] takes = library.TakesOf(clip);
                Assert.That(takes, Is.Not.Null, clip.name);
                Assert.That(takes.Length, Is.GreaterThanOrEqualTo(3), clip.name);
                Assert.That(takes[0], Is.SameAs(clip));
            }
        }

        [Test]
        public void OnlyHeavyStrikesAndTheEndOfACombo_SoundHeavy()
        {
            HitInfo Of(AttackKind kind, bool last = false) => new HitInfo(10f, kind, 0, Vector3.forward, 0.05f, last);
            Assert.That(SwordSounds.IsWeighty(Of(AttackKind.Light)), Is.False);
            Assert.That(SwordSounds.IsWeighty(Of(AttackKind.Aerial)), Is.False);
            Assert.That(SwordSounds.IsWeighty(Of(AttackKind.Light, last: true)), Is.True);
            Assert.That(SwordSounds.IsWeighty(Of(AttackKind.Heavy)), Is.True);
            Assert.That(SwordSounds.IsWeighty(Of(AttackKind.DashHeavy)), Is.True);
        }

        [Test]
        public void TheMixAsset_IsInTheLibrary()
        {
            Assert.That(Library().Mix, Is.Not.Null);
            Assert.That(Library().Mix.SoundLevel, Is.InRange(0.3f, 1f));
        }
    }
}
