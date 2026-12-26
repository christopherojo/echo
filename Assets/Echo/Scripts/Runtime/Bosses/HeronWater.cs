using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the Lantern Heron does to the water of its court. While it is hard to see, ripples run in to where its bill is about to
    /// strike; in the light its body says enough. And where its echo strikes the water swells, and shoots up.
    /// </summary>
    public sealed class HeronWater
    {
        /// <summary>A ring runs in from this far, and takes this long (m, s).</summary>
        const float From = 3.1f, To = 0.35f, Round = 0.55f;

        /// <summary>Water shoots up this fast, sinks back, and is gone after so long (s); before that it swells for this long.</summary>
        const float RiseTime = 0.07f, GoneTime = 0.5f, SwellTime = 0.35f;

        /// <summary>Its height as a share of the model's (4.6 m), and how high and how wide it swells beside that.</summary>
        const float Tall = 0.6f, Swell = 0.16f, SwellWide = 0.6f;

        /// <summary>Ripples, not breakers: so high, and so wide beside those (m, share).</summary>
        const float Crest = 0.09f, Width = 0.26f;

        static readonly Color Foam = new Color(0.87f, 0.93f, 1f), Deep = new Color(0.32f, 0.52f, 0.8f);

        /// <summary>One place in the water: two rings, and the hump it makes at last.</summary>
        sealed class Omen
        {
            public WaterRing[] Rings;
            public Transform Hump;

            public void Hide()
            {
                foreach (WaterRing ring in Rings)
                {
                    ring.Hide();
                }

                Hump.gameObject.SetActive(false);
            }
        }

        readonly Transform _parent;
        readonly Rect _ground;
        readonly float _floor;
        readonly Material _plain, _foam, _debris;
        readonly GameObject _spout;
        readonly List<Omen> _omens = new List<Omen>();
        readonly List<(Transform Spout, float Time)> _spouts = new List<(Transform, float)>();

        /// <param name="ground">The square round the court.</param>
        /// <param name="plain">The rings, and their lips.</param>
        /// <param name="spout">A template, inactive, its foot at its origin.</param>
        public HeronWater(Transform parent, Rect ground, float floor, Material plain, Material foam, Material debris, GameObject spout)
        {
            _parent = parent;
            _ground = ground;
            _floor = floor;
            _plain = plain;
            _foam = foam;
            _debris = debris;
            _spout = spout;
            spout.SetActive(false);
        }

        /// <summary>How many places tremble now, for tests.</summary>
        public int Trembling { get; private set; }

        /// <param name="hidden">How hard it is to see (0 to 1): so clearly the water shows where its bill comes down.</param>
        public void Show(HeronBrain brain, float hidden, float dt)
        {
            int used = 0;
            if (hidden > 0.02f && brain.Marks.Count > 0)
            {
                HeronMark mark = brain.Marks[0];
                float near = Mathf.Clamp01(1f - mark.Left / Mathf.Max(0.01f, mark.Whole));
                Show(used++, mark.At, hidden * (0.35f + 0.65f * near), mark.Locked ? mark.Left : -1f, 0f);
            }

            foreach (HeronRepeat repeat in brain.Repeats)
            {
                Show(used++, repeat.At, 0.4f, -1f, Mathf.Clamp01(1f - repeat.Left / SwellTime));
            }

            Trembling = used;
            for (int i = used; i < _omens.Count; i++)
            {
                _omens[i].Hide();
            }

            for (int i = _spouts.Count - 1; i >= 0; i--)
            {
                (Transform spout, float time) = _spouts[i];
                time += dt;
                float up = Mathf.Lerp(Swell, 1f, Mathf.Clamp01(time / RiseTime)), left = Mathf.Clamp01(1f - (time - RiseTime) / (GoneTime - RiseTime));
                spout.localScale = new Vector3(0.35f + 0.65f * left, Tall * up * Mathf.Sqrt(left), 0.35f + 0.65f * left);
                _spouts[i] = (spout, time);
                if (time >= GoneTime)
                {
                    Object.Destroy(spout.gameObject);
                    _spouts.RemoveAt(i);
                }
            }
        }

        /// <param name="stands">Seconds until the strike once its aim stands still; below 0 it still moves.</param>
        /// <param name="swells">0 flat, 1 about to burst.</param>
        void Show(int index, Vector2 at, float strength, float stands, float swells)
        {
            if (index >= _omens.Count)
            {
                WaterRing Ring() => new WaterRing(_parent, _plain, _foam, _ground, _floor, Crest, round: true, width: Width);
                _omens.Add(new Omen { Rings = new[] { Ring(), Ring() }, Hump = Water("Hump") });
            }

            Omen omen = _omens[index];
            for (int i = 0; i < 2; i++)
            {
                float u = stands >= 0f ? 1f - Mathf.Clamp01(stands / 0.32f) * (i == 0 ? 0.42f : 0.75f) : Mathf.Repeat(Time.time / Round + i * 0.5f, 1f);
                omen.Rings[i].Show(at, Mathf.Lerp(From, To, u), strength * Mathf.Sin(Mathf.PI * Mathf.Clamp(u, 0.12f, 0.8f)));
            }

            omen.Hump.gameObject.SetActive(swells > 0f);
            omen.Hump.position = new Vector3(at.x, _floor, at.y);
            omen.Hump.localScale = new Vector3(SwellWide * swells, Tall * Swell * swells, SwellWide * swells);
        }

        /// <summary>The model stands in a holder: its file has an up of its own.</summary>
        Transform Water(string name)
        {
            Transform holder = new GameObject(name).transform;
            holder.SetParent(_parent, false);
            GameObject water = Object.Instantiate(_spout, holder);
            water.transform.localPosition = Vector3.zero;
            water.transform.localRotation = _spout.transform.rotation;
            water.SetActive(true);
            return holder;
        }

        /// <summary>The water strikes there.</summary>
        public void Strike(Vector2 at)
        {
            Transform spout = Water("Spout");
            spout.SetPositionAndRotation(new Vector3(at.x, _floor, at.y), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            spout.localScale = new Vector3(1f, Tall * Swell, 1f);
            _spouts.Add((spout, 0f));
            ShardBurst.Spawn(_debris, new Vector3(at.x, _floor + 0.2f, at.y), Vector3.up, Foam, Deep, 26, 7f, 0.17f);
        }

        public void Clear()
        {
            Trembling = 0;
            foreach (Omen omen in _omens)
            {
                omen.Hide();
            }

            foreach ((Transform spout, _) in _spouts)
            {
                Object.Destroy(spout.gameObject);
            }

            _spouts.Clear();
        }

        public void Destroy()
        {
            foreach (Omen omen in _omens)
            {
                foreach (WaterRing ring in omen.Rings)
                {
                    ring.Destroy();
                }
            }
        }
    }
}
