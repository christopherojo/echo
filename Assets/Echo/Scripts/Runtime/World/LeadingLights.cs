using System.Collections.Generic;
using Echo.Player;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Leads somebody the party waits for to where the others are (N279): a small arrow in their colour beside them turns to the way
    /// their partner took. Nothing else shines, and it goes while they walk that way (<see cref="WayHint"/>, N294).
    /// </summary>
    public sealed class LeadingLights : MonoBehaviour
    {
        const float Reach = 20f;

        // Beside the body and not before it: there the guard would hide it from the camera behind them.
        const float Beside = 0.95f;
        const float High = 0.8f;
        const float Size = 0.55f;
        const float Strength = 0.85f;

        readonly List<Vector3> _way = new List<Vector3>();
        SpriteRenderer _arrow;
        WayHint _hint;
        PlayerController _who;
        Vector3 _toward = Vector3.forward;
        float _side = 1f;

        /// <summary>Whom it leads; null for nobody.</summary>
        public PlayerController Leads { get; private set; }

        /// <summary>The way before them, crumb by crumb.</summary>
        public IReadOnlyList<Vector3> Way => _way;

        /// <summary>How much of the arrow is there, 0 to 1.</summary>
        public float Shown => _hint.Shown;

        public static LeadingLights Create(Transform parent, StageTravelConfig config)
        {
            var lights = new GameObject("Leading Arrow").AddComponent<LeadingLights>();
            lights.transform.SetParent(parent, false);
            lights._hint = new WayHint(config.ArrowFade, config.ArrowAgain, config.ArrowPace);
            lights._arrow = new GameObject("Arrow").AddComponent<SpriteRenderer>();
            lights._arrow.transform.SetParent(lights.transform, false);
            lights._arrow.sprite = EchoGlyphs.Load().Arrow;
            lights._arrow.enabled = false;
            return lights;
        }

        /// <summary>Every frame, as long as they are to be led.</summary>
        /// <param name="trail">The way of whoever is there already.</param>
        /// <param name="end">Where it ends.</param>
        public void Lead(PlayerController who, Trail trail, Vector3 end)
        {
            Leads = _who = who;
            Vector3 feet = who.transform.position;
            trail.Ahead(feet, Reach, _way);
            if (_way.Count == 0 || (_way[_way.Count - 1] - feet).sqrMagnitude < 1f)
            {
                _way.Add(end);
            }

            Vector3 toward = _way[Mathf.Min(1, _way.Count - 1)] - feet;
            toward.y = 0f;
            _toward = toward.sqrMagnitude > 0.01f ? toward.normalized : _toward;
            _hint.Lead(Time.deltaTime, feet, _toward);
        }

        public void Stop() => Leads = null;

        void LateUpdate()
        {
            if (Leads == null)
            {
                _hint.Rest(Time.deltaTime);
            }

            Camera view = Camera.main;
            _arrow.enabled = _hint.Shown > 0f && _who != null && view != null;
            if (!_arrow.enabled)
            {
                return;
            }

            // On the side the way goes to; straight on, it stays where it was.
            Vector3 right = view.transform.right;
            float across = Vector3.Dot(_toward, right);
            float side = Mathf.Abs(across) > 0.25f ? Mathf.Sign(across) : _side < 0f ? -1f : 1f;
            _side = Mathf.MoveTowards(_side, side, Time.deltaTime * 5f);

            Vector3 feet = _who.transform.position;
            Transform arrow = _arrow.transform;
            arrow.position = feet + Vector3.up * High + right * (Beside * _side) + _toward * (0.06f * Mathf.Sin(Time.time * 3f));
            arrow.rotation = view.transform.rotation * Quaternion.Euler(0f, 0f, GlyphSign.Angle(view, feet, feet + _toward));
            arrow.localScale = Vector3.one * (Size / Mathf.Max(0.01f, _arrow.sprite.bounds.size.y));
            Color color = _who.Color;
            color.a = Strength * _hint.Shown;
            _arrow.color = color;
        }
    }
}
