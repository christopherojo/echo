using System.Collections.Generic;
using Echo.Session;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// A boss's bar at the bottom of the HUD, drawn by <see cref="BossBarInk"/> over the plain one of the stage. Its object is
    /// off when no fight is on.
    /// </summary>
    public sealed class BossBar : MonoBehaviour
    {
        [SerializeField] RectTransform _fill;

        readonly BossBarState _state = new BossBarState();
        BossBarInk _ink;
        bool _wasPositiveShown;
        bool _defeatTriggered;

        public bool IsShown => gameObject.activeSelf;
        public float Shown => _state.CurrentFraction;
        public float ChipShown => _state.ChipFraction;
        public BossBarState State => _state;

        /// <summary>How many places are marked on it.</summary>
        public int MarkCount => Ink.MarkCount;

        BossBarInk Ink => _ink ??= new BossBarInk((RectTransform)transform);

        void Awake()
        {
            Ink.Show(_state);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _state.Tick(Time.deltaTime);
            Ink.Show(_state);
        }

        /// <param name="fraction">What is left, 0 to 1.</param>
        public void Show(float fraction)
        {
            bool wasHidden = !gameObject.activeSelf;
            if (wasHidden)
            {
                _state.Snap(fraction);
            }
            else
            {
                _state.SetFraction(fraction);
            }

            Ink.Show(_state);
            gameObject.SetActive(true);

            // Trigger victory only when a live boss bar actually reaches 0 (never on Hide() / party wipe).
            if (fraction > 0f)
            {
                _wasPositiveShown = true;
                _defeatTriggered = false;
            }
            else if (_wasPositiveShown && !_defeatTriggered)
            {
                _defeatTriggered = true;
                _wasPositiveShown = false;
                BossVictoryOverlay.Trigger(Ink.Title.text, gameObject);
            }
        }

        /// <summary>Updates the displayed health fraction without changing active state.</summary>
        public void SetFraction(float fraction)
        {
            _state.SetFraction(fraction);
            Ink.Show(_state);
        }

        /// <summary>Marks where this boss changes: the shares of what is left from its own config. Without it nothing is marked.</summary>
        public void SetMarks(IReadOnlyList<float> shares)
        {
            Ink.SetMarks(shares);
            Ink.Show(_state);
        }

        /// <summary>Sets or updates the boss's name above the bar.</summary>
        public void SetTitle(string title)
        {
            Ink.Title.text = title ?? string.Empty;
        }

        public void Hide()
        {
            _wasPositiveShown = false;
            gameObject.SetActive(false);
        }
    }
}
