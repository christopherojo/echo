using System;
using System.Collections.Generic;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// One bell of the <see cref="TideLock"/> with all that shows how it sounds: its dial over the gate and the line toward it, and
    /// the same once more for an echo's blow. The two that everybody finds stand there always. Those that only three and four need
    /// come up out of the floor when there are so many. While each has a bell of their own, dial and line are in the colour of its
    /// owner's cloak, and over the bell hang two small lights, one for their blade and one for their echo
    /// (<see cref="HandLight"/>): pale while that voice is missing, large while it sounds.
    /// </summary>
    [Serializable]
    public sealed class LockBell
    {
        const float ComeOut = 0.45f, Sunk = 2.45f, Waiting = 0.16f;
        const float LightsHigh = 0.86f, LightsApart = 0.52f, LightSize = 0.32f, OwnerGlow = 1.9f;

        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color Violet = new Color(0.66f, 0.36f, 1f);

        [SerializeField] StrikeBell _bell;
        [SerializeField] Renderer _dial;

        [Tooltip("The lit part of the line, pivot at its gate end.")]
        [SerializeField] Transform _line;
        [SerializeField] Renderer _echoDial;
        [SerializeField] Transform _echoLine;

        [Tooltip("What comes up out of the floor: stand, bell and block. Nothing for a bell that always stands there.")]
        [SerializeField] Transform _stand;
        [SerializeField] Collider _block;

        Renderer _strip;
        Vector3 _dialSize, _echoDialSize, _place;
        HandLight _bladeLight, _echoLight;
        float _hung, _echoShown;
        bool _isColored;

        public LockBell()
        {
        }

        /// <summary>One that always stands there.</summary>
        public LockBell(StrikeBell bell, Renderer dial, Transform line, Renderer echoDial, Transform echoLine)
        {
            _bell = bell;
            _dial = dial;
            _line = line;
            _echoDial = echoDial;
            _echoLine = echoLine;
        }

        public StrikeBell Bell => _bell;

        /// <summary>It stands there, all of it.</summary>
        public bool IsUp => _stand == null || _hung >= 1f;

        /// <param name="isEast">Which of the two notes it has.</param>
        /// <param name="pitch">So much higher or lower than that.</param>
        public void Prepare(bool isEast, float pitch, MaterialPropertyBlock block)
        {
            _bell.IsEastBell = isEast;
            _bell.Pitch = pitch;
            _strip = _line.GetComponentInChildren<Renderer>(true);
            _dialSize = _dial.transform.localScale;
            _echoDialSize = _echoDial.transform.localScale;
            block.Clear();
            block.SetColor(BaseColorId, Violet);
            foreach (Renderer strip in _echoLine.GetComponentsInChildren<Renderer>(true))
            {
                strip.SetPropertyBlock(block);
            }

            if (_stand == null)
            {
                _hung = 1f;
                return;
            }

            _place = _stand.localPosition;
            _block.enabled = false;
            _stand.gameObject.SetActive(false);
        }

        /// <summary>A blow that wasn't for it: a few sparks in the colour of whose it is.</summary>
        public void Refuse(PlayerController owner)
        {
            if (owner != null)
            {
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, _bell.transform.position + Vector3.up * LightsHigh, Vector3.up, owner.Color, Color.white, 9, 2.4f, 0.09f);
            }
        }

        /// <param name="voice">Which of the voices are its own, or -1 while it isn't wanted.</param>
        /// <param name="owner">Whose it is, or null while it is anybody's.</param>
        public void Show(float deltaTime, BellVoices voices, int voice, PlayerController owner, IReadOnlyList<PlayerController> players, TideLockConfig config, MaterialPropertyBlock block)
        {
            bool hangs = voice >= 0;
            Rise(deltaTime, hangs, players, config);
            _echoShown = Mathf.MoveTowards(_echoShown, hangs && voices.Together ? 1f : 0f, deltaTime / ComeOut);
            float blade = hangs ? voices.Sounding(voice) : 0f, echo = hangs ? voices.Sounding(voice, echo: true) : 0f;

            Paint(owner, block);
            if (_stand != null)
            {
                _dial.gameObject.SetActive(_hung > 0f);
                _dial.transform.localScale = _dialSize * Mathf.SmoothStep(0f, 1f, _hung);
            }

            Light(_dial, _line, blade, owner != null ? owner.Color * OwnerGlow : config.Light, owner != null ? Waiting : 0f, block);

            // Dimly violet while it waits, so that it tells whose blow it is for.
            Light(_echoDial, _echoLine, echo, config.EchoLight, Waiting, block);
            _echoDial.gameObject.SetActive(_echoShown > 0f);
            _echoDial.transform.localScale = _echoDialSize * Mathf.SmoothStep(0f, 1f, _echoShown);

            if (_bladeLight == null && owner == null)
            {
                return;
            }

            _bladeLight ??= new HandLight(_bell.transform, LightSize);
            _echoLight ??= new HandLight(_bell.transform, LightSize);
            bool shows = owner != null && !voices.IsOpen && IsUp;
            Vector3 over = _bell.transform.position + Vector3.up * LightsHigh;
            Color cloak = owner != null ? owner.Color : Color.white;
            _bladeLight.Tick(deltaTime, shows, HandLight.InRow(over, 0, 2, LightsApart), blade > 0f ? cloak : (Color?)null, cloak);
            _echoLight.Tick(deltaTime, shows, HandLight.InRow(over, 1, 2, LightsApart), echo > 0f ? Violet : (Color?)null, Violet);
        }

        void Rise(float deltaTime, bool hangs, IReadOnlyList<PlayerController> players, TideLockConfig config)
        {
            if (_stand == null)
            {
                return;
            }

            if (hangs && _hung <= 0f && deltaTime > 0f)
            {
                _stand.gameObject.SetActive(true);
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, _stand.parent.TransformPoint(_place) + Vector3.up * 0.1f, Vector3.up, new Color(0.86f, 0.8f, 0.72f), Color.white, 26, 3.2f, 0.14f);
            }

            _hung = Mathf.MoveTowards(_hung, hangs ? 1f : 0f, deltaTime / config.BellRise);
            _stand.gameObject.SetActive(_hung > 0f);
            _stand.localPosition = _place + Vector3.down * (Sunk * (1f - Mathf.SmoothStep(0f, 1f, _hung)));

            // It never comes up around somebody and holds them.
            _block.enabled = hangs && _hung >= 1f && (_block.enabled || IsClear(players, config.BellRoom));
        }

        bool IsClear(IReadOnlyList<PlayerController> players, float room)
        {
            foreach (PlayerController player in players)
            {
                Vector3 off = player.transform.position - _stand.position;
                off.y = 0f;
                if (off.sqrMagnitude < room * room)
                {
                    return false;
                }
            }

            return true;
        }

        void Paint(PlayerController owner, MaterialPropertyBlock block)
        {
            if (owner == null && !_isColored)
            {
                return;
            }

            _isColored = owner != null;
            block.Clear();
            if (owner != null)
            {
                block.SetColor(BaseColorId, owner.Color);
            }

            _strip.SetPropertyBlock(owner != null ? block : null);
        }

        static void Light(Renderer dial, Transform line, float sounding, Color light, float waiting, MaterialPropertyBlock block)
        {
            line.gameObject.SetActive(sounding > 0f);
            line.localScale = new Vector3(1f, 1f, Mathf.Max(0.001f, sounding));
            light.a = sounding > 0f ? Mathf.Lerp(0.2f, 0.5f, sounding) : waiting;
            block.Clear();
            block.SetColor(FlashColorId, light);
            dial.SetPropertyBlock(block);
        }
    }
}
