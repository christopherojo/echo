using System;

namespace Echo.Echoes
{
    /// <summary>
    /// One player's echo charges. Skilful play earns parts; enough parts make a charge, and each echo spends one.
    /// Counted in whole parts, so three thirds always make exactly one.
    /// </summary>
    public sealed class EchoCharges
    {
        readonly EchoConfig _config;

        public EchoCharges(EchoConfig config)
        {
            _config = config;
            Parts = Math.Min(config.StartCharges, config.MaxCharges) * config.PartsPerCharge;
        }

        public int Parts { get; private set; }
        public int ExtraMaxCharges { get; private set; }
        public int Max => _config.MaxCharges + ExtraMaxCharges;

        /// <summary>Applies per-player extra echo charge upgrades (D63), optionally granting newly added charges immediately.</summary>
        public void SetExtraMaxCharges(int extra, bool grantNew = false)
        {
            int next = Math.Max(0, extra);
            int added = next - ExtraMaxCharges;
            ExtraMaxCharges = next;
            if (grantNew && added > 0)
            {
                Earn(added * _config.PartsPerCharge);
            }
            else if (Parts > Max * _config.PartsPerCharge)
            {
                Parts = Max * _config.PartsPerCharge;
            }
        }

        /// <summary>Charges ready to spend.</summary>
        public int Ready => Parts / _config.PartsPerCharge;

        /// <summary>How full the charge at <paramref name="index"/> is (0 to 1).</summary>
        public float FillOf(int index)
        {
            int parts = Parts - index * _config.PartsPerCharge;
            return Math.Max(0f, Math.Min(1f, (float)parts / _config.PartsPerCharge));
        }

        /// <summary>Adds parts up to the limit. True if this completed a charge.</summary>
        public bool Earn(int parts)
        {
            int before = Ready;
            Parts = Math.Min(Parts + parts, Max * _config.PartsPerCharge);
            return Ready > before;
        }

        /// <summary>Grants whole echo charges up to the limit. Returns true if Ready increased.</summary>
        public bool AddCharge(int count = 1)
        {
            return count > 0 && Earn(count * _config.PartsPerCharge);
        }

        public bool TrySpend()
        {
            if (Ready == 0)
            {
                return false;
            }

            Parts -= _config.PartsPerCharge;
            return true;
        }

        /// <summary>For an echo that only lends a hand. False, and nothing is spent, if there isn't enough.</summary>
        public bool TrySpendParts(int parts)
        {
            if (Parts < parts)
            {
                return false;
            }

            Parts -= parts;
            return true;
        }

        /// <summary>Carried over from another stage.</summary>
        public void Restore(int parts)
        {
            Parts = Math.Max(0, Math.Min(parts, Max * _config.PartsPerCharge));
        }

        /// <summary>One more charge for a player who has none; whatever they had earned toward the next stays. False if they had one.</summary>
        public bool Refill()
        {
            if (Ready > 0)
            {
                return false;
            }

            return Earn(_config.PartsPerCharge);
        }

        public void Fill()
        {
            Parts = Max * _config.PartsPerCharge;
        }
    }
}
