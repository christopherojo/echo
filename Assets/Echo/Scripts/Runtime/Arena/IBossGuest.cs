using UnityEngine;

namespace Echo.Arena
{
    /// <summary>
    /// A boss that can be called onto open round ground away from its own stage: by the endless arena, and by whoever practises.
    /// It stands ready in the scene, unseen, and can come as often as it is called.
    /// </summary>
    public interface IBossGuest
    {
        /// <summary>What it is called where bosses are chosen.</summary>
        string Title { get; }

        /// <summary>It is on the ground, or falling: called, and neither beaten and gone nor sent away.</summary>
        bool IsHere { get; }

        /// <summary>It was beaten since it was last called.</summary>
        bool IsBeaten { get; }

        /// <summary>Is always where the boss is, visit after visit, for whoever leads a camera there. Null for one that says nothing about it.</summary>
        Transform Body => null;

        /// <summary>
        /// It comes, whole, and fights, with its bar and its music: it tells <see cref="Echo.Bosses.BossGround"/> itself when its fight begins and
        /// ends. Nothing is shut and nothing is written down: whoever calls it sees to that.
        /// </summary>
        void Come();

        /// <summary>It is gone at once with everything it threw, and can be called again.</summary>
        void Leave();
    }
}
