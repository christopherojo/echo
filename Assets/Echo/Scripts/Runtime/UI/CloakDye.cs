using Echo.Player;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>Gives a player's cloak their own colour, and another one as soon as they choose it.</summary>
    public sealed class CloakDye : MonoBehaviour
    {
        static readonly int Albedo = Shader.PropertyToID("_Albedo");

        PlayerController _player;
        Material _cloth;
        Color _worn;

        public static void Wear(PlayerController player)
        {
            if (!player.TryGetComponent(out CloakDye _))
            {
                player.gameObject.AddComponent<CloakDye>();
            }
        }

        void Start()
        {
            _player = GetComponent<PlayerController>();
            CloakArt art = CloakArt.Load();
            if (art == null || art.Body == null || art.Cloth == null)
            {
                return;
            }

            foreach (SkinnedMeshRenderer body in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (body.sharedMesh == null || body.sharedMesh != art.Undyed)
                {
                    continue;
                }

                if (_cloth == null)
                {
                    _cloth = new Material(art.Cloth) { name = "Cloak", hideFlags = HideFlags.DontSave };
                    Dye(art);
                }

                Material[] before = body.sharedMaterials;
                var after = new Material[art.Body.subMeshCount];
                for (int i = 0; i < after.Length; i++)
                {
                    after[i] = i < after.Length - 1 && i < before.Length ? before[i] : _cloth;
                }

                body.sharedMesh = art.Body;
                body.sharedMaterials = after;
            }
        }

        void LateUpdate()
        {
            if (_cloth != null && _worn != _player.Color)
            {
                Dye(CloakArt.Load());
            }
        }

        void Dye(CloakArt art)
        {
            _worn = _player.Color;
            _cloth.SetColor(Albedo, Color.Lerp(Color.white, _worn, art.Strength));
        }

        void OnDestroy()
        {
            if (_cloth != null)
            {
                Destroy(_cloth);
            }
        }
    }
}
