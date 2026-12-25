using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Enemies;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Highmarch's own enemies on a plain floor, against players on their own devices: each one's tell, hit and weakness.</summary>
    public class HighmarchFoeTests : HandsOnTests
    {
        static readonly Vector3 Site = new Vector3(400f, 5f, 400f);

        static Vector3 At(float x, float y, float z) => Site + new Vector3(x, y, z);

        float Hurt => One.Life.Health.Max - One.Life.Health.Current;

        /// <summary>The twin-bell stage for its party, and a floor of our own far from it.</summary>
        IEnumerator Begin(float playerZ, Vector3? floorMin = null, Vector3? floorMax = null)
        {
            yield return Load(Echo.Menus.SceneNames.TideLock);
            Box(floorMin ?? new Vector3(-16f, -1f, -16f), floorMax ?? new Vector3(16f, 0f, 16f));
            Put(One, At(0f, 0f, playerZ));
            yield return Frame();
        }

        static GameObject Box(Vector3 min, Vector3 max)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = Site + (min + max) * 0.5f;
            box.transform.localScale = max - min;
            return box;
        }

        /// <summary>One of them in the middle, looking south.</summary>
        Enemy Spawn(string name, float x = 0f, float z = 0f)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Echo/Prefabs/{name}.prefab").GetComponent<Enemy>();
            Enemy enemy = Object.Instantiate(prefab, At(x, 0.05f, z), Quaternion.Euler(0f, 180f, 0f));
            enemy.Initialize(Party.Players, alert: false);
            return enemy;
        }

        static HitInfo Blow(float damage, AttackKind kind, Vector3 way) => new HitInfo(damage, kind, 0, way, 0f);

        static float Lost(Enemy enemy) => enemy.Health.Max - enemy.Health.Current;

        // ---- the Ramkin ------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Ramkin_CirclesWindsUpAndThenRams()
        {
            yield return Begin(-5.5f);
            Enemy ram = Spawn("Ramkin");
            var config = (MeleeEnemyConfig)ram.Config;
            yield return Until(() => ram.Melee.State == MeleeState.Windup, 4f, "It winds up");
            Assert.That(Vector3.Distance(ram.transform.position, At(0f, 0f, 0f)), Is.GreaterThan(0.8f), "It trotted round first.");
            Assert.That(ram.Motion.Clip, Is.EqualTo(EnemyMotions.Windup));
            Assert.That(ram.Glint, Is.Null, "Nothing gold: it can't be parried.");

            float tell = 0f;
            for (; Hurt == 0f && tell < 3f; tell += Time.deltaTime)
            {
                yield return Frame();
            }

            Assert.That(tell, Is.GreaterThan(config.WindupTime), "The whole tell comes before the hit.");
            Assert.That(Hurt, Is.EqualTo(config.Damage));
            Assert.That(ram.Melee.State, Is.EqualTo(MeleeState.Recover), "The run ends on whoever it hits.");
            yield return For(0.6f);
            Assert.That(Hurt, Is.EqualTo(config.Damage), "Once.");
        }

        [UnityTest]
        public IEnumerator Ramkin_Charging_TurnsBlowsFromTheFront_NotFromTheSide()
        {
            yield return Begin(-5.5f);
            Enemy ram = Spawn("Ramkin");
            yield return Until(() => ram.Melee.IsCharging, 5f, "It charges");
            Put(One, At(14f, 0f, 14f));
            Vector3 ahead = ram.transform.forward;
            Assert.That(ram.Motion.Clip, Is.EqualTo(EnemyMotions.Charge));
            ram.ReceiveHit(Blow(18f, AttackKind.AerialHeavy, -ahead));
            ram.ReceiveHit(Blow(10f, AttackKind.Heavy, -ahead));
            Assert.That(Lost(ram), Is.EqualTo(0f));
            Assert.That(ram.Melee.IsCharging, Is.True, "Nor do they stop it.");

            ram.ReceiveHit(Blow(10f, AttackKind.Heavy, Vector3.Cross(ahead, Vector3.up)));
            Assert.That(Lost(ram), Is.EqualTo(10f));
            Assert.That(ram.Melee.State, Is.EqualTo(MeleeState.Stagger));
        }

        [UnityTest]
        public IEnumerator Ramkin_ThatMisses_RunsItsLength_SkidsAndIsOpen()
        {
            yield return Begin(-5.5f);
            Enemy ram = Spawn("Ramkin");
            var config = (MeleeEnemyConfig)ram.Config;
            yield return Until(() => ram.Melee.IsCharging, 5f, "It charges");
            Vector3 from = ram.transform.position;
            Put(One, At(14f, 0f, 14f));
            yield return Until(() => ram.Melee.State == MeleeState.Recover, 2f, "It runs out");
            Assert.That(Vector3.Distance(from, ram.transform.position), Is.EqualTo(config.StrikeLungeDistance).Within(0.6f));
            float open = 0f;
            for (; ram.Melee.State == MeleeState.Recover; open += Time.deltaTime)
            {
                yield return Frame();
            }

            Assert.That(open, Is.EqualTo(config.RecoverTime).Within(0.1f));
            Assert.That(Vector3.Distance(from, ram.transform.position), Is.GreaterThan(config.StrikeLungeDistance + 0.5f), "It skidded on.");
            Assert.That(Hurt, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator Ramkin_LedIntoAWall_IsDazedForLonger()
        {
            yield return Begin(-5.5f);
            foreach ((Vector3 min, Vector3 max) in new[]
            {
                // Four walls: wherever it has trotted to, there is one behind you.
                (new Vector3(-16f, 0f, -8f), new Vector3(16f, 3f, -7f)), (new Vector3(-16f, 0f, 7f), new Vector3(16f, 3f, 8f)),
                (new Vector3(-8f, 0f, -8f), new Vector3(-7f, 3f, 8f)), (new Vector3(7f, 0f, -8f), new Vector3(8f, 3f, 8f)),
            })
            {
                Box(min, max);
            }

            Enemy ram = Spawn("Ramkin");
            yield return Until(() => ram.Melee.IsCharging, 6f, "It charges");
            Put(One, At(14f, 0f, 14f));
            yield return Until(() => ram.Melee.State != MeleeState.Strike, 2f, "The charge ends");
            Assert.That(ram.Melee.IsDazed, Is.True, "On the wall.");
            yield return Frame();
            Assert.That(ram.Motion.Clip, Is.EqualTo(EnemyMotions.Dazed));
            float open = 0f;
            for (; ram.Melee.IsDazed; open += Time.deltaTime)
            {
                yield return Frame();
            }

            var config = (MeleeEnemyConfig)ram.Config;
            Assert.That(open, Is.EqualTo(config.WallDazeTime).Within(0.1f));
            Assert.That(open, Is.GreaterThan(config.RecoverTime + 0.5f));
        }

        [UnityTest]
        public IEnumerator Ramkin_OnALedge_NeitherStrollsNorChargesOff()
        {
            // An island with you across the gap, so it keeps charging at the drop.
            yield return Begin(-9f, new Vector3(-4f, -1f, -4f), new Vector3(4f, 0f, 4f));
            Box(new Vector3(-6f, -1f, -12f), new Vector3(6f, 0f, -7f));
            Put(One, At(0f, 0f, -8f));
            Enemy ram = Spawn("Ramkin", 0f, -2f);
            int charges = 0;
            bool charging = false;
            for (float t = 0f; t < 9f; t += Time.deltaTime)
            {
                charges += ram.Melee.IsCharging && !charging ? 1 : 0;
                charging = ram.Melee.IsCharging;
                Assert.That(ram.transform.position.y, Is.GreaterThan(Site.y - 0.3f), "It stays up.");
                yield return Frame();
            }

            Assert.That(charges, Is.GreaterThan(0), "It did try.");
        }

        // ---- the Wayguard ----------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Wayguard_DrawsBackAndThrustsFar()
        {
            yield return Begin(-3.7f);
            Enemy guard = Spawn("Wayguard");
            var config = (MeleeEnemyConfig)guard.Config;
            yield return Until(() => guard.Melee.State == MeleeState.Windup, 4f, "It draws back");
            Assert.That(guard.Melee.Attack, Is.EqualTo(MeleeAttackKind.Lunge));
            float tell = 0f;
            bool glint = false;
            for (; Hurt == 0f && tell < 3f; tell += Time.deltaTime)
            {
                glint |= guard.Glint.gameObject.activeSelf;
                yield return Frame();
            }

            Assert.That(tell, Is.GreaterThan(config.WindupTime));
            Assert.That(glint, Is.True, "The gold glint: this one can be parried.");
            Assert.That(Hurt, Is.EqualTo(config.Damage));
        }

        [UnityTest]
        public IEnumerator Wayguard_CantReachWhoIsInsideTheLance_SoItShovesAndStepsBack()
        {
            yield return Begin(-3.7f);
            Enemy guard = Spawn("Wayguard");
            yield return Until(() => guard.Melee.State == MeleeState.Windup, 4f, "It draws back");
            Put(One, guard.transform.position + guard.transform.forward * 1.1f);
            yield return Until(() => guard.Melee.State == MeleeState.Recover, 3f, "It thrusts");
            Assert.That(Hurt, Is.EqualTo(0f), "Over your shoulder.");

            yield return Until(() => guard.Melee.State == MeleeState.Windup, 4f, "Its next");
            Assert.That(guard.Melee.Attack, Is.EqualTo(MeleeAttackKind.Cut));
            yield return Until(() => guard.Melee.State == MeleeState.Recover, 3f, "It shoves");
            Assert.That(Hurt, Is.EqualTo(((MeleeEnemyConfig)guard.Config).Cut.Damage));
            Vector3 stood = guard.transform.position, ahead = guard.transform.forward;
            yield return Until(() => guard.Melee.State != MeleeState.Recover, 3f, "And recovers");
            Assert.That(Vector3.Dot(guard.transform.position - stood, ahead), Is.LessThan(-0.8f), "A step back, to its own distance.");
        }

        [UnityTest]
        public IEnumerator Wayguard_CatchesAPlungingSmash_AndOpensUpToOtherBlows()
        {
            yield return Begin(-1.8f);
            Enemy guard = Spawn("Wayguard");
            guard.Initialize(null); // it sees nobody, so it stands
            yield return For(0.3f);
            yield return Do(Keys, Act.Jump, () => !One.GetComponent<CharacterController>().isGrounded, "Jump");
            yield return For(0.15f);
            yield return Do(Keys, Act.Heavy, () => One.CurrentAttack == AttackKind.AerialHeavy, "A plunging smash");
            yield return Until(() => guard.Motion.Clip == EnemyMotions.Catch, 1.5f, "Caught on the lance");
            Assert.That(Lost(guard), Is.EqualTo(0f));

            Vector3 ahead = guard.transform.forward;
            guard.ReceiveHit(Blow(18f, AttackKind.AerialHeavy, ahead));
            Assert.That(Lost(guard), Is.EqualTo(18f), "From behind it lands.");
            yield return Until(() => guard.Melee.State != MeleeState.Stagger, 2f, "It gets over that");
            guard.ReceiveHit(Blow(10f, AttackKind.Heavy, -ahead));
            Assert.That(Lost(guard), Is.EqualTo(28f), "A heavy blow from the ground lands from the front too.");
            Assert.That(guard.Melee.State, Is.EqualTo(MeleeState.Stagger));
        }

        // ---- the Rimebell ----------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Rimebell_OpensThenThrowsThreeShards_AndOnlyTheMiddleOneFindsYou()
        {
            yield return Begin(-7f);
            Enemy bell = Spawn("Rimebell");
            var config = (RangedEnemyConfig)bell.Config;
            yield return Until(() => bell.Ranged.IsTelegraphing, 4f, "It opens");
            Assert.That(bell.Motion.Clip, Is.EqualTo(EnemyMotions.Aim));
            float tell = 0f;
            for (; Shards == 0 && tell < 3f; tell += Time.deltaTime)
            {
                yield return Frame();
            }

            Assert.That(tell, Is.EqualTo(config.AimTime).Within(0.1f));
            Assert.That(Shards, Is.EqualTo(3));
            yield return Until(() => Hurt > 0f, 2f, "One hits");
            Assert.That(Hurt, Is.EqualTo(config.LaserDamage));
            Assert.That(Shards, Is.EqualTo(2), "It broke on you.");
            yield return Until(() => Shards == 0, 3f, "The others fall to pieces");
            Assert.That(Hurt, Is.EqualTo(config.LaserDamage));
        }

        [UnityTest]
        public IEnumerator Rimebell_ItsShardsPassEitherSideOfWhoStandsBetweenThem_AndBreakOnAWall()
        {
            yield return Begin(-7f);
            Enemy bell = Spawn("Rimebell");
            var config = (RangedEnemyConfig)bell.Config;
            yield return Until(() => Shards == 3, 5f, "It throws");
            float half = config.ShardSpread * 0.5f * Mathf.Deg2Rad;
            Put(One, At(7f * Mathf.Sin(half), 0f, -7f * Mathf.Cos(half)));
            Box(new Vector3(-16f, 0f, -11f), new Vector3(16f, 3f, -10f));
            float farthest = 0f;
            while (Shards > 0)
            {
                farthest = Mathf.Max(farthest, Object.FindObjectsByType<IceShard>(FindObjectsSortMode.None).Max(shard => Site.z - shard.transform.position.z));
                yield return Frame();
            }

            Assert.That(Hurt, Is.EqualTo(0f));
            Assert.That(farthest, Is.InRange(8.5f, 10.2f), "They got to the wall and no further.");
        }

        [UnityTest]
        public IEnumerator Rimebells_NoMoreThanTwoOpenAtOnce_AndTheirRootsStayPut()
        {
            yield return Begin(-7f);
            Enemy[] bells = { Spawn("Rimebell", -5f), Spawn("Rimebell"), Spawn("Rimebell", 5f) };
            Transform roots = bells[0].GetComponentsInChildren<Transform>().First(bone => bone.name == "roots");
            Quaternion planted = roots.rotation;
            Vector3 stood = bells[0].transform.position;
            bool[] threw = new bool[3];
            for (float t = 0f; t < 9f; t += Time.deltaTime)
            {
                Assert.That(bells.Count(bell => bell.Ranged.IsTelegraphing), Is.LessThanOrEqualTo(2));
                for (int i = 0; i < 3; i++)
                {
                    threw[i] |= bells[i].Ranged.State == RangedState.Recover;
                }

                yield return Frame();
            }

            Assert.That(threw, Is.All.True, "Each gets its turn.");
            Assert.That(Quaternion.Angle(bells[0].transform.rotation, Quaternion.Euler(0f, 180f, 0f)), Is.GreaterThan(20f), "It turned to you.");
            Assert.That(Quaternion.Angle(roots.rotation, planted), Is.LessThan(1f));
            bells[0].ReceiveHit(Blow(10f, AttackKind.Heavy, Vector3.right));
            yield return For(0.5f);
            Assert.That(Vector3.Distance(bells[0].transform.position, stood), Is.LessThan(0.1f), "Blows don't push it about.");
        }

        [UnityTest]
        public IEnumerator Rimebell_Closed_TurnsAPlungingSmash_OpenItTakesOne()
        {
            yield return Begin(-7f);
            Enemy bell = Spawn("Rimebell");
            bell.ReceiveHit(Blow(18f, AttackKind.AerialHeavy, Vector3.forward));
            Assert.That(Lost(bell), Is.EqualTo(0f));
            bell.ReceiveHit(Blow(4f, AttackKind.Light, Vector3.forward));
            Assert.That(Lost(bell), Is.EqualTo(4f), "Any other blow lands.");
            yield return Until(() => bell.Ranged.IsTelegraphing, 5f, "It opens");
            bell.ReceiveHit(Blow(18f, AttackKind.AerialHeavy, Vector3.forward));
            Assert.That(Lost(bell), Is.EqualTo(22f));
            Assert.That(bell.Ranged.IsTelegraphing, Is.False, "And that stops the shot.");
        }

        // ---- all three -------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Each_FightsWhicheverPlayerIsNearer_AndCanBeKilled()
        {
            yield return Begin(-15f);
            yield return Join();
            foreach (string name in new[] { "Ramkin", "Wayguard", "Rimebell" })
            {
                Put(One, At(0f, 0f, -15f));
                Put(Two, At(0f, 0f, 3.6f));
                Enemy enemy = Spawn(name);
                float before = Two.Life.Health.Current;
                yield return Until(() => Two.Life.Health.Current < before, 8f, $"The {name} hurts the second player");
                Assert.That(Hurt, Is.EqualTo(0f), name);

                enemy.ReceiveHit(Blow(500f, AttackKind.Light, enemy.transform.forward));
                Assert.That(enemy.IsDead, Is.True, name);
                Assert.That(enemy.Motion.Clip, Is.EqualTo(EnemyMotions.Death).Or.EqualTo(EnemyMotions.Idle), "It breaks, or goes down on its knees.");
                yield return Until(() => enemy == null, 4f, $"The {name} is gone");
                yield return Until(() => Shards == 0, 3f, "Nothing left in the air");
            }
        }

        static int Shards => Object.FindObjectsByType<IceShard>(FindObjectsSortMode.None).Length;
    }
}
