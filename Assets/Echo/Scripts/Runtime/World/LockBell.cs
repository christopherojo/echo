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
    /// come up out of the floor when there are so many. Dials and lines are in the colour of its owner's cloak, and over the bell hang
    /// two marks, a sword for their blade and a diamond for their echo (<see cref="BlowMark"/>), each lit while that voice sounds.
    /// Somebody alone has one mark at each bell: it shows which of the two is wanted there.
    /// </summary>
    [Serializable]
    public sealed class LockBell
    {
        const float ComeOut = 0.45f, Sunk = 2.45f, Waiting = 0.08f;
        const float MarksHigh = 1.4f, MarksApart = 1.2f, MarkSize = 1.05f, OwnerGlow = 1.25f;

        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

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
        Renderer[] _echoStrips;
        Vector3 _dialSize, _echoDialSize, _place;
        BlowMark _bladeMark, _echoMark;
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

        /// <summary>Over it: for the blade, or the only one for somebody alone; and for the echo. Null until somebody has come.</summary>
        public BlowMark BladeMark => _bladeMark;
        public BlowMark EchoMark => _echoMark;

        /// <summary>It stands there, all of it.</summary>
        public bool IsUp => _stand == null || _hung >= 1f;

        /// <param name="isEast">Which of the two notes it has.</param>
        /// <param name="pitch">So much higher or lower than that.</param>
        public void Prepare(bool isEast, float pitch)
        {
            _bell.IsEastBell = isEast;
            _bell.Pitch = pitch;
            _strip = _line.GetComponentInChildren<Renderer>(true);
            _dialSize = _dial.transform.localScale;
            _echoDialSize = _echoDial.transform.localScale;
            _echoStrips = _echoLine.GetComponentsInChildren<Renderer>(true);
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
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, _bell.transform.position + Vector3.up * MarksHigh, Vector3.up, owner.Color, Color.white, 9, 2.4f, 0.09f);
            }
        }

        /// <param name="voice">Which of the voices are its own, or -1 while it isn't wanted.</param>
        /// <param name="owner">Whose it is; somebody alone has all of them. Null while nobody is there.</param>
        /// <param name="wantsEcho">For somebody alone: this one is for their echo.</param>
        public void Show(float deltaTime, BellVoices voices, int voice, PlayerController owner, bool wantsEcho, IReadOnlyList<PlayerController> players, TideLockConfig config, MaterialPropertyBlock block)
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

            Light(_echoDial, _echoLine, echo, owner != null ? owner.Color * OwnerGlow : config.Light, Waiting, block);
            _echoDial.gameObject.SetActive(_echoShown > 0f);
            _echoDial.transform.localScale = _echoDialSize * Mathf.SmoothStep(0f, 1f, _echoShown);

            if (_bladeMark == null && owner == null)
            {
                return;
            }

            _bladeMark ??= new BlowMark(_bell.transform, MarkSize);
            _echoMark ??= new BlowMark(_bell.transform, MarkSize);
            bool shows = owner != null && hangs && !voices.IsOpen && IsUp;
            int marks = voices.Together ? 2 : 1;
            Vector3 over = _bell.transform.position + Vector3.up * MarksHigh;
            Color cloak = owner != null ? owner.Color : Color.white;
            // Somebody alone: who has struck it, and in silence, who should.
            bool isEchos = !voices.Together && (blade > 0f ? _bell.LastWasEcho : wantsEcho);
            _bladeMark.Tick(deltaTime, shows, HandLight.InRow(over, 0, marks, MarksApart), isEchos, cloak, blade);
            _echoMark.Tick(deltaTime, shows && voices.Together, HandLight.InRow(over, 1, 2, MarksApart), true, cloak, echo);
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
            foreach (Renderer strip in _echoStrips)
            {
                strip.SetPropertyBlock(owner != null ? block : null);
            }
        }

        static void Light(Renderer dial, Transform line, float sounding, Color light, float waiting, MaterialPropertyBlock block)
        {
            line.gameObject.SetActive(sounding > 0f);
            line.localScale = new Vector3(1f, 1f, Mathf.Max(0.001f, sounding));
            light.a = sounding > 0f ? Mathf.Lerp(0.6f, 0.9f, sounding) : waiting;
            block.Clear();
            block.SetColor(FlashColorId, light);
            dial.SetPropertyBlock(block);
        }
    }
}
