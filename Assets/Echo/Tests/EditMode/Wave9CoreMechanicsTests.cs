using System.Collections.Generic;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Vfx;
using Echo.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// Wave 9 Track 1 regression suite covering PT-02 asset tuning, PT-03 moving platform carry physics,
    /// PT-07 breakable crate filtering &amp; 1-in-15 loot cadence, PT-08 procedural campfire beacons,
    /// PT-09 proximity &amp; elevation-filtered enemy arrival, and PT-12 smooth semi-transparent camera occlusion.
    /// </summary>
    public class Wave9CoreMechanicsTests
    {
        readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
            BreakableCrateLoot.Reset();
        }

        T Track<T>(T obj) where T : Object
        {
            _created.Add(obj);
            return obj;
        }

        [Test]
        public void EchoFlaskAsset_HasStrategicCapThree_And1500msHoldTuning()
        {
            EchoFlaskConfig config = AssetDatabase.LoadAssetAtPath<EchoFlaskConfig>("Assets/Echo/Config/EchoFlask.asset");
            Assert.That(config, Is.Not.Null);
            Assert.That(config.MaxCharges, Is.EqualTo(3));
            Assert.That(config.StartingCharges, Is.EqualTo(2));
            Assert.That(config.CheckpointRefillTo, Is.EqualTo(2));
            Assert.That(config.DrinkDuration, Is.EqualTo(1.5f).Within(1e-4f));
            Assert.That(config.HealAtTime, Is.EqualTo(1.5f).Within(1e-4f));
            Assert.That(config.MoveSpeedMultiplier, Is.EqualTo(0.42f).Within(1e-4f));
            Assert.That(FlaskChannelRingVfx.ComputeArcAngle(0.5f), Is.EqualTo(180f).Within(1e-3f));
            Assert.That(FlaskChannelRingVfx.ComputeArcAngle(1f), Is.EqualTo(360f).Within(1e-3f));
        }

        [Test]
        public void MovingPlatformPhysics_DoesNotSuspendAirborneJumper_AndCatchesFallingLanding()
        {
            var riseDelta = new Vector3(0.08f, 0.06f, 0.04f);

            // 1. Grounded rider gets full delta + settle.
            Vector3 groundedCarry = MovingPlatformPhysics.ComputeRiderCarry(
                riseDelta, isGroundedOnPlatform: true, verticalVelocity: -2f,
                riderFeetY: 1.0f, oldDeckY: 1.0f, newDeckY: 1.06f,
                carryHorizontalWhileAirborne: true, out bool groundedSettle);
            Assert.That(groundedCarry, Is.EqualTo(riseDelta));
            Assert.That(groundedSettle, Is.True);

            // 2. Airborne ascending jump gets ZERO vertical delta and NO settle.
            Vector3 jumpCarry = MovingPlatformPhysics.ComputeRiderCarry(
                riseDelta, isGroundedOnPlatform: false, verticalVelocity: 8.5f,
                riderFeetY: 1.4f, oldDeckY: 1.0f, newDeckY: 1.06f,
                carryHorizontalWhileAirborne: true, out bool jumpSettle);
            Assert.That(jumpCarry.y, Is.EqualTo(0f), "Ascending jump must never receive vertical platform push.");
            Assert.That(jumpCarry.x, Is.EqualTo(riseDelta.x).Within(1e-5f));
            Assert.That(jumpSettle, Is.False);

            // 3. Vertical-only lift gives zero carry while ascending.
            Vector3 liftJumpCarry = MovingPlatformPhysics.ComputeRiderCarry(
                Vector3.up * 0.06f, isGroundedOnPlatform: false, verticalVelocity: 6.0f,
                riderFeetY: 1.3f, oldDeckY: 1.0f, newDeckY: 1.06f,
                carryHorizontalWhileAirborne: false, out bool liftJumpSettle);
            Assert.That(liftJumpCarry, Is.EqualTo(Vector3.zero));
            Assert.That(liftJumpSettle, Is.False);

            // 4. Falling rider whose feet are about to be swept through by a rising deck gets caught cleanly on top.
            Vector3 catchCarry = MovingPlatformPhysics.ComputeRiderCarry(
                riseDelta, isGroundedOnPlatform: false, verticalVelocity: -4.2f,
                riderFeetY: 1.03f, oldDeckY: 1.0f, newDeckY: 1.06f,
                carryHorizontalWhileAirborne: true, out bool catchSettle);
            Assert.That(catchCarry.y, Is.EqualTo(0.05f).Within(1e-4f), "Rising deck must lift falling feet cleanly onto deck top.");
            Assert.That(catchSettle, Is.True);

            // 5. Descending platform never drags an airborne jumper downward.
            Vector3 descJumpCarry = MovingPlatformPhysics.ComputeRiderCarry(
                Vector3.down * 0.08f, isGroundedOnPlatform: false, verticalVelocity: 5.0f,
                riderFeetY: 1.5f, oldDeckY: 1.0f, newDeckY: 0.92f,
                carryHorizontalWhileAirborne: false, out bool descJumpSettle);
            Assert.That(descJumpCarry, Is.EqualTo(Vector3.zero));
            Assert.That(descJumpSettle, Is.False);
        }

        [Test]
        public void BreakableCrateInstaller_MatchesDecorativeProps_AndRejectsFalsePositives()
        {
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("Crate"), Is.True);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("WoodenCrate_02"), Is.True);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("SM_Barrels"), Is.True);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("SM_Baskets"), Is.True);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("SM_Pot"), Is.True);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("OC_HarvestBasket"), Is.True);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("Flower Box"), Is.True);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("Jars East"), Is.True);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("StoneUrn"), Is.True);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("WineCask"), Is.True);

            // Must NOT match substrings inside unrelated words or excluded gameplay mechanisms.
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("FL_Turn"), Is.False);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("Turn Checkpoint"), Is.False);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("Furnace Stream"), Is.False);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("Spotlight"), Is.False);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("Lift Box"), Is.False);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("Hoist Crate"), Is.False);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("Bridge Barrel"), Is.False);
            Assert.That(BreakableCrateInstaller.IsBreakablePropName("Ropeway Basket"), Is.False);
        }

        [Test]
        public void BreakableCrateLoot_TriggersAtOneInFifteen_AndCyclesThreeRewards()
        {
            BreakableCrateLoot.Reset();

            Assert.That(BreakableCrateLoot.DropChance, Is.EqualTo(1f / 15f).Within(1e-5f));
            Assert.That(BreakableCrateLoot.RollPure(0.01f, 0), Is.EqualTo(CrateLootKind.HealthOrb));
            Assert.That(BreakableCrateLoot.RollPure(0.01f, 1), Is.EqualTo(CrateLootKind.MemoryExp));
            Assert.That(BreakableCrateLoot.RollPure(0.01f, 2), Is.EqualTo(CrateLootKind.EchoCharge));
            Assert.That(BreakableCrateLoot.RollPure(0.50f, 0), Is.EqualTo(CrateLootKind.None));

            // Even with high RNG rolls, fair cadence pops every 15th crate and cycles all 3 rewards.
            var drops = new List<CrateLootKind>();
            for (int i = 0; i < 45; i++)
            {
                CrateLootKind kind = BreakableCrateLoot.RollNext(0.99f);
                if (kind != CrateLootKind.None)
                {
                    drops.Add(kind);
                }
            }

            Assert.That(drops, Is.EqualTo(new[] { CrateLootKind.HealthOrb, CrateLootKind.MemoryExp, CrateLootKind.EchoCharge }));
        }

        [Test]
        public void BreakableCrate_ShattersOnHit_DisablingRendererAndCollider()
        {
            GameObject crateObj = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            crateObj.name = "WoodenCrate";
            var crate = crateObj.AddComponent<BreakableCrate>();

            Assert.That(crate.IsBroken, Is.False);
            Assert.That(crate.IsFoe, Is.False);

            crate.ReceiveHit(new HitInfo(15f, AttackKind.Light, 0, Vector3.forward, 0f));

            Assert.That(crate.IsBroken, Is.True);
            Assert.That(crateObj.GetComponent<Renderer>().enabled, Is.False);
            Assert.That(crateObj.GetComponent<Collider>().enabled, Is.False);
        }

        [Test]
        public void BreakableCrateInstaller_ScansInsideStructuralSceneryFolders_AndCraftsStylizedMeshes()
        {
            // Structural scenery folders like "House" or "Ground" must NOT hide crates placed underneath them.
            GameObject houseFolder = Track(new GameObject("House"));
            GameObject crateObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crateObj.name = "WoodenCrate";
            crateObj.transform.SetParent(houseFolder.transform, false);
            crateObj.transform.localScale = Vector3.one * 0.8f;

            // Verify crafted stylized meshes are multi-part vertex-colored meshes (not 24-vertex Unity cubes).
            Mesh crateMesh = StageBreakableCratePlacer.GetOrCreateCrateMesh();
            Mesh barrelMesh = StageBreakableCratePlacer.GetOrCreateBarrelMesh();
            Assert.That(crateMesh.vertexCount, Is.GreaterThan(80), "Stylized wooden crate must have framed planks & braces.");
            Assert.That(crateMesh.colors32.Length, Is.EqualTo(crateMesh.vertexCount), "Crate mesh must carry vertex colors.");
            Assert.That(barrelMesh.vertexCount, Is.GreaterThan(80), "Stylized hooped barrel must have staves & iron hoops.");
            Assert.That(barrelMesh.colors32.Length, Is.EqualTo(barrelMesh.vertexCount), "Barrel mesh must carry vertex colors.");

            int installed = BreakableCrateInstaller.InstallInScene(houseFolder.scene);
            Assert.That(installed, Is.GreaterThanOrEqualTo(1));
            Assert.That(crateObj.GetComponent<BreakableCrate>(), Is.Not.Null, "Crate inside 'House' scenery folder must be installed.");
        }

        [Test]
        public void CheckpointCampfireBeacon_BuildsStoneRingSmallLight_ZeroColliders_AndBrightensWhenLit()
        {
            GameObject host = Track(new GameObject("Test Checkpoint"));
            CheckpointCampfireBeacon beacon = CheckpointCampfireBeacon.Attach(host);

            Assert.That(beacon, Is.Not.Null);
            Assert.That(beacon.CampfireRoot, Is.Not.Null);
            Assert.That(beacon.BeaconLight, Is.Not.Null);
            Assert.That(host.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(0), "Campfire visual must add zero colliders.");
            Assert.That(beacon.CampfireRoot.Find("Stone Ring")?.childCount, Is.EqualTo(CheckpointCampfireBeacon.StoneCount));

            MeshFilter flameFilter = beacon.CampfireRoot.Find("Sanctuary Flame Outer")?.GetComponent<MeshFilter>();
            Assert.That(flameFilter, Is.Not.Null);
            Assert.That(flameFilter.sharedMesh.name, Is.EqualTo("CampfireTeardropFlame"), "Flame must use crafted teardrop mesh, not raw cube.");

            float unlitReach = beacon.BeaconLight.Reach;
            beacon.SetLit(true, triggerFlare: true);
            Assert.That(beacon.IsLit, Is.True);
            Assert.That(beacon.BeaconLight.Reach, Is.GreaterThan(unlitReach), "Lit sanctuary campfire must cast a wider warm glow.");
        }

        [Test]
        public void GuardArrival_Respects15_5mRangeAndElevationFilter()
        {
            Assert.That(GuardArrival.DefaultArriveRange, Is.EqualTo(15.5f).Within(1e-4f));

            // 18 m away on same level -> stays hidden until within 15.5 m!
            Vector3[] flatGuard = { new Vector3(18f, 0f, 0f) };
            Assert.That(GuardArrival.ShouldArrive(new[] { Vector3.zero }, flatGuard, GuardArrival.DefaultArriveRange), Is.False,
                "Guards 18 m away must stay hidden outside 15.5 m encounter range.");

            Vector3[] highTerraceGuard = { new Vector3(12f, 10f, 0f) };
            // Horizontally only 12 m away, but 10 m higher on another terrace -> stays hidden.
            Assert.That(GuardArrival.ShouldArrive(new[] { Vector3.zero }, highTerraceGuard, GuardArrival.DefaultArriveRange), Is.False,
                "Guards on a far higher terrace must stay hidden until players climb to their elevation.");

            // Once player climbs onto the terrace (y = 9.5 m, 12 m away) -> arrives cleanly.
            Assert.That(GuardArrival.ShouldArrive(new[] { new Vector3(0f, 9.5f, 0f) }, highTerraceGuard, GuardArrival.DefaultArriveRange), Is.True);
        }

        [Test]
        public void CameraOccluderFade_SmoothlyFadesEchoAndUrpMaterials_NeverPoppingShadowsOnly()
        {
            Shader toonShader = Shader.Find("Echo/Toon");
            Shader memoryShader = Shader.Find("Echo/Memory");
            Shader glowShader = Shader.Find("Echo/Glow");
            Assert.That(toonShader, Is.Not.Null, "Echo/Toon shader must exist.");
            Assert.That(memoryShader, Is.Not.Null, "Echo/Memory shader must exist.");
            Assert.That(glowShader, Is.Not.Null, "Echo/Glow shader must exist.");

            Material mat = Track(new Material(toonShader) { name = "TestOccluderToon" });
            Material memMat = Track(new Material(memoryShader) { name = "TestOccluderMemory" });
            Material glowMat = Track(new Material(glowShader) { name = "TestOccluderGlow" });
            Assert.That(mat.HasProperty("_EchoFade"), Is.True, "Echo/Toon must expose _EchoFade.");
            Assert.That(memMat.HasProperty("_EchoFade"), Is.True, "Echo/Memory must expose _EchoFade.");
            Assert.That(glowMat.HasProperty("_EchoFade"), Is.True, "Echo/Glow must expose _EchoFade.");

            GameObject camObj = Track(new GameObject("Test Camera", typeof(Camera)));
            var fade = camObj.AddComponent<CameraOccluderFade>();

            GameObject wall = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            wall.transform.localScale = new Vector3(2f, 4f, 0.5f);
            Renderer renderer = wall.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.On;

            // Step partially through occlusion -> alpha smoothly decreases between 1.0 and 0.28.
            fade.StepFade(0.05f, new[] { renderer });
            float midAlpha = fade.GetAlpha(renderer);
            Assert.That(midAlpha, Is.LessThan(1f).And.GreaterThan(CameraOccluderFade.OccludedAlpha));
            Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.On), "Echo/Toon occluders must stay smoothly dithered, not abruptly ShadowsOnly.");
            Assert.That(fade.IsHidden(renderer), Is.True);

            // Step to settled semi-transparency (~0.28).
            fade.StepFade(0.3f, new[] { renderer });
            Assert.That(fade.GetAlpha(renderer), Is.EqualTo(CameraOccluderFade.OccludedAlpha).Within(1e-3f));

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            Assert.That(block.GetFloat("_EchoFade"), Is.EqualTo(CameraOccluderFade.OccludedAlpha).Within(1e-3f));

            // Clear occlusion -> smoothly returns to 1.0.
            fade.StepFade(0.3f, System.Array.Empty<Renderer>());
            Assert.That(fade.GetAlpha(renderer), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(fade.IsHidden(renderer), Is.False);

            // Non-Echo URP Lit material must also fade smoothly without flipping to ShadowsOnly.
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit != null)
            {
                Material litMat = Track(new Material(urpLit) { name = "TestOccluderUrpLit" });
                GameObject litWall = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
                Renderer litRenderer = litWall.GetComponent<Renderer>();
                litRenderer.sharedMaterial = litMat;
                litRenderer.shadowCastingMode = ShadowCastingMode.On;

                fade.StepFade(0.3f, new[] { litRenderer });
                Assert.That(fade.GetAlpha(litRenderer), Is.EqualTo(CameraOccluderFade.OccludedAlpha).Within(1e-3f));
                Assert.That(litRenderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.On), "Non-Echo occluders must never pop to ShadowsOnly.");
                Assert.That(litRenderer.sharedMaterial, Is.Not.EqualTo(litMat), "Non-Echo occluders should swap to translucent clone while faded.");

                fade.StepFade(0.3f, System.Array.Empty<Renderer>());
                Assert.That(litRenderer.sharedMaterial, Is.EqualTo(litMat), "Original shared material must restore when clear.");
            }
        }
    }
}
