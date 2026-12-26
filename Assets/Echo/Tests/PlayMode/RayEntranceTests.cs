using System.Collections;
using Echo.Bosses;
using Echo.Menus;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The Mirror Ray's entrance shows the ray and the whole pool, wherever and however the party comes from (N234): at full speed out of
    /// the refuge, whose own low view still has the camera then, or walking in along one side.
    /// </summary>
    public class RayEntranceTests : HandsOnTests
    {
        const float LandingZ = 89.4f;

        RayPool _pool;

        IEnumerator Begin(bool two)
        {
            yield return Load(SceneNames.SaltPans);
            SendGuardsAway();
            _pool = Object.FindAnyObjectByType<RayPool>();
            // As on a screen: without a window the picture is 4:3.
            Camera.main.aspect = 16f / 9f;
            if (two)
            {
                yield return Join();
            }
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator AtFullSpeedOutOfTheRefuge_TheRayAndThePoolAreInThePicture([Values(false, true)] bool two)
        {
            yield return Begin(two);
            Put(One, new Vector3(6f, 1.5f, LandingZ));
            if (two)
            {
                Put(Two, new Vector3(3.5f, 1.5f, LandingZ - 1f));
            }

            // Long enough here that the refuge's own view has the camera.
            yield return For(3f);
            yield return RunIn(jump: false);
            yield return TheEntrance();
        }

        /// <summary>A jump on the way in is no wish to skip it.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator JumpingIn_AlongTheWestBank_TheRayAndThePoolAreInThePicture()
        {
            yield return Begin(two: false);
            Put(One, new Vector3(0.5f, 1.5f, 95f));
            yield return For(0.5f);
            yield return RunIn(jump: true);
            yield return TheEntrance();
        }

        IEnumerator RunIn(bool jump)
        {
            // With a partner the keyboard is the first player's.
            Pad.Stick = Vector2.up;
            Keys.Stick = Party.Players.Count > 1 ? Vector2.up : Vector2.zero;
            yield return Until(() => _pool.State == CourtState.Fighting, 6f, "The fight begins.");
            if (jump)
            {
                yield return For(0.3f);
                Pad.Held = Act.Jump;
                yield return For(0.1f);
                Pad.Held = Act.None;
            }
        }

        IEnumerator TheEntrance()
        {
            var entrance = _pool.GetComponent<BossEntrance>();
            Assert.That(entrance.IsPlaying, Is.True, "The entrance runs.");
            float best = 0f, began = Time.time;
            string how = "";
            while (entrance.IsPlaying)
            {
                float seen = Seen(out string missing);
                if (seen > best)
                {
                    best = seen;
                    how = $"{Time.time - began:F2} s in, camera at {Camera.main.transform.position}, {Camera.main.transform.eulerAngles.x:F0} degrees down, {Camera.main.aspect:F2} wide, unseen: {missing}";
                }

                yield return Frame();
            }

            Pad.Stick = Keys.Stick = Vector2.zero;
            Assert.That(best, Is.GreaterThan(0.89f), "At some moment of it the ray, the pool's middle and its banks are in the picture between the bars, but for one place behind their backs at most. " + how);
        }

        /// <summary>What share of the ray, the middle and eight places along the banks are in the picture.</summary>
        float Seen(out string missing)
        {
            PoolShape pool = _pool.Ray.Pool;
            float floor = _pool.Ray.transform.position.y;
            Vector3 middle = new Vector3(pool.Centre.x, floor, pool.Centre.y);
            RayPose ray = _pool.Ray.Brain.Pose;
            missing = "";
            int seen = Sees(middle, ref missing) + Sees(new Vector3(ray.Position.x, floor + ray.Height, ray.Position.y), ref missing);
            for (int i = 0; i < 8; i++)
            {
                float around = i * Mathf.PI / 4f;
                seen += Sees(middle + new Vector3(Mathf.Cos(around) * pool.Radii.x, 0f, Mathf.Sin(around) * pool.Radii.y), ref missing);
            }

            return seen / 10f;
        }

        static int Sees(Vector3 place, ref string missing)
        {
            const float bar = 88f / 1080f;
            Vector3 view = Camera.main.WorldToViewportPoint(place);
            if (view.z > 0f && view.x > 0f && view.x < 1f && view.y > bar && view.y < 1f - bar)
            {
                return 1;
            }

            missing += $"{place} at {view.x:F2}, {view.y:F2}; ";
            return 0;
        }
    }
}
