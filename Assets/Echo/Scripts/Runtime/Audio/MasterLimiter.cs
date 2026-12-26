using UnityEngine;

namespace Echo.Audio
{
    /// <summary>Sits on the object that listens, where Unity hands over the whole mix, and keeps it from being cut off (<see cref="PeakLimiter"/>). Put there by <see cref="SoundPlayer"/>.</summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class MasterLimiter : MonoBehaviour
    {
        const float LookAhead = 0.002f;

        PeakLimiter _limiter;
        SoundMix _mix;
        int _rate;

        /// <summary>Called right after it was added.</summary>
        public void Use(SoundMix mix)
        {
            _rate = AudioSettings.outputSampleRate;
            _mix = mix;
            _limiter = Make(2);
        }

        PeakLimiter Make(int channels) => new PeakLimiter(_rate, channels, Mathf.Pow(10f, _mix.Ceiling / 20f), LookAhead, _mix.CeilingRelease);

        void OnAudioFilterRead(float[] data, int channels)
        {
            PeakLimiter limiter = _limiter;
            if (limiter == null)
            {
                return;
            }

            if (limiter.Channels != channels)
            {
                // Somebody plugged in other speakers.
                _limiter = limiter = Make(channels);
            }

            limiter.Process(data);
        }
    }
}
