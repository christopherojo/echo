using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Combat;
using Echo.Session;
using Echo.Tutorial;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// The four places that open to a combined move (<see cref="MoveDoor"/>), one in a stage, right where its picture is shown.
    /// Where they stand and how their pieces move comes with the models: Art/Blender/Claude/MoveDoors/places.py. They take the
    /// stage's own paint and cast no shadow, so that they cost no material and no shadow caster. Built after the scene has been
    /// optimized: that would bake the pieces that move into the still land.
    /// </summary>
    static class MoveDoorBuilder
    {
        const string Source = "Art/Blender/Claude/MoveDoors/FBX";
        const string Folder = "Assets/Echo/Art/Environments/MoveDoors";
        const string ConfigPath = "Assets/Echo/Config/MoveDoor.asset";
        const float Under = 1f, Over = 6f, Thick = 0.8f;

#pragma warning disable 0649 // JsonUtility fills these.
        [Serializable]
        sealed class Doors
        {
            public Door[] doors;
        }

        [Serializable]
        sealed class Door
        {
            public string name, rest;
            public float[] at, side, hitFrom, hitTo;
            public float yaw, gap;
            public string[] stays;
            public Block[] blocks;
            public Piece[] pieces;
        }

        [Serializable]
        sealed class Block
        {
            public float[] box;
        }

        [Serializable]
        sealed class Piece
        {
            public string model;
            public float[] pivot, nudgeMove, nudgeTurn, openMove, openTurn;
            public float after, time;
            public bool falls, gone;
        }
#pragma warning restore 0649

        /// <summary>A board across the walk to the war front, held up by a rope overhead: a leaping light cuts it.</summary>
        internal static MoveDoor BuildBoard(PlayerJoinManager joinManager) =>
            Build("Board", GuardMove.Aerial, joinManager, "Assets/Echo/Art/Environments/WarFront/WF_painted.mat", new Color(0.47f, 0.32f, 0.22f), new Color(0.8f, 0.7f, 0.52f));

        /// <summary>A wedge in a wall of salt at the head of the pans' first stair: a leaping heavy drives it in.</summary>
        internal static MoveDoor BuildWedge(PlayerJoinManager joinManager) =>
            Build("Wedge", GuardMove.JumpingHeavy, joinManager, "Assets/Echo/Art/Environments/SaltPansLand/SP_painted.mat", new Color(0.93f, 0.72f, 0.82f), new Color(0.98f, 0.94f, 0.97f));

        /// <summary>Living shoots knotted over the Greenwood's road: a slash out of a roll cuts them before they can bend away.</summary>
        internal static MoveDoor BuildWithies(PlayerJoinManager joinManager) =>
            Build("Withies", GuardMove.DashSlash, joinManager, "Assets/Echo/Art/Environments/Greenwood/GD_painted.mat", new Color(0.5f, 0.62f, 0.25f), new Color(0.94f, 0.92f, 0.72f));

        /// <summary>A ram stuck in the snow at the foot of the Highmarch's ramp: a long lunge out of a roll drives it through.</summary>
        internal static MoveDoor BuildLog(PlayerJoinManager joinManager) =>
            Build("Log", GuardMove.RollingLunge, joinManager, "Assets/Echo/Art/Environments/HighmarchLand/HM_painted.mat", new Color(0.68f, 0.78f, 0.93f), new Color(0.95f, 0.98f, 1f));

        static MoveDoor Build(string name, GuardMove needs, PlayerJoinManager joinManager, string paint, Color chips, Color chipsLight)
        {
            Door door = JsonUtility.FromJson<Doors>(File.ReadAllText($"{Source}/doors.json")).doors.Single(one => one.name == name);
            var material = AssetDatabase.LoadAssetAtPath<Material>(paint);
            if (material == null)
            {
                throw new FileNotFoundException($"The stage's paint is missing: {paint}");
            }

            ArenaSceneBuilder.EnsureFolder(Folder);
            foreach (string model in door.pieces.Select(piece => piece.model).Concat(door.stays).Append(door.rest))
            {
                MillToSaltcoastBuilder.ImportModel($"{Source}/MD_{model}.fbx", $"{Folder}/MD_{model}.fbx", new Dictionary<string, Material> { ["MD_painted"] = material });
            }

            Vector3 at = At(door.at);
            Transform place = Child($"Move Door {name}", null, at, door.yaw);

            // Its sides are apart from it: a sword against them is no answer to it.
            Box(place, "West Side Block", new Vector3(-door.side[0], -Under, -Thick * 0.5f), new Vector3(-door.gap, Over, Thick * 0.5f));
            Box(place, "East Side Block", new Vector3(door.gap, -Under, -Thick * 0.5f), new Vector3(door.side[1], Over, Thick * 0.5f));
            foreach (string stays in door.stays)
            {
                Model(stays, place, at, door.yaw);
            }

            Transform root = Child("Door", place, at, door.yaw);
            var blocks = new List<Collider> { Box(root, "Way Block", new Vector3(-door.gap, -Under, -Thick * 0.5f), new Vector3(door.gap, Over, Thick * 0.5f)) };
            foreach (Block block in door.blocks)
            {
                blocks.Add(Box(root, "Way Block", new Vector3(block.box[0], block.box[1], block.box[2]), new Vector3(block.box[3], block.box[4], block.box[5])));
            }

            Box(root, "Hit Trigger", At(door.hitFrom), At(door.hitTo)).isTrigger = true;
            GameObject rest = Model(door.rest, root, at, door.yaw);
            rest.SetActive(false);

            var made = root.gameObject.AddComponent<MoveDoor>();
            FenlightSceneBuilder.Set(made, ("_config", ArenaSceneBuilder.LoadOrCreateAsset<MoveDoorConfig>(ConfigPath)), ("_joinManager", joinManager),
                ("_needs", (int)needs), ("_rest", rest), ("_blocks", blocks.ToArray()), ("_chips", chips), ("_chipsLight", chipsLight));
            var serialized = new SerializedObject(made);
            SerializedProperty pieces = serialized.FindProperty("_pieces");
            pieces.arraySize = door.pieces.Length;
            for (int i = 0; i < door.pieces.Length; i++)
            {
                Piece piece = door.pieces[i];
                Transform part = Child(piece.model, root, at, door.yaw);
                part.localPosition = At(piece.pivot);
                Model(piece.model, part, part.position, door.yaw);
                SerializedProperty entry = pieces.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Part").objectReferenceValue = part;
                entry.FindPropertyRelative("NudgeMove").vector3Value = At(piece.nudgeMove);
                entry.FindPropertyRelative("NudgeTurn").vector3Value = At(piece.nudgeTurn);
                entry.FindPropertyRelative("OpenMove").vector3Value = At(piece.openMove);
                entry.FindPropertyRelative("OpenTurn").vector3Value = At(piece.openTurn);
                entry.FindPropertyRelative("After").floatValue = piece.after;
                entry.FindPropertyRelative("Time").floatValue = piece.time;
                entry.FindPropertyRelative("Falls").boolValue = piece.falls;
                entry.FindPropertyRelative("Gone").boolValue = piece.gone;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            // The stage may use another paint that is the same: then they take that one, too.
            ScenePerfOptimizer.DeduplicateIdenticalMaterials(place.gameObject.scene.GetRootGameObjects().Select(one => one.transform));
            return made;
        }

        static Vector3 At(float[] point) => new Vector3(point[0], point[1], point[2]);

        static Transform Child(string name, Transform parent, Vector3 at, float yaw)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            return child;
        }

        static GameObject Model(string model, Transform parent, Vector3 at, float yaw)
        {
            GameObject made = MillToSaltcoastBuilder.Place($"MD_{model}", parent, at, yaw, Folder);
            foreach (Renderer renderer in made.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            return made;
        }

        /// <summary>An unseen box between two corners, in the axes of its parent.</summary>
        static BoxCollider Box(Transform parent, string name, Vector3 from, Vector3 to)
        {
            Transform box = Child(name, parent, parent.position, parent.eulerAngles.y);
            var solid = box.gameObject.AddComponent<BoxCollider>();
            solid.center = (from + to) * 0.5f;
            solid.size = to - from;
            return solid;
        }
    }
}
