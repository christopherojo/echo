using System;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Echoes
{
    /// <summary>
    /// The fountain of echo: whoever comes to it without a charge gets one, so a puzzle can always be tried again without a fight.
    /// The crystal over the bowl goes out to them in drops of light, into them and on into their sign in the corner of the screen,
    /// and it is gone. It grows again only once somebody has no echo left, and so could take one (N275). Somebody who has been without an echo for a while, and needs one here, is called: drops of light
    /// come to them from the bowl.
    /// </summary>
    [ExecuteAlways]
    public sealed class EchoSpring : MonoBehaviour
    {
        static readonly int RimStrengthId = Shader.PropertyToID("_RimStrength");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color EssenceViolet = new Color(0.68f, 0.34f, 1f);
        static readonly Color EssencePale = new Color(0.95f, 0.82f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TideLockConfig _config;
        [SerializeField] Transform _essenceOrb;
        [SerializeField] Transform _essenceOrbit;
        [SerializeField] Renderer _essenceCore;
        [SerializeField] Renderer _essenceRing;
        [SerializeField] Light _essenceLight;

        MaterialPropertyBlock _coreBlock;
        MaterialPropertyBlock _ringBlock;
        Vector3 _orbRestLocal;
        bool _hasOrbRest;
        float _flare;

        /// <summary>1: the crystal is whole. It goes as it gives, or when nobody needs one, and grows for whoever does.</summary>
        float _full;
        Vector3 _orbitRest = Vector3.one;
        EchoMotes _motes;
        TideLock _lock;
        readonly bool[] _giving = new bool[PlayerDeviceRoster.MaxPlayers];
        readonly float[] _without = new float[PlayerDeviceRoster.MaxPlayers];
        float _nextCall;
        int _sent;

        const float LeftAfterGiving = 0.15f;
        const float Ripe = 0.9f;
        const float GoesIn = 0.7f;
        const float CallEvery = 0.13f;

        /// <summary>Whether this player still needs an echo here; asked before calling them. Left out: as long as the bells keep the way shut.</summary>
        public Predicate<PlayerController> Needed { get; set; }

        /// <summary>Its light is out looking for this player.</summary>
        public bool IsCalling(PlayerController player) => _config != null && player.PlayerIndex < _without.Length && _without[player.PlayerIndex] >= _config.SpringCallAfter;

        /// <summary>How much of the crystal is there (0 to 1).</summary>
        public float Full => _full;

        void Awake()
        {
            if (_essenceOrb != null)
            {
                _orbRestLocal = _essenceOrb.localPosition;
                _hasOrbRest = true;
            }

            if (_essenceOrbit != null)
            {
                _orbitRest = _essenceOrbit.localScale;
            }

            _full = Application.isPlaying ? 0f : 1f;
            ApplyCrystalVisuals(2.5f);
        }

        void OnEnable() => ApplyCrystalVisuals(2.5f);

        void ApplyCrystalVisuals(float rimStrength)
        {
            if (_essenceCore != null)
            {
                if (_coreBlock == null)
                {
                    _coreBlock = new MaterialPropertyBlock();
                }

                _coreBlock.SetFloat(RimStrengthId, rimStrength);
                _coreBlock.SetFloat(AlphaId, 0.88f);
                _essenceCore.SetPropertyBlock(_coreBlock);
            }

            if (_essenceRing != null)
            {
                if (_ringBlock == null)
                {
                    _ringBlock = new MaterialPropertyBlock();
                }

                _ringBlock.SetFloat(RimStrengthId, rimStrength * 0.85f);
                _ringBlock.SetFloat(AlphaId, 0.42f);
                _essenceRing.SetPropertyBlock(_ringBlock);
            }
        }

        void Update()
        {
            if (!Application.isPlaying)
            {
                ApplyCrystalVisuals(2.5f);
                return;
            }

            if (GamePause.IsPaused)
            {
                return;
            }

            bool wanted = AnyoneWithout();
            float takes = wanted && _config != null ? _config.SpringFillTime : GoesIn;
            if (wanted && _joinManager.Players.Count > 2)
            {
                // It gives to one after the other: the last of four shouldn't wait four times as long.
                takes /= Mathf.Max(1, Without());
            }

            _full = Mathf.MoveTowards(_full, wanted ? 1f : 0f, Time.deltaTime / Mathf.Max(0.1f, takes));
            bool beckons = false;
            if (_joinManager != null && _config != null)
            {
                foreach (PlayerController player in _joinManager.Players)
                {
                    beckons |= player != null && player.PlayerIndex < _giving.Length && Attend(player);
                }
            }

            AnimateEssenceOrb(beckons);
        }

        /// <summary>Somebody could take one: they live and have none left.</summary>
        bool AnyoneWithout() => Without() > 0;

        /// <summary>How many stand there without an echo, and none on its way to them.</summary>
        int Without()
        {
            int without = 0;
            for (int i = 0; _joinManager != null && i < _joinManager.Players.Count; i++)
            {
                PlayerController player = _joinManager.Players[i];
                without += player != null && !player.IsDead && player.PlayerIndex < _giving.Length && !_giving[player.PlayerIndex]
                    && player.TryGetComponent(out EchoCaster caster) && caster.Charges.Ready == 0 ? 1 : 0;
            }

            return without;
        }

        /// <summary>Gives to them, or calls them. True while they have none and are near.</summary>
        bool Attend(PlayerController player)
        {
            int who = player.PlayerIndex;
            if (player.IsDead || _giving[who] || !player.TryGetComponent(out EchoCaster caster) || caster.Charges.Ready > 0)
            {
                _without[who] = 0f;
                return false;
            }

            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            float away = offset.magnitude;
            if (away <= _config.SpringRadius)
            {
                _without[who] = 0f;
                if (_full >= Ripe)
                {
                    Give(player, caster);
                }

                return true;
            }

            bool busy = caster.Phase != EchoPhase.Idle || caster.Ghost != null && caster.Ghost.IsVisible;
            _without[who] = !busy && away <= _config.SpringCallRange && IsNeededBy(player) ? _without[who] + Time.deltaTime : 0f;
            if (IsCalling(player))
            {
                Call(player, away);
            }

            return away <= _config.SpringCallRange && _without[who] > 0f;
        }

        bool IsNeededBy(PlayerController player)
        {
            if (Needed != null)
            {
                return Needed(player);
            }

            _lock = _lock != null ? _lock : FindAnyObjectByType<TideLock>();
            return _lock != null && !_lock.WayClear;
        }

        Vector3 Heart => _essenceOrb != null ? _essenceOrb.position : transform.position + Vector3.up * 1.4f;

        /// <summary>The crystal's light runs out into them; with the first drops they have it, and some run on into their sign.</summary>
        void Give(PlayerController player, EchoCaster caster)
        {
            const int Drops = 18, On = 7;
            int who = player.PlayerIndex;
            _giving[who] = true;
            _full = LeftAfterGiving;
            _flare = 1f;
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.8f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position);
            Vector3 Chest() => player != null ? player.transform.position + Vector3.up * 1.15f : Heart;
            Vector3 Sign()
            {
                Camera view = Camera.main;
                // Where their crystals are in the corner of the screen (PlayerHealthBars).
                return view != null ? view.ViewportToWorldPoint(new Vector3(who % 2 == 0 ? 0.095f : 0.905f, UI.HudCorner.IsBelow(who) ? 0.11f : 0.89f, 7f)) : Chest();
            }

            Color own = Color.Lerp(player.Color, Color.white, 0.25f);
            for (int i = 0; i < Drops; i++)
            {
                Motes.Send(Heart, Chest, 0.022f * i, _config.SpringFlowTime, 0.5f + 0.25f * (i % 3), 0.35f * Mathf.Sin(i * 2.4f), 0.2f - 0.004f * i, EssenceViolet, own, arrives: i == 0 ? Arrived : (Action)null);
            }

            void Arrived()
            {
                _giving[who] = false;
                if (player == null || caster == null || player.IsDead)
                {
                    return;
                }

                caster.Charges.Refill();
                SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.6f, pitchJitter: 0f, cooldown: 0.08f, worldPos: player.transform.position);
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, Chest(), Vector3.up, own, EssencePale, 12, 3.4f, 0.1f);
                for (int i = 0; i < On; i++)
                {
                    Motes.Send(Chest(), Sign, 0.16f + 0.05f * i, 0.55f, 0.3f, 0.2f * Mathf.Sin(i * 1.9f), 0.13f, own, EssencePale);
                }
            }
        }

        /// <summary>A thread of drops from the bowl to somebody who waits without an echo; it ends just before them, so that they look where it comes from.</summary>
        void Call(PlayerController player, float away)
        {
            if (Time.time < _nextCall)
            {
                return;
            }

            _nextCall = Time.time + CallEvery;
            _sent++;
            Vector3 Before()
            {
                Vector3 at = player != null ? player.transform.position : transform.position;
                Vector3 back = transform.position - at;
                back.y = 0f;
                return at + back.normalized * 0.9f + Vector3.up * 1.1f;
            }

            Motes.Send(Heart, Before, 0f, Mathf.Clamp(away / 7f, 0.6f, 2f), 0.6f + 0.05f * away, 0.4f * Mathf.Sin(_sent * 0.9f), 0.17f, EssenceViolet, EssencePale, fades: true);
            if (_sent % 16 == 1)
            {
                SoundPlayer.PlayCue(lib => lib.Gleam, volume: 0.35f, pitchJitter: 0.04f, cooldown: 0.5f, worldPos: transform.position);
            }
        }

        EchoMotes Motes
        {
            get
            {
                if (_motes == null)
                {
                    _motes = new GameObject("Echo Motes").AddComponent<EchoMotes>();
                    _motes.transform.SetParent(transform.parent, false);
                }

                return _motes;
            }
        }

        void AnimateEssenceOrb(bool beckon)
        {
            _flare = Mathf.MoveTowards(_flare, 0f, Time.deltaTime * 2.4f);
            float t = Time.time;
            float pulse = 1f + (beckon ? 0.14f : 0.06f) * Mathf.Sin(t * (beckon ? 5.2f : 2.8f)) + 0.28f * _flare;

            if (_essenceOrb != null)
            {
                if (!_hasOrbRest)
                {
                    _orbRestLocal = _essenceOrb.localPosition;
                    _hasOrbRest = true;
                }

                float bob = Mathf.Sin(t * 2.4f) * 0.14f;
                _essenceOrb.localPosition = _orbRestLocal + Vector3.up * bob;
                _essenceOrb.localRotation = Quaternion.Euler(12f * Mathf.Sin(t * 1.7f), t * 52f, 0f);
                _essenceOrb.localScale = Vector3.one * (pulse * Mathf.SmoothStep(0f, 1f, _full));
            }

            if (_essenceOrbit != null)
            {
                _essenceOrbit.localRotation = Quaternion.Euler(18f, -t * 95f, 14f);
                _essenceOrbit.localScale = _orbitRest * Mathf.SmoothStep(0f, 1f, _full);
            }

            if (_essenceLight != null)
            {
                _essenceLight.intensity = ((beckon ? 4.2f : 2.2f) + 0.5f * Mathf.Sin(t * 3.5f)) * _full + 2.0f * _flare;
            }

            float rim = (beckon ? 3.1f : 2.45f) + 0.35f * Mathf.Sin(t * 3.2f) + 1.4f * _flare;
            ApplyCrystalVisuals(rim);
        }
    }
}
