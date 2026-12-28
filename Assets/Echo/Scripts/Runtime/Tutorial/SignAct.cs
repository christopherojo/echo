namespace Echo.Tutorial
{
    /// <summary>What a <see cref="PlaceSign"/> can say.</summary>
    public enum SignAct
    {
        Move,
        Jump,
        Light,

        /// <summary>Light, three times in its own rhythm.</summary>
        TripleLight,
        Roll,
        Parry,
        Heavy,

        /// <summary>Heavy, held until it flashes.</summary>
        ChargedHeavy,

        /// <summary>Plant the echo, then strike.</summary>
        EchoThenLight,

        /// <summary>The flask, which gives life back.</summary>
        Drink,

        /// <summary>Here is life; no button, one only has to come.</summary>
        Life,

        /// <summary>Here one gets an echo back; no button either.</summary>
        EchoBack,

        /// <summary>An upgrade waits, and the button that opens the three; at a gate only the blossom.</summary>
        Upgrade,
    }
}
