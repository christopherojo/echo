using UnityEngine;

namespace Echo.Level
{
    /// <summary>
    /// Something a party has to work out before the stage goes on. If they can't, the testing page does the next one for them
    /// (N376), so that they play on from where they stand.
    /// </summary>
    public interface IRiddle
    {
        /// <summary>It stands in nobody's way any more.</summary>
        bool IsSolved { get; }

        /// <summary>Where it is, to find the next one along the stage.</summary>
        Vector3 Place { get; }

        /// <summary>
        /// Does it now, in the middle of play, as if they had done it themselves: with its scene, what it opens and what the save keeps.
        /// Unlike <see cref="IStageWork.SetDone"/>, which is for the first frame of a stage.
        /// </summary>
        void Solve();
    }
}
