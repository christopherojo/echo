using System;
using System.Collections.Generic;
using Echo.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Bosses
{
    /// <summary>
    /// What he sees while he lies there and all is quiet, for a moment, as light in the hall: himself as he was, on his knees before the king;
    /// and the king turns away from him. Then his heart beats.
    /// </summary>
    public sealed class KeeperMemory
    {
        /// <summary>It comes so long after he has fallen, the king turns away then, and it is gone again (s); it takes so long to come and to go.</summary>
        const float From = 3.1f, TurnsAt = 4f, TurnTakes = 0.8f, Until = 5.8f, Fades = 0.55f;

        /// <summary>So far from him it stands, so far apart the two of them are, and so much larger than people (m).</summary>
        const float Beside = 3.4f, Apart = 1.15f, Size = 1.45f;

        static readonly int ShareId = Shader.PropertyToID("_Share"), FadeId = Shader.PropertyToID("_Fade"), DeepId = Shader.PropertyToID("_Deep"), BrightId = Shader.PropertyToID("_Bright"), RimId = Shader.PropertyToID("_Rim"),
            VeinsId = Shader.PropertyToID("_Veins"), FloorId = Shader.PropertyToID("_Floor"), SizeId = Shader.PropertyToID("_Size");

        readonly Transform _hall, _root;
        readonly Func<string, AnimationClip> _clip;
        readonly One _man, _king;
        Vector3 _at;

        sealed class One
        {
            public Transform Stands;
            public ClipPoser Poser;
            public Material Light;
        }

        /// <param name="hall">Its place is the middle of the floor.</param>
        /// <param name="model">The Keeper's own, before anything hangs on it.</param>
        /// <param name="skin">Echo/KeeperEcho.</param>
        public KeeperMemory(Transform hall, GameObject model, Func<string, AnimationClip> clip, Material skin)
        {
            _hall = hall;
            _clip = clip;
            _root = new GameObject("What He Remembers").transform;
            _root.SetParent(hall, false);
            _man = Made("He As He Was", model, skin, "Body", "KindFace", "KindCloak", "KindLight");
            _king = Made("The King", model, skin, "Body", "FightFace", "FightCloak", "Crown");

            // He is warm, and the king is not.
            _man.Light.SetColor(DeepId, new Color(0.5f, 0.2f, 0.05f));
            _man.Light.SetColor(BrightId, new Color(1.4f, 0.8f, 0.34f));
            _man.Light.SetColor(RimId, new Color(1.7f, 1.25f, 0.7f));
            _man.Light.SetColor(VeinsId, new Color(2f, 1.35f, 0.6f));
            _root.gameObject.SetActive(false);
        }

        One Made(string name, GameObject model, Material skin, params string[] wears)
        {
            var one = new One { Stands = new GameObject(name).transform, Light = new Material(skin) { hideFlags = HideFlags.DontSave } };
            one.Stands.SetParent(_root, false);
            one.Stands.localScale = Vector3.one * Size;
            one.Light.SetFloat(ShareId, 1f);
            one.Light.SetFloat(SizeId, Size);
            GameObject body = Object.Instantiate(model, one.Stands, false);
            foreach (Collider part in body.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(part);
            }

            var worn = new HashSet<string>(wears);
            foreach (SkinnedMeshRenderer mesh in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                mesh.enabled = worn.Contains(mesh.name.Substring(mesh.name.IndexOf('_') + 1));
                var all = new Material[mesh.sharedMaterials.Length];
                Array.Fill(all, one.Light);
                mesh.sharedMaterials = all;
                mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            one.Poser = new ClipPoser(body.GetComponent<Animator>(), name);
            return one;
        }

        public bool IsShown => _root.gameObject.activeSelf;

        public void Destroy()
        {
            foreach (One one in new[] { _man, _king })
            {
                one.Poser.Destroy();
                Object.Destroy(one.Light);
            }
        }

        public void Show(KeeperBrain brain, float dt)
        {
            float t = brain.Time;
            bool shown = brain.Act == KeeperAct.FalseEnd && t > From && t < Until;
            if (shown != IsShown)
            {
                _root.gameObject.SetActive(shown);
                // Behind him as they see it, or before him where there is no floor behind him.
                Vector2 at = brain.Position + Vector2.up * (brain.Position.y > Beside * 1.5f ? -Beside : Beside);
                _at = new Vector3(at.x, 0f, at.y);
            }

            if (!shown)
            {
                return;
            }

            float fade = Mathf.SmoothStep(0f, 1f, (t - From) / Fades) * Mathf.SmoothStep(0f, 1f, (Until - t) / Fades);
            foreach (One one in new[] { _man, _king })
            {
                one.Light.SetFloat(FadeId, fade);
                one.Light.SetFloat(FloorId, _hall.position.y);
            }

            _man.Stands.localPosition = _at + Vector3.left * Apart;
            _man.Stands.localRotation = Quaternion.Euler(0f, 105f, 0f);
            Loop(_man, "LetGoHold", t, 0f, dt);

            // He looks down at him, turns round, and goes.
            float turns = Mathf.SmoothStep(0f, 1f, (t - TurnsAt) / TurnTakes), goes = Mathf.Max(0f, t - TurnsAt - TurnTakes);
            _king.Stands.localPosition = _at + Vector3.right * (Apart + 1.1f * goes);
            _king.Stands.localRotation = Quaternion.Euler(0f, 255f - 165f * turns, 0f);
            Loop(_king, goes > 0f ? "FightWalk" : turns > 0f ? "FightTurnL" : "FightIdle", t, 0.2f, dt);
        }

        void Loop(One one, string name, float time, float fade, float dt)
        {
            AnimationClip clip = _clip(name);
            if (clip != null)
            {
                one.Poser.Pose(clip, time % clip.length, fade, dt);
            }
        }
    }
}
