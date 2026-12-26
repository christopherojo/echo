using System.Collections;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>What a bell's ring does to whoever it meets, on a plain floor far from anything else.</summary>
    public class TollWaveTests : HandsOnTests
    {
        static readonly Vector3 Site = new Vector3(400f, 5f, 400f);

        MeleeEnemyConfig _config;
        int _parried;

        IEnumerator Begin()
        {
            yield return Load(SceneNames.TideLock);
            _config = UnityEditor.AssetDatabase.LoadAssetAtPath<MeleeEnemyConfig>("Assets/Echo/Config/Tollbell.asset");
            _parried = 0;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = Site + Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            Put(One, Site);
            yield return For(0.3f);
        }

        void Ring(Vector3 from) => TollWave.Send(from, _config, Party.Players, null, () => _parried++);

        static bool IsDazed(PlayerController player) => player.TryGetComponent(out DazedPlayer dazed) && dazed.IsDazed;

        [UnityTest]
        public IEnumerator WhoeverItMeets_StandsDazed_AndNotAgainRightAfter()
        {
            yield return Begin();
            float health = One.Life.Health.Current;
            Ring(Site + Vector3.forward * 5f);
            yield return Until(() => IsDazed(One), 1f, "Its edge gets there");
            Assert.That(One.Life.Health.Current, Is.EqualTo(health - _config.RingDamage).Within(0.01f));
            Vector3 held = One.transform.position;
            Keys.Stick = Vector2.right;
            yield return For(_config.RingDaze * 0.7f);
            Assert.That(Vector3.Distance(One.transform.position, held), Is.LessThan(0.3f), "They can't get away.");
            yield return Until(() => !IsDazed(One), 1f, "Then it is over");
            yield return For(0.4f);
            Keys.Stick = Vector2.zero;
            Assert.That(Vector3.Distance(One.transform.position, held), Is.GreaterThan(0.5f), "They move again.");

            health = One.Life.Health.Current;
            Ring(One.transform.position + Vector3.forward * 3f);
            yield return For(0.8f);
            Assert.That(IsDazed(One), Is.False, "Not again right after.");
            Assert.That(One.Life.Health.Current, Is.EqualTo(health));
        }

        [UnityTest]
        public IEnumerator ARoll_GoesThroughIt_AndAParry_ThrowsItBack()
        {
            yield return Begin();
            yield return Do(Keys, Act.Roll, () => One.IsRolling, "Rolls");
            Ring(One.transform.position + Vector3.forward * 0.5f);
            yield return For(0.9f);
            Assert.That(IsDazed(One), Is.False, "It passed over them.");

            yield return Do(Keys, Act.Parry, () => One.Parry.Phase == ParryPhase.Active, "Raises the blade");
            Ring(One.transform.position + One.transform.forward * 0.4f);
            yield return Until(() => _parried == 1, 0.5f, "The bell gets it back");
            Assert.That(IsDazed(One), Is.False);
        }

        [UnityTest]
        public IEnumerator OutOfItsReach_NothingHappens()
        {
            yield return Begin();
            Ring(Site + Vector3.forward * (_config.RingRadius + 1f));
            yield return For(1.2f);
            Assert.That(IsDazed(One), Is.False);
        }
    }
}
