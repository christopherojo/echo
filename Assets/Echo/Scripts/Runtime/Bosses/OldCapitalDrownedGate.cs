using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Locks the Drowned Hand's northern lake gates (<c>OC_Gate0..4</c>) with solid colliders until the Drowned Hand
    /// guardian court is cleared. Upon clearing the guardians, shatters the gates open with camera shake, violet-gold
    /// shard bursts, and opens the Night Walk toward the Lantern Keeper's Grand Hall.
    /// </summary>
    public sealed class OldCapitalDrownedGate : MonoBehaviour
    {
        const float PromptRadius = 15.5f;
        const float ShatterMessageDuration = 4.0f;

        static readonly Color Gold = new Color(1f, 0.84f, 0.4f);
        static readonly Color Violet = new Color(0.68f, 0.44f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] GuardPost _courtGuards;
        [SerializeField] GameObject[] _gates = Array.Empty<GameObject>();
        [SerializeField] Collider[] _gateColliders = Array.Empty<Collider>();
        [SerializeField] Caption _caption;
        [SerializeField] Material _debrisMaterial;

        bool _shattered;
        float _messageLeft;

        public bool IsOpen => _shattered;

        void OnEnable()
        {
            if (_courtGuards != null)
            {
                _courtGuards.Emptied += OnCourtCleared;
            }
        }

        void OnDisable()
        {
            if (_courtGuards != null)
            {
                _courtGuards.Emptied -= OnCourtCleared;
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (!_shattered && _courtGuards != null && _courtGuards.Cleared)
            {
                ShatterGates();
            }

            if (_messageLeft > 0f)
            {
                _messageLeft -= Time.deltaTime;
                SetCaption("The Drowned Hand gates shatter — cross the mirror lake to the Grand Hall!");
                return;
            }

            if (_shattered)
            {
                SetCaption(string.Empty);
                return;
            }

            if (AnyPlayerNear())
            {
                SetCaption("The Drowned Hand's gates stand locked — defeat the court guardians to shatter them!");
            }
            else
            {
                SetCaption(string.Empty);
            }
        }

        void OnCourtCleared() => ShatterGates();

        /// <summary>Shatters the locked lake gates open (also callable by tests).</summary>
        public void ShatterGates()
        {
            if (_shattered)
            {
                return;
            }

            _shattered = true;
            _messageLeft = ShatterMessageDuration;
            CameraShake.Add(0.55f);
            SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.92f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: transform.position);
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.78f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position, duckAmbience: true);

            Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
            for (int i = 0; i < _gateColliders.Length; i++)
            {
                if (_gateColliders[i] != null)
                {
                    if (debris != null)
                    {
                        ShardBurst.Spawn(debris, _gateColliders[i].bounds.center, Vector3.up, Gold, Violet, 22, 6.2f, 0.2f);
                    }

                    _gateColliders[i].enabled = false;
                }
            }

            for (int i = 0; i < _gates.Length; i++)
            {
                if (_gates[i] != null)
                {
                    _gates[i].SetActive(false);
                }
            }
        }

        bool AnyPlayerNear()
        {
            if (_joinManager == null)
            {
                return false;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Vector3 mid = transform.position;
            float sqr = PromptRadius * PromptRadius;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null || p.IsDead)
                {
                    continue;
                }

                Vector3 off = p.transform.position - mid;
                if (Mathf.Abs(off.y) < 4.5f && (off.x * off.x + off.z * off.z) <= sqr)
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
