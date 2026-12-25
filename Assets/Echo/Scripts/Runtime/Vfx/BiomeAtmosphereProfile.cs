using System;
using UnityEngine;

namespace Echo.Vfx
{
    /// <summary>High-level atmospheric signature for each campaign biome.</summary>
    public enum AtmosphereKind
    {
        BlossomAndMemory,
        SeaSprayAndStraw,
        SaltGlint,
        SnowCrystals,
        ForgeEmbers,
        FireflyMotes,
        ForestPollen,
        NeutralMotes,
    }

    /// <summary>Procedural billboard silhouette generated at runtime for living-air particles.</summary>
    public enum AtmosphereParticleShape
    {
        SoftDot,
        Petal,
        Diamond,
    }

    /// <summary>Immutable configuration for one particle layer of a biome's living-air rig.</summary>
    public readonly struct AtmosphereLayerSpec
    {
        public readonly string Name;
        public readonly AtmosphereParticleShape Shape;
        public readonly Color ColorMin;
        public readonly Color ColorMax;
        public readonly float SizeMin;
        public readonly float SizeMax;
        public readonly float LifetimeMin;
        public readonly float LifetimeMax;
        public readonly float RateOverTime;
        public readonly int MaxParticles;
        public readonly Vector3 VelocityMin;
        public readonly Vector3 VelocityMax;
        public readonly Vector3 SpawnBoxSize;
        public readonly Vector3 SpawnOffset;
        public readonly float GravityModifier;
        public readonly float NoiseStrength;
        public readonly float NoiseFrequency;
        public readonly float SpinSpeed;
        public readonly float AlphaPeak;
        public readonly bool Twinkle;

        public AtmosphereLayerSpec(
            string name,
            AtmosphereParticleShape shape,
            Color colorMin,
            Color colorMax,
            float sizeMin,
            float sizeMax,
            float lifetimeMin,
            float lifetimeMax,
            float rateOverTime,
            int maxParticles,
            Vector3 velocityMin,
            Vector3 velocityMax,
            Vector3 spawnBoxSize,
            Vector3 spawnOffset,
            float gravityModifier,
            float noiseStrength,
            float noiseFrequency,
            float spinSpeed,
            float alphaPeak,
            bool twinkle)
        {
            Name = name;
            Shape = shape;
            ColorMin = colorMin;
            ColorMax = colorMax;
            SizeMin = sizeMin;
            SizeMax = sizeMax;
            LifetimeMin = lifetimeMin;
            LifetimeMax = lifetimeMax;
            RateOverTime = rateOverTime;
            MaxParticles = maxParticles;
            VelocityMin = velocityMin;
            VelocityMax = velocityMax;
            SpawnBoxSize = spawnBoxSize;
            SpawnOffset = spawnOffset;
            GravityModifier = gravityModifier;
            NoiseStrength = noiseStrength;
            NoiseFrequency = noiseFrequency;
            SpinSpeed = spinSpeed;
            AlphaPeak = Mathf.Clamp01(alphaPeak);
            Twinkle = twinkle;
        }
    }

    /// <summary>
    /// Pure-C# mapping from campaign scene name to a distinctive *Hob* / *Hyper Light Drifter* / *Hades*
    /// atmospheric living-air particle signature (kept within 35–65 active particles total per biome).
    /// </summary>
    public sealed class BiomeAtmosphereProfile
    {
        public const int MinBudgetParticles = 35;
        public const int MaxBudgetParticles = 65;

        public static readonly string[] CampaignSceneNames =
        {
            "Awakening",
            "WarFront",
            "SaltPans",
            "Highmarch",
            "BuriedPass",
            "Ashforge",
            "Fenlight",
            "Greenwood",
            "LostValley",
            "OldCapital",
            "TideLock",
        };

        public string BiomeKey { get; }
        public AtmosphereKind Kind { get; }
        public AtmosphereLayerSpec Primary { get; }
        public AtmosphereLayerSpec Secondary { get; }
        public int TotalMaxParticles => Primary.MaxParticles + Secondary.MaxParticles;

        BiomeAtmosphereProfile(string biomeKey, AtmosphereKind kind, AtmosphereLayerSpec primary, AtmosphereLayerSpec secondary)
        {
            BiomeKey = biomeKey;
            Kind = kind;
            Primary = primary;
            Secondary = secondary;
        }

        /// <summary>Returns the atmospheric particle profile for <paramref name="sceneName"/> (case-insensitive).</summary>
        public static BiomeAtmosphereProfile ForScene(string sceneName)
        {
            string key = string.IsNullOrWhiteSpace(sceneName) ? string.Empty : sceneName.Trim();

            if (EqualsIgnoreCase(key, "Awakening"))
            {
                return new BiomeAtmosphereProfile(
                    "Awakening",
                    AtmosphereKind.BlossomAndMemory,
                    new AtmosphereLayerSpec(
                        "Pear Blossom Petals",
                        AtmosphereParticleShape.Petal,
                        new Color(0.99f, 0.76f, 0.85f, 1f),
                        new Color(1.00f, 0.96f, 0.93f, 1f),
                        sizeMin: 0.14f, sizeMax: 0.25f,
                        lifetimeMin: 5.5f, lifetimeMax: 8.5f,
                        rateOverTime: 5.2f, maxParticles: 36,
                        velocityMin: new Vector3(0.55f, -0.78f, 0.10f),
                        velocityMax: new Vector3(1.25f, -0.35f, 0.65f),
                        spawnBoxSize: new Vector3(24f, 6f, 20f),
                        spawnOffset: new Vector3(-3f, 5.2f, -1f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.45f, noiseFrequency: 0.35f,
                        spinSpeed: 1.4f, alphaPeak: 0.88f, twinkle: false),
                    new AtmosphereLayerSpec(
                        "Pale Violet Memory Motes",
                        AtmosphereParticleShape.SoftDot,
                        new Color(0.75f, 0.60f, 1.00f, 1f),
                        new Color(0.94f, 0.86f, 1.00f, 1f),
                        sizeMin: 0.10f, sizeMax: 0.20f,
                        lifetimeMin: 4.0f, lifetimeMax: 6.5f,
                        rateOverTime: 3.0f, maxParticles: 16,
                        velocityMin: new Vector3(-0.22f, 0.22f, -0.22f),
                        velocityMax: new Vector3(0.26f, 0.62f, 0.26f),
                        spawnBoxSize: new Vector3(22f, 4.5f, 18f),
                        spawnOffset: new Vector3(0f, 1.8f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.30f, noiseFrequency: 0.55f,
                        spinSpeed: 0f, alphaPeak: 0.58f, twinkle: true));
            }

            if (EqualsIgnoreCase(key, "WarFront"))
            {
                return new BiomeAtmosphereProfile(
                    "WarFront",
                    AtmosphereKind.SeaSprayAndStraw,
                    new AtmosphereLayerSpec(
                        "Golden Straw And Ash",
                        AtmosphereParticleShape.Petal,
                        new Color(0.97f, 0.82f, 0.46f, 1f),
                        new Color(0.72f, 0.66f, 0.60f, 1f),
                        sizeMin: 0.12f, sizeMax: 0.24f,
                        lifetimeMin: 3.6f, lifetimeMax: 6.0f,
                        rateOverTime: 6.0f, maxParticles: 30,
                        velocityMin: new Vector3(1.65f, -0.45f, 0.25f),
                        velocityMax: new Vector3(2.90f, 0.15f, 0.95f),
                        spawnBoxSize: new Vector3(24f, 5.5f, 20f),
                        spawnOffset: new Vector3(-5f, 2.8f, -1f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.42f, noiseFrequency: 0.42f,
                        spinSpeed: 1.9f, alphaPeak: 0.72f, twinkle: false),
                    new AtmosphereLayerSpec(
                        "Sunlit Sea Spray",
                        AtmosphereParticleShape.SoftDot,
                        new Color(0.84f, 0.93f, 0.98f, 1f),
                        new Color(1.00f, 0.97f, 0.88f, 1f),
                        sizeMin: 0.22f, sizeMax: 0.42f,
                        lifetimeMin: 3.8f, lifetimeMax: 5.8f,
                        rateOverTime: 4.0f, maxParticles: 20,
                        velocityMin: new Vector3(1.10f, 0.08f, -0.15f),
                        velocityMax: new Vector3(2.15f, 0.42f, 0.45f),
                        spawnBoxSize: new Vector3(26f, 4.5f, 22f),
                        spawnOffset: new Vector3(-4f, 1.9f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.25f, noiseFrequency: 0.28f,
                        spinSpeed: 0f, alphaPeak: 0.30f, twinkle: false));
            }

            if (EqualsIgnoreCase(key, "TideLock"))
            {
                return new BiomeAtmosphereProfile(
                    "TideLock",
                    AtmosphereKind.SeaSprayAndStraw,
                    new AtmosphereLayerSpec(
                        "Coastal Sea Spray Mist",
                        AtmosphereParticleShape.SoftDot,
                        new Color(0.70f, 0.90f, 0.98f, 1f),
                        new Color(0.95f, 0.99f, 1.00f, 1f),
                        sizeMin: 0.18f, sizeMax: 0.38f,
                        lifetimeMin: 3.4f, lifetimeMax: 5.4f,
                        rateOverTime: 6.8f, maxParticles: 32,
                        velocityMin: new Vector3(1.40f, 0.05f, -0.85f),
                        velocityMax: new Vector3(2.55f, 0.45f, -0.15f),
                        spawnBoxSize: new Vector3(26f, 5.0f, 20f),
                        spawnOffset: new Vector3(-4f, 2.0f, 1f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.32f, noiseFrequency: 0.36f,
                        spinSpeed: 0f, alphaPeak: 0.38f, twinkle: true),
                    new AtmosphereLayerSpec(
                        "Drifting Sea Straw",
                        AtmosphereParticleShape.Petal,
                        new Color(0.95f, 0.89f, 0.70f, 1f),
                        new Color(0.82f, 0.93f, 0.97f, 1f),
                        sizeMin: 0.11f, sizeMax: 0.20f,
                        lifetimeMin: 4.0f, lifetimeMax: 6.2f,
                        rateOverTime: 3.6f, maxParticles: 18,
                        velocityMin: new Vector3(1.25f, -0.55f, -0.60f),
                        velocityMax: new Vector3(2.20f, -0.12f, -0.10f),
                        spawnBoxSize: new Vector3(24f, 5.5f, 20f),
                        spawnOffset: new Vector3(-3f, 4.0f, 1f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.40f, noiseFrequency: 0.40f,
                        spinSpeed: 1.7f, alphaPeak: 0.68f, twinkle: false));
            }

            if (EqualsIgnoreCase(key, "SaltPans"))
            {
                return new BiomeAtmosphereProfile(
                    "SaltPans",
                    AtmosphereKind.SaltGlint,
                    new AtmosphereLayerSpec(
                        "Crystalline Salt Glints",
                        AtmosphereParticleShape.Diamond,
                        new Color(0.93f, 0.98f, 1.00f, 1f),
                        new Color(0.76f, 0.95f, 0.96f, 1f),
                        sizeMin: 0.10f, sizeMax: 0.20f,
                        lifetimeMin: 3.0f, lifetimeMax: 5.2f,
                        rateOverTime: 7.4f, maxParticles: 34,
                        velocityMin: new Vector3(0.10f, 0.24f, -0.25f),
                        velocityMax: new Vector3(0.80f, 0.78f, 0.30f),
                        spawnBoxSize: new Vector3(26f, 3.8f, 22f),
                        spawnOffset: new Vector3(0f, 1.1f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.24f, noiseFrequency: 0.62f,
                        spinSpeed: 0.9f, alphaPeak: 0.78f, twinkle: true),
                    new AtmosphereLayerSpec(
                        "Sun Haze Shimmer",
                        AtmosphereParticleShape.SoftDot,
                        new Color(1.00f, 0.96f, 0.86f, 1f),
                        new Color(0.86f, 0.97f, 1.00f, 1f),
                        sizeMin: 0.18f, sizeMax: 0.34f,
                        lifetimeMin: 3.8f, lifetimeMax: 6.0f,
                        rateOverTime: 2.8f, maxParticles: 14,
                        velocityMin: new Vector3(-0.15f, 0.15f, -0.15f),
                        velocityMax: new Vector3(0.45f, 0.48f, 0.20f),
                        spawnBoxSize: new Vector3(24f, 4.2f, 20f),
                        spawnOffset: new Vector3(0f, 1.5f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.20f, noiseFrequency: 0.35f,
                        spinSpeed: 0f, alphaPeak: 0.34f, twinkle: true));
            }

            if (EqualsIgnoreCase(key, "Highmarch"))
            {
                return new BiomeAtmosphereProfile(
                    "Highmarch",
                    AtmosphereKind.SnowCrystals,
                    new AtmosphereLayerSpec(
                        "Mountain Snow Crystals",
                        AtmosphereParticleShape.Diamond,
                        new Color(0.94f, 0.98f, 1.00f, 1f),
                        new Color(0.76f, 0.87f, 0.99f, 1f),
                        sizeMin: 0.11f, sizeMax: 0.22f,
                        lifetimeMin: 3.4f, lifetimeMax: 5.0f,
                        rateOverTime: 9.8f, maxParticles: 42,
                        velocityMin: new Vector3(2.80f, -1.85f, 0.55f),
                        velocityMax: new Vector3(4.30f, -1.10f, 1.35f),
                        spawnBoxSize: new Vector3(26f, 7.0f, 22f),
                        spawnOffset: new Vector3(-6f, 5.2f, -2f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.48f, noiseFrequency: 0.45f,
                        spinSpeed: 2.2f, alphaPeak: 0.86f, twinkle: false),
                    new AtmosphereLayerSpec(
                        "Ridge Frost Spindrift",
                        AtmosphereParticleShape.SoftDot,
                        new Color(0.85f, 0.93f, 1.00f, 1f),
                        new Color(1.00f, 1.00f, 1.00f, 1f),
                        sizeMin: 0.08f, sizeMax: 0.16f,
                        lifetimeMin: 2.8f, lifetimeMax: 4.4f,
                        rateOverTime: 5.2f, maxParticles: 20,
                        velocityMin: new Vector3(3.10f, -1.15f, 0.60f),
                        velocityMax: new Vector3(4.60f, -0.55f, 1.40f),
                        spawnBoxSize: new Vector3(26f, 5.5f, 20f),
                        spawnOffset: new Vector3(-6f, 3.6f, -2f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.35f, noiseFrequency: 0.55f,
                        spinSpeed: 0f, alphaPeak: 0.55f, twinkle: true));
            }

            if (EqualsIgnoreCase(key, "BuriedPass"))
            {
                return new BiomeAtmosphereProfile(
                    "BuriedPass",
                    AtmosphereKind.SnowCrystals,
                    new AtmosphereLayerSpec(
                        "Gorge Snow Crystals",
                        AtmosphereParticleShape.Diamond,
                        new Color(0.83f, 0.89f, 0.96f, 1f),
                        new Color(0.68f, 0.78f, 0.90f, 1f),
                        sizeMin: 0.11f, sizeMax: 0.21f,
                        lifetimeMin: 3.8f, lifetimeMax: 5.8f,
                        rateOverTime: 7.4f, maxParticles: 36,
                        velocityMin: new Vector3(1.55f, -1.65f, -0.55f),
                        velocityMax: new Vector3(2.65f, -0.92f, 0.35f),
                        spawnBoxSize: new Vector3(24f, 6.5f, 20f),
                        spawnOffset: new Vector3(-3.5f, 4.8f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.38f, noiseFrequency: 0.38f,
                        spinSpeed: 1.5f, alphaPeak: 0.80f, twinkle: false),
                    new AtmosphereLayerSpec(
                        "Slate Chill Motes",
                        AtmosphereParticleShape.SoftDot,
                        new Color(0.70f, 0.80f, 0.92f, 1f),
                        new Color(0.88f, 0.93f, 0.98f, 1f),
                        sizeMin: 0.14f, sizeMax: 0.26f,
                        lifetimeMin: 4.0f, lifetimeMax: 6.2f,
                        rateOverTime: 3.6f, maxParticles: 18,
                        velocityMin: new Vector3(0.95f, -0.75f, -0.35f),
                        velocityMax: new Vector3(1.85f, -0.25f, 0.25f),
                        spawnBoxSize: new Vector3(24f, 5.0f, 20f),
                        spawnOffset: new Vector3(-2.5f, 2.8f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.28f, noiseFrequency: 0.42f,
                        spinSpeed: 0f, alphaPeak: 0.44f, twinkle: true));
            }

            if (EqualsIgnoreCase(key, "Ashforge"))
            {
                return new BiomeAtmosphereProfile(
                    "Ashforge",
                    AtmosphereKind.ForgeEmbers,
                    new AtmosphereLayerSpec(
                        "Rising Forge Embers",
                        AtmosphereParticleShape.SoftDot,
                        new Color(1.00f, 0.48f, 0.12f, 1f),
                        new Color(1.00f, 0.84f, 0.30f, 1f),
                        sizeMin: 0.09f, sizeMax: 0.19f,
                        lifetimeMin: 2.6f, lifetimeMax: 4.6f,
                        rateOverTime: 9.8f, maxParticles: 38,
                        velocityMin: new Vector3(-0.45f, 1.35f, -0.40f),
                        velocityMax: new Vector3(0.65f, 2.85f, 0.60f),
                        spawnBoxSize: new Vector3(24f, 3.0f, 20f),
                        spawnOffset: new Vector3(0f, 0.4f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.65f, noiseFrequency: 0.65f,
                        spinSpeed: 0f, alphaPeak: 0.94f, twinkle: true),
                    new AtmosphereLayerSpec(
                        "Drifting Kiln Soot",
                        AtmosphereParticleShape.Petal,
                        new Color(0.38f, 0.32f, 0.30f, 1f),
                        new Color(0.62f, 0.42f, 0.32f, 1f),
                        sizeMin: 0.11f, sizeMax: 0.20f,
                        lifetimeMin: 4.2f, lifetimeMax: 6.5f,
                        rateOverTime: 4.2f, maxParticles: 22,
                        velocityMin: new Vector3(0.15f, 0.30f, -0.25f),
                        velocityMax: new Vector3(0.85f, 1.05f, 0.35f),
                        spawnBoxSize: new Vector3(24f, 4.5f, 20f),
                        spawnOffset: new Vector3(-1f, 1.2f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.42f, noiseFrequency: 0.38f,
                        spinSpeed: 1.3f, alphaPeak: 0.56f, twinkle: false));
            }

            if (EqualsIgnoreCase(key, "Fenlight"))
            {
                return new BiomeAtmosphereProfile(
                    "Fenlight",
                    AtmosphereKind.FireflyMotes,
                    new AtmosphereLayerSpec(
                        "Amber Jade Fireflies",
                        AtmosphereParticleShape.SoftDot,
                        new Color(1.00f, 0.78f, 0.28f, 1f),
                        new Color(0.46f, 0.98f, 0.68f, 1f),
                        sizeMin: 0.12f, sizeMax: 0.24f,
                        lifetimeMin: 4.4f, lifetimeMax: 7.4f,
                        rateOverTime: 5.4f, maxParticles: 32,
                        velocityMin: new Vector3(-0.38f, -0.14f, -0.38f),
                        velocityMax: new Vector3(0.38f, 0.46f, 0.38f),
                        spawnBoxSize: new Vector3(24f, 3.6f, 20f),
                        spawnOffset: new Vector3(0f, 1.4f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.60f, noiseFrequency: 0.72f,
                        spinSpeed: 0f, alphaPeak: 0.92f, twinkle: true),
                    new AtmosphereLayerSpec(
                        "Jade Marsh Mist Motes",
                        AtmosphereParticleShape.SoftDot,
                        new Color(0.34f, 0.74f, 0.64f, 1f),
                        new Color(0.62f, 0.92f, 0.78f, 1f),
                        sizeMin: 0.22f, sizeMax: 0.40f,
                        lifetimeMin: 4.8f, lifetimeMax: 7.2f,
                        rateOverTime: 2.8f, maxParticles: 16,
                        velocityMin: new Vector3(-0.20f, 0.04f, -0.20f),
                        velocityMax: new Vector3(0.35f, 0.26f, 0.20f),
                        spawnBoxSize: new Vector3(26f, 2.8f, 22f),
                        spawnOffset: new Vector3(0f, 1.0f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.25f, noiseFrequency: 0.30f,
                        spinSpeed: 0f, alphaPeak: 0.28f, twinkle: true));
            }

            if (EqualsIgnoreCase(key, "Greenwood"))
            {
                return new BiomeAtmosphereProfile(
                    "Greenwood",
                    AtmosphereKind.ForestPollen,
                    new AtmosphereLayerSpec(
                        "Golden Forest Pollen",
                        AtmosphereParticleShape.SoftDot,
                        new Color(1.00f, 0.92f, 0.44f, 1f),
                        new Color(0.88f, 0.98f, 0.64f, 1f),
                        sizeMin: 0.09f, sizeMax: 0.18f,
                        lifetimeMin: 4.5f, lifetimeMax: 7.2f,
                        rateOverTime: 5.5f, maxParticles: 32,
                        velocityMin: new Vector3(-0.30f, 0.06f, -0.30f),
                        velocityMax: new Vector3(0.55f, 0.44f, 0.40f),
                        spawnBoxSize: new Vector3(24f, 4.8f, 20f),
                        spawnOffset: new Vector3(0f, 2.0f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.42f, noiseFrequency: 0.48f,
                        spinSpeed: 0f, alphaPeak: 0.72f, twinkle: true),
                    new AtmosphereLayerSpec(
                        "Drifting Cedar Needles",
                        AtmosphereParticleShape.Petal,
                        new Color(0.36f, 0.56f, 0.26f, 1f),
                        new Color(0.64f, 0.54f, 0.26f, 1f),
                        sizeMin: 0.12f, sizeMax: 0.22f,
                        lifetimeMin: 5.0f, lifetimeMax: 7.8f,
                        rateOverTime: 3.4f, maxParticles: 20,
                        velocityMin: new Vector3(0.35f, -0.72f, 0.05f),
                        velocityMax: new Vector3(1.10f, -0.34f, 0.45f),
                        spawnBoxSize: new Vector3(24f, 5.5f, 20f),
                        spawnOffset: new Vector3(-2.5f, 5.2f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.36f, noiseFrequency: 0.36f,
                        spinSpeed: 1.5f, alphaPeak: 0.78f, twinkle: false));
            }

            if (EqualsIgnoreCase(key, "LostValley"))
            {
                return new BiomeAtmosphereProfile(
                    "LostValley",
                    AtmosphereKind.BlossomAndMemory,
                    new AtmosphereLayerSpec(
                        "Valley Pear Petals",
                        AtmosphereParticleShape.Petal,
                        new Color(1.00f, 0.80f, 0.90f, 1f),
                        new Color(0.96f, 0.92f, 1.00f, 1f),
                        sizeMin: 0.13f, sizeMax: 0.24f,
                        lifetimeMin: 5.0f, lifetimeMax: 8.0f,
                        rateOverTime: 5.0f, maxParticles: 34,
                        velocityMin: new Vector3(0.45f, -0.72f, 0.08f),
                        velocityMax: new Vector3(1.15f, -0.32f, 0.55f),
                        spawnBoxSize: new Vector3(24f, 6f, 20f),
                        spawnOffset: new Vector3(-2.5f, 5.2f, -1f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.44f, noiseFrequency: 0.34f,
                        spinSpeed: 1.35f, alphaPeak: 0.84f, twinkle: false),
                    new AtmosphereLayerSpec(
                        "Unfinished Morning Motes",
                        AtmosphereParticleShape.SoftDot,
                        new Color(0.76f, 0.62f, 1.00f, 1f),
                        new Color(1.00f, 0.86f, 0.62f, 1f),
                        sizeMin: 0.10f, sizeMax: 0.19f,
                        lifetimeMin: 4.2f, lifetimeMax: 6.6f,
                        rateOverTime: 3.2f, maxParticles: 18,
                        velocityMin: new Vector3(-0.22f, 0.18f, -0.22f),
                        velocityMax: new Vector3(0.28f, 0.54f, 0.28f),
                        spawnBoxSize: new Vector3(24f, 4.5f, 20f),
                        spawnOffset: new Vector3(0f, 1.8f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.32f, noiseFrequency: 0.52f,
                        spinSpeed: 0f, alphaPeak: 0.62f, twinkle: true));
            }

            if (EqualsIgnoreCase(key, "OldCapital"))
            {
                return new BiomeAtmosphereProfile(
                    "OldCapital",
                    AtmosphereKind.FireflyMotes,
                    new AtmosphereLayerSpec(
                        "Lantern Gold Embers",
                        AtmosphereParticleShape.SoftDot,
                        new Color(1.00f, 0.82f, 0.40f, 1f),
                        new Color(1.00f, 0.94f, 0.72f, 1f),
                        sizeMin: 0.11f, sizeMax: 0.22f,
                        lifetimeMin: 4.2f, lifetimeMax: 7.0f,
                        rateOverTime: 5.2f, maxParticles: 32,
                        velocityMin: new Vector3(-0.30f, 0.18f, -0.30f),
                        velocityMax: new Vector3(0.35f, 0.68f, 0.35f),
                        spawnBoxSize: new Vector3(26f, 4.4f, 22f),
                        spawnOffset: new Vector3(0f, 1.4f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.46f, noiseFrequency: 0.58f,
                        spinSpeed: 0f, alphaPeak: 0.90f, twinkle: true),
                    new AtmosphereLayerSpec(
                        "Abyssal Violet Echoes",
                        AtmosphereParticleShape.Diamond,
                        new Color(0.62f, 0.44f, 0.98f, 1f),
                        new Color(0.88f, 0.74f, 1.00f, 1f),
                        sizeMin: 0.10f, sizeMax: 0.20f,
                        lifetimeMin: 4.6f, lifetimeMax: 7.2f,
                        rateOverTime: 3.4f, maxParticles: 22,
                        velocityMin: new Vector3(-0.24f, 0.06f, -0.24f),
                        velocityMax: new Vector3(0.24f, 0.42f, 0.24f),
                        spawnBoxSize: new Vector3(26f, 5.0f, 22f),
                        spawnOffset: new Vector3(0f, 2.0f, 0f),
                        gravityModifier: 0.0f,
                        noiseStrength: 0.34f, noiseFrequency: 0.44f,
                        spinSpeed: 0.85f, alphaPeak: 0.66f, twinkle: true));
            }

            return new BiomeAtmosphereProfile(
                "Neutral",
                AtmosphereKind.NeutralMotes,
                new AtmosphereLayerSpec(
                    "Ambient Dust Motes",
                    AtmosphereParticleShape.SoftDot,
                    new Color(0.95f, 0.93f, 0.88f, 1f),
                    new Color(0.84f, 0.88f, 0.94f, 1f),
                    sizeMin: 0.09f, sizeMax: 0.16f,
                    lifetimeMin: 4.5f, lifetimeMax: 7.0f,
                    rateOverTime: 4.2f, maxParticles: 24,
                    velocityMin: new Vector3(-0.25f, 0.05f, -0.25f),
                    velocityMax: new Vector3(0.35f, 0.35f, 0.25f),
                    spawnBoxSize: new Vector3(22f, 4.5f, 18f),
                    spawnOffset: new Vector3(0f, 2.0f, 0f),
                    gravityModifier: 0.0f,
                    noiseStrength: 0.28f, noiseFrequency: 0.38f,
                    spinSpeed: 0f, alphaPeak: 0.46f, twinkle: true),
                new AtmosphereLayerSpec(
                    "Fine Air Specks",
                    AtmosphereParticleShape.Diamond,
                    new Color(0.92f, 0.90f, 0.86f, 1f),
                    new Color(0.98f, 0.96f, 0.92f, 1f),
                    sizeMin: 0.07f, sizeMax: 0.12f,
                    lifetimeMin: 4.0f, lifetimeMax: 6.0f,
                    rateOverTime: 2.2f, maxParticles: 12,
                    velocityMin: new Vector3(0.05f, -0.22f, -0.15f),
                    velocityMax: new Vector3(0.42f, 0.15f, 0.15f),
                    spawnBoxSize: new Vector3(22f, 4.5f, 18f),
                    spawnOffset: new Vector3(0f, 2.4f, 0f),
                    gravityModifier: 0.0f,
                    noiseStrength: 0.20f, noiseFrequency: 0.40f,
                    spinSpeed: 0.7f, alphaPeak: 0.38f, twinkle: true));
        }

        static bool EqualsIgnoreCase(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }
    }
}
