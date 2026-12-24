using System.Collections;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>PlayMode verification for Issue 16 (D26 + D48) enemy move matchups.</summary>
    public class EnemyMatchupTests : HandsOnTests
    {
        static readonly Vector3 Site = new Vector3(420f, 5f, 420f);
        static Vector3 At(float x, float y, float z) => Site + new Vector3(x, y, z);

        IEnumerator Begin(float playerZ = -14f)
        {
            yield return Load(SceneNames.TideLock);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = Site + new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(32f, 1f, 32f);
            Put(One, At(0f, 0f, playerZ));
            yield return Frame();
        }

        Enemy Spawn(string name, float x = 0f, float z = 0f)
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Echo/Prefabs/{name}.prefab").GetComponent<Enemy>();
            Enemy enemy = Object.Instantiate(prefab, At(x, 0.05f, z), Quaternion.Euler(0f, 180f, 0f));
            enemy.Initialize(Party.Players, alert: false);
            return enemy;
#else
            return null;
#endif
        }

        static float Lost(Enemy enemy) => enemy.Health.Max - enemy.Health.Current;

        [UnityTest]
        public IEnumerator PanSkate_AerialSlash_DealsBonusAndKnocksDown_WhileNeutralPlungeIsBlocked()
        {
            yield return Begin(-14f);
            Enemy skate = Spawn("PanSkate");
            yield return For(0.2f);
            Vector3 ahead = skate.transform.forward;

            // D48: neutral frontal Plunging Smash is blocked.
            skate.ReceiveHit(new HitInfo(18f, AttackKind.AerialHeavy, -1, -ahead, 0f));
            Assert.That(Lost(skate), Is.Zero);
            yield return Frame();
            Assert.That(skate.Motion.Clip, Is.EqualTo(EnemyMotions.Catch));

            // Aerial Slash cuts through for 1.6x damage and knocks down into a long stagger.
            skate.ReceiveHit(new HitInfo(10f, AttackKind.Aerial, -1, -ahead, 0f));
            Assert.That(Lost(skate), Is.EqualTo(16f).Within(0.01f));
            Assert.That(skate.Melee.State, Is.EqualTo(MeleeState.Stagger));
            Assert.That(skate.Melee.StaggerLeft, Is.GreaterThanOrEqualTo(0.8f));
        }

        [UnityTest]
        public IEnumerator Ramkin_FlankDashSlash_DealsBonusAndInterruptsCharge()
        {
            yield return Begin(-5.5f);
            Enemy ram = Spawn("Ramkin");
            yield return Until(() => ram.Melee.IsCharging, 5f, "Ramkin charges");
            Put(One, At(14f, 0f, 14f));
            Vector3 side = Vector3.Cross(ram.transform.forward, Vector3.up);

            ram.ReceiveHit(new HitInfo(10f, AttackKind.Dash, -1, side, 0f));
            Assert.That(Lost(ram), Is.EqualTo(17f).Within(0.01f));
            Assert.That(ram.Melee.State, Is.EqualTo(MeleeState.Stagger));
        }

        [UnityTest]
        public IEnumerator Wayguard_RollingLunge_PiercesGuardAndDealsBonus_WhilePlungeIsCaught()
        {
            yield return Begin(-14f);
            Enemy guard = Spawn("Wayguard");
            guard.Initialize(null);
            yield return For(0.2f);
            Vector3 ahead = guard.transform.forward;

            // D48: neutral frontal Plunging Smash is caught on its lance.
            guard.ReceiveHit(new HitInfo(18f, AttackKind.AerialHeavy, -1, -ahead, 0f));
            Assert.That(Lost(guard), Is.Zero);
            yield return Frame();
            Assert.That(guard.Motion.Clip, Is.EqualTo(EnemyMotions.Catch));

            // Rolling Lunge pierces the guard for 1.5x damage and long stagger.
            guard.ReceiveHit(new HitInfo(10f, AttackKind.DashHeavy, -1, -ahead, 0f));
            Assert.That(Lost(guard), Is.EqualTo(15f).Within(0.01f));
            Assert.That(guard.Melee.State, Is.EqualTo(MeleeState.Stagger));
            Assert.That(guard.Melee.StaggerLeft, Is.GreaterThanOrEqualTo(0.8f));
        }

        [UnityTest]
        public IEnumerator QuayCrab_Lv2ChargedHeavy_CrushesShellAndTips_AndOpenSmashHitsHarder()
        {
            yield return Begin(-14f);
            Enemy crab = Spawn("QuayCrab");
            crab.Initialize(null);
            yield return For(0.2f);
            Vector3 ahead = crab.transform.forward;

            // D48: upright Plunging Smash rings on the shell (30% damage) and does not tip.
            crab.ReceiveHit(new HitInfo(10f, AttackKind.AerialHeavy, -1, -ahead, 0f));
            Assert.That(Lost(crab), Is.EqualTo(3f).Within(0.01f));
            Assert.That(crab.IsTipped, Is.False);

            // Lv2 Charged Heavy crushes straight through the shell for belly damage (1.5x) and tips it.
            crab.ReceiveHit(new HitInfo(10f, AttackKind.Heavy, -1, -ahead, 0f, chargeLevel: 2));
            Assert.That(Lost(crab), Is.EqualTo(18f).Within(0.01f));
            Assert.That(crab.IsTipped, Is.True);

            // While tipped (OPEN), Plunging Smash earns OpenSmashBonus (1.6x * 1.5x belly = 2.4x).
            crab.ReceiveHit(new HitInfo(10f, AttackKind.AerialHeavy, -1, -ahead, 0f));
            Assert.That(Lost(crab), Is.EqualTo(42f).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator Rimebell_ClosedTurnsPlungingSmash_OpenRecoverTakesOpenSmashBonus()
        {
            yield return Begin(-7f);
            Enemy bell = Spawn("Rimebell");

            // D48: closed bell deflects Plunging Smash completely.
            bell.ReceiveHit(new HitInfo(10f, AttackKind.AerialHeavy, -1, Vector3.forward, 0f));
            Assert.That(Lost(bell), Is.Zero);

            // Wait for it to fire and enter its open recovery window.
            Put(One, At(3f, 0f, -7f));
            yield return Until(() => bell.Ranged.State == RangedState.Recover, 6f, "Rimebell fires and recovers open");

            bell.ReceiveHit(new HitInfo(10f, AttackKind.AerialHeavy, -1, Vector3.forward, 0f));
            Assert.That(Lost(bell), Is.EqualTo(22f).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator EchoCrossfire_PlayerAndEchoHitsWithinWindow_TriggerEchoBreakInEitherOrder()
        {
            yield return Begin(-14f);
            Enemy first = Spawn("Lunger", -2f, 0f);
            Enemy second = Spawn("Lunger", 2f, 0f);
            first.Initialize(null);
            second.Initialize(null);
            yield return For(0.2f);

            // Order 1: Player hit then Echo hit.
            first.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f, isEcho: false));
            Assert.That(Lost(first), Is.EqualTo(10f).Within(0.01f));
            yield return For(0.2f);
            first.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f, isEcho: true));
            Assert.That(Lost(first), Is.EqualTo(25f).Within(0.01f), "Echo Break applies 1.5x damage.");
            Assert.That(first.Melee.State, Is.EqualTo(MeleeState.Stagger));
            Assert.That(first.Melee.StaggerLeft, Is.GreaterThanOrEqualTo(0.8f));

            // Order 2: Echo hit then Player hit.
            second.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f, isEcho: true));
            Assert.That(Lost(second), Is.EqualTo(10f).Within(0.01f));
            yield return For(0.2f);
            second.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f, isEcho: false));
            Assert.That(Lost(second), Is.EqualTo(25f).Within(0.01f), "Reverse order also triggers Echo Break.");
            Assert.That(second.Melee.State, Is.EqualTo(MeleeState.Stagger));
            Assert.That(second.Melee.StaggerLeft, Is.GreaterThanOrEqualTo(0.8f));
        }
    }
}
