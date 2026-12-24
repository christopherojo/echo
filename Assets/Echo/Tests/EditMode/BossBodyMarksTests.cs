using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class BossBodyMarksTests
    {
        [Test]
        public void Shapes_BuildDistinctNonEmptySilhouettesForShieldedAndOpen()
        {
            Mesh hex = BossMarkShapes.HexShieldMesh();
            Mesh rib = BossMarkShapes.ShieldRibMesh();
            Mesh aperture = BossMarkShapes.OpenApertureMesh();
            Mesh core = BossMarkShapes.OpenCoreMesh();

            Assert.That(hex.vertexCount, Is.EqualTo(7), "Hexagon has centre + 6 rim vertices.");
            Assert.That(rib.vertexCount, Is.EqualTo(8), "Shield rib has two crossed bars.");
            Assert.That(aperture.vertexCount, Is.EqualTo(32), "Open aperture has 4 separated brackets (8 quads).");
            Assert.That(core.vertexCount, Is.EqualTo(4), "Open core is a diamond.");
            Assert.That(hex.vertexCount, Is.Not.EqualTo(aperture.vertexCount), "Shielded and open shapes must be distinct in silhouette.");
        }

        [Test]
        public void BodyMarks_TracksActiveShieldedAndOpenCounts_AndHidesUntouchedMarks()
        {
            var host = new GameObject("BossHost");
            try
            {
                BossBodyMarks marks = BossBodyMarks.Create(host.transform, null);
                marks.BeginFrame();
                marks.Show("front", BodyZoneKind.Shielded, new Vector3(0f, 1.5f, 1f), 0.6f);
                marks.Show("flank", BodyZoneKind.Open, new Vector3(1f, 1.5f, 0f), 0.5f);
                marks.EndFrame();

                Assert.That(marks.ActiveShieldedCount, Is.EqualTo(1));
                Assert.That(marks.ActiveOpenCount, Is.EqualTo(1));

                // Next frame: front shield drops and flank becomes emphasized open.
                marks.BeginFrame();
                marks.Show("flank", BodyZoneKind.Open, new Vector3(1f, 1.5f, 0f), 0.65f, emphasized: true);
                marks.EndFrame();

                Assert.That(marks.ActiveShieldedCount, Is.EqualTo(0));
                Assert.That(marks.ActiveOpenCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
