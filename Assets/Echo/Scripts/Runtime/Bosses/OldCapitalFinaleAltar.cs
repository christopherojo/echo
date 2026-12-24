using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.Valley;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Interactive Step of Choice grand finale altar behind the Lantern Keeper's Hall:
    /// floats a sculpted golden Crown emblem over the central pedestal flanked by the Ancient Throne and the
    /// glowing Morning Sapling. Once the Final Crown Piece is claimed and any player steps onto the Step of Choice,
    /// the altar flares to radiant gold with ascending light motes and celebrates campaign completion.
    /// </summary>
    public sealed class OldCapitalFinaleAltar : MonoBehaviour
    {
        const float ActivateZ = 222.5f;
        const float FloatSpeed = 1.8f;
        const float SpinSpeed = 36f;

        static readonly Color RadiantGold = new Color(1f, 0.88f, 0.42f);
        static readonly Color MorningGreen = new Color(0.75f, 0.96f, 0.68f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] OldCapitalBossCourt _court;
        [SerializeField] Transform _floatingCrown;
        [SerializeField] Transform _altarHalo;
        [SerializeField] SmallLight[] _altarLights = Array.Empty<SmallLight>();
        [SerializeField] Material _moteMaterial;
        [SerializeField] Material _debrisMaterial;

        LightStream _motes;
        Vector3 _crownRestPos;
        float _moteTimer;
        bool _illuminated;

        public bool IsIlluminated => _illuminated;

        void Awake()
        {
            if (_floatingCrown != null)
            {
                _crownRestPos = _floatingCrown.position;
            }

            if (_moteMaterial != null)
            {
                _motes = new LightStream(transform, _moteMaterial, 90);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            float now = Time.time;
            _motes?.Tick(dt);

            if (_floatingCrown != null)
            {
                float lift = _illuminated ? 0.55f : 0f;
                float bob = Mathf.Sin(now * FloatSpeed) * 0.16f;
                _floatingCrown.position = _crownRestPos + Vector3.up * (lift + bob);
                _floatingCrown.rotation = Quaternion.Euler(0f, now * (_illuminated ? SpinSpeed * 1.6f : SpinSpeed), 0f);
            }

            if (_altarHalo != null)
            {
                float pulse = (_illuminated ? 1.45f : 1.0f) * (1f + 0.08f * Mathf.Sin(now * 3.1f));
                _altarHalo.localScale = Vector3.one * pulse;
                _altarHalo.localRotation = Quaternion.Euler(0f, -now * 22f, 0f);
            }

            bool crownClaimed = _court != null && _court.CrownDrop != null && _court.CrownDrop.IsCollected;
            if (!_illuminated && crownClaimed && AnyPlayerOnStep())
            {
                Illuminate();
            }

            if (_illuminated && _motes != null)
            {
                _moteTimer += dt;
                if (_moteTimer >= 0.16f)
                {
                    _moteTimer = 0f;
                    Vector3 basePos = _floatingCrown != null ? _floatingCrown.position : transform.position;
                    _motes.Flow(basePos + Vector3.down * 0.6f, 1.4f, basePos + Vector3.up * 5.2f, 1.8f, 2.0f, 3, RadiantGold, MorningGreen);
                }
            }
        }

        void Illuminate()
        {
            _illuminated = true;
            CameraShake.Add(0.28f);
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.95f, pitchJitter: 0f, cooldown: 0.1f, worldPos: transform.position, duckAmbience: true);

            for (int i = 0; i < _altarLights.Length; i++)
            {
                if (_altarLights[i] != null)
                {
                    _altarLights[i].SetColor(i == 2
                        ? new Color(1.9f, 2.5f, 1.65f)
                        : new Color(2.9f, 2.25f, 0.95f));
                }
            }

            Vector3 at = _floatingCrown != null ? _floatingCrown.position : transform.position + Vector3.up * 1.2f;
            Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, at, Vector3.up, RadiantGold, MorningGreen, 36, 6.8f, 0.2f);
            }

            _motes?.Flow(at, 1.2f, at + Vector3.up * 6.5f, 2.4f, 2.4f, 32, RadiantGold, MorningGreen);
        }

        bool AnyPlayerOnStep()
        {
            if (_joinManager == null)
            {
                return false;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p != null && !p.IsDead && p.transform.position.z >= ActivateZ)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
