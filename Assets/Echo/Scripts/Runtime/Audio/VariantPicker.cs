using System;

namespace Echo.Audio
{
    /// <summary>
    /// Picks a random variant index in <c>0..count-1</c> without repeating the immediately previous pick when
    /// <c>count &gt; 1</c>.
    /// </summary>
    public sealed class VariantPicker
    {
        readonly Func<int, int> _nextInt;
        int _last = -1;

        public VariantPicker()
            : this(new Random())
        {
        }

        public VariantPicker(int seed)
            : this(new Random(seed))
        {
        }

        public VariantPicker(Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            _nextInt = maxExclusive => random.Next(maxExclusive);
        }

        public VariantPicker(Func<int, int> nextInt)
        {
            _nextInt = nextInt ?? throw new ArgumentNullException(nameof(nextInt));
        }

        /// <summary>The most recently picked index, or -1 before any pick.</summary>
        public int LastIndex => _last;

        /// <summary>Picks an index in <c>[0, count)</c>, avoiding <see cref="LastIndex"/> whenever <paramref name="count"/> &gt; 1.</summary>
        public int Next(int count)
        {
            if (count <= 0)
            {
                return -1;
            }

            if (count == 1)
            {
                _last = 0;
                return 0;
            }

            int pick;
            if (_last < 0 || _last >= count)
            {
                pick = Clamp(_nextInt(count), count);
            }
            else
            {
                int reduced = Clamp(_nextInt(count - 1), count - 1);
                pick = reduced >= _last ? reduced + 1 : reduced;
            }

            _last = pick;
            return pick;
        }

        /// <summary>Forgets the previous pick.</summary>
        public void Reset()
        {
            _last = -1;
        }

        static int Clamp(int value, int count)
        {
            if (value < 0)
            {
                return 0;
            }

            return value >= count ? count - 1 : value;
        }
    }
}
