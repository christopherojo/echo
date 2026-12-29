using System.Collections.Generic;
using Echo.Audio;
using Echo.Editor;
using Echo.Menus;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The music follows the fighting, and the game begins in the fog.</summary>
    public class FightMusicTests
    {
        const float Step = 0.05f;

        static void Run(FightTension tension, float time, int foes, bool boss = false, float bossLeft = 1f)
        {
            for (float t = 0f; t < time - Step * 0.5f; t += Step)
            {
                tension.Tick(Step, foes, boss, bossLeft);
            }
        }

        [Test]
        public void Tension_RisesWithTheEnemies_AndNeverJumps()
        {
            var tension = new FightTension();
            Run(tension, 5f, 0);
            Assert.That(tension.Level, Is.Zero);

            float before = 0f;
            for (int i = 0; i < 60; i++)
            {
                tension.Tick(Step, 3);
                Assert.That(tension.Level - before, Is.LessThanOrEqualTo(Step / FightTension.RiseTime + 1e-4f));
                before = tension.Level;
            }

            var one = new FightTension();
            Run(one, 3f, 1);
            Assert.That(one.Level, Is.GreaterThan(0.3f));
            Assert.That(tension.Level, Is.GreaterThan(one.Level), "Three are worse than one.");
        }

        [Test]
        public void Tension_TheSecondWaveIsTenser_AndAfterItTheMusicFades()
        {
            var tension = new FightTension();
            Run(tension, 8f, 2);
            float first = tension.Level;
            Assert.That(tension.Waves, Is.EqualTo(1));

            Run(tension, 1.35f, 0);
            Assert.That(tension.Level, Is.LessThan(first).And.GreaterThan(first * 0.7f), "In the pause between two waves it only sinks a little.");

            Run(tension, 8f, 2);
            Assert.That(tension.Waves, Is.EqualTo(2));
            Assert.That(tension.Level, Is.GreaterThan(first + 0.1f));

            Run(tension, 1f, 0);
            Assert.That(tension.Level, Is.GreaterThan(0.5f), "No sudden end.");
            Run(tension, FightTension.LullTime + FightTension.FadeTime, 0);
            Assert.That(tension.Level, Is.Zero);
            Assert.That(tension.Waves, Is.Zero, "The next fight starts from the beginning.");
        }

        [Test]
        public void Tension_EnemiesThatNoticeOneAfterTheOther_AreOneWave()
        {
            var tension = new FightTension();
            Run(tension, 0.6f, 1);
            Run(tension, 0.6f, 2);
            Run(tension, 6f, 4);
            Assert.That(tension.Waves, Is.EqualTo(1));

            Run(tension, 2f, 1);
            Run(tension, 2f, 3);
            Assert.That(tension.Waves, Is.EqualTo(2), "Two more after most have fallen: help has come.");
        }

        [Test]
        public void Tension_OfABoss_ComesInItsLastStretch_AndLetsGoAtTheEnd()
        {
            var tension = new FightTension();
            Run(tension, 6f, 5, boss: true, bossLeft: 0.8f);
            Assert.That(tension.Level, Is.Zero, "The boss has its own music; helpers don't add to it.");

            Run(tension, 4f, 0, boss: true, bossLeft: 0.5f);
            float half = tension.Level;
            Assert.That(half, Is.GreaterThan(0.5f));
            Run(tension, 4f, 0, boss: true, bossLeft: 0.05f);
            Assert.That(tension.Level, Is.GreaterThan(half));

            tension.Release();
            Assert.That(tension.Level, Is.Zero);
        }

        [Test]
        public void Tension_StandsStillWhileNoTimePasses()
        {
            var tension = new FightTension();
            Run(tension, 3f, 2);
            float level = tension.Level;
            tension.Tick(0f, 0);
            Assert.That(tension.Level, Is.EqualTo(level));
        }

        [Test]
        public void Layer_FadesOutBeforeItIsSwapped_AndSaysWhenToLineUp()
        {
            var layer = new TenseLayer();
            layer.Tick(Step, MusicTrack.Grass, 0f);
            Assert.That(layer.Swapped, Is.True);
            Assert.That(layer.Under, Is.EqualTo(MusicTrack.Grass));

            layer.Tick(Step, MusicTrack.Grass, 0.8f);
            Assert.That(layer.Begins, Is.True);
            layer.Tick(Step, MusicTrack.Grass, 0.8f);
            Assert.That(layer.Begins, Is.False);
            for (int i = 0; i < 40; i++)
            {
                layer.Tick(Step, MusicTrack.Grass, 0.8f);
            }

            Assert.That(layer.Weight, Is.EqualTo(0.8f).Within(1e-4f));

            layer.Tick(Step, MusicTrack.Boss, 0.8f);
            Assert.That(layer.Swapped, Is.False, "Still heard: the old one has to go silent first.");
            Assert.That(layer.Under, Is.EqualTo(MusicTrack.Grass));
            int ticks = 0;
            while (!layer.Swapped && ticks++ < 100)
            {
                float before = layer.Weight;
                layer.Tick(Step, MusicTrack.Boss, 0.8f);
                Assert.That(before - layer.Weight, Is.LessThanOrEqualTo(Step / TenseLayer.SwapTime + 1e-4f));
            }

            Assert.That(layer.Weight, Is.Zero);
            Assert.That(layer.Under, Is.EqualTo(MusicTrack.Boss));
        }

        [Test]
        public void Music_StepsBackUnderTheLayer_AndIsQuieterInPause()
        {
            var state = new MusicState();
            state.SetBiomeTrack(MusicTrack.Grass, immediate: true);
            float calm = state.ToVolume;
            Assert.That(state.TenseVolume, Is.Zero);

            state.Tension = 1f;
            Assert.That(state.ToVolume, Is.EqualTo(calm * (1f - MusicState.TenseStepsBack)).Within(1e-4f));
            Assert.That(state.TenseVolume, Is.GreaterThan(0f));

            state.Tension = 0f;
            state.Tick(0.05f, paused: true);
            Assert.That(state.ToVolume, Is.LessThan(calm).And.GreaterThan(calm * 0.8f), "It goes down smoothly.");
            for (int i = 0; i < 40; i++)
            {
                state.Tick(0.05f, paused: true);
            }

            Assert.That(state.ToVolume, Is.EqualTo(calm * MusicState.PausedShare).Within(1e-4f));
            for (int i = 0; i < 40; i++)
            {
                state.Tick(0.05f);
            }

            Assert.That(state.ToVolume, Is.EqualTo(calm).Within(1e-4f));
        }

        [Test]
        public void Waking_LastsUntilSomebodyIsToldToBeAwakeOrWalksOff()
        {
            var told = new WakingMusic(asleep: true);
            for (int i = 0; i < 400; i++)
            {
                Assert.That(told.Tick(Step, 0.4f), Is.False);
            }

            Assert.That(told.Wind, Is.EqualTo(1f));
            told.End();
            Assert.That(told.Tick(Step, 0f), Is.True);
            Assert.That(told.Tick(Step, 0f), Is.False, "Said only once.");
            for (int i = 0; i < 120; i++)
            {
                told.Tick(Step, 0f);
            }

            Assert.That(told.Wind, Is.Zero);

            var walker = new WakingMusic(asleep: true);
            Assert.That(walker.Tick(Step, WakingMusic.WalkedOff + 0.1f), Is.True);

            var elsewhere = new WakingMusic(asleep: false);
            Assert.That(elsewhere.Wind, Is.Zero);
            Assert.That(elsewhere.Tick(Step, 100f), Is.False);
        }

        [Test]
        public void Waking_FadesSlowlyIntoTheAwakeningsMusic()
        {
            var state = new MusicState();
            state.SetBiomeTrack(MusicTrack.Waking, immediate: true);
            state.SetBiomeTrack(MusicTrack.Awakening, fade: WakingMusic.FadeTime);
            state.Tick(WakingMusic.FadeTime * 0.5f);
            Assert.That(state.FromTrack, Is.EqualTo(MusicTrack.Waking));
            Assert.That(state.ToWeight, Is.EqualTo(0.5f).Within(1e-3f));

            state.Tick(WakingMusic.FadeTime);
            state.SetBossFight(true);
            state.Tick(MusicState.DefaultCrossfadeDuration);
            Assert.That(state.ToWeight, Is.EqualTo(1f).Within(1e-3f), "The next change takes its usual time.");
        }

        [Test]
        public void Fog_PutsItsWindInPlaceOfTheBirds()
        {
            var bed = new AmbientBedLogic(AmbientBedLogic.ForScene(SceneNames.Awakening));
            for (int i = 0; i < 60; i++)
            {
                bed.Tick(Step, paused: false);
            }

            float plain = bed.ComputeVolume(1f);
            Assert.That(bed.ComputeFogVolume(1f), Is.Zero);
            bed.Fog = 1f;
            Assert.That(bed.ComputeVolume(1f), Is.Zero);
            Assert.That(bed.ComputeFogVolume(1f), Is.GreaterThan(plain));
        }

        /// <summary>They are laid over each other sample by sample: a piece has three parts, each two layers long, or they would drift apart.</summary>
        [Test]
        public void EveryTenseLayer_IsHalfAsLongAsAPartOfItsPiece()
        {
            AudioLibrary library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioLibraryBuilder.LibraryAssetPath);
            var tracks = new List<MusicTrack>
            {
                MusicTrack.Awakening, MusicTrack.Snow, MusicTrack.Fire, MusicTrack.Grass, MusicTrack.Coast, MusicTrack.Dusk, MusicTrack.Boss, MusicTrack.LastFight, MusicTrack.Wright,
            };
            foreach (MusicTrack track in tracks)
            {
                AudioClip piece = library.MusicClip(track);
                AudioClip layer = library.TenseClip(track);
                Assert.That(layer, Is.Not.Null, $"{track}");
                Assert.That(layer.frequency, Is.EqualTo(piece.frequency), $"{track}");
                Assert.That(layer.samples * 6, Is.EqualTo(piece.samples).Within(6), $"{track}");
            }

            Assert.That(library.TenseClip(MusicTrack.Menu), Is.Null);
            Assert.That(library.TenseClip(MusicTrack.Waking), Is.Null);
        }
    }
}
