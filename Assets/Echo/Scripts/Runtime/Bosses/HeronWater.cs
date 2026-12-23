using System.Collections.Generic;
using Echo.Combat;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the Lantern Heron does to the water of its court: its light gathers in rings that run inward to where its bill will strike.
    /// Where no lantern burns only the rings are left of it. Later the water itself strikes again in the old place, with a bill of its own.
    /// </summary>
    public sealed class HeronWater
    {
        /// <summary>A ring runs in from this far, and takes this long (m, s).</summary>
        const float From = 3.1f, To = 0.35f, Round = 0.55f;

        /// <summary>A bill of water falls this far, this fast, and is gone after so long (m, s).</summary>
        const float Fall = 3.4f, FallTime = 0.07f, GoneTime = 0.42f;

        /// <summary>Ripples, not breakers: so high, and so wide beside those (m, share).</summary>
        const float Crest = 0.09f, Width = 0.26f;

        static readonly Color Foam = new Color(0.87f, 0.93f, 1f), Violet = new Color(0.7f, 0.5f, 1f);

        /// <summary>One place in the water: two rings of light, two of plain water, and what they throw on everything near.</summary>
        sealed class Omen
        {
            public WaterRing[] Bright, Plain;
            public SmallLight Light;

            public void Hide()
            {
                foreach (WaterRing ring in Bright)
                {
                    ring.Hide();
                }

                foreach (WaterRing ring in Plain)
                {
                    ring.Hide();
                }

                Light.Glow = 0f;
            }
        }

        readonly Transform _parent;
        readonly Rect _ground;
        readonly float _floor;
        readonly Material _light, _lip, _plain, _foam, _debris;
        readonly GameObject _bill;
        readonly List<Omen> _omens = new List<Omen>();
        readonly List<(Transform Bill, float Time)> _bills = new List<(Transform, float)>();
        readonly Vector3 _size;

        /// <param name="ground">The square round the court.</param>
        /// <param name="light">The rings where its light shows, and their lips; and the rings where it doesn't.</param>
        /// <param name="bill">A template, inactive, its point at its origin.</param>
        public HeronWater(Transform parent, Rect ground, float floor, Material light, Material lip, Material plain, Material foam, Material debris, GameObject bill)
        {
            _parent = parent;
            _ground = ground;
            _floor = floor;
            _light = light;
            _lip = lip;
            _plain = plain;
            _foam = foam;
            _debris = debris;
            _bill = bill;
            _size = bill.transform.localScale;
            bill.SetActive(false);
        }

        /// <summary>How many places show its light now, and how many only rings, for tests.</summary>
        public int Shining { get; private set; }
        public int Dim { get; private set; }

        public void Show(HeronBrain brain, float dt)
        {
            Shining = Dim = 0;
            int used = 0;
            for (int i = 0; i < brain.Marks.Count; i++)
            {
                HeronMark mark = brain.Marks[i];

                // In a long round only the next two show: the others have not begun to gather yet.
                if (i > 1)
                {
                    break;
                }

                float near = Mathf.Clamp01(1f - mark.Left / Mathf.Max(0.01f, mark.Whole));
                Show(used++, mark.At, brain.IsLit(mark.At), 0.35f + 0.65f * near, mark.Locked ? mark.Left : -1f, brain.IsLit(mark.At) ? 0.35f + 1.3f * near * near : 0f);
            }

            foreach (HeronRepeat repeat in brain.Repeats)
            {
                bool lit = brain.IsLit(repeat.At);
                Show(used++, repeat.At, lit, 0.75f, -1f, lit ? 0.7f : 0f);
            }

            for (int i = used; i < _omens.Count; i++)
            {
                _omens[i].Hide();
            }

            for (int i = _bills.Count - 1; i >= 0; i--)
            {
                (Transform bill, float time) = _bills[i];
                time += dt;
                float thin = Mathf.Clamp01(1f - (time - FallTime) / (GoneTime - FallTime));
                bill.position = new Vector3(bill.position.x, _floor + Fall * Mathf.Clamp01(1f - time / FallTime) - 0.2f, bill.position.z);
                bill.localScale = new Vector3(_size.x * thin, _size.y * (0.4f + 0.6f * thin), _size.z * thin);
                _bills[i] = (bill, time);
                if (time >= GoneTime)
                {
                    Object.Destroy(bill.gameObject);
                    _bills.RemoveAt(i);
                }
            }
        }

        /// <param name="stands">Seconds until the strike once the light stands still; below 0 it still moves.</param>
        void Show(int index, Vector2 at, bool lit, float strength, float stands, float glow)
        {
            if (index >= _omens.Count)
            {
                _omens.Add(Make());
            }

            Omen omen = _omens[index];
            Shining += lit ? 1 : 0;
            Dim += lit ? 0 : 1;
            for (int i = 0; i < 2; i++)
            {
                WaterRing shown = (lit ? omen.Bright : omen.Plain)[i];
                (lit ? omen.Plain : omen.Bright)[i].Hide();
                float u = stands >= 0f ? 1f - Mathf.Clamp01(stands / 0.32f) * (i == 0 ? 0.42f : 0.75f) : Mathf.Repeat(Time.time / Round + i * 0.5f, 1f);
                shown.Show(at, Mathf.Lerp(From, To, u), strength * Mathf.Sin(Mathf.PI * Mathf.Clamp(u, 0.12f, 0.8f)));
            }

            omen.Light.transform.position = new Vector3(at.x, _floor + 0.9f, at.y);
            omen.Light.Glow = glow;
        }

        Omen Make()
        {
            WaterRing Ring(Material body, Material lip) => new WaterRing(_parent, body, lip, _ground, _floor, Crest, round: true, width: Width);
            var light = new GameObject("Heron Light").AddComponent<SmallLight>();
            light.transform.SetParent(_parent, false);
            light.Glow = 0f;
            return new Omen { Bright = new[] { Ring(_light, _lip), Ring(_light, _lip) }, Plain = new[] { Ring(_plain, _foam), Ring(_plain, _foam) }, Light = light };
        }

        /// <summary>The water strikes there.</summary>
        public void Strike(Vector2 at)
        {
            Transform bill = Object.Instantiate(_bill, _parent).transform;
            bill.SetPositionAndRotation(new Vector3(at.x, _floor + Fall, at.y), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            bill.gameObject.SetActive(true);
            _bills.Add((bill, 0f));
            ShardBurst.Spawn(_debris, new Vector3(at.x, _floor + 0.2f, at.y), Vector3.up, Foam, Violet, 26, 7f, 0.17f);
        }

        public void Clear()
        {
            foreach (Omen omen in _omens)
            {
                omen.Hide();
            }

            foreach ((Transform bill, _) in _bills)
            {
                Object.Destroy(bill.gameObject);
            }

            _bills.Clear();
        }

        public void Destroy()
        {
            foreach (Omen omen in _omens)
            {
                foreach (WaterRing ring in omen.Bright)
                {
                    ring.Destroy();
                }

                foreach (WaterRing ring in omen.Plain)
                {
                    ring.Destroy();
                }
            }
        }
    }
}
