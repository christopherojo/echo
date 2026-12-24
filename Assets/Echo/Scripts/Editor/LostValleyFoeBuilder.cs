using System.Collections.Generic;
using Echo.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// The Lost Valley's own enemies, from Art/Blender/Claude/LostValleyFoes: the Gleaner whose echo strikes before it does, the
    /// Snarebloom that lies among the paving and holds on, and the Pipback that rolls. Imports their models and clips, makes their
    /// configs (existing ones are kept) and builds their prefabs.
    /// </summary>
    public static class LostValleyFoeBuilder
    {
        public const string GleanerPrefabPath = "Assets/Echo/Prefabs/Gleaner.prefab";
        public const string SnarebloomPrefabPath = "Assets/Echo/Prefabs/Snarebloom.prefab";
        public const string PipbackPrefabPath = "Assets/Echo/Prefabs/Pipback.prefab";
        const string Source = "Art/Blender/Claude/LostValleyFoes";

        const float Bottom = -40f;

        /// <summary>A clip made of a stretch of one of a model's takes (frames counted from 0; <c>To</c> below 0: to its end).</summary>
        readonly struct Piece
        {
            public readonly string Take, Name;
            public readonly bool Loops;
            public readonly int From, To;

            public Piece(string take, string name = null, bool loops = false, int from = 0, int to = -1)
            {
                Take = take;
                Name = name ?? take;
                Loops = loops;
                From = from;
                To = to;
            }
        }

        // Its strokes are whole takes. The game stretches wind-up, blow and recovery each to its own time, so they are cut where those
        // meet; its echo makes them in one.
        static readonly Piece[] GleanerPieces =
        {
            new Piece("Idle", EnemyMotions.Idle, loops: true), new Piece("Walk", EnemyMotions.Move, loops: true), new Piece("Appear", EnemyMotions.Appear),
            new Piece("Sweep"), new Piece("Sweep", EnemyMotions.CutWindup, to: 24), new Piece("Sweep", EnemyMotions.Cut, from: 24, to: 28), new Piece("Sweep", EnemyMotions.CutRecover, from: 28),
            new Piece("SweepBack"), new Piece("SweepBack", ValleyMotions.BackWindup, to: 24), new Piece("SweepBack", ValleyMotions.Back, from: 24, to: 28), new Piece("SweepBack", ValleyMotions.BackRecover, from: 28),
            new Piece("Pull"), new Piece("Pull", EnemyMotions.Windup, to: 33), new Piece("Pull", EnemyMotions.Strike, from: 33, to: 40), new Piece("Pull", EnemyMotions.Recover, from: 40),
            new Piece("Pull", EnemyMotions.Catch, from: 12, to: 22),
            new Piece("Hit", EnemyMotions.Stagger), new Piece("Hit", EnemyMotions.Parried, to: 7),
            new Piece("Spill"), new Piece("Fall", EnemyMotions.Death),
        };

        static readonly Piece[] SnarebloomPieces =
        {
            new Piece("Closed", loops: true), new Piece("Appear"), new Piece("Tremble"), new Piece("Snap"), new Piece("Hold", loops: true), new Piece("Hit_Holding"),
            new Piece("Release"), new Piece("Open", loops: true), new Piece("Hit", EnemyMotions.Stagger), new Piece("Close"), new Piece("Fall", EnemyMotions.Death),
        };

        static readonly Piece[] PipbackPieces =
        {
            new Piece("Idle", EnemyMotions.Idle, loops: true), new Piece("Walk", EnemyMotions.Move, loops: true), new Piece("Appear"), new Piece("Curl"),
            new Piece("Rolled", loops: true), new Piece("Uncurl"), new Piece("Ready", EnemyMotions.Windup), new Piece("Leap", EnemyMotions.Strike),
            new Piece("Land", to: 4), new Piece("Land", ValleyMotions.Stuck, loops: true, from: 4, to: 17), new Piece("Land", ValleyMotions.PullOut, from: 17),
            // Hit begins and ends wide open: slowed down and over and over, it sways.
            new Piece("Hit", EnemyMotions.Stagger), new Piece("Hit", ValleyMotions.Dizzy, loops: true), new Piece("Fall", EnemyMotions.Death),
        };

        [MenuItem("Echo/Build Lost Valley Foes")]
        public static void Build()
        {
            Import("Gleaner", GleanerPieces, EnemyMotions.Idle);
            Import("Snarebloom", SnarebloomPieces, ValleyMotions.Closed);
            Import("Pipback", PipbackPieces, EnemyMotions.Idle);
            Material back = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarBack", new Color(0.12f, 0.12f, 0.12f));
            Material fill = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarFill", new Color(0.4f, 0.9f, 0.4f));
            BuildGleaner(back, fill);
            BuildSnarebloom(back, fill);
            BuildPipback(back, fill);
            AssetDatabase.SaveAssets();
        }

        /// <summary>The prefabs as they were last built; null for one that hasn't been.</summary>
        public static (Enemy gleaner, Enemy snarebloom, Enemy pipback) Load()
        {
            return (LoadPrefab(GleanerPrefabPath), LoadPrefab(SnarebloomPrefabPath), LoadPrefab(PipbackPrefabPath));
        }

        static Enemy LoadPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab != null ? prefab.GetComponent<Enemy>() : null;
        }

        /// <summary>Its echo mows low from one hand to the other, then it does, now and then from the other end. Further off it hooks you in.</summary>
        static void BuildGleaner(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/Gleaner.asset", made =>
            {
                made.MaxHealth = 75f;
                made.MoveSpeed = 2.2f;
                made.TurnSpeed = 300f;
                made.Stride = 1.15f;
                made.AggroRange = 11f;
                made.DisengageRange = 18f;
                made.KillHeight = Bottom;
                made.AppearTime = 1.2f;
                made.ExtraAttackersTogether = 1;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.5f;
                made.KnockbackSpeed = 3f;
                made.StaggerDuration = 0.47f;
                made.LightFlinchDuration = 0.3f;
                made.ParriedStaggerDuration = 2f;
                made.WatchesItsStep = true;

                // The pull. The echo's lead is part of each wind-up; it has stopped turning before the echo's blade goes.
                made.AttackRange = 3.3f;
                made.WindupTime = 1.65f;
                made.WindupLockTime = 0.6f;
                made.WindupStepBack = 0f;
                made.ParryCueTime = 0.3f;
                made.StrikeTime = 0.233f;
                made.StrikeLungeDistance = 0.45f;
                made.RecoverTime = 0.8f;
                made.Damage = 10f;
                made.Hooks = true;
                made.HitboxCenter = new Vector3(0f, 0.35f, 2.1f);
                made.HitboxSize = new Vector3(1f, 0.7f, 1.5f);

                made.CutRange = 2.5f;
                made.SameAttackLimit = 2;
                made.Cut = new MeleeAttack
                {
                    WindupTime = 1.35f, WindupLockTime = 0.6f, StrikeTime = 0.133f, StepDistance = 0.45f, RecoverTime = 0.9f, Damage = 16f,
                    PlayerKnockbackSpeed = 6f, HitboxCenter = new Vector3(0f, 0.2f, 1.3f), HitboxSize = new Vector3(4.6f, 0.36f, 2.9f),
                };

                made.EchoLead = 0.55f;
                made.OtherEndChance = 0.5f;
                made.WindupTurn = 0.18f;
                made.FollowUpTime = 0.65f;
                made.BackDamage = 1.5f;
                made.SpillTime = 2f;
                made.SpillDamage = 1.6f;
                made.CatchTime = 0.45f;
                made.CatchDamage = 8f;
                made.GuardCover = 180f;
                made.WaitDistance = 3.8f;
                made.CircleSpeed = 1.5f;
                made.RestTime = 0.5f;
                made.LungePierceBonus = 1.3f;
            });

            const float height = 1.8f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Gleaner", 0.42f, height, out Transform visual);
            Animator animator = ArenaSceneBuilder.AddEnemyModel(root, visual, "Gleaner", 1f, afterimage: false);
            ArenaSceneBuilder.AddEnemyTrail(root, visual, "GleanerHook");
            Animator picture = ArenaSceneBuilder.PlaceEnemyModel(EnemyCharacterBuilder.LoadModel("Gleaner"), root.transform, "Its Echo", 1f, EnemyCharacterBuilder.LoadController("Gleaner"));
            Material pale = Picture();
            foreach (Renderer part in picture.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterials = System.Array.ConvertAll(part.sharedMaterials, _ => pale);
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                part.receiveShadows = false;
            }

            AddBladeTrail(picture.transform);
            picture.gameObject.SetActive(false);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.6f, back, fill);
            Enemy prefab = ArenaSceneBuilder.SaveEnemyPrefab(root, GleanerPrefabPath, config, visual, bar, null, null, null, null);

            var serialized = new SerializedObject(prefab);
            Transform saved = prefab.transform;
            serialized.FindProperty("_weakSpot").objectReferenceValue = ArenaSceneBuilder.FindChild(saved.Find("Visual"), "basket");
            serialized.FindProperty("_picture").objectReferenceValue = saved.Find("Its Echo").GetComponent<Animator>();
            serialized.FindProperty("_pictureTrail").objectReferenceValue = saved.Find("Its Echo").GetComponentInChildren<TrailRenderer>(true);
            SerializedProperty strokes = serialized.FindProperty("_pictureStrokes");
            Dictionary<string, AnimationClip> clips = Clips("Gleaner");
            string[] whole = { ValleyMotions.Sweep, ValleyMotions.SweepBack, ValleyMotions.Pull };
            strokes.arraySize = whole.Length;
            for (int i = 0; i < whole.Length; i++)
            {
                strokes.GetArrayElementAtIndex(i).FindPropertyRelative("Clip").objectReferenceValue = clips[whole[i]];
                strokes.GetArrayElementAtIndex(i).FindPropertyRelative("Contact").floatValue = whole[i] == ValleyMotions.Pull ? 1.1f : 0.8f;
            }

            Save(serialized, prefab);
        }

        /// <summary>Pale violet in the shape of a body.</summary>
        static Material Picture()
        {
            Material pale = MillToSaltcoastBuilder.ModelMaterial("GN_picture", "Echo/Memory", $"{EnemyCharacterBuilder.Root}/Gleaner/Materials");
            pale.SetColor("_Deep", new Color(0.52f, 0.35f, 0.92f));
            pale.SetColor("_Bright", new Color(0.86f, 0.72f, 1f));
            pale.SetColor("_Rim", new Color(0.97f, 0.9f, 1f));
            pale.SetFloat("_RimStrength", 1.8f);
            pale.SetFloat("_Fade", 1f);
            EditorUtility.SetDirty(pale);
            return pale;
        }

        /// <summary>What the echo's blade leaves in the air, so that its path over the ground can be seen.</summary>
        static void AddBladeTrail(Transform picture)
        {
            foreach (MeshFilter hook in picture.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!hook.name.StartsWith("GleanerHook"))
                {
                    continue;
                }

                // The end of its long axis that is farther from the hand.
                Bounds bounds = hook.sharedMesh.bounds;
                int axis = bounds.size.x >= bounds.size.y && bounds.size.x >= bounds.size.z ? 0 : bounds.size.y >= bounds.size.z ? 1 : 2;
                Vector3 half = Vector3.zero;
                half[axis] = bounds.extents[axis] * 0.92f;
                Vector3 hand = hook.transform.InverseTransformPoint(hook.transform.parent.position);
                Vector3 tip = (bounds.center + half - hand).sqrMagnitude >= (bounds.center - half - hand).sqrMagnitude ? bounds.center + half : bounds.center - half;
                var end = new GameObject("Blade's End");
                end.transform.SetParent(hook.transform, false);
                end.transform.localPosition = tip;
                var trail = end.AddComponent<TrailRenderer>();
                trail.sharedMaterial = ArenaSceneBuilder.GlowMaterial("EchoBladeTrail", new Color(0.72f, 0.5f, 1f), 0.55f);
                trail.time = 0.3f;
                trail.widthCurve = AnimationCurve.Linear(0f, 0.34f, 1f, 0f);
                trail.minVertexDistance = 0.05f;
                trail.emitting = false;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return;
            }
        }

        /// <summary>One of the paving stones. It trembles, snaps, and holds somebody until they are cut free or tear loose.</summary>
        static void BuildSnarebloom(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<SnarebloomConfig>("Assets/Echo/Config/Snarebloom.asset", made =>
            {
                made.MaxHealth = 45f;
                made.MoveSpeed = 0f;
                made.TurnSpeed = 0f;
                made.KillHeight = Bottom * 3f;
                made.AppearTime = 1f;
                made.KnockbackSpeed = 0f;
                made.TideProof = true;
            });

            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Snarebloom", 0.3f, 0.6f, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "Snarebloom", 1f, afterimage: false);

            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Mesh round = slab.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(slab.GetComponent<Collider>());
            Object.DestroyImmediate(slab.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(slab.GetComponent<MeshFilter>());
            slab.name = "Slab";
            slab.transform.SetParent(root.transform, false);
            slab.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            slab.transform.localScale = new Vector3(1.4f, 0.1f, 1.4f);
            var stone = slab.AddComponent<MeshCollider>();
            stone.sharedMesh = round;
            stone.convex = true;

            var reach = new GameObject("Reach").AddComponent<BoxCollider>();
            reach.transform.SetParent(root.transform, false);
            reach.center = new Vector3(0f, 0.4f, 0f);
            reach.size = new Vector3(1.4f, 0.8f, 1.4f);
            reach.isTrigger = true;

            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, 1.25f, back, fill);
            Enemy prefab = ArenaSceneBuilder.SaveEnemyPrefab(root, SnarebloomPrefabPath, config, visual, bar, null, null, null, null);
            var serialized = new SerializedObject(prefab);
            serialized.FindProperty("_weakSpot").objectReferenceValue = ArenaSceneBuilder.FindChild(prefab.transform, "light");
            serialized.FindProperty("_slab").objectReferenceValue = prefab.transform.Find("Slab").GetComponent<Collider>();
            serialized.FindProperty("_reach").objectReferenceValue = prefab.transform.Find("Reach").GetComponent<Collider>();
            serialized.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            Save(serialized, prefab);
        }

        /// <summary>Trots round you, closes when you swing, flies at you point first. A heavy blow makes a ball of it.</summary>
        static void BuildPipback(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<PipbackConfig>("Assets/Echo/Config/Pipback.asset", made =>
            {
                made.MaxHealth = 40f;
                made.MoveSpeed = 3.4f;
                made.TurnSpeed = 420f;
                made.AggroRange = 11f;
                made.DisengageRange = 18f;
                made.KillHeight = Bottom;
                made.AppearTime = 0.8f;
                made.ExtraAttackersTogether = 1;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.5f;
                made.KnockbackSpeed = 2.5f;
            });

            // It is small on the screen, so it is built larger than it was modelled; every length above and here holds that already.
            const float scale = 1.35f, height = 0.7f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Pipback", 0.33f, height, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "Pipback", scale, afterimage: false);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.75f, back, fill);
            Enemy prefab = ArenaSceneBuilder.SaveEnemyPrefab(root, PipbackPrefabPath, config, visual, bar, null, null, null, null);
            var serialized = new SerializedObject(prefab);
            serialized.FindProperty("_weakSpot").objectReferenceValue = ArenaSceneBuilder.FindChild(prefab.transform, "works");
            serialized.FindProperty("_egg").objectReferenceValue = ArenaSceneBuilder.FindChild(prefab.transform, "body");
            serialized.FindProperty("_spike").objectReferenceValue = ArenaSceneBuilder.FindChild(prefab.transform, "tip");
            serialized.FindProperty("_eggHeight").floatValue = 0.24f * scale;
            serialized.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            Save(serialized, prefab);
        }

        static void Save(SerializedObject serialized, Enemy prefab)
        {
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SavePrefabAsset(prefab.gameObject);
        }

        static string ClipsPath(string name) => $"{EnemyCharacterBuilder.Root}/{name}/{name}_Animations.fbx";

        /// <summary>The import every enemy gets, and then its takes cut into the clips the game plays.</summary>
        static void Import(string name, Piece[] pieces, string first)
        {
            HighmarchFoeBuilder.Import(Source, name);
            var importer = (ModelImporter)AssetImporter.GetAtPath(ClipsPath(name));
            var takes = new Dictionary<string, ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation take in importer.defaultClipAnimations)
            {
                takes[take.takeName.Substring(take.takeName.LastIndexOf('|') + 1)] = take;
            }

            importer.clipAnimations = System.Array.ConvertAll(pieces, piece =>
            {
                ModelImporterClipAnimation take = takes[piece.Take];
                return new ModelImporterClipAnimation
                {
                    name = piece.Name,
                    takeName = take.takeName,
                    firstFrame = take.firstFrame + piece.From,
                    lastFrame = piece.To < 0 ? take.lastFrame : take.firstFrame + piece.To,
                    loopTime = piece.Loops,
                };
            });
            importer.SaveAndReimport();

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>($"{EnemyCharacterBuilder.Root}/{name}/{name}.controller");
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState old in machine.states)
            {
                machine.RemoveState(old.state);
            }

            foreach (KeyValuePair<string, AnimationClip> pair in Clips(name))
            {
                AnimatorState state = machine.AddState(pair.Key);
                state.motion = pair.Value;
                state.speedParameter = EnemyCharacterBuilder.SpeedParameter;
                state.speedParameterActive = true;
                if (pair.Key == first)
                {
                    machine.defaultState = state;
                }
            }

            EditorUtility.SetDirty(controller);
        }

        static Dictionary<string, AnimationClip> Clips(string name)
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ClipsPath(name)))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    clips[clip.name] = clip;
                }
            }

            return clips;
        }
    }
}
