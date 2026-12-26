using System.Collections.Generic;
using Echo.Echoes;
using Echo.Player;
using Echo.Tutorial;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Leads somebody the party waits for to where the others are (N279): they stand in their own light, an arrow beside them shows
    /// the way to walk, and lights in their colour hop ahead of them along the way their partner took.
    /// </summary>
    public sealed class LeadingLights : MonoBehaviour
    {
        const float Reach = 20f;
        const float Every = 0.75f;
        const float Pace = 13f;
        const float Above = 0.9f;
        const float ArrowBeside = 1.7f;
        const float ArrowHigh = 1.15f;

        readonly List<Vector3> _way = new List<Vector3>();
        EchoMotes _motes;
        PupilLight _light;
        SpriteRenderer _arrow;
        float _next;
        float _shown;
        Vector3 _toward;

        /// <summary>Whom it leads; null for nobody.</summary>
        public PlayerController Leads { get; private set; }

        /// <summary>The way before them, crumb by crumb.</summary>
        public IReadOnlyList<Vector3> Way => _way;

        public int Flying => _motes.Flying;

        public static LeadingLights Create(Transform parent)
        {
            var lights = new GameObject("Leading Lights").AddComponent<LeadingLights>();
            lights.transform.SetParent(parent, false);
            lights._motes = new GameObject("Motes").AddComponent<EchoMotes>();
            lights._motes.transform.SetParent(lights.transform, false);
            lights._light = PupilLight.Create(lights.transform, "Waited For");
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
            Leads = who;
            Vector3 feet = who.transform.position;
            trail.Ahead(feet, Reach, _way);
            if (_way.Count == 0 || (_way[_way.Count - 1] - feet).sqrMagnitude < 1f)
            {
                _way.Add(end);
            }

            _light.Show(feet, who.Color);
            Vector3 toward = _way[Mathf.Min(1, _way.Count - 1)] - feet;
            toward.y = 0f;
            _toward = toward.sqrMagnitude > 0.01f ? toward.normalized : _toward;
            _next -= Time.deltaTime;
            if (_next <= 0f)
            {
                _next = Every;
                Hop(feet, _way.ToArray(), 1, Color.Lerp(who.Color, Color.white, 0.25f) * 1.5f);
            }
        }

        public void Stop()
        {
            if (Leads == null)
            {
                return;
            }

            Leads = null;
            _next = 0f;
            _light.Hide();
        }

        /// <summary>From one place to the next but one, until the way is at its end.</summary>
        void Hop(Vector3 from, Vector3[] way, int index, Color color)
        {
            int to = Mathf.Min(index, way.Length - 1);
            Vector3 target = way[to] + Vector3.up * Above;
            float time = Mathf.Clamp(Vector3.Distance(from, way[to]) / Pace, 0.12f, 1.2f);
            bool last = to == way.Length - 1;
            _motes.Send(from + Vector3.up * Above, () => target, 0f, time, 0.55f, 0f, 0.3f, color, color, fades: last,
                arrives: last ? null : () => Hop(way[to], way, to + 2, color));
        }

        void LateUpdate()
        {
            _shown = Mathf.MoveTowards(_shown, Leads != null ? 1f : 0f, Time.deltaTime * 4f);
            Camera view = Camera.main;
            _arrow.enabled = _shown > 0f && Leads != null && view != null;
            if (!_arrow.enabled)
            {
                return;
            }

            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
            Vector3 feet = Leads.transform.position;
            Transform arrow = _arrow.transform;
            arrow.position = feet + Vector3.up * ArrowHigh + _toward * (ArrowBeside + 0.25f * beat);
            arrow.rotation = view.transform.rotation * Quaternion.Euler(0f, 0f, GlyphSign.Angle(view, feet, feet + _toward));
            arrow.localScale = Vector3.one * (0.95f * _shown / Mathf.Max(0.01f, _arrow.sprite.bounds.size.y));
            Color color = Color.Lerp(Leads.Color, Color.white, 0.2f + 0.2f * beat);
            color.a = _shown;
            _arrow.color = color;
        }
    }
}
