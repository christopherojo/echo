namespace Echo.Bosses
{
    /// <summary>Who joins the Lantern Keeper now.</summary>
    public enum KeeperGuest
    {
        Nobody,

        /// <summary>Somebody who comes close.</summary>
        Fighter,

        /// <summary>Somebody who shoots from afar.</summary>
        Shooter,
    }

    /// <summary>
    /// When foes of the city join the Lantern Keeper, engine-free: only in his third part, never soon after he has drawn from the crown, few at
    /// the same time, one shooter at most, and only so many altogether.
    /// </summary>
    public sealed class KeeperCompany
    {
        readonly LanternKeeperConfig _config;
        float _due;
        int _sent;

        public KeeperCompany(LanternKeeperConfig config)
        {
            _config = config;
            Reset();
        }

        public void Reset()
        {
            _due = _config.CompanyFirst;
            _sent = 0;
        }

        /// <param name="calm">Nothing goes on that asks for all of their eyes: he isn't open, and no lighthouse shines.</param>
        /// <param name="alive">Those who are still there.</param>
        /// <param name="shooters">How many of them shoot.</param>
        public KeeperGuest Tick(float dt, bool calm, bool together, int alive, int shooters)
        {
            _due -= dt;
            int most = together ? _config.Company : _config.CompanyAlone, all = together ? _config.CompanyInAll : _config.CompanyInAllAlone;
            if (_due > 0f || !calm || alive >= most || _sent >= all)
            {
                return KeeperGuest.Nobody;
            }

            _due = _config.CompanyEvery;
            _sent++;
            return shooters == 0 && _sent % 3 == 0 ? KeeperGuest.Shooter : KeeperGuest.Fighter;
        }
    }
}
