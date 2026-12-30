using UnityEngine;

namespace Echo.Combat
{
    /// <summary>
    /// A few chips that are fresh and green inside, among all the dead ones, wherever a root or a branch of the tangled is cut or torn. Nobody
    /// says anything about it: whoever has seen it knows at the end what was under there all the time.
    /// </summary>
    public static class GreenCore
    {
        static readonly Color Fresh = new Color(0.36f, 0.78f, 0.26f), Core = new Color(0.76f, 0.98f, 0.5f);

        /// <summary>Beside the burst that is thrown there anyway: with the same way, speed and size, but only these few.</summary>
        /// <param name="settle">They lie there a while, as in <see cref="ShardBurst.Spawn"/>.</param>
        public static void Spill(Material material, Vector3 position, Vector3 direction, int count, float speed, float size, bool settle = false) =>
            ShardBurst.Spawn(material, position, direction, Fresh, Core, count, speed, size, settle);
    }
}
