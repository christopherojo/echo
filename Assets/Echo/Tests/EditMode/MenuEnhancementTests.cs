using Echo.Audio;
using Echo.Menus;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class MenuEnhancementTests
    {
        [Test]
        public void MusicState_MapsMainMenuToMenuTrack_AndLibraryResolvesClip()
        {
            Assert.That(MusicState.TrackForScene(SceneNames.MainMenu), Is.EqualTo(MusicTrack.Menu));

            AudioLibrary library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(Echo.Editor.AudioLibraryBuilder.LibraryAssetPath);
            Assert.That(library, Is.Not.Null);
            Assert.That(library.MusicClip(MusicTrack.Menu), Is.Not.Null);
            Assert.That(library.MusicClip(MusicTrack.Menu), Is.SameAs(library.MusicTitle));
        }

        [Test]
        public void MenuBackdrop_MapsAllLevelsButtonsToExpectedStagePreviews()
        {
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("Awakening"), Is.EqualTo("Stages/Awakening"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("War Front and Saltcoast"), Is.EqualTo("Stages/WarFront"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("The Salt Pans"), Is.EqualTo("Stages/SaltPans"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("Highmarch's Road"), Is.EqualTo("Stages/Highmarch"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("The Buried Pass"), Is.EqualTo("Stages/BuriedPass"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("Buried Pass"), Is.EqualTo("Stages/BuriedPass"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("The Tangled Mile"), Is.EqualTo("Stages/TangledMile"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("Ashforge"), Is.EqualTo("Stages/Ashforge"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("Fenlight"), Is.EqualTo("Stages/Fenlight"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("Greenwood"), Is.EqualTo("Stages/Greenwood"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("The Lost Valley"), Is.EqualTo("Stages/LostValley"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("The Old Capital"), Is.EqualTo("Stages/OldCapital"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("Combat Arena"), Is.EqualTo("Stages/CombatArena"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("Training Ground"), Is.EqualTo("Stages/TrainingGround"));
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel("Back"), Is.Null);
            Assert.That(MenuBackdrop.StagePreviewKeyForLabel(null), Is.Null);
        }

        [Test]
        public void StagePreviewResources_AllExistAndLoadAsTextures()
        {
            string[] keys =
            {
                "Stages/Awakening",
                "Stages/WarFront",
                "Stages/SaltPans",
                "Stages/Highmarch",
                "Stages/BuriedPass",
                "Stages/Ashforge",
                "Stages/Fenlight",
                "Stages/Greenwood",
                "Stages/LostValley",
                "Stages/OldCapital",
                "Stages/CombatArena",
                "Stages/TrainingGround",
            };

            foreach (string key in keys)
            {
                Texture2D texture = Resources.Load<Texture2D>($"Menus/{key}");
                Assert.That(texture, Is.Not.Null, $"Expected Resources/Menus/{key}.png to load as Texture2D.");
                Assert.That(texture.width, Is.GreaterThan(0));
                Assert.That(texture.height, Is.GreaterThan(0));
            }
        }
    }
}
