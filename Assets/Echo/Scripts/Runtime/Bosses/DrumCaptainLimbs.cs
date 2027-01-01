using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the Drum Captain's takes don't have is added to the pose here: she leans, bows, turns her head, lets a beater go round or come
    /// down lower. For her own body and for her echo's alike. Her bones hang side by side from one root, so a limb is turned bone by bone about
    /// its joint. Every take sets every bone, so nothing adds up from frame to frame.
    /// </summary>
    public sealed class DrumCaptainLimbs
    {
        static readonly string[] ArmBones = { "Upper", "Lower", "Hand", "Fingers", "Tips", "Thumb", "Beater" };
        static readonly string[] HeadBones = { "Head", "Plume", "PlumeLow", "Plait", "PlaitLow" };

        /// <summary>A beater comes down to here for a great blow, and goes round at this height in an about-face, over the ground (m).</summary>
        const float OnTheGround = 0.18f, AtTheChest = 1.15f;

        /// <summary>So much of a beat before a blow it comes down, and so long it stays there.</summary>
        const float ComesDown = 0.4f, StaysDown = 0.35f;

        readonly Transform[][] _arms = new Transform[2][];
        readonly Transform[] _head, _above;
        readonly Transform _hip, _neck;
        readonly Vector3[] _tips;

        /// <param name="body">The model, or a copy of it.</param>
        /// <param name="tips">Where a beater's head is, seen from its bone: right, left.</param>
        public DrumCaptainLimbs(Transform body, Vector3[] tips)
        {
            _tips = tips;
            var bones = new Dictionary<string, Transform>();
            foreach (Transform bone in body.GetComponentsInChildren<Transform>(true))
            {
                bones[bone.name] = bone;
            }

            _hip = bones["Hip"];
            _neck = bones["Head"];
            _head = System.Array.ConvertAll(HeadBones, name => bones[name]);
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "_r" : "_l";
                _arms[i] = System.Array.ConvertAll(ArmBones, name => bones[name + side]);
            }

            // Everything over the hips; the legs and the gown stay where they are.
            var above = new List<Transform>(_head) { bones["Torso"], bones["Drum"], bones["Flag"], bones["FlagLow"], bones["Skin_r"], bones["Skin_l"] };
            above.AddRange(_arms[0]);
            above.AddRange(_arms[1]);
            _above = above.ToArray();
        }

        Transform Beater(bool left) => _arms[left ? 1 : 0][ArmBones.Length - 1];
        public Vector3 Tip(bool left) => Beater(left).TransformPoint(_tips[left ? 1 : 0]);

        static void Turn(Transform[] bones, Vector3 about, Quaternion by)
        {
            foreach (Transform bone in bones)
            {
                bone.SetPositionAndRotation(about + by * (bone.position - about), by * bone.rotation);
            }
        }

        /// <summary>All of her over the hips goes forward (degrees), or back below 0.</summary>
        public void Lean(Vector3 ahead, float degrees) => Turn(_above, _hip.position, Quaternion.AngleAxis(degrees, Vector3.Cross(Vector3.up, ahead)));

        /// <summary>Her head turns to one side and the other: to her right (degrees).</summary>
        public void TurnHead(float degrees) => Turn(_head, _neck.position, Quaternion.AngleAxis(degrees, Vector3.up));

        /// <summary>A whole arm turns about its shoulder.</summary>
        public void TurnArm(bool left, Quaternion by)
        {
            Transform[] arm = _arms[left ? 1 : 0];
            Turn(arm, arm[0].position, by);
        }

        /// <summary>A beater turns in her fist (degrees).</summary>
        public void Twirl(bool left, Vector3 axis, float degrees)
        {
            Transform beater = Beater(left);
            beater.rotation = Quaternion.AngleAxis(degrees, axis) * beater.rotation;
        }

        /// <summary>The arm sinks until the head of the beater is this high (m, in the world); it never goes up for it.</summary>
        void Lower(bool left, float to, float weight)
        {
            Vector3 shoulder = _arms[left ? 1 : 0][0].position, arm = Tip(left) - shoulder, flat = new Vector3(arm.x, 0f, arm.z);
            float length = arm.magnitude;
            if (weight <= 0f || flat.sqrMagnitude < 0.01f || Tip(left).y <= to)
            {
                return;
            }

            float now = Mathf.Asin(Mathf.Clamp(arm.y / length, -1f, 1f)), wants = Mathf.Asin(Mathf.Clamp((to - shoulder.y) / length, -0.95f, 1f));
            TurnArm(left, Quaternion.AngleAxis(Mathf.Clamp((now - wants) * Mathf.Rad2Deg, 0f, 50f) * weight, Vector3.Cross(Vector3.up, flat.normalized)));
        }

        /// <summary>What a blow has besides its take: her great blow goes down to the ground, and the beater of an about-face meets people, not the air over them.</summary>
        /// <param name="ground">How high the ground is (m).</param>
        public void Strike(DrumCue cue, double beats, Vector3 ahead, float ground)
        {
            float off = (float)(beats - cue.Land), weight = off < 0f ? Mathf.SmoothStep(0f, 1f, 1f + off / ComesDown) : Mathf.SmoothStep(1f, 0f, (off - StaysDown) / 0.4f);
            if (weight <= 0f)
            {
                return;
            }

            if (cue.Take == DrumTake.Downbeat || cue.Take == DrumTake.Leap)
            {
                Lean(ahead, 13f * weight);
                Lower(false, ground + OnTheGround, weight);
                Lower(true, ground + OnTheGround, weight);
            }
            else if (cue.Take == DrumTake.AboutTurn)
            {
                Lower(cue.Left, ground + AtTheChest, weight);
            }
        }
    }
}
