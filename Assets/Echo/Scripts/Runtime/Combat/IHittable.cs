namespace Echo.Combat
{
    /// <summary>Something a player's sword can hit (training dummies, enemies).</summary>
    public interface IHittable
    {
        /// <summary>Returns true if the hit stopped an attack in progress.</summary>
        bool ReceiveHit(in HitInfo hit);
    }
}
