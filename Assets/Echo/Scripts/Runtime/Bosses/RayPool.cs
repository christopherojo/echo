using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The still pool the Mirror Ray lives in. Walking out onto it starts the fight.</summary>
    public sealed class RayPool : BossGround
    {
        [SerializeField] MirrorRay _ray;

        [Tooltip("Nobody nearer the way in than this Z counts as on the pool.")]
        [SerializeField] float _nearZ;

        public MirrorRay Ray => _ray;
        protected override string BossTitle => "MIRROR RAY";
        protected override Transform BossFocus => _ray != null ? _ray.transform : null;
        protected override Vector3 Middle => new Vector3(_ray.Pool.Centre.x, _ray.transform.position.y, _ray.Pool.Centre.y);
        protected override bool IsBeaten => _ray.IsSettled;
        protected override bool IsInside(Vector3 position) => position.z >= _nearZ && _ray.Pool.Share(new Vector2(position.x, position.z)) < 1.08f;
        protected override void StartFight() => _ray.Begin();
        protected override void ResetFight() => _ray.ResetFight();
    }
}
