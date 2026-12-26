using System;
using System.Collections.Generic;
using Echo.Enemies;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The capital's guests are echoes of the foes of every place they have come through: the same bodies in deep violet, with a
    /// dark line round them: the city is pale (D72), and they have to stand out from it. Each region has its own light along the edges and something of its own about them: drops, snow, embers, leaves,
    /// sparks of a lamp, petals. What shines by itself on them (embers, frost, a lamp) keeps its own colour, and so do their flashes: they fight as
    /// they did there. Each material is dyed once and shared.
    /// </summary>
    public sealed class EchoDress : MonoBehaviour
    {
        static readonly int Albedo = Shader.PropertyToID("_Albedo"), Flash = Shader.PropertyToID("_FlashColor"), ShadowTint = Shader.PropertyToID("_ShadowTint"), ShadowHue = Shader.PropertyToID("_ShadowHue"),
            Outline = Shader.PropertyToID("_OutlineColor"), RimColor = Shader.PropertyToID("_RimColor"), RimStrength = Shader.PropertyToID("_RimStrength");

        [Serializable]
        public sealed class Region
        {
            public Enemy[] Foes = Array.Empty<Enemy>();
            [ColorUsage(false, true)] public Color Edge;

            [Tooltip("Gives nothing off by itself: this scatters it about its foes.")]
            public ParticleSystem Motes;
        }

        /// <summary>So many motes a second about each of them.</summary>
        const float MotesEach = 5f;

        [SerializeField] GuardPost[] _posts = Array.Empty<GuardPost>();
        [SerializeField] Region[] _regions = Array.Empty<Region>();

        [Header("Deep violet with a light edge: the whole city is pale, and nobody should have to look for them")]
        [SerializeField] Color _dye = new Color(0.66f, 0.4f, 1.3f);
        [SerializeField] Color _shade = new Color(0.6f, 0.42f, 1f);
        [SerializeField] Color _ink = new Color(0.1f, 0.03f, 0.22f);
        [SerializeField, ColorUsage(false, true)] Color _edge = new Color(1.25f, 0.95f, 2.1f);

        readonly HashSet<Enemy> _dressed = new HashSet<Enemy>();
        readonly Dictionary<(Material, int), Material> _dyed = new Dictionary<(Material, int), Material>();
        float _due;

        /// <summary>How many materials it has made, for tests.</summary>
        public int Materials => _dyed.Count;

        public bool IsDressed(Enemy guest) => _dressed.Contains(guest);

        /// <summary>The region somebody comes from; -1 if none of them.</summary>
        public int RegionOf(Enemy guest) => Array.FindIndex(_regions, region => Array.Exists(region.Foes, foe => foe != null && foe.name == guest.name));

        void Update()
        {
            _due += Time.deltaTime * MotesEach;
            int motes = Mathf.FloorToInt(_due);
            _due -= motes;
            foreach (GuardPost post in _posts)
            {
                IReadOnlyList<Enemy> guests = post.Alive;
                for (int i = 0; i < guests.Count; i++)
                {
                    if (guests[i] == null)
                    {
                        continue;
                    }

                    if (_dressed.Add(guests[i]))
                    {
                        Dress(guests[i]);
                    }

                    if (motes > 0 && !guests[i].IsDead && !guests[i].IsPendingArrival)
                    {
                        Scatter(guests[i], motes);
                    }
                }
            }
        }

        /// <summary>Somebody who doesn't stand at any post is dressed like them, with the lake's own light.</summary>
        public void Take(Enemy guest)
        {
            if (_dressed.Add(guest))
            {
                Dress(guest);
            }
        }

        void Scatter(Enemy guest, int motes)
        {
            int region = RegionOf(guest);
            if (region < 0 || _regions[region].Motes == null)
            {
                return;
            }

            for (int i = 0; i < motes; i++)
            {
                Vector2 aside = UnityEngine.Random.insideUnitCircle * 0.7f;
                Vector3 at = guest.transform.position + new Vector3(aside.x, UnityEngine.Random.Range(0.3f, 1.7f), aside.y);
                _regions[region].Motes.Emit(new ParticleSystem.EmitParams { position = at }, 1);
            }
        }

        void OnDestroy()
        {
            foreach (Material dyed in _dyed.Values)
            {
                Destroy(dyed);
            }
        }

        void Dress(Enemy guest)
        {
            int region = RegionOf(guest);
            foreach (Renderer part in guest.GetComponentsInChildren<Renderer>(true))
            {
                if (!(part is MeshRenderer || part is SkinnedMeshRenderer))
                {
                    continue;
                }

                Material[] own = part.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < own.Length; i++)
                {
                    Material dyed = Dyed(own[i], region);
                    changed |= dyed != own[i];
                    own[i] = dyed;
                }

                if (changed)
                {
                    part.sharedMaterials = own;
                }
            }
        }

        Material Dyed(Material own, int region)
        {
            // Without a flash it is no toon body (a health bar, a shade on the ground); without a shadow side it shines by itself.
            if (own == null || !own.HasProperty(Flash) || !own.HasProperty(Albedo) || own.GetFloat(ShadowTint) > 0.98f)
            {
                return own;
            }

            if (_dyed.TryGetValue((own, region), out Material dyed))
            {
                return dyed;
            }

            dyed = new Material(own) { name = $"{own.name} (echo)", hideFlags = HideFlags.DontSave };
            Color colour = own.GetColor(Albedo);
            // Half of its own colour goes: a red shell and a green one are still two things, but both belong to the lake.
            float grey = colour.grayscale;
            colour = Color.Lerp(colour, new Color(grey, grey, grey, colour.a), 0.5f);
            // Dark bodies are lifted as well.
            colour = Color.Lerp(colour, new Color(0.62f, 0.62f, 0.62f, colour.a), 0.3f);
            dyed.SetColor(Albedo, new Color(colour.r * _dye.r, colour.g * _dye.g, colour.b * _dye.b, colour.a));
            dyed.SetColor(ShadowHue, _shade);
            dyed.SetColor(Outline, _ink);
            dyed.SetColor(RimColor, region < 0 ? _edge : _regions[region].Edge);
            dyed.SetFloat(RimStrength, 1f);
            return _dyed[(own, region)] = dyed;
        }
    }
}
