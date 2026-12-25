using System.Collections;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Lost Valley's enemies on a plain floor, against players on their own devices.</summary>
    public class LostValleyFoeTests : HandsOnTests
    {
        static readonly Vector3 Site = new Vector3(400f, 5f, 400f);

        static Vector3 At(float x, float y, float z) => Site + new Vector3(x, y, z);

        float Hurt => One.Life.Health.Max - One.Life.Health.Current;

        IEnumerator Begin(float x, float z)
        {
            yield return Load(Echo.Menus.SceneNames.TideLock);
            Box(new Vector3(-18f, -1f, -18f), new Vector3(18f, 0f, 18f));
            Put(One, At(x, 0f, z));
            yield return Frame();
        }

        static void Box(Vector3 min, Vector3 max)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = Site + (min + max) * 0.5f;
            box.transform.localScale = max - min;
        }

        /// <summary>One of them, looking south.</summary>
        Enemy Spawn(string name, float x = 0f, float z = 0f, bool pending = false)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Echo/Prefabs/{name}.prefab").GetComponent<Enemy>();
            Enemy enemy = Object.Instantiate(prefab, At(x, 0.05f, z), Quaternion.Euler(0f, 180f, 0f));
            enemy.Initialize(Party.Players, alert: false, pendingArrival: pending);
            return enemy;
        }

        static HitInfo Blow(float damage, AttackKind kind, Vector3 way) => new HitInfo(damage, kind, 0, way, 0f);

        static float Lost(Enemy enemy) => enemy.Health.Max - enemy.Health.Current;

        static float ToBlow(Enemy foe) => foe.Melee.State == MeleeState.Windup ? foe.Melee.CurrentWindup * (1f - foe.Melee.WindupProgress) : float.PositiveInfinity;

        // ---- the Gleaner -------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Gleaner_ItsEchoGoesFirstAndHarmsNobody_ThenTheRealStrokeHurts()
        {
            yield return Begin(0f, -2.2f);
            Enemy foe = Spawn("Gleaner");
            var config = (MeleeEnemyConfig)foe.Config;
            yield return Until(() => foe.EchoCuts, 5f, "Its echo mows");
            Assert.That(foe.Melee.Attack, Is.EqualTo(MeleeAttackKind.Cut));
            Assert.That(foe.TryGetPicture(out string _, out float _, out float strength) && strength > 0.9f, Is.True, "Plain to see.");
            yield return null;
            Assert.That(foe.GetComponentInChildren<TrailRenderer>().emitting, Is.True, "And its blade leaves its path in the air.");
            float lead = 0f;
            for (; Hurt == 0f && lead < 2f; lead += Time.deltaTime)
            {
                Assert.That(foe.Melee.State == MeleeState.Windup || foe.Melee.State == MeleeState.Strike, Is.True);
                yield return Frame();
            }

            Assert.That(lead, Is.EqualTo(config.EchoLead + config.Cut.StrikeTime * 0.5f).Within(0.14f), "The real one comes that much later.");
            Assert.That(Hurt, Is.EqualTo(config.Cut.Damage));
            yield return For(0.3f);
            Assert.That(Hurt, Is.EqualTo(config.Cut.Damage), "Once.");
        }

        [UnityTest]
        public IEnumerator Gleaner_ALowStrokeCanBeJumped()
        {
            yield return Begin(0f, -2.2f);
            Enemy foe = Spawn("Gleaner");
            yield return Until(() => ToBlow(foe) < 0.16f, 5f, "The real one is close");
            Assert.That(foe.Melee.Attack, Is.EqualTo(MeleeAttackKind.Cut));
            yield return Do(Keys, Act.Jump, () => !One.IsGrounded, "They jump");
            yield return Until(() => foe.Melee.State == MeleeState.Recover, 1f, "It has struck");
            Assert.That(Hurt, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator Gleaner_Parried_IsOpenForLong()
        {
            yield return Begin(0f, -2.2f);
            Enemy foe = Spawn("Gleaner");
            yield return Until(() => ToBlow(foe) < 0.08f, 5f, "The real one is close");
            Assert.That(foe.Glint.gameObject.activeSelf, Is.True, "The gold glint says so.");
            yield return Do(Keys, Act.Parry, () => One.ParriesLanded > 0, "They parry it");
            Assert.That(Hurt, Is.EqualTo(0f));
            Assert.That(foe.Melee.State, Is.EqualTo(MeleeState.Stagger));
            Assert.That(foe.Melee.CurrentStagger, Is.GreaterThanOrEqualTo(2f));
        }

        [UnityTest]
        public IEnumerator Gleaner_NowAndThenTheRealOneComesFromTheOtherEnd_AndItsBodyShowsIt()
        {
            yield return Begin(0f, -2.2f);
            Enemy foe = Spawn("Gleaner");
            var config = (MeleeEnemyConfig)foe.Config;
            float chance = config.OtherEndChance;
            config.OtherEndChance = 1f;
            try
            {
                int cuts = 0;
                bool last = true;
                for (int i = 0; i < 6 && cuts < 4; i++)
                {
                    One.Life.Health.Restore();
                    yield return Until(() => foe.Melee.State == MeleeState.Windup && !foe.Melee.IsFollowingUp && ToBlow(foe) < 0.6f, 8f, "It winds up");
                    if (foe.Melee.Attack == MeleeAttackKind.Cut)
                    {
                        Assert.That(foe.Feint.Differs, Is.Not.EqualTo(last), "Never twice running, and not the first.");
                        last = foe.Feint.Differs;
                        cuts++;
                        yield return Until(() => foe.Motion.Clip != EnemyMotions.Idle, 0.3f, "Its body moves");
                        Assert.That(foe.TryGetPicture(out string shown, out float _, out float _), Is.True);
                        Assert.That(shown, Is.EqualTo(foe.Feint.ShownBack ? ValleyMotions.SweepBack : ValleyMotions.Sweep));
                        Assert.That(foe.Motion.Clip, Is.EqualTo(foe.Feint.RealBack ? ValleyMotions.BackWindup : EnemyMotions.CutWindup));
                    }

                    yield return Until(() => foe.Melee.State != MeleeState.Windup, 2f, "It strikes");
                    Put(One, foe.transform.position + foe.transform.forward * 2.1f);
                }

                Assert.That(cuts, Is.GreaterThanOrEqualTo(3));
            }
            finally
            {
                config.OtherEndChance = chance;
            }
        }

        [UnityTest]
        public IEnumerator Gleaner_AHeavyInItsBackSpillsThePears_AndThenEverythingCountsMore()
        {
            yield return Begin(0f, -2.2f);
            Enemy foe = Spawn("Gleaner");
            var config = (MeleeEnemyConfig)foe.Config;
            foe.ReceiveHit(Blow(10f, AttackKind.Light, -foe.transform.forward));
            Assert.That(Lost(foe), Is.EqualTo(10f), "From the front it is worth what it is worth.");
            yield return Until(() => foe.Melee.State == MeleeState.Windup, 5f, "It winds up");
            Put(One, foe.transform.position - foe.transform.forward * 1.3f);
            One.transform.rotation = foe.transform.rotation;
            float before = Lost(foe);
            yield return Do(Keys, Act.Heavy, () => One.IsAttacking, "They strike from behind");
            yield return Until(() => Lost(foe) > before, 1.5f, "And hit the basket");
            Assert.That(foe.IsSpilled, Is.True);
            yield return Until(() => foe.Motion.Clip == ValleyMotions.Spill, 0.3f, "It scrabbles for them, once the blow has sunk in");

            before = Lost(foe);
            foe.ReceiveHit(Blow(10f, AttackKind.Light, -foe.transform.forward));
            Assert.That(Lost(foe) - before, Is.EqualTo(10f * config.SpillDamage).Within(0.01f));
            float open = 0f;
            for (; foe.IsSpilled && open < 5f; open += Time.deltaTime)
            {
                yield return Frame();
            }

            Assert.That(open, Is.EqualTo(config.SpillTime).Within(0.3f));
            before = Lost(foe);
            foe.ReceiveHit(Blow(10f, AttackKind.Light, foe.transform.forward));
            Assert.That(Lost(foe) - before, Is.EqualTo(10f * config.BackDamage).Within(0.01f), "Any blow in the back counts more.");
        }

        [UnityTest]
        public IEnumerator Gleaner_HooksInWhoeverKeepsTheirDistance_AndCutsAfterwards()
        {
            yield return Begin(0f, -3.1f);
            Enemy foe = Spawn("Gleaner");
            var config = (MeleeEnemyConfig)foe.Config;
            yield return Until(() => foe.Melee.State == MeleeState.Windup, 5f, "It winds up");
            Assert.That(foe.Melee.Attack, Is.EqualTo(MeleeAttackKind.Lunge));
            yield return Until(() => Hurt > 0f, 3f, "Its hook gets them");
            Assert.That(Hurt, Is.EqualTo(config.Damage));
            yield return Until(() => foe.Melee.IsFollowingUp, 0.5f, "It goes on at once");
            yield return For(0.35f);
            Assert.That(Vector3.Distance(One.transform.position, foe.transform.position), Is.LessThan(2f), "They are drawn in.");
            yield return Until(() => foe.Melee.State == MeleeState.Recover, 2f, "And cut");
            Assert.That(Hurt, Is.EqualTo(config.Damage + config.Cut.Damage));
        }

        [UnityTest]
        public IEnumerator Gleaner_WhoeverWalksInCloseIsUnderThePull()
        {
            yield return Begin(0f, -3.1f);
            Enemy foe = Spawn("Gleaner");
            yield return Until(() => ToBlow(foe) < 0.5f, 5f, "It winds up its pull");
            Assert.That(foe.Melee.Attack, Is.EqualTo(MeleeAttackKind.Lunge));
            Keys.Stick = Vector2.up;
            yield return Until(() => foe.Melee.State == MeleeState.Recover, 2f, "It has pulled");
            Keys.Stick = Vector2.zero;
            Assert.That(Hurt, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator Gleaner_WhoeverSmashesDownOnItsHook_IsSweptAway_ButNotForTheirEcho()
        {
            yield return Begin(0f, -4.5f);
            Enemy foe = Spawn("Gleaner");
            var config = (MeleeEnemyConfig)foe.Config;
            yield return For(0.2f);
            Vector3 way = -foe.transform.forward;
            foe.ReceiveHit(new HitInfo(30f, AttackKind.AerialHeavy, 0, way, 0f, attackerIndex: 0, isEcho: true));
            yield return Frame();
            yield return Frame();
            Assert.That(Lost(foe) + Hurt, Is.EqualTo(0f), "It is caught, and they are elsewhere.");
            foe.ReceiveHit(new HitInfo(30f, AttackKind.AerialHeavy, 0, way, 0f, attackerIndex: 0));
            yield return Frame();
            yield return Frame();
            Assert.That(Lost(foe), Is.EqualTo(0f));
            Assert.That(Hurt, Is.EqualTo(config.CatchDamage));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Gleaner_OnlyJumpingHeaviesFromTheFront_DoWorseThanReadingIt()
        {
            yield return Begin(0f, -2.2f);
            const float fight = 16f;
            float plungeDealt = 0f, plungeTaken = 0f, readDealt = 0f, readTaken = 0f;
            foreach (bool reads in new[] { false, true })
            {
                Enemy foe = Spawn("Gleaner");
                Put(One, At(0f, 0f, -2.2f));
                One.Life.Health.Restore();
                float dealt = 0f, taken = 0f, foeWas = foe.Health.Current, oneWas = One.Life.Health.Current;
                int frame = 0;
                for (float t = 0f; t < fight; t += Time.deltaTime, frame++)
                {
                    Vector3 way = foe.transform.position - One.transform.position;
                    float far = new Vector2(way.x, way.z).magnitude;
                    Vector2 toward = new Vector2(way.x, way.z).normalized;
                    Keys.Held = Act.None;
                    Keys.Stick = far > 1.7f ? toward : Vector2.zero;
                    if (reads)
                    {
                        // Parries the real stroke, and strikes while it is open.
                        bool open = foe.Melee.State == MeleeState.Stagger || foe.Melee.State == MeleeState.Recover;
                        Keys.Stick = far > (open ? 1.4f : 2.1f) ? toward : Vector2.zero;
                        Keys.Held = ToBlow(foe) < 0.09f ? Act.Parry : open && far < 1.9f && frame % 8 < 4 ? Act.Light : Act.None;
                    }
                    else if (One.IsGrounded && !One.IsAttacking && frame % 8 < 4)
                    {
                        Keys.Held = Act.Jump;
                    }
                    else if (!One.IsGrounded && !One.IsAttacking && One.Velocity.y < 2f && frame % 6 < 3)
                    {
                        Keys.Held = Act.Heavy;
                    }

                    yield return Frame();
                    dealt += Mathf.Max(0f, foeWas - foe.Health.Current);
                    taken += Mathf.Max(0f, oneWas - One.Life.Health.Current);
                    foe.Health.Restore();
                    One.Life.Health.Restore();
                    foeWas = foe.Health.Current;
                    oneWas = One.Life.Health.Current;
                }

                Keys.Held = Act.None;
                Keys.Stick = Vector2.zero;
                Object.Destroy(foe.gameObject);
                yield return For(0.8f);
                if (reads)
                {
                    (readDealt, readTaken) = (dealt, taken);
                }
                else
                {
                    (plungeDealt, plungeTaken) = (dealt, taken);
                }
            }

            Debug.Log($"[Valley] Gleaner in {fight} s: jumping heavies deal {plungeDealt:F0} and take {plungeTaken:F0}; reading it deals {readDealt:F0} and takes {readTaken:F0}.");
            Assert.That(readDealt, Is.GreaterThan(plungeDealt * 1.3f));
            Assert.That(plungeTaken, Is.GreaterThan(readTaken));
        }

        // ---- the Snarebloom ----------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Snare_ClosedItRings_AndWhoeverRunsOverItIsGoneBeforeItSnaps()
        {
            yield return Begin(0f, -4f);
            Enemy foe = Spawn("Snarebloom");
            yield return For(0.3f);
            foe.ReceiveHit(Blow(50f, AttackKind.Heavy, Vector3.forward));
            Assert.That(Lost(foe), Is.EqualTo(0f));
            Keys.Stick = Vector2.up;
            yield return Until(() => foe.Snare.State == SnareState.Tremble, 3f, "It wakes");
            yield return Until(() => One.transform.position.z > Site.z + 1.6f, 1f, "They are over it");
            Keys.Stick = Vector2.zero;
            yield return Until(() => foe.Snare.State == SnareState.Open, 3f, "It has snapped at nothing");
            Assert.That(One.Holder, Is.Null);
            Assert.That(Hurt, Is.EqualTo(0f));
            foe.ReceiveHit(Blow(10f, AttackKind.Light, Vector3.forward));
            Assert.That(Lost(foe), Is.EqualTo(10f), "Open it can be hurt.");
        }

        [UnityTest]
        public IEnumerator Snare_HoldsOne_WhoCantLeaveButCanParry_AndThePartnersBlowsFreeThem()
        {
            yield return Begin(0f, -6f);
            yield return Join();
            Put(Two, At(0f, 0f, -1.5f));
            Put(One, At(0.4f, 0.25f, 0.2f));
            Enemy foe = Spawn("Snarebloom");
            Put(Two, At(0f, 0f, -6f));
            yield return Until(() => One.Holder != null, 4f, "It has them");
            Assert.That(foe.Prisoner, Is.SameAs(One));
            float atFirst = Hurt;
            Keys.Stick = Vector2.right;
            Keys.Held = Act.Light;
            yield return For(0.7f);
            Keys.Held = Act.None;
            Assert.That(One.IsAttacking, Is.False);
            Vector3 off = One.transform.position - foe.transform.position;
            Assert.That(new Vector2(off.x, off.z).magnitude, Is.LessThan(0.15f), "In its middle, whatever they push.");
            Assert.That(off.y, Is.LessThan(0.15f), "On the ground.");
            Assert.That(Hurt, Is.GreaterThan(atFirst), "It takes from them.");
            Keys.Stick = Vector2.zero;
            bool parried = false;
            yield return Do(Keys, Act.Parry, () => One.Parry.IsBusy, "They parry");
            One.ReceiveHit(new IncomingHit(20f, -One.transform.forward, 5f, parryable: true, parried: () => parried = true));
            Assert.That(parried, Is.True, "A parry is still theirs.");

            Put(Two, At(0f, 0f, -1.4f));
            yield return Tap(Pad, Act.Light, () => Lost(foe) > 0f, 1.5f, "The partner strikes it");
            Assert.That(One.Holder, Is.Not.Null, "One light blow isn't enough.");
            yield return Tap(Pad, Act.Light, () => One.Holder == null, 2f, "The second cuts them free");
            Assert.That(foe.Snare.State, Is.EqualTo(SnareState.Open));
            Assert.That(foe.Snare.OpenFor, Is.EqualTo(((SnarebloomConfig)foe.Config).FreedOpenTime));
            Keys.Stick = Vector2.right;
            yield return For(0.5f);
            Keys.Stick = Vector2.zero;
            Assert.That(One.transform.position.x, Is.GreaterThan(Site.x + 1f), "And they can go.");
        }

        [UnityTest]
        public IEnumerator Snare_Alone_TheWrongMomentDoesNothing_TheRightOneFrees()
        {
            yield return Begin(0.3f, 0f);
            Enemy foe = Spawn("Snarebloom");
            yield return Until(() => One.Holder != null, 4f, "It has them");
            yield return For(0.3f);
            Assert.That(foe.Snare.Flares, Is.False);
            yield return Do(Keys, Act.Roll, () => foe.Snare.FlareLost, "They pull too early");
            Assert.That(One.Holder, Is.Not.Null);
            Assert.That(One.IsRolling, Is.False);
            yield return Until(() => foe.Snare.Flares, 2f, "The flare they have lost");
            yield return Until(() => !foe.Snare.Flares, 2f, "Goes by");
            yield return Until(() => foe.Snare.Flares, 2f, "The next");
            Assert.That(foe.Snare.FlareLost, Is.False);
            yield return Do(Keys, Act.Roll, () => One.Holder == null, "They tear loose");
            Assert.That(foe.Snare.State, Is.EqualTo(SnareState.Open));
            Assert.That(One.IsRolling, Is.True, "And roll out of it.");
        }

        [UnityTest]
        public IEnumerator Snare_KeepsNobodyForEver_NorTheFallen()
        {
            yield return Begin(0.3f, 0f);
            Enemy foe = Spawn("Snarebloom");
            var config = (SnarebloomConfig)foe.Config;
            yield return Until(() => One.Holder != null, 4f, "It has them");
            float held = 0f;
            for (; One.Holder != null && held < 10f; held += Time.deltaTime)
            {
                yield return Frame();
            }

            Assert.That(held, Is.EqualTo(config.HoldTime).Within(0.2f));
            Assert.That(Hurt, Is.EqualTo(config.SnapDamage + config.HoldTime * config.DrainPerSecond).Within(2.1f));

            One.Life.Health.Damage(One.Life.Health.Current - 6f);
            yield return Until(() => One.Holder != null, 8f, "It has them again");
            yield return Until(() => One.IsDead, 3f, "They fall");
            Assert.That(One.Holder, Is.Null);
            yield return Frame();
            yield return Frame();
            Assert.That(foe.Snare.IsHolding, Is.False);
            Assert.That(foe.Prisoner, Is.Null);
        }

        [UnityTest]
        public IEnumerator Snare_WhileOneHasSomebody_TheOthersLeaveThePartnerAlone()
        {
            yield return Begin(0f, -6f);
            yield return Join();
            Enemy first = Spawn("Snarebloom"), second = Spawn("Snarebloom", 4f);
            Put(One, At(0.2f, 0.25f, 0f));
            Put(Two, At(8f, 0f, 0f));
            yield return Until(() => One.Holder != null, 4f, "The first has one of them");
            Put(Two, At(4.2f, 0.25f, 0f));
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                Assert.That(Two.Holder, Is.Null);
                Assert.That(second.Snare.State, Is.EqualTo(SnareState.Closed));
                yield return Frame();
            }

            first.ReceiveHit(Blow(500f, AttackKind.Heavy, Vector3.forward));
            Assert.That(One.Holder, Is.Null, "Destroyed, it lets go.");
            yield return Until(() => second.Snare.State == SnareState.Tremble, 1f, "Now the other may");
        }

        // ---- the Pipback -------------------------------------------------------------------------------------------------

        /// <summary>Makes it curl up by swinging near it.</summary>
        IEnumerator Frighten(Enemy pip)
        {
            yield return Until(() => pip.Pip.State == PipState.Trot, 2f, "It trots");
            yield return Tap(Keys, Act.Light, () => pip.Pip.IsShut, 3f, "It curls up");
        }

        [UnityTest]
        public IEnumerator Pip_CurledItCantBeHurt_ButAHeavySendsItIntoOthers_AndNeverHurtsAPlayer()
        {
            yield return Begin(0f, -1.5f);
            yield return Join();
            Put(Two, At(0f, 0f, 2.2f));
            Enemy pip = Spawn("Pipback");
            Enemy other = Spawn("Gleaner", 0f, 5f);
            var config = (PipbackConfig)pip.Config;
            yield return Frighten(pip);
            float was = Lost(pip);
            pip.ReceiveHit(Blow(20f, AttackKind.Light, Vector3.forward));
            pip.ReceiveHit(Blow(20f, AttackKind.AerialHeavy, Vector3.forward));
            Assert.That(Lost(pip), Is.EqualTo(was), "Shut tight.");
            Assert.That(pip.Pip.IsShut, Is.True);

            // Square up to it, and knock it through the partner's legs into the other one.
            pip.transform.position = At(0f, 0.05f, 0f);
            other.transform.position = At(0f, 0.05f, 5f);
            Physics.SyncTransforms();
            Put(One, At(0f, 0f, -1.2f));
            yield return Until(() => !One.IsAttacking, 2f, "Their last swing is over");
            pip.Pip.KnockAway(Vector2.up, 0f);
            pip.Pip.Reel(0.01f, false);
            yield return Until(() => pip.Pip.IsShut, 2f, "It is an egg again");
            pip.transform.position = At(0f, 0.05f, 0f);
            Physics.SyncTransforms();
            float twoWas = Two.Life.Health.Current, otherWas = other.Health.Current;
            pip.ReceiveHit(Blow(20f, AttackKind.Heavy, Vector3.forward));
            Assert.That(pip.Pip.State, Is.EqualTo(PipState.Rolling));
            float fastest = 0f;
            for (float t = 0f; t < 2f && other.Health.Current == otherWas; t += Time.deltaTime)
            {
                fastest = Mathf.Max(fastest, pip.Pip.Roll.magnitude);
                yield return Frame();
            }

            Assert.That(fastest, Is.EqualTo(config.RollSpeed).Within(0.5f));
            Assert.That(otherWas - other.Health.Current, Is.GreaterThanOrEqualTo(config.RollDamage));
            Assert.That(other.Melee.State, Is.EqualTo(MeleeState.Stagger));
            Assert.That(Two.Life.Health.Current, Is.EqualTo(twoWas), "It went between their legs.");
            yield return Until(() => pip.Pip.State == PipState.Dizzy, 3f, "Then it is dizzy");
            was = Lost(pip);
            pip.ReceiveHit(Blow(10f, AttackKind.Light, Vector3.forward));
            Assert.That(Lost(pip) - was, Is.EqualTo(10f), "And open.");
        }

        [UnityTest]
        public IEnumerator Pip_AHeavyWithTheirOwnHands_KnocksItAway_AndItComesOffAWall()
        {
            yield return Begin(0f, -1.6f);
            Box(new Vector3(-8f, 0f, 5f), new Vector3(8f, 2f, 6f));
            Enemy pip = Spawn("Pipback");
            yield return Frighten(pip);
            yield return Until(() => !One.IsAttacking, 2f, "Their swing is over");
            for (int i = 0; i < 5 && pip.Pip.State != PipState.Rolling; i++)
            {
                Vector3 off = pip.transform.position - One.transform.position;
                Put(One, pip.transform.position - new Vector3(0f, 0.05f, 1.3f));
                yield return Do(Keys, Act.Heavy, () => One.IsAttacking, "They strike hard");
                yield return Until(() => pip.Pip.State == PipState.Rolling || !One.IsAttacking, 2f, "It lands");
            }

            Assert.That(pip.Pip.State, Is.EqualTo(PipState.Rolling));
            bool cameBack = false;
            for (float t = 0f; t < 3f && pip.Pip.State == PipState.Rolling; t += Time.deltaTime)
            {
                cameBack |= pip.Pip.Roll.y < -1f;
                Assert.That(pip.transform.position.z, Is.LessThan(Site.z + 5f), "Not through it.");
                yield return Frame();
            }

            Assert.That(cameBack, Is.True);
            Assert.That(pip.Pip.IsOpen, Is.True);
        }

        [UnityTest]
        public IEnumerator Pip_ItsLeapHurts_AndLeavesItOpen()
        {
            yield return Begin(0f, -3.6f);
            Enemy pip = Spawn("Pipback");
            var config = (PipbackConfig)pip.Config;
            yield return Until(() => pip.Pip.State == PipState.Ready, 5f, "It gets ready");
            Assert.That(Hurt, Is.EqualTo(0f), "Touching it does nothing.");
            yield return Until(() => pip.Pip.State == PipState.Stuck, 3f, "It has leapt");
            Assert.That(Hurt, Is.EqualTo(config.LeapDamage));
            pip.ReceiveHit(Blow(10f, AttackKind.Light, Vector3.forward));
            Assert.That(Lost(pip), Is.EqualTo(10f));
        }

        [UnityTest]
        public IEnumerator Pip_ParriedOutOfTheAir_LiesOnItsBackLonger()
        {
            yield return Begin(0f, -3.6f);
            Enemy pip = Spawn("Pipback");
            var config = (PipbackConfig)pip.Config;
            yield return Until(() => pip.Pip.State == PipState.Leap, 6f, "It leaps");
            yield return Until(() => Vector3.Distance(pip.transform.position, One.transform.position) < 2.6f, 1f, "It is nearly there");
            yield return Do(Keys, Act.Parry, () => One.ParriesLanded > 0, "They parry it");
            Assert.That(Hurt, Is.EqualTo(0f));
            Assert.That(pip.Pip.IsOnItsBack, Is.True);
            Assert.That(pip.Pip.DizzyFor, Is.EqualTo(config.OnItsBackTime));
            Assert.That(config.OnItsBackTime, Is.GreaterThan(config.StuckTime));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Pip_OneLeftAlone_IsBeatenQuicklyByMixing_AndNotByJumpingHeavies()
        {
            yield return Begin(0f, -2f);
            const float most = 25f;
            float mixed = most, plunging = most;
            foreach (bool mixes in new[] { true, false })
            {
                Enemy pip = Spawn("Pipback");
                Put(One, At(0f, 0f, -2f));
                int frame = 0;
                float t = 0f;
                for (; t < most && !pip.IsDead; t += Time.deltaTime, frame++)
                {
                    One.Life.Health.Restore();
                    Vector3 way = pip.transform.position - One.transform.position;
                    float far = new Vector2(way.x, way.z).magnitude;
                    Keys.Stick = far > 1.1f ? new Vector2(way.x, way.z).normalized : Vector2.zero;
                    Keys.Held = Act.None;
                    bool press = frame % 8 < 4;
                    if (mixes)
                    {
                        // Light blows on the works, hard ones on the shell.
                        Keys.Held = far < 1.6f && press ? pip.Pip.IsOpen ? Act.Light : Act.Heavy : Act.None;
                    }
                    else if (One.IsGrounded && !One.IsAttacking && far < 2.2f && press)
                    {
                        Keys.Held = Act.Jump;
                    }
                    else if (!One.IsGrounded && !One.IsAttacking && One.Velocity.y < 2f && press)
                    {
                        Keys.Held = Act.Heavy;
                    }

                    yield return Frame();
                }

                Keys.Held = Act.None;
                Keys.Stick = Vector2.zero;
                if (mixes)
                {
                    mixed = t;
                }
                else
                {
                    plunging = t;
                }

                Object.Destroy(pip.gameObject);
                yield return For(0.8f);
            }

            Debug.Log($"[Valley] A lone Pipback: {mixed:F1} s with heavy and light blows, {plunging:F1} s with jumping heavies only (at most {most}).");
            Assert.That(mixed, Is.LessThan(14f));
            Assert.That(plunging, Is.GreaterThan(mixed));
        }

        // ---- all three ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Each_ArrivesInItsOwnWay_AndFallsBeforeItBreaks([Values("Gleaner", "Snarebloom", "Pipback")] string name)
        {
            yield return Begin(0f, -9f);
            Enemy foe = Spawn(name, pending: true);
            yield return For(0.2f);
            Assert.That(foe.IsPendingArrival, Is.True);
            foe.BeginArrival();
            yield return Frame();
            yield return Frame();
            Assert.That(foe.Motion.Clip, Is.EqualTo(EnemyMotions.Appear));
            yield return Until(() => foe.HasArrived, 2f, "It has arrived");
            if (foe.Snare != null)
            {
                Put(One, At(0.7f, 0.25f, 0f));
                yield return Until(() => foe.Snare.CanBeHurt, 3f, "It opens");
            }

            // With the hit stop a real blow has.
            foe.ReceiveHit(new HitInfo(500f, AttackKind.Heavy, 0, Vector3.forward, 0.08f));
            Assert.That(foe.IsDead, Is.True);
            yield return Frame();
            Assert.That(foe.Motion.Clip, Is.EqualTo(EnemyMotions.Death));
            Assert.That(foe.InHitStop, Is.False, "Its fall isn't frozen.");
            yield return Until(() => foe == null || foe.HasShattered, 2f, "It breaks into pieces");
        }
    }
}
