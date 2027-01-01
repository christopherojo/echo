namespace Echo.Mile
{
    /// <summary>
    /// Whether somebody has fallen, engine-free. Over the basin they have as soon as they are well under the road they last stood on: soon
    /// enough that it costs them time and nothing else, however high the road runs there (the mountain's own edges count from seven metres,
    /// and hurt). Anywhere else it is a fixed depth that counts.
    /// </summary>
    public sealed class RoadFall
    {
        readonly float _below, _after;
        float _stood = float.NegativeInfinity;
        float _under;

        /// <param name="below">So far under the road they last stood on, over the basin (m).</param>
        /// <param name="after">So long under the fixed depth (s).</param>
        public RoadFall(float below, float after)
        {
            _below = below;
            _after = after;
        }

        /// <summary>They were put somewhere else, or lie down: what they stood on before says nothing any more.</summary>
        public void Forget()
        {
            _stood = float.NegativeInfinity;
            _under = 0f;
        }

        /// <param name="height">Where their feet are (m).</param>
        /// <param name="overBasin">There is nothing but the couriers' road to stand on here.</param>
        /// <param name="tooDeep">Under the fixed depth of this place.</param>
        /// <returns>True when they have fallen.</returns>
        public bool Tick(float deltaTime, float height, bool grounded, bool overBasin, bool tooDeep)
        {
            _stood = grounded ? height : _stood;
            _under = tooDeep ? _under + deltaTime : 0f;
            return overBasin && !grounded && _stood - height > _below || tooDeep && _under >= _after;
        }
    }
}
