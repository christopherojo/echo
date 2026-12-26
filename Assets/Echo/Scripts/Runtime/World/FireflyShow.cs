using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Shows how a light is taken, without a word, to a party that has never done it: a big firefly comes to the lantern, sits still on it
    /// while the ring closes and the flame grows, and flies off again. Then it all sinks back, and the firefly comes once more. Engine-free.
    /// </summary>
    public sealed class FireflyShow
    {
        /// <summary>It comes, sits there, goes, and stays away (s).</summary>
        public const float Comes = 1.3f, Sits = 1.1f, Goes = 1.1f, Away = 1.6f;

        const float Round = Comes + Sits + Goes + Away;
        float _time;

        /// <summary>How far the ring has closed for it, 0 to 1.</summary>
        public float Share { get; private set; }

        /// <summary>How big it is, 0 to 1. 0: it isn't there.</summary>
        public float Size { get; private set; }

        /// <summary>Where it is, seen from the lantern's fire (m).</summary>
        public Vector3 Off { get; private set; }

        /// <summary>The ring has closed for it just now.</summary>
        public bool Took { get; private set; }

        /// <param name="wanted">Somebody is near who doesn't know, and nobody stands at the lantern.</param>
        public void Tick(float deltaTime, bool wanted)
        {
            Took = false;
            if (!wanted)
            {
                // It makes room for whoever has come.
                Size = Mathf.Max(0f, Size - deltaTime * 4f);
                Share = Mathf.Max(0f, Share - deltaTime * 4f);
                Off += Vector3.up * (deltaTime * 3f);
                _time = 0f;
                return;
            }

            bool sat = _time < Comes + Sits;
            _time += deltaTime;
            if (_time >= Round)
            {
                _time -= Round;
            }

            if (_time < Comes)
            {
                float left = 1f - Mathf.SmoothStep(0f, 1f, _time / Comes);
                Size = Mathf.Clamp01(_time / 0.4f);
                Share = 0f;
                Off = new Vector3(-3.4f * left + 0.5f * Mathf.Sin(left * 9f), 1.9f * left + 0.25f * Mathf.Sin(left * 14f), -1.2f * left);
            }
            else if (_time < Comes + Sits)
            {
                Size = 1f;
                Share = Mathf.Clamp01((_time - Comes) / (Sits * 0.94f));
                Off = Vector3.zero;
            }
            else
            {
                Took = sat;
                float gone = Mathf.Clamp01((_time - Comes - Sits) / Goes);
                Size = 1f - gone * gone;
                Share = Mathf.Max(0f, Share - deltaTime / 0.5f);
                Off = new Vector3(3f * gone + 0.4f * Mathf.Sin(gone * 9f), 3.2f * gone, 0.8f * gone);
            }
        }
    }
}
