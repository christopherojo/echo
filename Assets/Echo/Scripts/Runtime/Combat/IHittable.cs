namespace Echo.Combat
{
    /// <summary>Something a player's sword can hit (training dummies, enemies, bells).</summary>
    public interface IHittable
    {
        /// <summary>Returns true if the hit stopped an attack in progress.</summary>
        bool ReceiveHit(in HitInfo hit);

        /// <summary>False for things that aren't fought: hitting them earns no echo charge, and an echo's aim help ignores them.</summary>
        bool IsFoe => true;

        /// <summary>False for blows that go right through it: they neither land nor count.</summary>
        bool IsHitBy(in HitInfo hit) => true;

        /// <summary>A shield is in the way of this blow. Ask before it lands: that may turn or break the shield.</summary>
        bool IsShieldedFrom(in HitInfo hit) => false;
    }
}
