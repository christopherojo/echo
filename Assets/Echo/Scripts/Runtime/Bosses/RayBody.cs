using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Holds the Mirror Ray's model the way a <see cref="RayPose"/> says: its wings bend at four joints and its tail at six,
    /// and both ripple a little on their own. The Ray, its reflection and its shadow are three of these.
    /// </summary>
    public sealed class RayBody
    {
        // The height about which it pitches and rolls.
        const float Middle = 1f;
        const float LidSwing = 112f;

        // How a wing's curl is shared among its three outer joints.
        static readonly float[] Curl = { 0f, 0.32f, 0.72f, 1f };

        sealed class Joint
        {
            public Transform Bone;
            public Joint Parent;

            /// <summary>Its turn within the root: at rest, and now.</summary>
            public Quaternion Rest, Now;
        }

        readonly Transform _root;
        readonly Joint[] _wingL, _wingR, _tail, _streamL, _streamR;
        readonly Joint _head, _crown, _lidL, _lidR;
        readonly Vector3 _hingeL, _hingeR;
        readonly Vector3 _crownAt;
        readonly List<Joint> _joints = new List<Joint>();
        float _time;

        /// <param name="root">Holds the model, which faces the root's +Z at rest.</param>
        public RayBody(Transform root)
        {
            _root = root;
            Joint body = Find("body", null);
            _head = Find("head", body);
            _crown = Find("crown", _head);
            _crownAt = _crown.Bone.localPosition;
            _wingL = Chain("wing_l", 4, body);
            _wingR = Chain("wing_r", 4, body);
            _tail = Chain("tail_", 6, body);
            _streamL = Chain("stream_l", 4, body);
            _streamR = Chain("stream_r", 4, body);
            _lidL = Find("lid_l", body);
            _lidR = Find("lid_r", body);
            _hingeL = Hinge(-1f);
            _hingeR = Hinge(1f);
        }

        /// <summary>The outer part of a wing (0 left, 1 right), where a low one cuts and where a parry meets it.</summary>
        public Vector3 WingEdge(int side) => (side == 0 ? _wingL : _wingR)[3].Bone.position;
        public Vector3 WingMiddle(int side) => (side == 0 ? _wingL : _wingR)[2].Bone.position;
        public Vector3 TailTip => _tail[5].Bone.position;

        /// <summary>The bone in the middle of it.</summary>
        public Transform Core => _joints[0].Bone;

        Joint Find(string name, Joint parent)
        {
            foreach (Transform one in _root.GetComponentsInChildren<Transform>(true))
            {
                if (one.name == name)
                {
                    Quaternion rest = Within(one);
                    var joint = new Joint { Bone = one, Parent = parent, Rest = rest, Now = rest };
                    _joints.Add(joint);
                    return joint;
                }
            }

            throw new System.InvalidOperationException($"The Ray's model has no bone '{name}'.");
        }

        Quaternion Within(Transform bone)
        {
            Quaternion turn = bone.localRotation;
            for (Transform up = bone.parent; up != null && up != _root; up = up.parent)
            {
                turn = up.localRotation * turn;
            }

            return turn;
        }

        Joint[] Chain(string name, int count, Joint first)
        {
            var chain = new Joint[count];
            for (int i = 0; i < count; i++)
            {
                chain[i] = Find($"{name}{i + 1}", i == 0 ? first : chain[i - 1]);
            }

            return chain;
        }

        /// <summary>About which a lid opens: across the relay's face, so that its lower rim swings out and up.</summary>
        static Vector3 Hinge(float side)
        {
            // The way a relay faces, from Art/Blender/Claude/MirrorRay/build.py.
            Vector3 face = new Vector3(side * 0.8f, 0.56f, -0.22f).normalized;
            Vector3 down = -(Vector3.up - face * Vector3.Dot(Vector3.up, face)).normalized;
            return Vector3.Cross(down, face).normalized;
        }

        /// <param name="floor">The water's height.</param>
        /// <param name="lidL">How far each relay's lid is up, 0 to 1.</param>
        /// <param name="lively">How much it ripples of itself, 0 to 1.</param>
        public void Show(in RayPose pose, float floor, float lidL, float lidR, float lively, float deltaTime)
        {
            _time += deltaTime;
            Quaternion turn = Quaternion.Euler(-pose.Pitch, pose.Heading, 0f) * Quaternion.AngleAxis(-pose.Roll, Vector3.forward);
            var middle = new Vector3(pose.Position.x, floor + pose.Height + Middle, pose.Position.y);
            _root.SetPositionAndRotation(middle - turn * Vector3.up * (Middle * _root.localScale.y), turn);
            Wing(_wingL, -1f, pose.WingL, pose.CurlL, lively);
            Wing(_wingR, 1f, pose.WingR, pose.CurlR, lively);
            for (int k = 0; k < _tail.Length; k++)
            {
                float share = (k + 1f) / _tail.Length;
                float sway = lively * 5f * share * Mathf.Sin(_time * 2.3f - k * 0.7f);
                Turn(_tail[k], Quaternion.AngleAxis(-pose.Tail * RayTail.Bend(k) + sway - pose.Roll * 0.25f * share, Vector3.up)
                    * Quaternion.AngleAxis(pose.TailUp * share + pose.Pitch * 0.2f * share, Vector3.right));
            }

            Stream(_streamL, -1f, pose, lively);
            Stream(_streamR, 1f, pose, lively);
            Quaternion nod = Quaternion.AngleAxis(lively * 2.5f * Mathf.Sin(_time * 1.1f), Vector3.up) * Quaternion.AngleAxis(-pose.Pitch * 0.15f, Vector3.right);
            Turn(_head, nod);
            Turn(_crown, nod * Quaternion.AngleAxis(_time * 24f, Vector3.up));
            Turn(_lidL, Quaternion.AngleAxis(LidSwing * lidL, _hingeL));
            Turn(_lidR, Quaternion.AngleAxis(LidSwing * lidR, _hingeR));
            foreach (Joint joint in _joints)
            {
                // The body's own bone never moves within the root.
                if (joint.Parent != null)
                {
                    joint.Bone.localRotation = Quaternion.Inverse(joint.Parent.Now) * joint.Now;
                }
            }

            _crown.Bone.localPosition = _crownAt;
            _crown.Bone.position += _root.up * (0.12f * _root.localScale.y * Mathf.Sin(_time * 1.7f));
        }

        void Wing(Joint[] wing, float side, float up, float curl, float lively)
        {
            for (int k = 0; k < wing.Length; k++)
            {
                float ripple = lively * (4f + 3f * k) * Mathf.Sin(_time * 2.6f - k * 0.85f);
                Turn(wing[k], Quaternion.AngleAxis(side * (up + curl * Curl[k] + ripple), Vector3.forward));
            }
        }

        void Stream(Joint[] stream, float side, in RayPose pose, float lively)
        {
            for (int k = 0; k < stream.Length; k++)
            {
                float share = (k + 1f) / stream.Length;
                float aside = 9f * Mathf.Sin(_time * 2.9f - k + side) - (pose.Tail + pose.Roll) * 0.4f;
                float up = (4f + 8f * lively) * Mathf.Sin(_time * 2.1f - k * 0.9f) + pose.TailUp * 0.5f;
                Turn(stream[k], Quaternion.AngleAxis(aside * share, Vector3.up) * Quaternion.AngleAxis(up * share, Vector3.right));
            }
        }

        static void Turn(Joint joint, Quaternion by) => joint.Now = by * joint.Rest;
    }
}
