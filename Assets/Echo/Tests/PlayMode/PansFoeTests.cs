using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The salt pans' own enemies on a plain floor, and the Mirror Ray on its pool, against players on their own devices.</summary>
    public class PansFoeTests : HandsOnTests
    {
        static readonly Vector3 Site = new Vector3(400f, 5f, 400f);
        static Vector3 At(float x, float y, float z) => Site + new Vector3(x, y, z);

        float Hurt => One.Life.Health.Max - One.Life.Health.Current;
        MirrorRay Ray => Object.FindAnyObjectByType<MirrorRay>();
        RayPool Pool => Object.FindAnyObjectByType<RayPool>();

        IEnumerator Begin(float playerZ)
        {
            yield return Load(SceneNames.TideLock);
            Box(new Vector3(-16f, -1f, -16f), new Vector3(16f, 0f, 16f));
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

        Enemy Spawn(string name, float x = 0f, float z = 0f, float y = 0f)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Echo/Prefabs/{name}.prefab").GetComponent<Enemy>();
            Enemy enemy = Object.Instantiate(prefab, At(x, y + 0.05f, z), Quaternion.Euler(0f, 180f, 0f));
            enemy.Initialize(Party.Players, alert: false);
            return enemy;
        }

        static HitInfo Blow(float damage, AttackKind kind, Vector3 way) => new HitInfo(damage, kind, 0, way, 0f);
        static float Lost(Enemy enemy) => enemy.Health.Max - enemy.Health.Current;

        // ---- the Raker ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Raker_HooksSomeoneAtTheEndOfItsRake_AndPullsThemIn()
        {
            yield return Begin(-2.7f);
            Enemy raker = Spawn("Raker");
            var config = (MeleeEnemyConfig)raker.Config;
            yield return Until(() => raker.Melee.State == MeleeState.Windup, 4f, "It winds up");
            Assert.That(raker.Melee.Attack, Is.EqualTo(MeleeAttackKind.Lunge));
            Assert.That(raker.Motion.Clip, Is.EqualTo(EnemyMotions.Windup));
            yield return Until(() => Hurt > 0f, 2f, "It strikes");
            float before = Vector3.Distance(One.transform.position, raker.transform.position);
            Assert.That(Hurt, Is.EqualTo(config.Damage));
            Assert.That(One.Life.IsThrown, Is.False, "Dragged, not thrown.");
            yield return For(0.4f);
            Assert.That(Vector3.Distance(One.transform.position, raker.transform.position), Is.LessThan(before - 1f), "Pulled in, though they only stood there.");
            Assert.That(raker.Melee.State, Is.EqualTo(MeleeState.Recover), "And there is time to make use of it.");
        }

        [UnityTest]
        public IEnumerator Raker_SweepsWideAtSomeoneClose()
        {
            yield return Begin(-1.3f);
            Enemy raker = Spawn("Raker");
            yield return Until(() => raker.Melee.State == MeleeState.Windup, 4f, "It winds up");
            Assert.That(raker.Melee.Attack, Is.EqualTo(MeleeAttackKind.Cut));
            Put(One, At(1.6f, 0f, -0.9f));
            yield return Until(() => Hurt > 0f, 2f, "Beside it is no shelter from the sweep");
            Assert.That(Hurt, Is.EqualTo(((MeleeEnemyConfig)raker.Config).Cut.Damage));
        }

        [UnityTest]
        public IEnumerator Raker_ClimbsBackUpALedge()
        {
            yield return Begin(6f);
            Box(new Vector3(-8f, 0f, 3f), new Vector3(8f, 1.3f, 12f));
            Put(One, At(0f, 1.3f, 7f));
            Enemy raker = Spawn("Raker");
            yield return Until(() => raker.transform.position.y > Site.y + 1.2f, 8f, "It jumps up after them");
        }

        // ---- the Pan Skate -----------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Skate_IsAsWideAsItsWings_ButLow()
        {
            yield return Begin(-6f);
            Enemy skate = Spawn("PanSkate");
            var config = (MeleeEnemyConfig)skate.Config;
            yield return Until(() => skate.Melee.State == MeleeState.Windup && skate.Melee.WindupProgress > 0.85f, 6f, "It rears up and drops");
            // A step aside isn't enough.
            Vector3 aside = Vector3.Cross(Vector3.up, skate.transform.forward);
            Vector3 ahead = skate.transform.position + skate.transform.forward * 4f + aside * 1.1f;
            Put(One, new Vector3(ahead.x, Site.y, ahead.z));
            yield return Until(() => Hurt > 0f, 2f, "Its wing catches them");
            Assert.That(Hurt, Is.EqualTo(config.Damage));
            Assert.That(One.Life.IsThrown, Is.True);
        }

        [UnityTest]
        public IEnumerator Skate_IsJumped()
        {
            yield return Begin(-6f);
            Enemy skate = Spawn("PanSkate");
            int jumped = 0;
            for (float t = 0f; t < 20f && jumped < 3; t += Time.deltaTime)
            {
                Vector3 gap = One.transform.position - skate.transform.position;
                gap.y = 0f;
                if (skate.Melee.IsCharging && gap.magnitude < 3.6f)
                {
                    jumped++;
                    Pad.Held = Act.Jump;
                    yield return For(0.25f);
                    Pad.Held = Act.None;
                    yield return For(0.8f);
                }

                yield return Frame();
            }

            Assert.That(jumped, Is.EqualTo(3));
            Assert.That(Hurt, Is.Zero, "It passes under a jump.");
        }

        [UnityTest]
        public IEnumerator Skate_DucksUnderASmash_ButNotUnderABlowFromTheGround()
        {
            yield return Begin(-14f);
            Enemy skate = Spawn("PanSkate");
            yield return For(0.2f);
            Vector3 ahead = skate.transform.forward;
            skate.ReceiveHit(Blow(18f, AttackKind.AerialHeavy, -ahead));
            Assert.That(Lost(skate), Is.Zero);
            yield return Frame();
            Assert.That(skate.Motion.Clip, Is.EqualTo(EnemyMotions.Catch));
            yield return For(0.8f);
            skate.ReceiveHit(Blow(18f, AttackKind.Heavy, -skate.transform.forward));
            Assert.That(Lost(skate), Is.EqualTo(18f));
        }

        // ---- the Mirror Ray ----------------------------------------------------------------------------------------------

        IEnumerator BeginPool(bool two = false)
        {
            yield return Load(SceneNames.SaltPans);
            yield return For(0.2f);
            if (two)
            {
                yield return Join();
            }

            foreach (Enemy enemy in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                Object.Destroy(enemy.gameObject);
            }

            Put(One, new Vector3(6f, 1.35f, 89.4f));
            if (two)
            {
                Put(Two, new Vector3(6.8f, 1.35f, 88.6f));
            }

            yield return For(0.3f);
        }

        static RayRelay[] Relays => Object.FindObjectsByType<RayRelay>(FindObjectsSortMode.None);

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheRay_WakesWhenSomeoneWalksOut_AndBringsTheOtherAlong()
        {
            yield return BeginPool(two: true);
            Assert.That(Pool.State, Is.EqualTo(CourtState.Waiting));
            Keys.Stick = Vector2.up;
            yield return Until(() => Pool.State == CourtState.Fighting, 6f, "The first player walks out onto the pool");
            Keys.Stick = Vector2.zero;
            yield return For(0.3f);
            Assert.That(Pool.Closed, Is.True);
            Assert.That(Two.transform.position.z, Is.GreaterThan(95f), "Nobody is left outside.");
            Assert.That(Ray.Charge.Max, Is.EqualTo(Ray.Config.MaxCharge + Ray.Config.PartnerCharge));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheRay_IsOnlyHurtThroughAnOpenRelay_AndSettlesWhenItsChargeIsGone()
        {
            yield return BeginPool();
            Put(One, new Vector3(6f, 0.2f, 99f));
            yield return Until(() => Pool.State == CourtState.Fighting, 2f, "It begins");
            foreach (RayRelay relay in Relays)
            {
                Assert.That(relay.IsFoe, Is.False);
                relay.ReceiveHit(Blow(30f, AttackKind.Heavy, Vector3.forward));
            }

            Ray.ReceiveHit(Blow(30f, AttackKind.Heavy, Vector3.forward));
            Assert.That(Ray.Charge.Fraction, Is.EqualTo(1f), "Its shell and its lids turn blades.");

            int blows = 0;
            for (float t = 0f; t < 180f && !Ray.IsSettled; t += Time.deltaTime)
            {
                One.Life.Health.Set(One.Life.Health.Max);
                RayRelay open = Relays.FirstOrDefault(relay => relay.IsFoe);
                if (open != null)
                {
                    float before = Ray.Charge.Current;
                    open.ReceiveHit(Blow(40f, AttackKind.Light, Vector3.forward));
                    Assert.That(Ray.Charge.Current, Is.LessThan(before));
                    blows++;
                }

                yield return Frame();
            }

            Assert.That(Ray.IsSettled, Is.True, $"Settled after {blows} blows");
            Assert.That(Ray.IsGone, Is.False, "First it falls.");
            yield return Until(() => Ray.IsGone, 4f, "It bursts like the other animals (N119)");
            Assert.That(Ray.Body.GetComponentsInChildren<Renderer>().Any(part => part.enabled), Is.False, "Nothing of it is left.");
            yield return Until(() => Pool.WayOnOpen, 5f, "The way on opens");
            Assert.That(Pool.State, Is.EqualTo(CourtState.Won));
            Assert.That(Pool.Closed, Is.False);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AWipeOnThePool_StartsTheFightOver()
        {
            yield return BeginPool();
            Put(One, new Vector3(6f, 0.2f, 99f));
            yield return Until(() => Pool.State == CourtState.Fighting, 2f, "It begins");
            Ray.Charge.Damage(100f);
            yield return Until(() =>
            {
                One.ReceiveHit(new IncomingHit(500f, Vector3.back, 0f));
                return One.IsDead;
            }, 4f, "Dies");
            yield return Until(() => Pool.State == CourtState.Waiting && !One.IsDead, 9f, "Everything as before");
            Assert.That(Ray.Charge.Fraction, Is.EqualTo(1f));
            Assert.That(Ray.Brain.Phase, Is.EqualTo(RayPhase.Waiting));
            Assert.That(Pool.Closed, Is.False);
            Assert.That(One.transform.position.z, Is.LessThan(93f), "Back on the refuge.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ParriesOfItsWing_BringTheRayDown_ButNotTheFirst()
        {
            yield return BeginPool();
            Put(One, new Vector3(6f, 0.2f, 101f));
            yield return Until(() => Pool.State == CourtState.Fighting, 2f, "It begins");
            bool down = false, shaken = false, flewOn = false;
            float rest = 0f;
            for (float t = 0f; t < 180f && !down; t += Time.deltaTime)
            {
                One.Life.Health.Set(One.Life.Health.Max);
                rest -= Time.deltaTime;
                float wing = Ray.Brain.TimeToWing(One.transform.position);
                Pad.Held = Act.None;

                // Back from where its blows push them: it leaps at whoever stays at the edge, and that can't be parried.
                Vector3 home = new Vector3(6f, 0f, 101f) - One.transform.position;
                var back = new Vector2(home.x, home.z);
                Pad.Stick = back.magnitude > 1.5f && (wing <= 0f || wing > 0.6f) ? back.normalized : Vector2.zero;
                if (wing > 0f && wing < 0.1f && rest <= 0f)
                {
                    Pad.Held = Act.Parry;
                    rest = 0.6f;
                }

                yield return Frame();
                shaken |= Ray.Brain.IsShaken;
                if (Ray.Brain.Crashes == 0 && Ray.Brain.IsShaken && Ray.Brain.Phase == RayPhase.Strike)
                {
                    flewOn = true;
                }

                down = Ray.Brain.Crashes > 0 && Ray.Brain.IsOpen(0) && Ray.Brain.IsOpen(1);
            }

            Pad.Stick = Vector2.zero;
            Pad.Held = Act.None;
            Assert.That(shaken && flewOn, Is.True, "The first parry only takes the blow away.");
            Assert.That(down, Is.True, $"Both relays lie open ({One.ParriesLanded} parries; {string.Join(", ", ((RayAttack[])System.Enum.GetValues(typeof(RayAttack))).Select(a => $"{a} {Ray.Brain.Attacks(a)}"))}; at {One.transform.position}, {Pool.State})");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator APlayersEcho_StirsThePool()
        {
            yield return BeginPool();
            Put(One, new Vector3(6f, 0.2f, 99f));
            yield return Until(() => Pool.State == CourtState.Fighting, 2f, "It begins");
            var caster = One.GetComponent<EchoCaster>();
            GiveEcho(One);
            // Whoever is still in the air has made their first move already: the recording would begin at once, and their one charge be gone.
            yield return Until(() => One.IsGrounded, 1f, "Their feet are down");
            yield return Tap(Pad, Act.Echo, () => caster.Phase == EchoPhase.Recording, 2f, "Ready to record");
            Pad.Stick = Vector2.up;
            yield return For(0.8f);
            Pad.Stick = Vector2.zero;
            int stirred = 0;
            yield return Until(() =>
            {
                One.Life.Health.Set(One.Life.Health.Max);
                stirred = Mathf.Max(stirred, Ray.Wading.Count);
                return stirred > 1;
            }, 8f, "Rings run out from where the echo goes");
        }
    }
}
