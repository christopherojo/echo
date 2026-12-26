namespace Echo.Enemies
{
    /// <summary>What an enemy sounds like before and while it strikes, so that two players with their eyes elsewhere still know who is coming. The numbers are written in the config assets: only add at the end.</summary>
    public enum EnemyVoice
    {
        /// <summary>A soldier's steel.</summary>
        Steel = 0,

        /// <summary>A hollow man's breath.</summary>
        Hollow = 1,

        /// <summary>A hook on a chain.</summary>
        Chain = 2,

        /// <summary>Hooves.</summary>
        Hooves = 3,

        /// <summary>Runners on salt.</summary>
        Salt = 4,

        /// <summary>Fire in slag.</summary>
        Ember = 5,
        Wings = 6,

        /// <summary>Roots.</summary>
        Wood = 7,
        Bell = 8,

        /// <summary>A lantern that isn't one.</summary>
        Lantern = 9,

        /// <summary>A bud that spits.</summary>
        Bud = 10,

        /// <summary>Frozen bells.</summary>
        Ice = 11,

        /// <summary>A belly full of slag.</summary>
        Pot = 12,
    }
}
