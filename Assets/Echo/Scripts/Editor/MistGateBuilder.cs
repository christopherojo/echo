using Echo.Tutorial;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>The mist that shuts a way: the gardens', the orchard's and the mill court's in Awakening, and round every boss's ground after that.</summary>
    static class MistGateBuilder
    {
        /// <summary>A place's mist: its colours, and what hangs in it. Each place has one material, so a stage pays for one more at most.</summary>
        internal sealed class Look
        {
            internal string Name { get; }
            internal Color Deep { get; }
            internal Color Bright { get; }
            internal Color Thread { get; }
            internal Color Mote { get; }
            internal Color OtherMote { get; }
            internal float Size { get; }

            /// <summary>How fast the motes go up, or down if less than nothing (m/s).</summary>
            internal Vector2 Rises { get; }

            /// <summary>Petals or leaves; otherwise soft points.</summary>
            internal bool Leafy { get; }

            internal Look(string name, Color deep, Color bright, Color thread, Color mote, Color otherMote, float size, Vector2 rises, bool leafy)
            {
                Name = name;
                Deep = deep;
                Bright = bright;
                Thread = thread;
                Mote = mote;
                OtherMote = otherMote;
                Size = size;
                Rises = rises;
                Leafy = leafy;
            }
        }

        static readonly Look Garden = new Look("Mist", new Color(0.47f, 0.33f, 0.72f), new Color(0.95f, 0.88f, 1f), new Color(1f, 0.86f, 0.94f),
            new Color(0.96f, 0.52f, 0.68f), new Color(1f, 0.86f, 0.92f), 0.12f, new Vector2(0.1f, 0.5f), true);

        /// <summary>Spray over the coast's pale stone and salt.</summary>
        internal static readonly Look Sea = new Look("MistSea", new Color(0.08f, 0.36f, 0.48f), new Color(0.62f, 0.93f, 0.92f), new Color(1f, 0.96f, 0.8f),
            new Color(0.7f, 1f, 0.98f), Color.white, 0.09f, new Vector2(0.2f, 0.7f), false);

        /// <summary>Driving snow: deep blue, or nobody would see it before the white ground.</summary>
        internal static readonly Look Snow = new Look("MistSnow", new Color(0.18f, 0.34f, 0.64f), new Color(0.7f, 0.88f, 1f), Color.white,
            Color.white, new Color(0.8f, 0.93f, 1f), 0.1f, new Vector2(-0.9f, -0.4f), false);

        /// <summary>Smoke with embers in it.</summary>
        internal static readonly Look Embers = new Look("MistEmbers", new Color(0.3f, 0.13f, 0.16f), new Color(0.94f, 0.5f, 0.25f), new Color(1f, 0.86f, 0.5f),
            new Color(1f, 0.6f, 0.2f), new Color(1f, 0.86f, 0.42f), 0.08f, new Vector2(0.6f, 1.4f), false);

        /// <summary>Haze in the light of the lamps.</summary>
        internal static readonly Look Lamps = new Look("MistLamps", new Color(0.4f, 0.26f, 0.32f), new Color(1f, 0.79f, 0.42f), new Color(1f, 0.95f, 0.72f),
            new Color(1f, 0.82f, 0.4f), new Color(1f, 0.94f, 0.66f), 0.1f, new Vector2(0.05f, 0.3f), false);

        /// <summary>Haze under trees, with leaves in it.</summary>
        internal static readonly Look Wood = new Look("MistWood", new Color(0.08f, 0.32f, 0.26f), new Color(0.72f, 0.92f, 0.6f), new Color(1f, 0.97f, 0.7f),
            new Color(0.5f, 0.74f, 0.28f), new Color(0.95f, 0.84f, 0.36f), 0.13f, new Vector2(-0.4f, 0.1f), true);

        /// <summary>The lost valley's violet, with rose petals in it.</summary>
        internal static readonly Look Valley = new Look("MistValley", new Color(0.36f, 0.2f, 0.66f), new Color(0.88f, 0.76f, 1f), new Color(1f, 0.82f, 0.94f),
            new Color(0.94f, 0.42f, 0.62f), new Color(1f, 0.8f, 0.9f), 0.13f, new Vector2(0.1f, 0.5f), true);

        // The sheets stand behind each other and a little askew, so that they never look like one pane.
        static readonly (float Off, float Turn, float Lean)[] Sheets = { (-0.5f, 4f, 3f), (0f, -3f, -2f), (0.5f, 5f, -4f) };

        /// <summary>A gate that is shut while it is switched on. It is as wide as the way; its mist frays out a little beyond.</summary>
        internal static GameObject Build(string name, Transform parent, Vector3 foot, float wide, float high = 3f, float deep = 0.4f)
        {
            var gate = new GameObject(name);
            gate.transform.SetParent(parent, false);
            gate.transform.position = foot + Vector3.up * 1.5f;
            gate.AddComponent<BoxCollider>().size = new Vector3(wide, 3f, deep);
            Fill(gate, wide + 1.2f, high);
            return gate;
        }

        /// <summary>
        /// Puts the mist into a gate whose middle is 1.5 m above the ground. One that is lower than a player stands between the camera and
        /// a fight: it is thinner too, so that nobody is lost behind it.
        /// </summary>
        /// <param name="apart">How far the sheets stand from each other, 1 is half a metre.</param>
        internal static void Fill(GameObject gate, float wide, float high, float apart = 1f)
        {
            bool low = high < 1.8f;
            Transform mist = Mist(gate, 1.5f);
            Material material = low ? Material(Garden, "MistLow", 0.42f, 0.35f) : Material(Garden, Garden.Name, 0.66f, 0.6f);
            foreach ((float off, float turn, float lean) in Sheets)
            {
                Sheet(mist, material, new Vector3(0f, high * 0.5f, off * apart), Quaternion.Euler(lean * apart, turn * apart, 0f), new Vector2(wide, high));
            }

            Motes(mist, wide, high, low, Garden);
            Finish(gate, mist);
        }

        /// <summary>
        /// Puts a place's mist into a gate that stands on the ground, at the edge of a boss's: two thicker sheets instead of three, all of
        /// one material. A gate that runs away from the camera is seen from its side, so its sheets stand like slats, turned to where the
        /// camera is.
        /// </summary>
        /// <param name="low">It stands between the camera and the fight: no higher than a waist.</param>
        internal static void Fill(GameObject gate, float wide, bool low, Look look)
        {
            float high = low ? 1.3f : 3f;
            float yaw = Mathf.DeltaAngle(0f, gate.transform.eulerAngles.y);
            Transform mist = Mist(gate, 0f);
            Material material = Material(look, look.Name, 0.58f, 0.5f);
            if (Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.9f)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Sheet(mist, material, new Vector3(i * wide * 0.28f, high * 0.5f, 0f), Quaternion.Euler(0f, -45f * Mathf.Sign(yaw), 0f), new Vector2(wide * 0.62f, high));
                }
            }
            else
            {
                Sheet(mist, material, new Vector3(0f, high * 0.5f, -0.35f), Quaternion.Euler(3f, 3f, 0f), new Vector2(wide, high));
                Sheet(mist, material, new Vector3(0f, high * 0.5f, 0.35f), Quaternion.Euler(-3f, -4f, 0f), new Vector2(wide, high));
            }

            Motes(mist, wide, high, low, look);
            Finish(gate, mist);
        }

        static Transform Mist(GameObject gate, float aboveGround)
        {
            Transform mist = new GameObject("Mist").transform;
            mist.SetParent(gate.transform, false);
            mist.localPosition = Vector3.down * aboveGround;
            return mist;
        }

        static void Finish(GameObject gate, Transform mist)
        {
            FenlightSceneBuilder.Set(gate.AddComponent<MistGate>(), ("_mist", mist.gameObject));
        }

        static void Sheet(Transform mist, Material material, Vector3 at, Quaternion turned, Vector2 size)
        {
            GameObject sheet = ArenaSceneBuilder.CreateVisual(PrimitiveType.Quad, "Sheet", mist, material);
            sheet.transform.localPosition = at;
            sheet.transform.localRotation = turned;
            sheet.transform.localScale = new Vector3(size.x, size.y, 1f);
            Renderer renderer = sheet.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static Material Material(Look look, string name, float alpha, float top)
        {
            Material material = MillToSaltcoastBuilder.ModelMaterial(name, "Echo/Mist", AwakeningSceneBuilder.Folder + "/Materials");
            material.shader = Shader.Find("Echo/Mist");
            material.SetColor("_Deep", look.Deep);
            material.SetColor("_Bright", look.Bright);
            material.SetColor("_Thread", look.Thread);
            material.SetFloat("_Alpha", alpha);
            material.SetFloat("_Top", top);
            return material;
        }

        /// <summary>What hangs in it and is carried slowly up or down: petals, leaves, snow, embers.</summary>
        static void Motes(Transform mist, float wide, float high, bool low, Look look)
        {
            var go = new GameObject("Petals");
            go.transform.SetParent(mist, false);
            go.transform.localPosition = Vector3.up * (high * 0.45f);
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = false;
            main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.4f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(look.Size * 0.67f, look.Size * 1.33f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(look.Mote, look.OtherMote);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = low ? 3f : 8f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(wide - 1f, high * 0.7f, 0.9f);
            ParticleSystem.VelocityOverLifetimeModule rise = particles.velocityOverLifetime;
            rise.enabled = true;
            rise.space = ParticleSystemSimulationSpace.World;
            rise.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.35f);
            rise.y = new ParticleSystem.MinMaxCurve(look.Rises.x, look.Rises.y);
            rise.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            ParticleSystem.NoiseModule sway = particles.noise;
            sway.enabled = true;
            sway.strength = 0.4f;
            sway.frequency = 0.5f;
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = look.Leafy
                ? TutorialStretchBuilder.PetalMaterial()
                : AssetDatabase.LoadAssetAtPath<Material>("Assets/Echo/Art/Environments/HighmarchLand/HM_flake.mat");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
