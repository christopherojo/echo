using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Echoes
{
    /// <summary>Drops of echo light on their way from one place to another, along an arc: what a fountain gives, and how it calls.</summary>
    public sealed class EchoMotes : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static Material _material;

        sealed class Mote
        {
            public Transform Body;
            public Renderer Look;
            public Vector3 From;
            public Func<Vector3> To;
            public Action Arrives;
            public Color First, Last;
            public float Age, Time, Arc, Side, Size;
            public bool Fades, Busy;
        }

        readonly List<Mote> _motes = new List<Mote>();
        MaterialPropertyBlock _block;

        /// <summary>How many are under way.</summary>
        public int Flying { get; private set; }

        /// <param name="to">Asked every frame, so that they follow whoever walks on.</param>
        /// <param name="wait">Before it sets out (s).</param>
        /// <param name="time">On its way (s).</param>
        /// <param name="arc">How high it rises over the straight line (m).</param>
        /// <param name="side">How far it swings out to one side (m).</param>
        /// <param name="fades">It goes out before it is there; otherwise it goes into what it flies to.</param>
        public void Send(Vector3 from, Func<Vector3> to, float wait, float time, float arc, float side, float size, Color first, Color last, bool fades = false, Action arrives = null)
        {
            Mote mote = null;
            foreach (Mote one in _motes)
            {
                if (!one.Busy)
                {
                    mote = one;
                    break;
                }
            }

            if (mote == null)
            {
                mote = Make();
                _motes.Add(mote);
            }

            (mote.From, mote.To, mote.Arrives, mote.First, mote.Last) = (from, to, arrives, first, last);
            (mote.Age, mote.Time, mote.Arc, mote.Side, mote.Size, mote.Fades, mote.Busy) = (-wait, Mathf.Max(0.05f, time), arc, side, size, fades, true);
        }

        Mote Make()
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Mote";
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.SetActive(false);
            var look = body.GetComponent<Renderer>();
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            if (_material == null)
            {
                Shader glow = Shader.Find("Echo/Glow");
                _material = glow != null ? new Material(glow) { name = "Echo Motes", hideFlags = HideFlags.DontSave } : null;
            }

            if (_material != null)
            {
                look.sharedMaterial = _material;
            }

            return new Mote { Body = body.transform, Look = look };
        }

        void Update()
        {
            float deltaTime = Time.deltaTime;
            Flying = 0;
            // By number: what arrives may send others.
            for (int i = 0; i < _motes.Count; i++)
            {
                Mote mote = _motes[i];
                if (!mote.Busy)
                {
                    continue;
                }

                mote.Age += deltaTime;
                if (mote.Age >= mote.Time)
                {
                    mote.Busy = false;
                    mote.Body.gameObject.SetActive(false);
                    mote.Arrives?.Invoke();
                    continue;
                }

                Flying++;
                if (mote.Age >= 0f)
                {
                    Draw(mote, mote.Age / mote.Time);
                }
            }
        }

        void Draw(Mote mote, float t)
        {
            Vector3 at = Along(mote, t), ahead = Along(mote, Mathf.Min(1f, t + 0.02f)) - at;
            float size = mote.Size * Mathf.Clamp01(t * 8f) * (mote.Fades ? Mathf.Clamp01((1f - t) * 3f) : Mathf.Lerp(1f, 0.6f, t));
            mote.Body.gameObject.SetActive(true);
            mote.Body.SetPositionAndRotation(at, ahead.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(ahead) : Quaternion.identity);
            // Drawn out along its way: one sees where it is going.
            mote.Body.localScale = new Vector3(size, size, size * 2.1f);
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(BaseColorId, Color.Lerp(mote.First, mote.Last, t * t));
            mote.Look.SetPropertyBlock(_block);
        }

        static Vector3 Along(Mote mote, float t)
        {
            Vector3 to = mote.To();
            float eased = t * t * (3f - 2f * t), swing = 4f * t * (1f - t);
            Vector3 way = to - mote.From;
            Vector3 beside = new Vector3(way.z, 0f, -way.x).normalized;
            return Vector3.Lerp(mote.From, to, eased) + Vector3.up * (mote.Arc * swing) + beside * (mote.Side * swing);
        }
    }
}
