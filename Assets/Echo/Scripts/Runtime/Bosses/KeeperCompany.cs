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
    /// When foes of the city join the Lantern Keeper, engine-free: in his third part, never soon after he has drawn from the crown, few at the
    /// same time, one shooter at most, and only so many altogether; and while the great echo is outside, quickly one after the other.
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

        /// <summary>The great echo has gone outside: the first one comes at once.</summary>
        public void GoesOut() => _due = _sent = 0;

        /// <summary>All who come while it is outside have come.</summary>
        public bool AllCame(bool together) => _sent >= (together ? _config.AwayFoesInAll : _config.AwayFoesInAllAlone);

        /// <summary>Who comes while the great echo is outside.</summary>
        /// <param name="together">It fights as against two (<see cref="Echo.Session.Difficulty"/>).</param>
        /// <param name="more">So many more at the same time, for three and four.</param>
        public KeeperGuest TickOutside(float dt, bool together, int more, int alive)
        {
            _due -= dt;
            if (_due > 0f || alive >= (together ? _config.AwayFoes + more : _config.AwayFoesAlone) || AllCame(together))
            {
                return KeeperGuest.Nobody;
            }

            _due = OutsideEvery;
            _sent++;
            return KeeperGuest.Fighter;
        }

        /// <summary>Between two of them (s).</summary>
        const float OutsideEvery = 0.9f;

        /// <param name="calm">Nothing goes on that asks for all of their eyes: he isn't open, and no lighthouse shines.</param>
        /// <param name="together">He fights as against two (<see cref="Echo.Session.Difficulty"/>).</param>
        /// <param name="alive">Those who are still there.</param>
        /// <param name="shooters">How many of them shoot.</param>
        /// <param name="more">So many more at the same time, for three and four.</param>
        public KeeperGuest Tick(float dt, bool calm, bool together, int alive, int shooters, int more = 0)
        {
            _due -= dt;
            int most = together ? _config.Company + more : _config.CompanyAlone, all = together ? _config.CompanyInAll : _config.CompanyInAllAlone;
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
