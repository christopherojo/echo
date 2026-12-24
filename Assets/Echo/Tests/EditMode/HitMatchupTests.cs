using Echo.Combat;
using Echo.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Unit tests for Issue 16 (D26 + D48): combat payload, charged shield cracking, HitMatchup rules and enemy config tuning.</summary>
    public class HitMatchupTests
    {
        const float Dt = 1f / 240f;
        static readonly Vector2 North = Vector2.up;
        static readonly Vector2 FrontBlow = Vector2.down;
        static readonly Vector2 SideBlow = Vector2.right;

        ComboConfig _comboConfig;
        MeleeEnemyConfig _enemyConfig;
        ShieldConfig _shieldConfig;

        [SetUp]
        public void SetUp()
        {
            _comboConfig = ScriptableObject.CreateInstance<ComboConfig>();
            _enemyConfig = ScriptableObject.CreateInstance<MeleeEnemyConfig>();
            _shieldConfig = ScriptableObject.CreateInstance<ShieldConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_comboConfig);
            Object.DestroyImmediate(_enemyConfig);
            Object.DestroyImmediate(_shieldConfig);
        }

        static ComboInput In(bool light = false, bool heavy = false, bool heavyHeld = false, bool grounded = true) =>
            new ComboInput(light, heavy, grounded, false, 0f, Vector2.zero, North, Vector2.zero, heavyHeld);

        // ---- Combat payload: ComboState.HitboxChargeLevel & HitInfo helpers -----------------------------------------------

        [Test]
        public void ComboState_HitboxChargeLevel_MatchesChargeReachedOnGroundHeavy()
        {
            var combo = new ComboState(_comboConfig);
            combo.Tick(Dt, In(heavy: true, heavyHeld: true));
            for (float t = 0f; t < _comboConfig.ChargeLevelTimes[1] + 0.05f; t += Dt)
            {
                combo.Tick(Dt, In(heavyHeld: true));
            }

            combo.Tick(Dt, In(heavyHeld: false));
            int observedLevel = -1;
            for (int i = 0; i < 2000 && combo.IsAttacking; i++)
            {
                combo.Tick(Dt, In());
                if (combo.HitboxLiveThisTick)
                {
                    observedLevel = combo.HitboxChargeLevel;
                }
            }

            Assert.That(observedLevel, Is.EqualTo(2));
        }

        [Test]
        public void ComboState_HitboxChargeLevel_IsZeroForLightAndTapHeavy()
        {
            var combo = new ComboState(_comboConfig);
            combo.Tick(Dt, In(light: true));
            int lightLevel = -1;
            for (int i = 0; i < 1000 && combo.IsAttacking; i++)
            {
                combo.Tick(Dt, In());
                if (combo.HitboxLiveThisTick)
                {
                    lightLevel = combo.HitboxChargeLevel;
                }
            }

            Assert.That(lightLevel, Is.EqualTo(0));

            combo.Tick(Dt, In(heavy: true, heavyHeld: false));
            int tapLevel = -1;
            for (int i = 0; i < 1000 && combo.IsAttacking; i++)
            {
                combo.Tick(Dt, In());
                if (combo.HitboxLiveThisTick)
                {
                    tapLevel = combo.HitboxChargeLevel;
                }
            }

            Assert.That(tapLevel, Is.EqualTo(0));
        }

        [Test]
        public void HitInfo_ExposesChargeLevelIsEchoAndMoveHelpers_WithoutChangingIsHeavy()
        {
            var lv2Heavy = new HitInfo(30f, AttackKind.Heavy, -1, Vector3.forward, 0.06f, chargeLevel: 2);
            var tapHeavy = new HitInfo(15f, AttackKind.Heavy, -1, Vector3.forward, 0.06f, chargeLevel: 0);
            var aerial = new HitInfo(10f, AttackKind.Aerial, -1, Vector3.forward, 0.04f);
            var dash = new HitInfo(10f, AttackKind.Dash, -1, Vector3.forward, 0.04f);
            var lunge = new HitInfo(18f, AttackKind.DashHeavy, -1, Vector3.forward, 0.06f);
            var echoLight = new HitInfo(7f, AttackKind.Light, 0, Vector3.forward, 0.04f, isEcho: true);

            Assert.That(lv2Heavy.IsHeavy, Is.True);
            Assert.That(lv2Heavy.IsChargedHeavy, Is.True);
            Assert.That(lv2Heavy.ChargeLevel, Is.EqualTo(2));
            Assert.That(lv2Heavy.IsEcho, Is.False);

            Assert.That(tapHeavy.IsHeavy, Is.True);
            Assert.That(tapHeavy.IsChargedHeavy, Is.False);

            Assert.That(aerial.IsAerialSlash, Is.True);
            Assert.That(aerial.IsHeavy, Is.False);
            Assert.That(dash.IsDashSlash, Is.True);
            Assert.That(dash.IsHeavy, Is.False);
            Assert.That(lunge.IsRollingLunge, Is.True);
            Assert.That(lunge.IsHeavy, Is.True);

            Assert.That(echoLight.IsEcho, Is.True);
            Assert.That(echoLight.ChargeLevel, Is.EqualTo(0));
        }

        // ---- ShieldGuard: Lv2 Charged Heavy 2-crack -----------------------------------------------------------------------

        [Test]
        public void ShieldGuard_Lv2ChargedHeavy_AddsTwoCracks_AndOneMoreHeavyBreaksIt()
        {
            _shieldConfig.HeaviesToBreak = 3;
            var guard = new ShieldGuard(_shieldConfig);

            Assert.That(guard.Take(North, FrontBlow, heavyPower: 2), Is.EqualTo(GuardResult.Cracked));
            Assert.That(guard.Cracks, Is.EqualTo(2));
            Assert.That(guard.IsBroken, Is.False);

            Assert.That(guard.Take(North, FrontBlow, heavyPower: 1), Is.EqualTo(GuardResult.Broken));
            Assert.That(guard.IsBroken, Is.True);
        }

        // ---- HitMatchup: all 6 rules + D48 safety -------------------------------------------------------------------------

        [Test]
        public void HitMatchup_AerialSlash_AppliesBonusAndKnockdown()
        {
            _enemyConfig.AerialBonusDamage = 1.6f;
            _enemyConfig.AerialKnocksDown = true;

            var aerial = new HitInfo(10f, AttackKind.Aerial, -1, Vector3.back, 0f);
            HitMatchupResult res = HitMatchup.Evaluate(aerial, _enemyConfig, new HitMatchupContext(North, FrontBlow));

            Assert.That(res.DamageMultiplier, Is.EqualTo(1.6f).Within(1e-4f));
            Assert.That(res.ForcesInterrupt, Is.True);
            Assert.That(res.LongStagger, Is.True);
            Assert.That(res.CueLabel, Is.EqualTo("AIR CUT!"));

            var heavy = new HitInfo(18f, AttackKind.Heavy, -1, Vector3.back, 0f);
            HitMatchupResult heavyRes = HitMatchup.Evaluate(heavy, _enemyConfig, new HitMatchupContext(North, FrontBlow));
            Assert.That(heavyRes.DamageMultiplier, Is.EqualTo(1f));
            Assert.That(heavyRes.CueLabel, Is.Null);
        }

        [Test]
        public void HitMatchup_DashSlash_AppliesOnFlankOrTelegraph_NotOnFrontNeutralOrHeavy()
        {
            _enemyConfig.FlankDashBonus = 1.7f;
            _enemyConfig.DashInterruptsTelegraph = true;

            var dash = new HitInfo(10f, AttackKind.Dash, -1, Vector3.right, 0f);
            HitMatchupResult flankRes = HitMatchup.Evaluate(dash, _enemyConfig, new HitMatchupContext(North, SideBlow));
            Assert.That(flankRes.DamageMultiplier, Is.EqualTo(1.7f).Within(1e-4f));
            Assert.That(flankRes.ForcesInterrupt, Is.True);
            Assert.That(flankRes.CueLabel, Is.EqualTo("FLANK!"));

            HitMatchupResult frontNeutral = HitMatchup.Evaluate(dash, _enemyConfig, new HitMatchupContext(North, FrontBlow));
            Assert.That(frontNeutral.DamageMultiplier, Is.EqualTo(1f));
            Assert.That(frontNeutral.ForcesInterrupt, Is.False);

            HitMatchupResult frontWindup = HitMatchup.Evaluate(dash, _enemyConfig, new HitMatchupContext(North, FrontBlow, isWindupOrAiming: true));
            Assert.That(frontWindup.DamageMultiplier, Is.EqualTo(1.7f).Within(1e-4f));
            Assert.That(frontWindup.ForcesInterrupt, Is.True);

            var sideHeavy = new HitInfo(10f, AttackKind.Heavy, -1, Vector3.right, 0f);
            HitMatchupResult heavyRes = HitMatchup.Evaluate(sideHeavy, _enemyConfig, new HitMatchupContext(North, SideBlow));
            Assert.That(heavyRes.DamageMultiplier, Is.EqualTo(1f), "Flank bonus is on Dash Slash, not Heavy.");
        }

        [Test]
        public void HitMatchup_RollingLunge_PiercesGuardAndAppliesBonus()
        {
            _enemyConfig.LungePierceBonus = 1.5f;
            _enemyConfig.LungeBreaksGuard = true;

            var lunge = new HitInfo(18f, AttackKind.DashHeavy, -1, Vector3.back, 0f);
            HitMatchupResult res = HitMatchup.Evaluate(lunge, _enemyConfig, new HitMatchupContext(North, FrontBlow, hasFrontGuard: true));

            Assert.That(res.DamageMultiplier, Is.EqualTo(1.5f).Within(1e-4f));
            Assert.That(res.PiercesFrontGuard, Is.True);
            Assert.That(res.ForcesInterrupt, Is.True);
            Assert.That(res.LongStagger, Is.True);
            Assert.That(res.CueLabel, Is.EqualTo("PIERCE!"));
        }

        [Test]
        public void HitMatchup_Lv2ChargedHeavy_BreaksShellAndAppliesBonus_NotOnTapOrLv1()
        {
            _enemyConfig.ChargedArmorBreak = true;
            _enemyConfig.ChargedBonusDamage = 1.4f;

            var lv2 = new HitInfo(25f, AttackKind.Heavy, -1, Vector3.back, 0f, chargeLevel: 2);
            HitMatchupResult res = HitMatchup.Evaluate(lv2, _enemyConfig, new HitMatchupContext(North, FrontBlow));
            Assert.That(res.BreaksShell, Is.True);
            Assert.That(res.DamageMultiplier, Is.EqualTo(1.4f).Within(1e-4f));
            Assert.That(res.ForcesInterrupt, Is.True);
            Assert.That(res.CueLabel, Is.EqualTo("CRUSH!"));

            var lv1 = new HitInfo(20f, AttackKind.Heavy, -1, Vector3.back, 0f, chargeLevel: 1);
            HitMatchupResult lv1Res = HitMatchup.Evaluate(lv1, _enemyConfig, new HitMatchupContext(North, FrontBlow));
            Assert.That(lv1Res.BreaksShell, Is.False);
            Assert.That(lv1Res.DamageMultiplier, Is.EqualTo(1f));
        }

        [Test]
        public void HitMatchup_PlungingSmash_OnlyTriggersWhenOpen_AndNeverPiercesGuards_D48()
        {
            _enemyConfig.OpenSmashBonus = 2.2f;
            _enemyConfig.LungeBreaksGuard = true;
            _enemyConfig.AerialKnocksDown = true;

            var plunge = new HitInfo(18f, AttackKind.AerialHeavy, -1, Vector3.back, 0f);

            HitMatchupResult closed = HitMatchup.Evaluate(plunge, _enemyConfig, new HitMatchupContext(North, FrontBlow, isOpen: false, hasFrontGuard: true));
            Assert.That(closed.DamageMultiplier, Is.EqualTo(1f), "D48: no smash bonus while neutral/closed.");
            Assert.That(closed.PiercesFrontGuard, Is.False, "D48: Plunging Smash NEVER bypasses guards.");
            Assert.That(closed.CueLabel, Is.Null);

            HitMatchupResult open = HitMatchup.Evaluate(plunge, _enemyConfig, new HitMatchupContext(North, FrontBlow, isOpen: true));
            Assert.That(open.DamageMultiplier, Is.EqualTo(2.2f).Within(1e-4f));
            Assert.That(open.PiercesFrontGuard, Is.False);
            Assert.That(open.CueLabel, Is.EqualTo("SMASH!"));

            HitMatchupResult lurking = HitMatchup.Evaluate(plunge, _enemyConfig, new HitMatchupContext(North, FrontBlow, isLurkingUnroused: true));
            Assert.That(lurking.DamageMultiplier, Is.EqualTo(2.2f).Within(1e-4f));
            Assert.That(lurking.CueLabel, Is.EqualTo("SMASH!"));
        }

        [Test]
        public void HitMatchup_EchoCrossfire_TriggersEchoBreak()
        {
            var echoHit = new HitInfo(10f, AttackKind.Light, 0, Vector3.back, 0f, isEcho: true);
            HitMatchupResult res = HitMatchup.Evaluate(echoHit, _enemyConfig, new HitMatchupContext(North, FrontBlow, isEchoCrossfire: true));

            Assert.That(res.TriggeredEchoBreak, Is.True);
            Assert.That(res.DamageMultiplier, Is.EqualTo(1.5f).Within(1e-4f));
            Assert.That(res.ForcesInterrupt, Is.True);
            Assert.That(res.LongStagger, Is.True);
            Assert.That(res.CueLabel, Is.EqualTo("ECHO BREAK!"));

            HitMatchupResult single = HitMatchup.Evaluate(echoHit, _enemyConfig, new HitMatchupContext(North, FrontBlow, isEchoCrossfire: false));
            Assert.That(single.TriggeredEchoBreak, Is.False);
            Assert.That(single.DamageMultiplier, Is.EqualTo(1f));
        }

        // ---- Enemy config assets keep tuned values and Lunger stays neutral -----------------------------------------------

        [Test]
        public void EnemyConfigAssets_HaveExpectedMoveMatchupTuning()
        {
            EnemyConfig Load(string name) => AssetDatabase.LoadAssetAtPath<EnemyConfig>($"Assets/Echo/Config/{name}.asset");

            EnemyConfig lunger = Load("Lunger");
            Assert.That(lunger.AerialBonusDamage, Is.EqualTo(1f));
            Assert.That(lunger.FlankDashBonus, Is.EqualTo(1f));
            Assert.That(lunger.LungePierceBonus, Is.EqualTo(1f));
            Assert.That(lunger.ChargedBonusDamage, Is.EqualTo(1f));
            Assert.That(lunger.OpenSmashBonus, Is.EqualTo(1f));
            Assert.That(lunger.EchoCrossfireWindow, Is.EqualTo(1.2f).Within(1e-4f));
            Assert.That(lunger.EchoCrossfireMultiplier, Is.EqualTo(1.5f).Within(1e-4f));

            var snuffwing = (MeleeEnemyConfig)Load("Snuffwing");
            Assert.That(snuffwing.HoverHeight, Is.EqualTo(1.9f).Within(1e-4f));
            Assert.That(snuffwing.AerialBonusDamage, Is.EqualTo(1.8f).Within(1e-4f));
            Assert.That(Load("Leafwing").AerialBonusDamage, Is.EqualTo(2.2f).Within(1e-4f));
            Assert.That(Load("PanSkate").AerialBonusDamage, Is.EqualTo(1.6f).Within(1e-4f));
            Assert.That(Load("PanSkate").AerialKnocksDown, Is.True);
            Assert.That(Load("Stumplash").AerialBonusDamage, Is.EqualTo(1.5f).Within(1e-4f));

            Assert.That(Load("Spitter").FlankDashBonus, Is.EqualTo(1.5f).Within(1e-4f));
            Assert.That(Load("Ramkin").FlankDashBonus, Is.EqualTo(1.7f).Within(1e-4f));
            Assert.That(Load("Ramkin").DashInterruptsTelegraph, Is.True);
            Assert.That(Load("Cinderfin").FlankDashBonus, Is.EqualTo(1.6f).Within(1e-4f));
            Assert.That(Load("Wakeblade").FlankDashBonus, Is.EqualTo(1.6f).Within(1e-4f));
            Assert.That(Load("Tollbell").FlankDashBonus, Is.EqualTo(1.6f).Within(1e-4f));
            Assert.That(Load("Tollbell").DashInterruptsTelegraph, Is.True);

            Assert.That(Load("Wayguard").LungePierceBonus, Is.EqualTo(1.5f).Within(1e-4f));
            Assert.That(Load("Wayguard").LungeBreaksGuard, Is.True);
            Assert.That(Load("Wayguard").ChargedBonusDamage, Is.EqualTo(1.25f).Within(1e-4f));
            Assert.That(Load("Raker").LungePierceBonus, Is.EqualTo(1.45f).Within(1e-4f));
            Assert.That(Load("Raker").ChargedBonusDamage, Is.EqualTo(1.25f).Within(1e-4f));
            Assert.That(Load("Hookhand").LungePierceBonus, Is.EqualTo(1.45f).Within(1e-4f));
            Assert.That(Load("Hookhand").LungeBreaksGuard, Is.True);
            Assert.That(Load("Rimebell").LungePierceBonus, Is.EqualTo(1.55f).Within(1e-4f));
            Assert.That(Load("Rimebell").OpenSmashBonus, Is.EqualTo(2.2f).Within(1e-4f));

            Assert.That(Load("QuayCrab").ChargedArmorBreak, Is.True);
            Assert.That(Load("QuayCrab").OpenSmashBonus, Is.EqualTo(1.6f).Within(1e-4f));
            Assert.That(Load("Falselight").ChargedBonusDamage, Is.EqualTo(1.4f).Within(1e-4f));
            Assert.That(Load("Falselight").OpenSmashBonus, Is.EqualTo(1.6f).Within(1e-4f));
            Assert.That(Load("Stumplash").ChargedBonusDamage, Is.EqualTo(1.25f).Within(1e-4f));
            Assert.That(Load("Stumplash").OpenSmashBonus, Is.EqualTo(1.8f).Within(1e-4f));
            Assert.That(Load("Slagtoad").OpenSmashBonus, Is.EqualTo(1.6f).Within(1e-4f));
        }
    }
}
