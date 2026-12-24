using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// Interactive Twin Echo Bell bridge-unlock puzzle on King's Square in the Old Capital.
    /// Players ring both flanking Echo Bells within <see cref="_ringWindow"/> seconds (using Planted Echo solo
    /// or coordinating in 2-player co-op) to shatter the shimmering seals guarding the east bridge and hanging garden stairs.
    /// </summary>
    public sealed class OldCapitalEchoGate : MonoBehaviour
    {
        const float PromptRadius = 15.5f;
        const float UnlockMessageTime = 4.2f;

        static readonly Color IdleViolet = new Color(1.55f, 0.85f, 2.35f);
        static readonly Color SoundingGold = new Color(2.8f, 2.15f, 0.85f);
        static readonly Color OpenWarm = new Color(2.3f, 1.75f, 0.82f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] StrikeBell[] _bells = Array.Empty<StrikeBell>();
        [SerializeField] SmallLight[] _bellLights = Array.Empty<SmallLight>();
        [SerializeField] GameObject[] _barriers = Array.Empty<GameObject>();
        [SerializeField] Caption _caption;
        [SerializeField] Material _debrisMaterial;
        [SerializeField, Min(1f)] float _ringWindow = 5.2f;

        PairedBells _paired;
        float _unlockNoticeLeft;

        public PairedBells Paired => _paired;
        public bool IsOpen => _paired != null && _paired.IsOpen;

        void Awake()
        {
            _paired = new PairedBells(_ringWindow);
            for (int i = 0; i < _bells.Length; i++)
            {
                if (_bells[i] == null)
                {
                    continue;
                }

                int bellIndex = i;
                _bells[i].IsEastBell = i == 1;
                _bells[i].Struck += _ => OnBellStruck(bellIndex);
            }

            ApplyLightState();
        }

        void OnBellStruck(int index)
        {
            if (_paired == null || _paired.IsOpen || index < 0 || index >= PairedBells.Count)
            {
                return;
            }

            Vector3 at = _bells[index].transform.position;
            Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, at + Vector3.up * 0.6f, Vector3.up, SoundingGold, IdleViolet, 16, 4.8f, 0.14f);
            }

            if (_paired.Strike(index))
            {
                OpenGate();
            }
        }

        void OpenGate()
        {
            CameraShake.Add(0.45f);
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.92f, pitchJitter: 0f, cooldown: 0.1f, worldPos: transform.position, duckAmbience: true);
            Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;

            for (int i = 0; i < _barriers.Length; i++)
            {
                if (_barriers[i] == null)
                {
                    continue;
                }

                if (debris != null)
                {
                    ShardBurst.Spawn(debris, _barriers[i].transform.position + Vector3.up * 1.4f, Vector3.up, SoundingGold, IdleViolet, 26, 6.2f, 0.2f);
                }

                _barriers[i].SetActive(false);
            }

            _unlockNoticeLeft = UnlockMessageTime;
            ApplyLightState();
        }

        void Update()
        {
            if (GamePause.IsPaused || _paired == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            _paired.Tick(dt);
            ApplyLightState();

            if (_unlockNoticeLeft > 0f)
            {
                _unlockNoticeLeft -= dt;
                SetCaption("The King's Bridge is unsealed — onward to the Drowned Hand and the Grand Hall!");
                return;
            }

            if (_paired.IsOpen)
            {
                SetCaption(string.Empty);
                return;
            }

            if (AnyPlayerNearSquare())
            {
                bool oneRinging = _paired.Sounding(0) > 0f || _paired.Sounding(1) > 0f;
                SetCaption(oneRinging
                    ? "One Echo Bell resonates — strike the opposite bell before the chime fades!"
                    : "Two Echo Bells seal King's Bridge — ring both together (Planted Echo solo, or split in 2P).");
            }
            else
            {
                SetCaption(string.Empty);
            }
        }

        void ApplyLightState()
        {
            if (_paired == null)
            {
                return;
            }

            for (int i = 0; i < _bellLights.Length && i < PairedBells.Count; i++)
            {
                if (_bellLights[i] == null)
                {
                    continue;
                }

                if (_paired.IsOpen)
                {
                    _bellLights[i].SetColor(OpenWarm);
                }
                else
                {
                    float ring = _paired.Sounding(i);
                    _bellLights[i].SetColor(Color.Lerp(IdleViolet, SoundingGold, ring));
                }
            }
        }

        bool AnyPlayerNearSquare()
        {
            if (_joinManager == null)
            {
                return false;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Vector3 center = transform.position;
            float sqr = PromptRadius * PromptRadius;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null || p.IsDead)
                {
                    continue;
                }

                Vector3 off = p.transform.position - center;
                if (Mathf.Abs(off.y) < 5f && (off.x * off.x + off.z * off.z) <= sqr)
                {
                    return true;
                }
            }

            return false;
        }

        void SetCaption(string text)
        {
            if (_caption != null && _caption.Shown != text)
            {
                _caption.Show(text);
            }
        }
    }
}
