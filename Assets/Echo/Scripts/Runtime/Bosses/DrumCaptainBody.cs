using System;
using System.Collections.Generic;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Drum Captain's body: poses it from its takes, keeps an arm up on a beat that isn't struck and lets one strike twice on a doubled one,
    /// and lets the skins of the drum shine, flash, swing and hang slack.
    /// </summary>
    public sealed class DrumCaptainBody
    {
        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), StrengthId = Shader.PropertyToID("_Strength"), TintId = Shader.PropertyToID("_Albedo");
        static readonly string[] Arm = { "Upper", "Lower", "Hand", "Fingers", "Tips", "Thumb", "Beater" };
        static readonly Color Gold = new Color(1f, 0.6f, 0.14f), White = new Color(1f, 0.97f, 0.9f), Dead = new Color(0.2f, 0.19f, 0.25f);

        // What her painted skins are multiplied with: lit from inside, flashing, slack.
        static readonly Color LitSkin = new Color(1.18f, 0.84f, 0.42f), WhiteSkin = new Color(1.5f, 1.5f, 1.45f), DeadSkin = new Color(0.4f, 0.4f, 0.5f);

        /// <summary>How strong the light in a skin is that can be struck.</summary>
        const float Lit = 1.9f;

        /// <summary>In the takes a beat is this long (s).</summary>
        public const float Beat = 0.8f;

        /// <summary>A skin bulges this far when it is struck (m).</summary>
        const float Bulge = 0.05f;

        sealed class Skin
        {
            public Transform Bone;
            public Renderer Light, Painted;
            public float Since = 9f, Hard, Glow;
            public Color Colour = Gold, Tint = LitSkin;
        }

        readonly Dictionary<string, AnimationClip> _take = new Dictionary<string, AnimationClip>();
        readonly Dictionary<string, Transform> _bone = new Dictionary<string, Transform>();
        readonly Dictionary<string, Renderer> _part = new Dictionary<string, Renderer>();
        readonly Transform[][] _arms = new Transform[2][];
        readonly (Vector3 at, Quaternion turn)[][] _raised = new (Vector3, Quaternion)[2][];
        readonly (Vector3 at, Quaternion turn)[] _struck, _struckRight;
        readonly Skin[] _skins = new Skin[2];
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly ClipPoser _poser;
        readonly Transform _torso;
        readonly Vector3[] _tips;

        /// <param name="tips">Where a beater's head is, seen from its bone: right, left.</param>
        public DrumCaptainBody(Animator animator, AnimationClip[] clips, Vector3[] tips)
        {
            _tips = tips;
            foreach (AnimationClip clip in clips)
            {
                _take[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            foreach (Transform bone in animator.GetComponentsInChildren<Transform>(true))
            {
                _bone[bone.name] = bone;
                if (bone.TryGetComponent(out Renderer renderer))
                {
                    _part[bone.name] = renderer;
                }
            }

            _torso = _bone["Torso"];
            _poser = new ClipPoser(animator, "Drum Captain");
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "_r" : "_l";
                _arms[i] = Array.ConvertAll(Arm, name => _bone[name + side]);
                _skins[i] = new Skin { Bone = _bone["Skin" + side], Light = _part["DC_Light" + side], Painted = _part["DC_Skin" + side] };
            }

            // The right beater falls on the first beat of the marching take and the left one on the second.
            _raised[0] = Held(0, 1.62f * Beat);
            _raised[1] = Held(1, 0.62f * Beat);
            _struck = Held(1, 1f * Beat);
            _struckRight = Held(0, 0f);
        }

        public Transform this[string bone] => _bone[bone];
        public Renderer Part(string name) => _part[name];
        public AnimationClip Clip(string take) => _take[take];
        public float Length(string take) => _take[take].length;

        /// <summary>The head of a beater.</summary>
        public Vector3 Tip(bool left) => _bone[left ? "Beater_l" : "Beater_r"].TransformPoint(_tips[left ? 1 : 0]);
        public Vector3 SkinAt(bool left) => _skins[left ? 1 : 0].Bone.position;

        public void Destroy() => _poser.Destroy();

        public void Take(string name, float time, float fade, float deltaTime) => _poser.Pose(_take[name], time, fade, deltaTime);

        public void Loop(string name, float time, float fade, float deltaTime) => _poser.Pose(_take[name], Mathf.Repeat(time, _take[name].length), fade, deltaTime);

        /// <summary>Held back, an arm stays here in its take (beats), until so long before it strikes.</summary>
        const float HeldAt = 0.55f, HeldUntil = 0.45f;

        /// <summary>
        /// Which take a blow has, and how far into it she is on that beat (s). Up to its landing it takes as long as the beats give it, and after
        /// that it swings out at the beat's pace. The same for her and for her echo.
        /// </summary>
        public static (string take, float time) TakeOf(DrumCue cue, double beats)
        {
            (string take, float lands) = cue.Take switch
            {
                DrumTake.Stroke => (cue.Left ? "StrokeL" : "StrokeR", 1f),
                DrumTake.AboutTurn => (cue.Left ? "AboutTurnL" : "AboutTurn", 1f),
                DrumTake.Call => (cue.Left ? "CallL" : "Call", 1f),
                DrumTake.Gale => ("Call", 1f),
                DrumTake.Slam => ("Slam", 1f),
                DrumTake.Rise => ("Rise", 1f),
                DrumTake.Leap => ("Downbeat", 2f),
                DrumTake.Catch => ("Face", 2f),
                _ => (cue.Take.ToString(), 2f), // Downbeat, Broadside, Face, Find
            };
            float since = (float)(beats - cue.Start), long_ = (float)(cue.Land - cue.Start);
            float at = since >= long_ ? lands + since - long_
                : cue.IsHeld ? since < long_ - HeldUntil ? Mathf.Min(since, HeldAt) : 1f - (long_ - since)
                : since / long_ * lands;
            return (take, at * Beat);
        }

        /// <summary>Two beats of the marching take from the beat of the bar (s).</summary>
        public static float InStep(BeatClock clock) => (float)(clock.Beats - Math.Floor(clock.Beats / 2d) * 2d) * Beat;

        // ---- arms -------------------------------------------------------------------------------------------------------------

        (Vector3, Quaternion)[] Held(int side, float time)
        {
            _poser.Pose(_take["March"], time);
            return Array.ConvertAll(_arms[side], bone => (_torso.InverseTransformPoint(bone.position), Quaternion.Inverse(_torso.rotation) * bone.rotation));
        }

        void Hold(int side, (Vector3 at, Quaternion turn)[] pose, float weight)
        {
            if (weight <= 0f)
            {
                return;
            }

            for (int i = 0; i < pose.Length; i++)
            {
                Transform bone = _arms[side][i];
                bone.SetPositionAndRotation(Vector3.Lerp(bone.position, _torso.TransformPoint(pose[i].at), weight), Quaternion.Slerp(bone.rotation, _torso.rotation * pose[i].turn, weight));
            }
        }

        /// <summary>After the marching take: an arm stays up where the bar has a hole, and falls twice where it is doubled.</summary>
        /// <param name="rests">How far both beaters lie on the skins (0 to 1).</param>
        public void KeepBar(BeatClock clock, float rests = 0f)
        {
            double near = Math.Round(clock.Beats), whole = Math.Floor(clock.Beats);
            float off = (float)(clock.Beats - near);
            if (near >= 0d && !clock.IsStroke(near))
            {
                Hold(near % 2d < 0.5d ? 0 : 1, _raised[near % 2d < 0.5d ? 0 : 1], Mathf.SmoothStep(0f, 1f, (0.5f - Mathf.Abs(off)) / 0.2f));
            }

            if (whole >= 0d && clock.IsStroke(whole + 0.5d))
            {
                Hold(1, _struck, Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs((float)(clock.Beats - whole) - 0.5f) / 0.24f));
            }

            Hold(0, _struckRight, rests);
            Hold(1, _struck, rests);
        }

        // ---- skins ------------------------------------------------------------------------------------------------------------

        /// <summary>A skin gives and swings.</summary>
        public void Swing(bool left, float hard)
        {
            Skin skin = _skins[left ? 1 : 0];
            skin.Since = 0f;
            skin.Hard = hard;
        }

        /// <summary>A drum by itself, lit as hers is while nobody strikes it.</summary>
        public static void Shine(GameObject drum, float share)
        {
            var block = new MaterialPropertyBlock();
            foreach (Renderer part in drum.GetComponentsInChildren<Renderer>(true))
            {
                // Only the glowing parts know these.
                part.GetPropertyBlock(block);
                block.SetColor(ColorId, Gold);
                block.SetFloat(StrengthId, Lit * share);
                part.SetPropertyBlock(block);
            }
        }

        /// <summary>What a skin looks like now. White: it throws a blade back. Gold: it can be struck. Dark: it hangs slack.</summary>
        public void Shine(bool left, bool tight, bool loose, float share, float deltaTime)
        {
            Skin skin = _skins[left ? 1 : 0];
            skin.Since += deltaTime;
            Color colour = tight ? White : loose ? Gold : Dead;
            float glow = share * (tight ? 3.3f : loose ? Lit : 0.35f);
            // White comes at once, so that it is there with the stroke, and goes softly.
            float speed = tight ? 60f : 14f;
            skin.Colour = Color.Lerp(skin.Colour, colour, 1f - Mathf.Exp(-speed * deltaTime));
            skin.Tint = Color.Lerp(skin.Tint, Color.Lerp(Color.white, tight ? WhiteSkin : loose ? LitSkin : DeadSkin, share), 1f - Mathf.Exp(-speed * deltaTime));
            skin.Glow = Mathf.Lerp(skin.Glow, glow, 1f - Mathf.Exp(-speed * deltaTime));
            skin.Painted.GetPropertyBlock(_block);
            _block.SetColor(TintId, skin.Tint);
            skin.Painted.SetPropertyBlock(_block);
            skin.Light.GetPropertyBlock(_block);
            _block.SetColor(ColorId, skin.Colour);
            _block.SetFloat(StrengthId, skin.Glow);
            skin.Light.SetPropertyBlock(_block);

            float swing = skin.Hard * Mathf.Exp(-7f * skin.Since) * Mathf.Cos(46f * skin.Since);
            if (Mathf.Abs(swing) > 0.01f)
            {
                Vector3 out_ = (skin.Bone.position - _bone["Drum"].position).normalized;
                skin.Bone.position -= out_ * (Bulge * swing);
            }
        }
    }
}
