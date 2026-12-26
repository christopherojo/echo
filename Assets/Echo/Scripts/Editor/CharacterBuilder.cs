using System.Collections.Generic;
using System.IO;
using Echo.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Sets up the player character exported from Blender (D27, D28): imports the model and its clips as a Generic
    /// rig (EchoGuard_Animations.fbx: our swings plus Universal Animation Library moves), makes toon and glow materials from EchoGuard.materials.json and builds the Animator
    /// Controller. ArenaSceneBuilder calls this before it builds the player prefab.
    /// Usage: Unity.exe -batchmode -quit -projectPath . -executeMethod Echo.Editor.CharacterBuilder.Build
    /// </summary>
    public static class CharacterBuilder
    {
        public const string Folder = "Assets/Echo/Art/Characters/EchoGuard";
        public const string ModelPath = Folder + "/EchoGuard.fbx";
        public const string MaterialsJsonPath = Folder + "/EchoGuard.materials.json";
        public const string ControllerPath = Folder + "/EchoGuard.controller";
        public const string MaterialsFolder = Folder + "/Materials";
        /// <summary>Where Blender writes the model; it is copied into the project on every build.</summary>
        const string ModelSource = "Art/Blender/Claude/EchoGuard";
        /// <summary>Every clip the player plays, baked on the model's own skeleton in Blender.</summary>
        public const string AnimationsPath = Folder + "/EchoGuard_Animations.fbx";

        /// <summary>The rolling and the jumping heavy with their long ends (Art/Blender/strong_moves.py); they replace the clips of the same name.</summary>
        const string StrongMovesPath = Folder + "/EchoGuard_Strong.fbx";

        /// <summary>Everything between the blows: standing, jumping, landing, falling, getting up, helping, and what the arms do (Art/Blender/Claude/PlayerMoves).</summary>
        const string MovesPath = Folder + "/EchoGuard_Moves.fbx";

        const string IdleClip = "Breathe_Loop";
        const string WalkClip = "Walk_Loop";
        const string JogClip = "Jog_Fwd_Loop";
        const string SprintClip = "Sprint_Loop";
        const string HitClip = "Hit_Chest";
        const string DeathClip = "Death01";

        [System.Serializable]
        sealed class MaterialEntry
        {
            public string name;
            public string kind;
            public string color;
            public bool shade;
            public float strength;
            public float alpha = 1f;
            /// <summary>How bright the shadow side is, 0 to 1; 0 keeps the shader's own. Set ones are also tinted violet.</summary>
            public float shadow;
        }

        /// <summary>The imported character model, or null when it has not been exported from Blender yet.</summary>
        public static GameObject LoadModel()
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        }

        public static RuntimeAnimatorController LoadController()
        {
            return AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        }

        [MenuItem("Echo/Build Player Character")]
        public static void Build()
        {
            if (!File.Exists(ModelPath) || !File.Exists(AnimationsPath))
            {
                Debug.LogWarning($"[Echo] No character model at {ModelPath}; the player keeps its placeholder.");
                return;
            }

            // Idle and sword swings of our own (Art/Blender/sword_swings.py), locomotion and reactions from the library,
            // all exported from the model's skeleton with the sword hand gripping.
            Dictionary<string, AnimationClip> clips = ImportAnimations(AnimationsPath);
            foreach (string path in new[] { StrongMovesPath, MovesPath })
            {
                foreach (KeyValuePair<string, AnimationClip> newer in ImportAnimations(path))
                {
                    clips[newer.Key] = newer.Value;
                }
            }

            ImportModel();
            BuildController(clips);
            AssetDatabase.SaveAssets();
        }

        static Dictionary<string, AnimationClip> ImportAnimations(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            // Generic, not Humanoid: the clips play the bones exactly as baked. Humanoid retargeting clamps the wrist
            // and turned the sword round in the swings.
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            // Keep the Armature node so the clips' bone paths (Armature/root/...) match the model's.
            importer.preserveHierarchy = true;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();

            var settings = new List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation clip in importer.defaultClipAnimations)
            {
                string name = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
                clip.name = name;
                clip.loopTime = name.EndsWith("_Loop") || name == "Guard_Idle";
                settings.Add(clip);
            }

            importer.clipAnimations = settings.ToArray();
            importer.SaveAndReimport();

            var clips = new Dictionary<string, AnimationClip>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    clips[clip.name] = clip;
                }
            }

            return clips;
        }

        static void ImportModel()
        {
            CopyModel(ModelSource, Folder, "EchoGuard");
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            ClearRemaps(importer);
            foreach (KeyValuePair<string, Material> pair in BuildMaterials(MaterialsJsonPath, MaterialsFolder))
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            }

            importer.SaveAndReimport();
            CheckAvatar(ModelPath);
        }

        /// <summary>Brings a character's files over from its Blender folder: the model, its materials list, and its clips when it has its own.</summary>
        internal static void CopyModel(string source, string destination, string name)
        {
            foreach (string file in new[] { $"{name}.fbx", $"{name}.materials.json", $"{name}_Animations.fbx" })
            {
                if (File.Exists($"{source}/{file}"))
                {
                    ArenaSceneBuilder.EnsureFolder(destination);
                    File.Copy($"{source}/{file}", $"{destination}/{file}", true);
                    AssetDatabase.ImportAsset($"{destination}/{file}", ImportAssetOptions.ForceUpdate);
                }
            }
        }

        /// <summary>Forgets the material links of the model this one replaces.</summary>
        internal static void ClearRemaps(ModelImporter importer)
        {
            foreach (AssetImporter.SourceAssetIdentifier old in new List<AssetImporter.SourceAssetIdentifier>(importer.GetExternalObjectMap().Keys))
            {
                importer.RemoveRemap(old);
            }
        }

        static void CheckAvatar(string path)
        {
            var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(path);
            if (avatar == null || !avatar.isValid)
            {
                Debug.LogError($"[Echo] {path} did not produce a valid avatar.");
            }
        }

        /// <summary>Toon and glow materials in <paramref name="folder"/> for every entry of a Blender materials file.</summary>
        internal static Dictionary<string, Material> BuildMaterials(string jsonPath, string folder)
        {
            ArenaSceneBuilder.EnsureFolder(folder);
            var result = new Dictionary<string, Material>();
            Shader toon = Shader.Find("Echo/Toon");
            Shader glow = Shader.Find("Echo/Glow");
            foreach (MaterialEntry entry in ReadMaterials(jsonPath))
            {
                string path = $"{folder}/{entry.name}.mat";
                bool isGlow = entry.kind == "glow";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(isGlow ? glow : toon);
                    AssetDatabase.CreateAsset(material, path);
                }

                material.shader = isGlow ? glow : toon;
                ColorUtility.TryParseHtmlString(entry.color, out Color color);
                if (isGlow)
                {
                    bool translucent = entry.alpha < 0.999f;
                    material.SetColor("_BaseColor", color);
                    material.SetFloat("_Strength", entry.strength);
                    material.SetFloat("_Alpha", entry.alpha);
                    material.SetFloat("_SrcBlend", (float)(translucent ? UnityEngine.Rendering.BlendMode.SrcAlpha : UnityEngine.Rendering.BlendMode.One));
                    material.SetFloat("_DstBlend", (float)(translucent ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.Zero));
                    material.SetFloat("_ZWrite", translucent ? 0f : 1f);
                    material.renderQueue = translucent ? (int)UnityEngine.Rendering.RenderQueue.Transparent : -1;
                }
                else
                {
                    material.SetColor("_Albedo", color);
                    material.SetFloat("_UseShade", entry.shade ? 1f : 0f);
                    if (entry.shadow > 0f)
                    {
                        material.SetFloat("_ShadowTint", entry.shadow);
                        material.SetColor("_ShadowHue", new Color(0.9f, 0.84f, 1.05f));
                    }
                }

                EditorUtility.SetDirty(material);
                result[entry.name] = material;
            }

            return result;
        }

        static IEnumerable<MaterialEntry> ReadMaterials(string jsonPath)
        {
            // The file maps names to entries; JsonUtility needs a list, so wrap each entry with its key.
            string json = File.ReadAllText(jsonPath);
            var entries = new List<MaterialEntry>();
            int index = 0;
            while ((index = json.IndexOf("\": {", index, System.StringComparison.Ordinal)) >= 0)
            {
                int nameStart = json.LastIndexOf('"', index - 1) + 1;
                int bodyStart = index + 3;
                int bodyEnd = json.IndexOf('}', bodyStart);
                var entry = JsonUtility.FromJson<MaterialEntry>(json.Substring(bodyStart, bodyEnd - bodyStart + 1));
                entry.name = json.Substring(nameStart, index - nameStart);
                entries.Add(entry);
                index = bodyEnd;
            }

            return entries;
        }

        static void BuildController(Dictionary<string, AnimationClip> clips)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = "Pace", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Rise", AnimatorControllerParameterType.Float);
            controller.AddParameter("Lands", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Rolling", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Raising", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Raise", AnimatorControllerParameterType.Float);
            controller.AddParameter("Helping", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Resting", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Throw", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Lying", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Down", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackClip", AnimatorControllerParameterType.Int);
            controller.AddParameter("Attacking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter(new AnimatorControllerParameter { name = "RollSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            controller.AddParameter(new AnimatorControllerParameter { name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var parameters = controller.parameters;
            foreach (var p in parameters)
            {
                p.defaultBool = p.name == "Grounded" || p.defaultBool;
            }

            controller.parameters = parameters;

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(clips[IdleClip], 0f);
            tree.AddChild(clips[WalkClip], PlayerAnimator.WalkSpeed);
            tree.AddChild(clips[JogClip], PlayerAnimator.JogSpeed);
            tree.AddChild(clips[SprintClip], PlayerAnimator.SprintSpeed);
            locomotion.speedParameter = "Pace";
            locomotion.speedParameterActive = true;
            machine.defaultState = locomotion;

            // In the air: stretched going up, gathered at the top, reaching for the ground coming down.
            AnimatorState air = controller.CreateBlendTreeInController("Air", out BlendTree jump, 0);
            jump.blendParameter = "Rise";
            jump.useAutomaticThresholds = false;
            jump.AddChild(clips["Air_Fall_Loop"], -9f);
            jump.AddChild(clips["Air_Top_Loop"], 1f);
            jump.AddChild(clips["Air_Rise_Loop"], 7f);
            AnimatorState roll = machine.AddState("Roll");
            roll.motion = clips[PlayerAnimator.RollClipName];
            roll.speedParameter = "RollSpeed";
            roll.speedParameterActive = true;
            AnimatorState hit = machine.AddState("Hit");
            hit.motion = clips[HitClip];
            AnimatorState death = machine.AddState("Death");
            death.motion = clips[DeathClip];

            Transition(locomotion, air, 0.07f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

            // Down again: deep into the knees standing, one long step into the run otherwise, and nothing at all off a kerb.
            AnimatorState land = machine.AddState("Land");
            land.motion = clips["Land"];
            AnimatorState landRun = machine.AddState("Land_Run");
            landRun.motion = clips["Land_Run"];
            const float walking = 2f;
            foreach ((AnimatorState to, AnimatorConditionMode than) in new[] { (land, AnimatorConditionMode.Less), (landRun, AnimatorConditionMode.Greater) })
            {
                AnimatorStateTransition touch = Transition(air, to, 0.04f);
                touch.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
                touch.AddCondition(AnimatorConditionMode.If, 0f, "Lands");
                touch.AddCondition(than, walking, "Speed");
                Transition(to, air, 0.07f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            }

            Transition(air, locomotion, 0.08f).AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            Transition(land, locomotion, 0.1f).AddCondition(AnimatorConditionMode.Greater, walking, "Speed");
            ExitTransition(land, locomotion, 0.1f);
            Transition(landRun, land, 0.08f).AddCondition(AnimatorConditionMode.Less, walking, "Speed");
            ExitTransition(landRun, locomotion, 0.08f);

            // Nothing has happened for a while: a look round, the sword from one shoulder to the other.
            AnimatorState rest = machine.AddState("Rest");
            rest.motion = clips["Rest_Loop"];
            Transition(locomotion, rest, 0.35f).AddCondition(AnimatorConditionMode.If, 0f, "Resting");
            Transition(rest, locomotion, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Resting");

            // Down on a knee beside a fallen partner, until they do anything else.
            AnimatorState help = machine.AddState("Help");
            help.motion = clips["Help_Loop"];
            Transition(locomotion, help, 0.18f).AddCondition(AnimatorConditionMode.If, 0f, "Helping");
            Transition(rest, help, 0.18f).AddCondition(AnimatorConditionMode.If, 0f, "Helping");
            Transition(help, locomotion, 0.12f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Helping");

            AnimatorStateTransition toRoll = AnyState(machine, roll, 0.05f, false);
            toRoll.AddCondition(AnimatorConditionMode.If, 0f, "Rolling");
            toRoll.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
            Transition(roll, locomotion, 0.1f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Rolling");

            // One state per swing. Each swing's follow-through ends where the next one winds up, so a short blend is
            // enough for the combo to flow.
            for (int i = 0; i < AnimationCues.SwingClips.Length; i++)
            {
                AnimatorState swing = machine.AddState(AnimationCues.SwingClips[i]);
                swing.motion = clips[AnimationCues.SwingClips[i]];
                swing.speedParameter = "AttackSpeed";
                swing.speedParameterActive = true;
                AnimatorStateTransition toSwing = AnyState(machine, swing, 0.08f, true);
                toSwing.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
                toSwing.AddCondition(AnimatorConditionMode.Equals, i, "AttackClip");
                toSwing.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
                if (i == AnimationCues.HeavyCharge || i == AnimationCues.PlungeRise)
                {
                    // Holds its last pose until the release or landing; leaves if the attack ends some other way.
                    Transition(swing, locomotion, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Attacking");
                    continue;
                }

                AnimatorStateTransition settle = swing.AddTransition(locomotion);
                settle.hasExitTime = true;
                settle.exitTime = 0.95f;
                settle.duration = 0.2f;
            }

            AnimatorStateTransition toHit = AnyState(machine, hit, 0.05f, true);
            toHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            toHit.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
            ExitTransition(hit, locomotion, 0.15f);

            // Off their feet: on their back, lying there, and up again as the stun runs out.
            AnimatorState thrown = machine.AddState("Thrown");
            thrown.motion = clips["Thrown"];
            AnimatorState getUp = machine.AddState("Get_Up");
            getUp.motion = clips["Get_Up"];
            AnimatorStateTransition toThrown = AnyState(machine, thrown, 0.05f, true);
            toThrown.AddCondition(AnimatorConditionMode.If, 0f, "Throw");
            toThrown.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
            Transition(thrown, getUp, 0.05f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Lying");
            Transition(getUp, locomotion, 0.12f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Down");

            AnimatorStateTransition toDeath = AnyState(machine, death, 0.1f, false);
            toDeath.AddCondition(AnimatorConditionMode.If, 0f, "Dead");
            toDeath.AddCondition(AnimatorConditionMode.IfNot, 0f, "Raising");
            Transition(death, locomotion, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");

            // A partner helps: the fallen one comes up as far as the help has come, and sinks back when it is broken off.
            AnimatorState raise = machine.AddState("Raise");
            raise.motion = clips["Raise"];
            raise.timeParameter = "Raise";
            raise.timeParameterActive = true;
            Transition(death, raise, 0.12f).AddCondition(AnimatorConditionMode.If, 0f, "Raising");
            Transition(raise, locomotion, 0.18f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");

            AddArms(controller, clips);
            EditorUtility.SetDirty(controller);
        }

        /// <summary>A second layer for the chest, the arms and the head, over whatever the legs do. PlayerAnimator picks its state and its weight.</summary>
        static void AddArms(AnimatorController controller, Dictionary<string, AnimationClip> clips)
        {
            var mask = new AvatarMask { name = "Arms" };
            Transform model = LoadModel().transform;
            Transform[] bones = model.GetComponentsInChildren<Transform>(true);
            mask.transformCount = bones.Length;
            for (int i = 0; i < bones.Length; i++)
            {
                string path = AnimationUtility.CalculateTransformPath(bones[i], model);
                mask.SetTransformPath(i, path);
                mask.SetTransformActive(i, path.Contains("/spine_02"));
            }

            AssetDatabase.AddObjectToAsset(mask, controller);
            var machine = new AnimatorStateMachine { name = "Arms", hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(machine, controller);
            machine.defaultState = machine.AddState("None");
            foreach ((ArmGesture gesture, string clip) in new[]
                { (ArmGesture.Call, "Call"), (ArmGesture.Drink, "Drink"), (ArmGesture.Carry, "Carry_Loop"), (ArmGesture.Lantern, "Lantern_Loop") })
            {
                machine.AddState(gesture.ToString()).motion = clips[clip];
            }

            controller.AddLayer(new AnimatorControllerLayer
            {
                name = "Arms",
                defaultWeight = 0f,
                avatarMask = mask,
                blendingMode = AnimatorLayerBlendingMode.Override,
                stateMachine = machine,
            });
        }

        static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to, float blend)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = blend;
            return transition;
        }

        static void ExitTransition(AnimatorState from, AnimatorState to, float blend)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = true;
            transition.exitTime = 0.9f;
            transition.duration = blend;
        }

        static AnimatorStateTransition AnyState(AnimatorStateMachine machine, AnimatorState to, float blend, bool canRestart)
        {
            AnimatorStateTransition transition = machine.AddAnyStateTransition(to);
            transition.hasExitTime = false;
            transition.duration = blend;
            transition.canTransitionToSelf = canRestart;
            return transition;
        }
    }
}
