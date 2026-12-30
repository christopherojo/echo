using System;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The end of the obstacle course: a stake, and behind it a tall mast with a bell. Each blow on the stake sends a light up the mast,
    /// as high as the blow is heavy; only the plunge out of a jump sends it all the way, and the bell rings. In the wreath on it hang the
    /// colour and the time of the fastest.
    /// </summary>
    public sealed class StrikerMast : MonoBehaviour
    {
        const float RiseTime = 0.42f, HoldTime = 0.3f, SinkTime = 0.8f, LightSize = 0.55f, DriveTime = 0.08f, GlowReach = 6f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] StrikePlate _stake;

        [Tooltip("What is driven into the ground by a blow.")]
        [SerializeField] Transform _stakeBody;
        [SerializeField] float _depth = 0.5f;

        [Tooltip("Where the light starts and where the bell hangs.")]
        [SerializeField] Transform _low;
        [SerializeField] Transform _high;
        [SerializeField] StrikeBell _bell;
        [SerializeField] SpriteRenderer _wreath;
        [SerializeField] WorldNumber _best;

        HandLight _light;
        StrikeGlow _glow;
        Vector3 _stakeRest;
        HitInfo _blow;
        float _share;
        float _since = float.PositiveInfinity;
        bool _rings;

        /// <summary>A blow that rings the bell; whose it was.</summary>
        public event Action<int> Rang;

        public Vector3 StakeAt => _stake.transform.position;

        /// <summary>How high the last blow sent the light, 0 to 1.</summary>
        public float LastShare => _share;
        public int TimesRung => _bell.Strikes;

        void Awake()
        {
            _light = new HandLight(transform, LightSize);
            _glow = new StrikeGlow(transform, _stakeBody.GetComponentsInChildren<Renderer>(), ShardBurst.DefaultMaterial);
            _stakeRest = _stakeBody.localPosition;
            _stake.Struck += OnStruck;
        }

        void OnDestroy()
        {
            if (_stake != null)
            {
                _stake.Struck -= OnStruck;
            }
        }

        /// <summary>Who is the fastest, and how fast; -1 for nobody yet.</summary>
        public void ShowBest(int player, float time)
        {
            _wreath.color = player >= 0 ? PracticeCheer.ColourOf(player) : new Color(1f, 0.95f, 0.85f, 0.35f);
            if (player >= 0)
            {
                _best.ShowTime(time, Color.Lerp(PracticeCheer.ColourOf(player), InkUi.Cream, 0.35f));
            }
        }

        void OnStruck(StrikePlate stake, HitInfo hit)
        {
            // A weaker one doesn't take back a light that is still on its way up.
            float share = PracticeBlows.MastShare(hit);
            if (_since < RiseTime && share < _share)
            {
                return;
            }

            _share = share;
            _blow = hit;
            _since = 0f;
            _rings = share >= 1f;
            CameraShake.Add(0.1f + 0.3f * share);
            SoundPlayer.PlayCue(lib => lib.StoneSlam, volume: 0.35f + 0.4f * share, pitchJitter: 0.04f, worldPos: StakeAt);
            ShardBurst.Spawn(ShardBurst.DefaultMaterial, StakeAt, Vector3.up, new Color(0.75f, 0.6f, 0.42f), Color.white, 6 + Mathf.RoundToInt(14f * share), 3f + 3f * share, 0.12f);
            if (_rings)
            {
                _glow.Burst(StakeAt, _high.position);
                Rang?.Invoke(hit.AttackerIndex);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _since += dt;
            bool near = _since > RiseTime + HoldTime && PracticeNear.Anybody(_joinManager, StakeAt, GlowReach);
            _glow.Tick(dt, near, StakeAt + Vector3.up * 0.6f, RiseTime, hurry: false);
            if (_rings && _since >= RiseTime)
            {
                _rings = false;
                _bell.ReceiveHit(_blow);
                PracticeCheer.Show(_high.position, _blow.AttackerIndex, 4f, 1.3f);
            }

            float up = _since < RiseTime ? InkUi.Out(_since / RiseTime) : 1f - InkUi.InOut((_since - RiseTime - HoldTime) / SinkTime);
            bool shows = _since < RiseTime + HoldTime + SinkTime;
            _light.Tick(dt, shows, Vector3.Lerp(_low.position, _high.position, _share * up), PracticeCheer.ColourOf(_blow.AttackerIndex));

            float driven = _since < DriveTime ? _since / DriveTime : 1f - InkUi.InOut((_since - DriveTime) / (RiseTime + HoldTime));
            _stakeBody.localPosition = _stakeRest + Vector3.down * (_depth * _share * Mathf.Clamp01(driven));
        }
    }
}
