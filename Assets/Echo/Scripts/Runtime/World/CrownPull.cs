using Echo.Audio;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The pull of the crown: a small light that leaves whoever holds the newest piece and flies ahead to the way out of the
    /// stage, leaving a thread of gold behind it for a moment. Nobody is told where to go; the pieces want to each other.
    /// </summary>
    public sealed class CrownPull : MonoBehaviour
    {
        const float Speed = 11f;
        const float Furthest = 34f;
        const float TrailTime = 1.7f;

        Vector3 _from;
        Vector3 _to;
        float _seconds;
        float _time;
        Light _light;

        /// <summary>From there to the way out nearest to it. Without one, nothing.</summary>
        public static CrownPull FromTo(Vector3 from)
        {
            StageExit nearest = null;
            foreach (StageExit exit in FindObjectsByType<StageExit>(FindObjectsSortMode.None))
            {
                if (nearest == null || (exit.transform.position - from).sqrMagnitude < (nearest.transform.position - from).sqrMagnitude)
                {
                    nearest = exit;
                }
            }

            return nearest != null ? Fly(from, nearest.transform.position) : null;
        }

        public static CrownPull Fly(Vector3 from, Vector3 to)
        {
            var pull = new GameObject("Crown Pull").AddComponent<CrownPull>();
            Vector3 way = to - from;
            pull._from = from + Vector3.up * 1.2f;
            pull._to = from + Vector3.ClampMagnitude(way, Furthest) + Vector3.up * 1.8f;
            pull._seconds = Mathf.Max(1.2f, (pull._to - pull._from).magnitude / Speed);
            pull.transform.position = pull._from;
            pull.Build();
            SoundPlayer.PlayCue(lib => lib.FlaskRefill, volume: 0.45f, pitchJitter: 0f, cooldown: 0.1f, worldPos: from);
            return pull;
        }

        void Build()
        {
            CrownArt art = CrownArt.Load();
            if (art.Veil != null)
            {
                var trail = gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = art.Veil;
                trail.time = TrailTime;
                trail.minVertexDistance = 0.12f;
                trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(1f, 0.02f));
                trail.numCapVertices = 3;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var fade = new Gradient();
                fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.35f, 0.4f), new GradientAlphaKey(0f, 1f) });
                trail.colorGradient = fade;
            }

            _light = gameObject.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.8f, 0.45f);
            _light.range = 6f;
            _light.intensity = 3f;
            var glow = gameObject.AddComponent<SmallLight>();
            glow.SetColor(new Color(1.4f, 1.05f, 0.5f));
            glow.SetReach(5f);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _time += Time.deltaTime;
            float t = Mathf.Clamp01(_time / _seconds);
            // It hesitates, then goes; a slow wave to both sides, and a little over everything on the way.
            float way = Mathf.Pow(t, 1.7f);
            Vector3 along = _to - _from;
            Vector3 aside = Vector3.Cross(Vector3.up, along).normalized;
            transform.position = Vector3.Lerp(_from, _to, way)
                + aside * (Mathf.Sin(t * Mathf.PI * 3f) * 0.7f * Mathf.Sin(t * Mathf.PI))
                + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 1.6f);
            _light.intensity = 3f * Mathf.Clamp01((_seconds + 0.6f - _time) / 0.6f);
            if (_time > _seconds + TrailTime)
            {
                Destroy(gameObject);
            }
        }
    }
}
