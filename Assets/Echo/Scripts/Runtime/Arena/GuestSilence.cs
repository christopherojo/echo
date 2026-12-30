using Echo.Audio;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>For a guest who keeps the beat herself: no other music while she is here, as on her own ground, and what played before when she goes.</summary>
    public sealed class GuestSilence : MonoBehaviour
    {
        MusicRig _music;
        MusicTrack _before = MusicTrack.None;

        void OnEnable()
        {
            _music = FindAnyObjectByType<MusicRig>();
            if (_music != null)
            {
                _before = _music.State.BiomeTrack;
            }
        }

        void LateUpdate()
        {
            if (_music != null && (_music.State.IsBossFight || _music.State.BiomeTrack != MusicTrack.None))
            {
                _music.SetBossFight(false);
                _music.SetBiomeTrack(MusicTrack.None, fade: 0.5f);
            }
        }

        void OnDisable()
        {
            if (_music != null && _music.isActiveAndEnabled)
            {
                _music.SetBiomeTrack(_before, fade: 1.5f);
            }
        }
    }
}
