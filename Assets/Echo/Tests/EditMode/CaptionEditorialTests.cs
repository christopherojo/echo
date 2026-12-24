using System.Reflection;
using Echo.Tutorial;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// Verifies Wave 7 editorial unification for <see cref="Caption"/> and <see cref="ReviveIndicator"/>:
    /// feathered dark-ink backdrop, warm-gold hairlines, flanking diamond crests, outlined warm-ivory text,
    /// non-overlapping clearance above <see cref="AbilityGuide"/>, and clean show/update/clear lifecycle.
    /// </summary>
    public class CaptionEditorialTests
    {
        [Test]
        public void Caption_RendersFeatheredEditorialRibbonWithHairlinesCrestsAndOutlinedText()
        {
            var canvasGo = new GameObject("TestHud", typeof(RectTransform), typeof(Canvas));
            try
            {
                Caption caption = Caption.CreateRuntime(canvasGo.transform, "Bell Message", new Vector2(0.5f, 0f), new Vector2(0f, 110f), fontSize: 32);
                caption.Show("Ring both bells together");

                Assert.That(caption.Shown, Is.EqualTo("Ring both bells together"));
                Assert.That(caption.gameObject.activeSelf, Is.True);
                Assert.That(caption.FadeAlpha, Is.EqualTo(1f).Within(1e-4f));

                Assert.That(caption.Backdrop, Is.Not.Null);
                Assert.That(caption.Backdrop.sprite, Is.Not.Null, "Backdrop should use a horizontally feathered sprite.");
                Assert.That(caption.Backdrop.color.r, Is.LessThan(0.1f), "Backdrop should use deep dark-ink tone.");
                Assert.That(caption.Backdrop.color.b, Is.GreaterThan(caption.Backdrop.color.r), "Dark-ink tone should skew midnight navy.");

                Transform topBorder = caption.RibbonRect.Find("Gold Border Top");
                Transform bottomBorder = caption.RibbonRect.Find("Gold Border Bottom");
                Transform leftCrest = caption.RibbonRect.Find("Crest Left");
                Transform rightCrest = caption.RibbonRect.Find("Crest Right");

                Assert.That(topBorder, Is.Not.Null, "Caption ribbon must include warm-gold top hairline.");
                Assert.That(bottomBorder, Is.Not.Null, "Caption ribbon must include warm-gold bottom hairline.");
                Assert.That(leftCrest, Is.Not.Null, "Caption ribbon must include left diamond crest.");
                Assert.That(rightCrest, Is.Not.Null, "Caption ribbon must include right diamond crest.");

                Image topImg = topBorder.GetComponent<Image>();
                Assert.That(topImg.sprite, Is.Not.Null, "Warm-gold hairlines should feather cleanly toward the ends.");
                Assert.That(topImg.color.r, Is.GreaterThan(0.75f), "Hairline should be warm gold.");
                Assert.That(topImg.color.g, Is.GreaterThan(0.60f), "Hairline should be warm gold.");

                Assert.That(caption.Label, Is.Not.Null);
                Assert.That(caption.Label.text, Is.EqualTo("Ring both bells together"));
                Assert.That(caption.Label.GetComponent<Outline>(), Is.Not.Null, "Caption text must have a crisp dark outline.");
                Assert.That(caption.RibbonRect.sizeDelta.x, Is.GreaterThanOrEqualTo(340f), "Ribbon auto-fits with generous horizontal padding.");
                Assert.That(caption.RibbonRect.sizeDelta.y, Is.GreaterThanOrEqualTo(46f));
            }
            finally
            {
                Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void Caption_SitsCleanlyAboveAbilityGuideWithoutOverlap()
        {
            var canvasGo = new GameObject("TestHud", typeof(RectTransform), typeof(Canvas));
            var guideHost = new GameObject("AbilityGuideHost");
            try
            {
                AbilityGuide guide = guideHost.AddComponent<AbilityGuide>();
                guide.BuildCanvas();

                float abilityGuideTopEdge = guide.RibbonRect.anchoredPosition.y + guide.RibbonRect.sizeDelta.y * (1f - guide.RibbonRect.pivot.y);

                // Even if a bottom-anchored caption is spawned low (overlapping AbilityGuide's band), it lifts cleanly clear.
                Caption lowCaption = Caption.CreateRuntime(canvasGo.transform, "Low Prompt", new Vector2(0.5f, 0f), new Vector2(0f, 36f));
                lowCaption.Show("Stand together on the seal");

                float lowCaptionBottomEdge = lowCaption.RibbonRect.anchoredPosition.y - lowCaption.RibbonRect.sizeDelta.y * lowCaption.RibbonRect.pivot.y;
                Assert.That(lowCaptionBottomEdge, Is.GreaterThanOrEqualTo(Caption.MinBottomClearance));
                Assert.That(lowCaptionBottomEdge, Is.GreaterThan(abilityGuideTopEdge + 10f),
                    "Bottom-anchored Caption must leave clean vertical clearance above AbilityGuide.");

                // Scene-style bottom caption (e.g. TideLock at y = 110) keeps its generous clearance above AbilityGuide.
                Caption sceneCaption = Caption.CreateRuntime(canvasGo.transform, "Bell Message", new Vector2(0.5f, 0f), new Vector2(0f, 110f));
                sceneCaption.Show("Ring both bells together");
                float sceneBottomEdge = sceneCaption.RibbonRect.anchoredPosition.y - sceneCaption.RibbonRect.sizeDelta.y * sceneCaption.RibbonRect.pivot.y;
                Assert.That(sceneBottomEdge, Is.EqualTo(110f).Within(0.01f));
                Assert.That(sceneBottomEdge, Is.GreaterThan(abilityGuideTopEdge));

                // Top-anchored captions are never altered by the bottom clearance guard.
                Caption topCaption = Caption.CreateRuntime(canvasGo.transform, "Stage Exit Message", new Vector2(0.5f, 1f), new Vector2(0f, -150f));
                topCaption.Show("Step north to continue");
                Assert.That(topCaption.RibbonRect.anchoredPosition.y, Is.EqualTo(-150f).Within(0.01f));
            }
            finally
            {
                Object.DestroyImmediate(canvasGo);
                Object.DestroyImmediate(guideHost);
            }
        }

        [Test]
        public void Caption_ShowUpdateClearAndVoiceCoordination_WorkWithZeroNullRefs()
        {
            // Mirrors HighmarchPartsTests.Strip(): bare RectTransform + Text with no pre-existing Image.
            var strip = new GameObject("Strip", typeof(RectTransform));
            try
            {
                strip.SetActive(false);
                Text text = new GameObject("Words", typeof(RectTransform)).AddComponent<Text>();
                text.transform.SetParent(strip.transform, false);
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

                Caption caption = strip.AddComponent<Caption>();
                typeof(Caption)
                    .GetField("_text", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(caption, text);

                Assert.That(caption.Shown, Is.Empty);

                caption.Show("Strike the levers in turn");
                Assert.That(caption.Shown, Is.EqualTo("Strike the levers in turn"));
                Assert.That(caption.gameObject.activeSelf, Is.True);
                Assert.That(caption.Backdrop, Is.Not.Null, "Editorial upgrade should add feathered backdrop even when none existed.");

                // Update in place with a wider message and verify no duplicate border/crest children are created.
                int childCountAfterFirst = strip.transform.childCount;
                caption.Show("Take a lever each and strike in turn to raise the floodgate");
                Assert.That(caption.Shown, Is.EqualTo("Take a lever each and strike in turn to raise the floodgate"));
                Assert.That(strip.transform.childCount, Is.EqualTo(childCountAfterFirst));

                // Null and empty both clear cleanly.
                caption.Show(null);
                Assert.That(caption.Shown, Is.Empty);
                Assert.That(caption.gameObject.activeSelf, Is.False);
                Assert.That(caption.FadeAlpha, Is.EqualTo(0f).Within(1e-4f));

                // CaptionVoice coordination stays 100% intact.
                var voiceA = new CaptionVoice(caption);
                var voiceB = new CaptionVoice(caption);
                voiceA.Say("Gate sealed");
                Assert.That(caption.Shown, Is.EqualTo("Gate sealed"));
                voiceB.Say("Minor note", news: false);
                Assert.That(caption.Shown, Is.EqualTo("Gate sealed"));
                voiceB.Say("Boss approaches", news: true);
                Assert.That(caption.Shown, Is.EqualTo("Boss approaches"));
                voiceA.Say(string.Empty);
                Assert.That(caption.Shown, Is.EqualTo("Boss approaches"), "Voice A must not clear Voice B's news.");
                voiceB.Say(string.Empty);
                Assert.That(caption.Shown, Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(strip);
            }
        }

        [Test]
        public void ReviveIndicator_BuildsEditorialDarkInkAndGoldVisualsCleanly()
        {
            var playerGo = new GameObject("DownedPlayer");
            try
            {
                ReviveIndicator indicator = playerGo.AddComponent<ReviveIndicator>();
                indicator.EnsureVisuals();

                Assert.That(indicator.Root, Is.Not.Null);
                Assert.That(indicator.Root.name, Is.EqualTo("Revive Indicator"));
                Assert.That(indicator.Root.gameObject.activeSelf, Is.False, "Starts hidden until downed.");
                Assert.That(indicator.Root.Find("Back"), Is.Not.Null);
                Assert.That(indicator.Root.Find("Fill"), Is.Not.Null);
                Assert.That(indicator.Root.Find("Gold Border Top"), Is.Not.Null);
                Assert.That(indicator.Root.Find("Gold Border Bottom"), Is.Not.Null);
                Assert.That(indicator.Root.Find("Crest Left"), Is.Not.Null);
                Assert.That(indicator.Root.Find("Crest Right"), Is.Not.Null);
                Assert.That(indicator.Root.GetComponentsInChildren<Collider>(true), Is.Empty, "World prompt quads must not carry physics colliders.");
            }
            finally
            {
                Object.DestroyImmediate(playerGo);
            }
        }
    }
}
