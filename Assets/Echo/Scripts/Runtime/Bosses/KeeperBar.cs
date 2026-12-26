using System;
using System.Collections.Generic;
using Echo.UI;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What is left of the whole fight, in one pull of the brush like every other boss's, with a crystal where each part of it ends. No words. It
    /// shakes when a part is over, and beats like his heart while blows count in full.
    /// </summary>
    public sealed class KeeperBar : MonoBehaviour
    {
        [SerializeField] RectTransform _row;

        readonly BossBarState _state = new BossBarState();
        float[] _marks = Array.Empty<float>();
        BossBarInk _ink;
        int _behind;
        float _shaken;

        public bool IsShown => gameObject.activeSelf;

        /// <summary>What is seen of the whole fight (0 to 1), and the marks on it.</summary>
        public float Shown => _state.CurrentFraction;
        public IReadOnlyList<float> Marks => _marks;

        /// <param name="open">Blows count in full now.</param>
        public void Show(KeeperBrain brain, bool open, float dt)
        {
            bool begins = !gameObject.activeSelf;
            if (begins)
            {
                gameObject.SetActive(true);
                _state.Reset();
                _shaken = 0f;
            }

            if (_ink == null)
            {
                _ink = new BossBarInk(_row);
                _marks = new[] { brain.ShareAfter(KeeperPart.Pole), brain.ShareAfter(KeeperPart.Hooks), brain.ShareAfter(KeeperPart.Crown) };
                _ink.SetMarks(_marks);
            }

            _state.SetFraction(brain.Share);
            _state.Tick(dt);
            _ink.Show(_state);
            int behind = 0;
            foreach (float mark in _marks)
            {
                behind += brain.Share <= mark + 0.0005f ? 1 : 0;
            }

            _shaken = !begins && behind > _behind ? 1f : Mathf.MoveTowards(_shaken, 0f, dt / 0.6f);
            _behind = behind;
            float beats = open ? 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f * 2.4f) : 0f;
            _row.anchoredPosition = new Vector2(0f, 8f * _shaken * Mathf.Sin(_shaken * 38f));
            _row.localScale = new Vector3(1f, 1f + 0.12f * beats, 1f);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
