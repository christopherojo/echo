using System.Collections.Generic;
using System.Linq;
using Echo.Tutorial;
using Echo.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Where three and four find room: their signs, behind a doorway, and their bolts on what stands in the way. Two find it as it always was.</summary>
    public class PartyPlacesTests
    {
        static float[] Signs(params float[] along)
        {
            Vector3[] players = along.Select(x => new Vector3(x, 0f, 0f)).ToArray();
            return along.Select((x, who) => x + SignRow.Shift(players, who, Vector3.right)).ToArray();
        }

        [Test]
        public void Signs_OfTwo_GoAsFarApartAsTheyAlwaysDid()
        {
            Assert.That(Signs(1f), Is.EqualTo(new[] { 1f }));
            float[] close = Signs(1f, 0f);
            Assert.That(close[0], Is.EqualTo(0.5f + SignRow.Apart * 0.5f).Within(0.001f));
            Assert.That(close[1], Is.EqualTo(0.5f - SignRow.Apart * 0.5f).Within(0.001f));
            Assert.That(Signs(0f, 5f), Is.EqualTo(new[] { 0f, 5f }), "Far enough apart: over their heads.");
            Assert.That(Signs(2f, 2f)[0], Is.LessThan(2f), "In one line: the first one's to the left.");
        }

        [Test]
        public void Signs_OfFour_NeverHangOverEachOther_AndKeepTheirOrder([Values(0f, 0.4f, 1.3f, 2.8f, 4f)] float spread)
        {
            float[] along = { spread, 0f, spread * 3f, spread * 2f };
            float[] signs = Signs(along);
            int[] order = { 0, 1, 2, 3 };
            int[] left = order.OrderBy(i => signs[i]).ToArray();
            for (int i = 1; i < 4; i++)
            {
                Assert.That(signs[left[i]] - signs[left[i - 1]], Is.GreaterThanOrEqualTo(SignRow.Apart - 0.001f));
                Assert.That(along[left[i]], Is.GreaterThanOrEqualTo(along[left[i - 1]]));
            }

            Assert.That(signs.Average(), Is.EqualTo(along.Average()).Within(0.001f), "None is pushed further than it must.");
        }

        [Test]
        public void Signs_OfWhoeverStandsFarOff_StayWhereTheyAre()
        {
            var players = new[] { new Vector3(0f, 0f, 0f), new Vector3(0.5f, 0f, 1f), new Vector3(0.2f, 0f, 30f) };
            Assert.That(SignRow.Shift(players, 2, Vector3.right, reach: SignRow.Apart), Is.Zero);
            Assert.That(SignRow.Shift(players, 0, Vector3.right, reach: SignRow.Apart), Is.EqualTo((0.5f - SignRow.Apart) * 0.5f).Within(0.001f));
        }

        [Test]
        public void BehindADoorway_TwoStandAsEver_AndMoreInRowsTowardTheDoor()
        {
            Vector3 first = new Vector3(-6f, 0f, 75f), apart = new Vector3(1.3f, 0f, 0.3f), door = new Vector3(-3.8f, 0f, 71.5f);
            Assert.That(DoorRows.PlaceOf(0, 2, first, apart, door), Is.EqualTo(first));
            Assert.That(DoorRows.PlaceOf(1, 2, first, apart, door), Is.EqualTo(first + apart));
            for (int party = 3; party <= 4; party++)
            {
                List<Vector3> places = Enumerable.Range(0, party).Select(i => DoorRows.PlaceOf(i, party, first, apart, door)).ToList();
                Assert.That(places[0], Is.EqualTo(first));
                Assert.That(places[1], Is.EqualTo(first + apart));
                for (int i = 0; i < party; i++)
                {
                    Assert.That(Vector3.Distance(places[i], first), Is.LessThan(2f), "Nobody far off.");
                    Assert.That(places.Where((_, k) => k != i).Min(other => Vector3.Distance(other, places[i])), Is.GreaterThan(1.1f), "Nor inside each other.");
                }

                Assert.That(Vector3.Distance(places[2], door), Is.LessThan(Vector3.Distance(first, door)), "Behind: where they came from.");
                Assert.That(places[2].z, Is.GreaterThan(72.4f), "But not in the doorway, which would lead them back.");
            }
        }

        [Test]
        public void ThereIsABoltForEach_WhateverTheSceneHas([Values(2, 4)] int built)
        {
            var thing = new GameObject("Thing");
            try
            {
                var bolts = thing.AddComponent<LessonBolts>();
                var serialized = new SerializedObject(bolts);
                SerializedProperty list = serialized.FindProperty("_bolts");
                list.arraySize = built;
                for (int i = 0; i < built; i++)
                {
                    Transform bolt = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                    bolt.name = "Bolt";
                    bolt.SetParent(thing.transform, false);
                    bolt.localPosition = Vector3.up * (0.7f + 0.5f * (built - 1 - i));
                    list.GetArrayElementAtIndex(i).objectReferenceValue = bolt;
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
                float[] Heights(int players)
                {
                    bolts.Present(Enumerable.Range(0, players).ToArray(), _ => false, 0.02f);
                    return thing.GetComponentsInChildren<MeshRenderer>(false).Select(one => one.transform.localPosition.y).OrderByDescending(y => y).ToArray();
                }

                Assert.That(Heights(1), Is.EqualTo(new[] { 0.95f }).Within(0.001f), "One: in the middle.");
                Assert.That(Heights(2), Is.EqualTo(new[] { 1.2f, 0.7f }).Within(0.001f), "Two: as they always were.");
                for (int players = 3; players <= 4; players++)
                {
                    float[] heights = Heights(players);
                    Assert.That(heights, Has.Length.EqualTo(players));
                    Assert.That(heights.Average(), Is.EqualTo(0.95f).Within(0.001f));
                    for (int i = 0; i < players; i++)
                    {
                        Assert.That(bolts.Holds(i), Is.True);
                        Assert.That(i == 0 || heights[i - 1] - heights[i] > 0.35f, Is.True, "One can tell them apart.");
                    }
                }

                Assert.That(Heights(2), Is.EqualTo(new[] { 1.2f, 0.7f }).Within(0.001f), "And back.");
            }
            finally
            {
                Object.DestroyImmediate(thing);
            }
        }
    }
}
