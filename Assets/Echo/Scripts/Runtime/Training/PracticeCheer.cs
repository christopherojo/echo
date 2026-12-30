using Echo.Audio;
using Echo.Combat;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Training
{
    /// <summary>Done right: a bloom of light in the colour of whoever did it, chips of the same, and a clear note. It is gone in a moment.</summary>
    public sealed class PracticeCheer : MonoBehaviour
    {
        const float Lasts = 0.45f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");

        Renderer _looks;
        MaterialPropertyBlock _block;
        Color _color;
        float _size;
        float _age;

        /// <summary>What this player wears; cream for nobody.</summary>
        public static Color ColourOf(int player) => player >= 0 ? CloakColours.For(player) : InkUi.Cream;

        /// <param name="size">How wide the bloom gets (m).</param>
        /// <param name="note">How high it sounds; 1 as recorded.</param>
        public static void Show(Vector3 at, int player, float size = 2.2f, float note = 1f)
        {
            Color color = ColourOf(player);
            ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, Vector3.up, color, Color.Lerp(color, Color.white, 0.6f), 16, 5.4f, 0.14f);
            SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.75f, pitchJitter: 0f, cooldown: 0.03f, worldPos: at, pitch: note);

            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Practice Cheer";
            Destroy(ball.GetComponent<Collider>());
            ball.transform.position = at;
            var cheer = ball.AddComponent<PracticeCheer>();
            cheer._looks = ball.GetComponent<Renderer>();
            cheer._looks.sharedMaterial = HandLight.Glow;
            cheer._looks.shadowCastingMode = ShadowCastingMode.Off;
            cheer._looks.receiveShadows = false;
            cheer._block = new MaterialPropertyBlock();
            cheer._color = color;
            cheer._size = size;
            cheer.Draw();
        }

        /// <summary>Not that blow: a dull knock and a few chips, and nothing is lost.</summary>
        public static void Refuse(Vector3 at, in HitInfo hit, Color chips)
        {
            SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.5f, pitchJitter: 0.05f, worldPos: at);
            ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, -hit.Direction + Vector3.up * 0.5f, chips, Color.Lerp(chips, Color.white, 0.4f), 5, 2.4f, 0.06f);
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= Lasts)
            {
                Destroy(gameObject);
                return;
            }

            Draw();
        }

        void Draw()
        {
            float t = _age / Lasts;
            transform.localScale = Vector3.one * (_size * Mathf.Lerp(0.25f, 1f, InkUi.Out(t)));
            _block.SetColor(ColorId, _color);
            _block.SetFloat(AlphaId, 0.55f * (1f - t) * (1f - t));
            _looks.SetPropertyBlock(_block);
        }
    }
}
