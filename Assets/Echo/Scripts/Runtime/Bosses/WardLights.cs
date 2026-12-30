using System.Collections.Generic;
using Echo.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// What the bells of the Guard-lord's ward show, so that nobody needs a word for it. A bell, the light that runs from it to her and the light that
    /// runs to it from its player's feet have that player's colour. Round all of them a ring of light closes at the same moment: that is
    /// when to strike. From the first one struck a light goes over the floor to each that still waits, and the ring there closes with it: that
    /// is the time left. After a joint stroke a light in each colour goes on from the old bell to the next one, which wakes as it arrives.
    /// </summary>
    public sealed class WardLights
    {
        const int Steps = 40, Dashes = 3;

        /// <summary>Of the ring round a bell: open, and closed (m).</summary>
        const float Open = 2.1f, Closed = 0.92f;

        /// <summary>So far toward the camera, so that the stand doesn't cut it (m).</summary>
        const float Nearer = 0.7f;

        /// <summary>The lights on the floor begin and end this far in front of a bell (m).</summary>
        const float InFront = 1.1f;

        /// <summary>This near to their bell nobody has to be led there (m).</summary>
        const float AtTheBell = 3.2f;

        const float DashLength = 0.9f, DashSpeed = 7f;

        /// <summary>Two who change places pass each other: each light keeps this far to its own side (m).</summary>
        const float Lane = 0.45f;

        const float FlashTime = 0.45f, HaloAlpha = 0.34f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");

        /// <summary>What belongs to one bell.</summary>
        sealed class Lamp
        {
            public Transform Halo, Line;
            public Renderer HaloLight, LineLight;
            public Transform[] Beads;
            public Renderer[] BeadLights;
            public LineRenderer Ring, Path, Way;
            public LineRenderer[] Dashes;
            public float Flash;

            /// <summary>On the floor in front of it.</summary>
            public Vector3 Foot;
        }

        readonly Lamp[] _lamps;
        readonly GuardLordConfig _config;
        readonly float _beadSpeed;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        /// <param name="lines">One for each bell, from it to her; the pivot is at her end.</param>
        /// <param name="beads">As many for each bell.</param>
        public WardLights(Transform parent, GuardLordConfig config, IReadOnlyList<Transform> halos, IReadOnlyList<Transform> lines, IReadOnlyList<Transform> beads, float beadSpeed)
        {
            _config = config;
            _beadSpeed = beadSpeed;
            _lamps = new Lamp[halos.Count];
            int each = beads.Count / Mathf.Max(1, halos.Count);
            for (int i = 0; i < _lamps.Length; i++)
            {
                var lamp = _lamps[i] = new Lamp { Halo = halos[i], Line = lines[i], HaloLight = halos[i].GetComponentInChildren<Renderer>(true), LineLight = lines[i].GetComponentInChildren<Renderer>(true) };
                Material glow = lamp.HaloLight.sharedMaterial;
                lamp.Beads = new Transform[each];
                lamp.BeadLights = new Renderer[each];
                for (int k = 0; k < each; k++)
                {
                    lamp.Beads[k] = beads[i * each + k];
                    lamp.BeadLights[k] = lamp.Beads[k].GetComponentInChildren<Renderer>(true);
                }

                Vector3 inward = lamp.Line.position - lamp.Halo.position;
                inward.y = 0f;
                lamp.Foot = new Vector3(lamp.Halo.position.x, lamp.Line.position.y + 0.03f, lamp.Halo.position.z) + inward.normalized * InFront;
                lamp.Ring = Stroke(parent, glow, "Bell Ring", Steps, flat: false);
                lamp.Path = Stroke(parent, glow, "Bell Path", 2, flat: true);
                lamp.Way = Stroke(parent, glow, "Bell Way", 2, flat: true);
                lamp.Dashes = new LineRenderer[Dashes];
                for (int k = 0; k < Dashes; k++)
                {
                    lamp.Dashes[k] = Stroke(parent, glow, "Bell Dash", 2, flat: true);
                }
            }
        }

        /// <summary>This bell flares up: it was struck, or somebody else should have done it.</summary>
        public void Flash(int bell) => _lamps[bell].Flash = 1f;

        /// <param name="beat">How far the ring of light that says when has closed (0 to 1, and over 1 just after it); below 0 there is none.</param>
        public void Show(float deltaTime, WardBells bells, bool warded, float beat, IReadOnlyList<PlayerController> players)
        {
            float rested = Mathf.Clamp01(1f - bells.RestLeft / Mathf.Max(0.01f, _config.TogetherRest));
            bool rests = bells.RestLeft > 0f, due = bells.IsRunning;
            beat = bells.Together && !rests && !due ? beat : -1f;
            for (int i = 0; i < _lamps.Length; i++)
            {
                Lamp lamp = _lamps[i];
                lamp.Flash = Mathf.MoveTowards(lamp.Flash, 0f, deltaTime / FlashTime);
                int whose = bells.Whose(i);
                PlayerController owner = whose >= 0 && whose < players.Count ? players[whose] : null;
                bool used = warded && owner != null;
                Color color = owner != null ? owner.Color : Color.white;
                bool waits = used && !bells.IsStruck(i), feeds = waits && !rests;
                lamp.Line.gameObject.SetActive(feeds);
                Tint(lamp.LineLight, color, 1f);
                Halo(lamp, used, rests ? rested : feeds ? 1f : 0f, color, beat, i);
                Beads(lamp, feeds, color);
                if (!waits)
                {
                    Hide(lamp);
                    continue;
                }

                // How much of its time is gone, and from where the light comes.
                float gone = due ? bells.Gone : rested;
                Lamp from = _lamps[due ? bells.First : (i + bells.Count - 1) % bells.Count];
                Travel(lamp, due || rests, from.Foot, gone, color);
                Ring(lamp, due ? gone : beat, due, color);
                Lead(lamp, feeds && !due && bells.Together, owner.transform.position, color);
            }
        }

        /// <summary>The light round it. Struck, it hangs there small and steady: that one is done.</summary>
        void Halo(Lamp lamp, bool used, float awake, Color color, float beat, int bell)
        {
            lamp.Halo.gameObject.SetActive(used || lamp.Flash > 0f);
            float swell = awake > 0f ? awake * (1f + 0.12f * Mathf.Sin(Time.time * 7f + bell)) : 0.55f;
            lamp.Halo.localScale = Vector3.one * (Mathf.Max(0.05f, used ? swell : 0f) + 0.9f * lamp.Flash);
            bool now = beat >= 1f && awake >= 1f;
            Tint(lamp.HaloLight, Color.Lerp(color, Color.white, now ? 0.35f : 0f), Mathf.Min(0.9f, (awake > 0f && !now ? HaloAlpha : 0.6f) + 0.4f * lamp.Flash));
        }

        /// <summary>Light running to her: this bell feeds the ward.</summary>
        void Beads(Lamp lamp, bool feeds, Color color)
        {
            Vector3 from = lamp.Halo.position, to = lamp.Line.position;
            from.y = to.y;
            float length = Mathf.Max(0.1f, (to - from).magnitude);
            for (int k = 0; k < lamp.Beads.Length; k++)
            {
                lamp.Beads[k].gameObject.SetActive(feeds);
                if (feeds)
                {
                    lamp.Beads[k].position = Vector3.Lerp(from, to, Mathf.Repeat(Time.time * _beadSpeed / length + k / (float)lamp.Beads.Length, 1f)) + Vector3.up * 0.1f;
                    Tint(lamp.BeadLights[k], color, 1f);
                }
            }
        }

        /// <summary>The light on its way here over the floor: it arrives as the time is over.</summary>
        void Travel(Lamp lamp, bool on, Vector3 from, float gone, Color color)
        {
            Vector3 way = lamp.Foot - from;
            on &= way.sqrMagnitude > 0.01f;
            Vector3 side = on ? Vector3.Cross(Vector3.up, way.normalized) * Lane : Vector3.zero;
            Vector3 begins = from + side, ends = lamp.Foot + side;
            Draw(lamp.Path, begins, ends, 0.07f, color, on ? 0.3f : 0f);
            Draw(lamp.Way, begins, Vector3.Lerp(begins, ends, gone), 0.24f, color, on && gone > 0.01f ? 0.95f : 0f);
        }

        /// <summary>From its player's feet to it, while they are further off.</summary>
        void Lead(Lamp lamp, bool on, Vector3 feet, Color color)
        {
            Vector3 from = feet;
            from.y = lamp.Foot.y;
            Vector3 way = lamp.Foot - from;
            float length = way.magnitude;
            on &= length > AtTheBell;
            for (int k = 0; k < Dashes; k++)
            {
                float along = Mathf.Repeat(Time.time * DashSpeed / Mathf.Max(1f, length) + k / (float)Dashes, 1f) * length;
                Vector3 step = on ? way / length : Vector3.forward;
                float alpha = on ? 0.85f * Mathf.Clamp01(Mathf.Min(along - 0.6f, length - along)) : 0f;
                Draw(lamp.Dashes[k], from + step * Mathf.Max(0f, along - DashLength), from + step * along, 0.13f, color, alpha);
            }
        }

        /// <param name="closed">How far it has closed (0 to 1). A little over 1 it stands closed and fades; below 0 there is none.</param>
        /// <param name="due">The time runs: it is all there from the start.</param>
        void Ring(Lamp lamp, float closed, bool due, Color color)
        {
            float shut = Mathf.Clamp01(closed), after = Mathf.Clamp01((closed - 1f) * 5f);
            float alpha = closed < 0f ? 0f : closed > 1f ? 1f - after : due ? 1f : Mathf.Lerp(0.15f, 0.9f, shut);
            lamp.Ring.enabled = alpha > 0.01f;
            if (!lamp.Ring.enabled)
            {
                return;
            }

            Camera view = Camera.main;
            Transform seen = view != null ? view.transform : lamp.Halo;
            Vector3 middle = lamp.Halo.position + (seen.position - lamp.Halo.position).normalized * Nearer;
            float radius = Mathf.Lerp(Open, Closed, shut) + 0.3f * after;
            for (int k = 0; k < Steps; k++)
            {
                float angle = k * Mathf.PI * 2f / Steps;
                lamp.Ring.SetPosition(k, middle + (seen.right * Mathf.Cos(angle) + seen.up * Mathf.Sin(angle)) * radius);
            }

            lamp.Ring.widthMultiplier = due ? 0.16f : Mathf.Lerp(0.05f, 0.14f, shut);
            Tint(lamp.Ring, Color.Lerp(color, Color.white, closed > 1f ? 0.7f : 0f), alpha);
        }

        static void Hide(Lamp lamp)
        {
            lamp.Ring.enabled = lamp.Path.enabled = lamp.Way.enabled = false;
            foreach (LineRenderer dash in lamp.Dashes)
            {
                dash.enabled = false;
            }
        }

        void Draw(LineRenderer line, Vector3 from, Vector3 to, float width, Color color, float alpha)
        {
            line.enabled = alpha > 0.01f;
            if (line.enabled)
            {
                line.SetPosition(0, from);
                line.SetPosition(1, to);
                line.widthMultiplier = width;
                Tint(line, color, alpha);
            }
        }

        void Tint(Renderer renderer, Color color, float alpha)
        {
            _block.SetColor(ColorId, color);
            _block.SetFloat(AlphaId, alpha);
            renderer.SetPropertyBlock(_block);
        }

        static LineRenderer Stroke(Transform parent, Material glow, string name, int points, bool flat)
        {
            var thing = new GameObject(name);
            thing.transform.SetParent(parent, false);
            thing.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var line = thing.AddComponent<LineRenderer>();
            line.sharedMaterial = glow;
            line.useWorldSpace = true;
            line.alignment = flat ? LineAlignment.TransformZ : LineAlignment.View;
            line.positionCount = points;
            line.loop = !flat;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
