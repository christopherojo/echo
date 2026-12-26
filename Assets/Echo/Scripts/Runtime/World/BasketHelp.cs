using Echo.Audio;
using UnityEngine;

namespace Echo.World
{
    /// <summary>Highmarch: he winds a basket over the gorge to the road. In it is something for everybody's flask.</summary>
    public sealed class BasketHelp : FriendHelp
    {
        /// <summary>It stops before the near wheel (share of the rope).</summary>
        const float Stops = 0.93f;

        [SerializeField] Transform _basket;
        [SerializeField] Transform _far;
        [SerializeField] Transform _nearWheel;

        [Tooltip("Turns round x with his hand.")]
        [SerializeField] Transform _drum;

        float _way;

        public override bool Help(float time, float dt)
        {
            if (_way <= 0f)
            {
                SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.75f, worldPos: _drum.position);
            }

            Friend.Play("Crank", fade: 0.25f);
            _drum.localRotation = Quaternion.Euler(360f * Friend.NowAt, 0f, 0f);
            _way = Mathf.Clamp01((time + dt) / By.Config.BasketTime);
            if (_way >= 1f && !IsGiven)
            {
                IsGiven = true;
                Place(0f);
                Vector3 at = _basket.position;
                Sparks(at + Vector3.down * 0.5f);
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.6f, worldPos: at);
                Gift(new Vector3(at.x, Friend.transform.position.y, at.z), health: false, flask: true);
            }

            return IsGiven;
        }

        public override void Restore()
        {
            base.Restore();
            _way = 1f;
        }

        public override void Go(float dt)
        {
            bool moves = _way > 0f && _way < 1f;
            Place((moves ? 7f : 2f) * Mathf.Sin(Time.time * (moves ? 4.2f : 1.3f)));
        }

        void Place(float swing)
        {
            float along = Stops * (1f - (1f - _way) * (1f - _way));
            _basket.position = Vector3.Lerp(_far.position, _nearWheel.position, along);
            _basket.localRotation = Quaternion.Euler(0f, 0f, swing);
        }
    }
}
