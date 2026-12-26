using System;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>A light that flies in a high bow from one place to another and leaves a trail: one sees what belongs to what.</summary>
    public sealed class SealFlight : MonoBehaviour
    {
        Vector3 _from, _to;
        float _time, _length, _size;
        Action _there;
        bool _arrived;

        /// <param name="time">How long it takes (s).</param>
        /// <param name="size">How wide it is (m).</param>
        /// <param name="there">Called once, as it arrives.</param>
        public static SealFlight Send(Transform parent, Material glow, Vector3 from, Vector3 to, float time, float size, Action there = null)
        {
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Seal Light Flying";
            Destroy(ball.GetComponent<Collider>());
            ball.transform.SetParent(parent, false);
            ball.transform.position = from;
            ball.transform.localScale = Vector3.one * size;
            var renderer = ball.GetComponent<Renderer>();
            renderer.sharedMaterial = glow;
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            var trail = ball.AddComponent<TrailRenderer>();
            trail.sharedMaterial = glow;
            trail.time = 0.45f;
            trail.widthCurve = AnimationCurve.Linear(0f, size * 0.7f, 1f, 0f);
            trail.minVertexDistance = 0.4f;
            trail.shadowCastingMode = ShadowCastingMode.Off;

            var flight = ball.AddComponent<SealFlight>();
            flight._from = from;
            flight._to = to;
            flight._length = Mathf.Max(0.05f, time);
            flight._size = size;
            flight._there = there;
            return flight;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _time += Time.deltaTime;
            float u = Mathf.Clamp01(_time / _length);
            float along = u * u * (3f - 2f * u);
            float bow = Mathf.Min(9f, Vector3.Distance(_from, _to) * 0.22f);
            transform.position = Vector3.Lerp(_from, _to, along) + Vector3.up * (bow * 4f * along * (1f - along));
            if (u < 1f)
            {
                return;
            }

            if (!_arrived)
            {
                _arrived = true;
                _there?.Invoke();
            }

            // The trail runs out before it is gone.
            transform.localScale = Vector3.one * (_size * Mathf.Max(0f, 1f - (_time - _length) / 0.2f));
            if (_time > _length + 0.6f)
            {
                Destroy(gameObject);
            }
        }
    }
}
