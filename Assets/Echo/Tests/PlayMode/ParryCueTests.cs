using System.Collections;
using System.Linq;
using Echo.Enemies;
using Echo.Player;
using Echo.Training;
using Echo.Tutorial;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The gold glint says when to parry, in a fight as in the lesson, and two pupils each get their own attacker.</summary>
    public class ParryCueTests : HandsOnTests
    {
        /// <summary>The splinters are seen running together, so nobody is surprised by the star: this late after it (s).</summary>
        const float Late = 0.05f;

        [UnityTest]
        public IEnumerator PressingOnTheStar_ParriesTheLungersLungeAndCut_AndTheBulwarksSweep()
        {
            yield return Load("Training");
            var spawner = Object.FindAnyObjectByType<TrainingSpawner>();
            foreach ((TrainingEnemy kind, float distance, string attack) in new[]
                { (TrainingEnemy.Lunger, 2f, "lunge"), (TrainingEnemy.Lunger, 1.4f, "cut"), (TrainingEnemy.Bulwark, 2.4f, "sweep") })
            {
                Put(One, Vector3.zero);
                yield return For(0.3f);
                float health = One.Life.Health.Current;
                Enemy enemy = spawner.Spawn(kind, new Vector3(0f, 0f, distance));
                yield return null;
                Assert.That(enemy.Glint, Is.Not.Null, $"{attack}: a blade that can be parried can glint.");
                yield return Until(() => enemy.Glint.gameObject.activeSelf, 8f, $"The {attack} glints.");
                yield return Until(() => enemy.Glint.IsBright, 1.5f, $"The {attack}'s star opens.");
                yield return For(Late);
                yield return Do(Keys, Act.Parry, () => One.Parry.Phase == ParryPhase.Active, $"Parries the {attack}.");
                yield return Until(() => One.Parry.Succeeded || One.Life.Health.Current < health, 1f, $"The {attack} lands.");
                Assert.That(One.Parry.Succeeded, Is.True, $"The {attack} is parried on the star.");
                Assert.That(One.Life.Health.Current, Is.EqualTo(health), attack);
                yield return Frame();
                Assert.That(enemy.Glint.gameObject.activeSelf, Is.False, $"{attack}: no glint once it has landed.");
                Object.Destroy(enemy.gameObject);
                yield return For(0.6f);
            }
        }

        [UnityTest]
        public IEnumerator TwoPupils_GetTheirOwnAttackers_AndASignEach()
        {
            yield return Load("Awakening");
            yield return Join();
            var director = Object.FindAnyObjectByType<TutorialDirector>();
            var attackers = Object.FindObjectsByType<PracticeAttacker>(FindObjectsSortMode.None);
            foreach ((Lesson lesson, float z, SignAct sign) in new[] { (Lesson.Dodge, 50f, SignAct.Roll), (Lesson.Parry, 68f, SignAct.Parry) })
            {
                Put(One, new Vector3(-0.8f, 0f, z - 1.5f));
                Put(Two, new Vector3(0.8f, 0f, z - 1.5f));
                yield return For(0.2f);
                Keys.Stick = Pad.Stick = Vector2.up;
                yield return Until(() => One.transform.position.z > z + 1.5f && Two.transform.position.z > z + 1.5f, 4f, "Both walk in.");
                Keys.Stick = Pad.Stick = Vector2.zero;
                yield return Until(() => director.Progress.PhaseOf(lesson) == LessonPhase.Practising && attackers.All(a => a.Visible), 20f, $"{lesson}: an attacker each.");
                yield return For(0.3f);
                Assert.That(director.SignOf(One).Shown, Is.EqualTo(sign), $"{lesson}: its picture over the first.");
                Assert.That(director.SignOf(Two).Shown, Is.EqualTo(sign), $"{lesson}: its picture over the second.");
                Assert.That(Vector3.Distance(attackers[0].Body, attackers[1].Body), Is.GreaterThan(1.5f), $"{lesson}: they don't share a place.");
                Assert.That(attackers.Count(a => a.Body.x > One.transform.position.x && a.Body.x < Two.transform.position.x), Is.LessThan(2), $"{lesson}: not both in between.");
            }
        }
    }
}
