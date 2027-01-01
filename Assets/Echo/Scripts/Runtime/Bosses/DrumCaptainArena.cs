using Echo.Audio;
using Echo.CameraRig;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Muster Ground. The stage's own music is silent here: the drum leads the march of the stands (<see cref="DrumMusic"/>), and when the beat is lost it is quiet.
    /// </summary>
    public sealed class DrumCaptainArena : BossGround
    {
        [SerializeField] DrumCaptain _captain;

        [Tooltip("How far the players' camera goes along with her (share of her way from the middle).")]
        [Range(0f, 1f)] [SerializeField] float _follow = 0.85f;

        MusicRig _music;

        public DrumCaptain Captain => _captain;

        protected override string BossTitle => "DRUM CAPTAIN";
        protected override Transform BossFocus => _captain != null ? _captain.transform : null;
        protected override Vector3 Middle => _captain.Middle;
        protected override Vector3 Watched => Vector3.Lerp(Middle, _captain.transform.position, _follow);

        /// <summary>She lets go of her drum first; the way on opens when nothing of her is left.</summary>
        protected override bool IsBeaten => _captain.IsBeaten;
        protected override bool WaitForCrownPickup => _captain.HasPendingCrownDrop;

        protected override bool IsInside(Vector3 position)
        {
            Vector2 off = new Vector2(position.x - Middle.x, position.z - Middle.z);
            return off.magnitude < _captain.Radius + 0.2f;
        }

        protected override void Awake()
        {
            base.Awake();
            _captain.KeepsCrownPart = true;
        }

        protected override void StartFight() => _captain.Begin();

        protected override void ResetFight() => _captain.ResetFight();

        protected override void LieBeaten(bool pieceTaken) => _captain.BeGone(pieceTaken);

        void LateUpdate()
        {
            if (_music == null)
            {
                _music = FindAnyObjectByType<MusicRig>();
            }

            if (_music != null && (_music.State.IsBossFight || _music.State.BiomeTrack != MusicTrack.None))
            {
                _music.SetBossFight(false);
                _music.SetBiomeTrack(MusicTrack.None, fade: 0.5f);
            }
        }
    }
}
