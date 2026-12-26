using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The way across the War Front, played with the players' own devices: arrows to roll under, the two armies fighting in
    /// the gate, and soldiers of the front instead of the mountain's guards.
    /// </summary>
    public class WarFrontCrossingTests : HandsOnTests
    {
        WarFront _front;
        ArcherLine _archers;
        MeleeKnot[] _knots;

        IEnumerator LoadFront()
        {
            yield return Load(SceneNames.WarFront);
            _front = Object.FindAnyObjectByType<WarFront>();
            _archers = Object.FindAnyObjectByType<ArcherLine>();
            _knots = Object.FindObjectsByType<MeleeKnot>(FindObjectsSortMode.None).OrderBy(knot => knot.transform.position.x).ToArray();
            SendGuardsAway();
            yield return For(0.2f);
        }

        /// <summary>The walk's middle line with its height, as the finished ground of Art/Blender/Claude/SaltcoastLand2 has it.</summary>
        static readonly Vector3[] Walk =
        {
            new Vector3(-12f, 4.1f, 92f), new Vector3(-5f, 4.9f, 104f), new Vector3(5f, 6.2f, 114f), new Vector3(11f, 7.8f, 125f), new Vector3(8f, 9.2f, 136f),
            new Vector3(0f, 10.4f, 145f), new Vector3(-4f, 10.5f, 153f), new Vector3(-3f, 9.85f, 162f), new Vector3(5f, 7.4f, 171f), new Vector3(14f, 4.85f, 179f),
            new Vector3(20f, 3f, 188f), new Vector3(19f, 1.87f, 199f), new Vector3(13f, 0f, 216f),
        };

        [UnityTest]
        public IEnumerator TheWalk_LeadsOverTheDowns_ToTheMusterGround_WithoutAFight()
        {
            yield return Load(SceneNames.WarFront);
            MoveDoorsInTheWay.Open();
            yield return For(0.3f);
            Assert.That(Vector2.Distance(new Vector2(One.transform.position.x, One.transform.position.z), new Vector2(Walk[0].x, Walk[0].z)), Is.LessThan(2f), "They come in at its start.");
            float health = One.Life.Health.Current;
            foreach (Vector3 place in Walk.Skip(1))
            {
                Assert.That(Party.CheckpointOrder, Is.EqualTo(-1));
                yield return WalkTo(Keys, One, place);
                Assert.That(One.transform.position.y, Is.EqualTo(place.y).Within(0.4f), $"The ground at {place}");
                Assert.That(Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Count(foe => Vector3.Distance(foe.transform.position, One.transform.position) < 9f), Is.Zero, "No enemies on the walk.");
            }

            Assert.That(One.Life.Health.Current, Is.EqualTo(health));
            Assert.That(Party.CheckpointOrder, Is.EqualTo(0), "A fall at the front starts from here.");
        }

        [UnityTest]
        public IEnumerator Arrows_HitWhoeverStandsInTheirWay_AndAParryKnocksThemDown()
        {
            yield return LoadFront();
            VolleyLane lane = _archers.Lanes[0];
            Put(One, new Vector3(13f, 0f, lane.Z));
            float health = One.Life.Health.Current;
            yield return Until(() => _archers.HitsDealt == 1, 6f, "An arrow finds them");
            Assert.That(One.Life.Health.Current, Is.LessThan(health));
            Assert.That(_front.HitsDealt, Is.Zero, "No rank runs there.");
            yield return Until(() => !lane.Flying, 2f, "They have gone by");
            Assert.That(_archers.HitsDealt, Is.EqualTo(1), "Once for each volley.");

            // Facing them, just before they arrive.
            health = One.Life.Health.Current;
            int parries = One.ParriesLanded;
            Keys.Stick = new Vector2(-lane.Way, 0f);
            yield return For(0.1f);
            Keys.Stick = Vector2.zero;
            yield return Until(() => lane.Flying && Away(lane) < 2.2f, 6f, "The next volley");
            Keys.Held = Act.Parry;
            yield return Until(() => One.ParriesLanded > parries, 0.4f, "Parried");
            Keys.Held = Act.None;
            Assert.That(One.Life.Health.Current, Is.EqualTo(health));
        }

        float Away(VolleyLane lane) => (One.transform.position.x - lane.ArrowX) * lane.Way;

        [UnityTest]
        public IEnumerator Arrows_FlyOverARoll()
        {
            yield return LoadFront();
            VolleyLane lane = _archers.Lanes[1];
            Put(One, new Vector3(13f, 0f, lane.Z));
            yield return Until(() => lane.Flying && Away(lane) < 3.6f && Away(lane) > 1.8f, 6f, "They come");
            // Toward them, so that the roll stays in their way.
            Keys.Stick = new Vector2(-lane.Way, 0f);
            yield return Do(Keys, Act.Roll, () => One.IsRolling, "Rolls");
            Keys.Stick = Vector2.zero;
            yield return Until(() => !lane.Flying, 2f, "They have gone by");
            Assert.That(_archers.HitsDealt, Is.Zero);
        }

        [UnityTest]
        public IEnumerator TheFight_FillsTheGate_AndBlowsOpenAWayThroughIt()
        {
            yield return LoadFront();
            Assert.That(_knots.Length, Is.EqualTo(3));
            MeleeKnot knot = _knots[1];
            Put(One, new Vector3(knot.transform.position.x, 0f, 244f));
            yield return Until(() => knot.Round.Phase == MeleePhase.Locked && knot.Round.Age < 0.3f, 12f, "Locked");
            Put(One, new Vector3(knot.transform.position.x, 0f, 256.9f));
            Keys.Stick = Vector2.up;
            yield return For(0.5f);
            Assert.That(One.transform.position.z, Is.LessThan(258.2f), "They are in the way.");
            int blows = knot.Round.Blows;
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "A cut");
            yield return Until(() => knot.Round.Blows > blows || !knot.Round.Solid, 0.6f, "It lands on them");

            var blow = new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f);
            while (knot.Round.Solid)
            {
                knot.ReceiveHit(blow);
            }

            yield return Until(() => One.transform.position.z > 261.5f, 3f, "Through the gap");
            Keys.Stick = Vector2.zero;
            yield return Until(() => _front.Ended, 1f, "The memory ends");
            yield return For(1.2f);
            Assert.That(_knots.All(one => !one.gameObject.activeInHierarchy), Is.True, "The fight goes with it.");
            Assert.That(_archers.gameObject.activeInHierarchy, Is.False, "And the archers.");
        }

        [UnityTest]
        public IEnumerator AClash_ThrowsBackWhoeverIsTooClose_AndNotWhoWaitsAStepAway()
        {
            yield return LoadFront();
            MeleeKnot knot = _knots[2];
            yield return Until(() => knot.Round.Phase == MeleePhase.Drawing, 15f, "They draw apart");
            Put(One, new Vector3(knot.transform.position.x, 0f, 256.3f));
            yield return Until(() => knot.Round.Phase == MeleePhase.Clash, 2f, "They clash");
            Assert.That(knot.HitsDealt, Is.Zero, "A step away is far enough.");
            yield return Until(() => knot.Round.Phase == MeleePhase.Drawing, 15f, "Again");
            Put(One, new Vector3(knot.transform.position.x, 0f, 257.4f));
            yield return Until(() => knot.HitsDealt == 1, 2f, "Too close");
            yield return For(0.3f);
            Assert.That(One.transform.position.z, Is.LessThan(257.4f), "Pushed back, not through.");
        }

        [UnityTest]
        public IEnumerator TheSoldiersThere_AreOfTheTwoArmies()
        {
            yield return Load(SceneNames.WarFront);
            yield return For(0.2f);
            GuardPost[] posts = Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None).Where(post => post.transform.position.z < 290f).ToArray();
            Enemy[] soldiers = posts.SelectMany(post => post.Alive).ToArray();
            Assert.That(soldiers.Length, Is.EqualTo(4), "Few: the field itself is the danger.");
            Assert.That(soldiers.All(soldier => soldier.name.Contains("FrontGuard")), Is.True);

            // Nobody sees them before the party is near: then they arrive, in their army's colours.
            Object.FindAnyObjectByType<WarFront>().enabled = false;
            Object.FindAnyObjectByType<ArcherLine>().enabled = false;
            foreach (GuardPost post in posts)
            {
                Vector3 beside = post.transform.position;
                beside.x = Mathf.MoveTowards(beside.x, 13f, 4f);
                Put(One, beside);
                yield return Until(() => post.Arrived && post.Alive.Count > 0 && post.Alive.All(InTheirColours), 3f, $"{post.name} arrives");
            }

            bool InTheirColours(Enemy soldier) => soldier.GetComponentsInChildren<Renderer>()
                .Any(part => part.enabled && part.sharedMaterial != null && part.sharedMaterial.name.StartsWith("FrontGuard"));
        }
    }
}
