using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// On a player whom a bell's ring has met: for a moment they stand there and can only parry, with sparks going round their head.
    /// It holds them the way anything holds a player (<see cref="IHolder"/>), but pulling at it is no use.
    /// </summary>
    public sealed class DazedPlayer : MonoBehaviour, IHolder
    {
        const float SparkEvery = 0.035f, SparkCircle = 0.42f, OverHead = 2.05f, Turns = 1.6f;

        static readonly Color Spark = new Color(1f, 0.9f, 0.5f), SparkShade = new Color(1f, 0.68f, 0.22f);

        readonly Daze _daze = new Daze();
        PlayerController _player;
        DustCloud _sparks;
        float _angle;
        float _due;

        /// <summary>They can't move just now.</summary>
        public bool IsDazed => _daze.IsOn;

        /// <summary>A bell can daze them.</summary>
        public bool MayBeDazed => _daze.MayBegin;

        public static DazedPlayer On(PlayerController player, Material sparks)
        {
            if (!player.TryGetComponent(out DazedPlayer dazed))
            {
                dazed = player.gameObject.AddComponent<DazedPlayer>();
                dazed._player = player;
                dazed._sparks = sparks != null ? new DustCloud(player.transform, sparks, Spark, SparkShade, 80) : null;
            }

            return dazed;
        }

        public void Begin(float time, float rest)
        {
            // Whatever has them by the leg already keeps them there.
            if (_player.IsDead || _player.Holder != null || !_daze.Begin(time, rest))
            {
                return;
            }

            _player.Seize(this);
        }

        void IHolder.Struggle(PlayerController player)
        {
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool was = _daze.IsOn;
            _daze.Tick(dt);
            if (!was)
            {
                return;
            }

            if (_player.IsDead || !ReferenceEquals(_player.Holder, this))
            {
                // Thrown out of it, down, or put somewhere else.
                _daze.End();
            }

            if (!_daze.IsOn)
            {
                _player.Free(this);
                return;
            }

            _angle += dt * Turns * Mathf.PI * 2f;
            for (_due += dt; _due >= SparkEvery; _due -= SparkEvery)
            {
                float at = _angle + (Random.value < 0.5f ? 0f : Mathf.PI);
                Vector3 spot = transform.position + new Vector3(Mathf.Cos(at) * SparkCircle, OverHead + 0.06f * Mathf.Sin(at * 2f), Mathf.Sin(at) * SparkCircle);
                _sparks?.Throw(spot, spot + Vector3.up * 0.04f, 0.17f, 0.3f);
            }
        }

        void OnDisable()
        {
            _daze.End();
            if (_player != null)
            {
                _player.Free(this);
            }
        }
    }
}
