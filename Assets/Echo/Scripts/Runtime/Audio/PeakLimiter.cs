using System;

namespace Echo.Audio
{
    /// <summary>
    /// Keeps the sum of all sounds under a ceiling: looks a moment ahead, turns down just before a peak arrives, and comes back slowly. Below
    /// the ceiling it changes nothing. Works on interleaved samples and makes no garbage, so it can run on the audio thread.
    /// </summary>
    public sealed class PeakLimiter
    {
        readonly float _ceiling;
        readonly float _release;
        readonly int _ahead;
        readonly int _channels;
        readonly float[] _late;
        int _at;
        float _gain = 1f;
        float _target = 1f;
        float _step;
        int _hold;

        /// <param name="ceiling">The highest sample let through (0 to 1).</param>
        /// <param name="aheadSeconds">How far it looks ahead; the sound comes later by as much.</param>
        /// <param name="releaseSeconds">Time to come back most of the way.</param>
        public PeakLimiter(int sampleRate, int channels, float ceiling, float aheadSeconds, float releaseSeconds)
        {
            _ceiling = Math.Max(0.01f, ceiling);
            _channels = Math.Max(1, channels);
            _ahead = Math.Max(1, (int)Math.Round(sampleRate * (double)aheadSeconds));
            _release = 1f - (float)Math.Exp(-1.0 / Math.Max(1.0, sampleRate * (double)releaseSeconds));
            _late = new float[_ahead * _channels];
        }

        /// <summary>1: nothing is turned down.</summary>
        public float Gain => _gain;

        public int Channels => _channels;

        public void Process(float[] samples)
        {
            int frames = samples.Length / _channels;
            for (int f = 0; f < frames; f++)
            {
                int first = f * _channels;
                float peak = 0f;
                for (int c = 0; c < _channels; c++)
                {
                    peak = Math.Max(peak, Math.Abs(samples[first + c]));
                }

                float need = peak > _ceiling ? _ceiling / peak : 1f;
                if (need < _gain)
                {
                    // Down there by the time this very sample comes out at the other end.
                    _target = Math.Min(_hold > 0 ? _target : 1f, need);
                    _step = Math.Max(_hold > 0 ? _step : 0f, (_gain - _target) / _ahead);
                    _hold = _ahead + 1;
                }
                else if (need < 1f)
                {
                    // Low enough already: it only has to stay there until this sample is through.
                    if (_hold == 0)
                    {
                        _target = _gain;
                        _step = 0f;
                    }

                    _hold = _ahead + 1;
                }

                if (_hold > 0)
                {
                    _hold--;
                    _gain = Math.Max(_target, _gain - _step);
                }
                else
                {
                    _gain += (1f - _gain) * _release;
                }

                int late = _at * _channels;
                for (int c = 0; c < _channels; c++)
                {
                    float x = _late[late + c] * _gain;
                    _late[late + c] = samples[first + c];
                    samples[first + c] = Math.Max(-_ceiling, Math.Min(_ceiling, x));
                }

                _at = _at + 1 < _ahead ? _at + 1 : 0;
            }
        }
    }
}
