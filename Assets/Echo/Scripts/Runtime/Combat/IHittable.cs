namespace Echo.Combat
{
    /// <summary>Something a player's sword can hit (training dummies, enemies).</summary>
    public interface IHittable
    {
        void ReceiveHit(in HitInfo hit);
    }
}
