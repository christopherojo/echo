using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// The three lesson dots over the remembered guard during the combo memory: one fills at each real contact frame
    /// (16, 38, 64 at 30 fps), earlier dots stay lit, all three hold to the end of the take, then fade. Counts come from
    /// the sampled demo frame, so a skipped frame never loses a dot, and each new dot pulses once. Plain C# for tests.
    /// </summary>
    public sealed class ContactDots
    {
        readonly int[] _contacts;
        readonly float _fadeTime;
        readonly float _pulseTime;
        readonly float[] _pulse;

        public ContactDots(int[] contacts, float fadeTime = 0.5f, float pulseTime = 0.25f)
        {
            _contacts = contacts;
            _fadeTime = Mathf.Max(0.01f, fadeTime);
            _pulseTime = Mathf.Max(0.01f, pulseTime);
            _pulse = new float[contacts.Length];
        }

        public int Count => _contacts.Length;

        /// <summary>Dots filled now.</summary>
        public int Lit { get; private set; }

        /// <summary>Opacity of the whole row: 1 while the memory plays, then fading to 0.</summary>
        public float Alpha { get; private set; }

        /// <summary>Pulse of one dot, 1 at its contact falling to 0.</summary>
        public float PulseOf(int dot) => dot >= 0 && dot < _pulse.Length ? _pulse[dot] : 0f;

        /// <summary>A new viewing starts (also every replay): empty, visible.</summary>
        public void Begin()
        {
            Lit = 0;
            Alpha = 1f;
            System.Array.Clear(_pulse, 0, _pulse.Length);
        }

        /// <summary>Cancelled (scene change, the memory interrupted): gone at once.</summary>
        public void Clear()
        {
            Lit = 0;
            Alpha = 0f;
            System.Array.Clear(_pulse, 0, _pulse.Length);
        }

        /// <summary>
        /// Advances by <paramref name="deltaTime"/>. <paramref name="frame"/> is the memory's local frame while it plays,
        /// or null once it has ended (the row then fades out).
        /// </summary>
        public void Tick(float deltaTime, float? frame)
        {
            for (int i = 0; i < _pulse.Length; i++)
            {
                _pulse[i] = Mathf.Max(0f, _pulse[i] - deltaTime / _pulseTime);
            }

            if (frame == null)
            {
                Alpha = Mathf.Max(0f, Alpha - deltaTime / _fadeTime);
                if (Alpha <= 0f)
                {
                    Lit = 0;
                }

                return;
            }

            Alpha = 1f;
            int lit = 0;
            while (lit < _contacts.Length && frame.Value >= _contacts[lit])
            {
                lit++;
            }

            for (int i = Lit; i < lit; i++)
            {
                _pulse[i] = 1f;
            }

            Lit = Mathf.Max(Lit, lit);
        }
    }
}
