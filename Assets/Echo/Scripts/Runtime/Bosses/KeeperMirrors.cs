using System.Collections.Generic;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The players' own echoes that the great echo calls: each strikes the blow its player has used most.</summary>
    public sealed class KeeperMirrors
    {
        /// <summary>So long before it strikes it raises the blade (s).</summary>
        const float Raises = 0.6f;

        /// <summary>At the very end two for each player.</summary>
        const int Most = 2 * Session.PlayerDeviceRoster.MaxPlayers;

        readonly DoubleGhost[] _ghosts = new DoubleGhost[Most];
        readonly (string Clip, float Contact)[] _blows = new (string, float)[Most];
        readonly Vector2[] _was = new Vector2[Most];
        readonly float[] _came = new float[Most];
        readonly Transform _middle;

        public KeeperMirrors(Transform middle, DoubleGhost ghost)
        {
            _middle = middle;
            for (int i = 0; i < _ghosts.Length && ghost != null; i++)
            {
                _ghosts[i] = Object.Instantiate(ghost, middle);
                _ghosts[i].name = "Mirror " + (i + 1);
                _ghosts[i].Hide();
            }
        }

        public void Clear()
        {
            foreach (DoubleGhost ghost in _ghosts)
            {
                if (ghost != null)
                {
                    ghost.Hide();
                }
            }
        }

        /// <summary>The end of its blade, for the glint on it.</summary>
        public Vector3 Tip(int number) => _ghosts[number] != null && _ghosts[number].IsShown ? _ghosts[number].Figure.Tip : _middle.position;

        /// <summary>Their own blow, and when it lands in its clip.</summary>
        static (string, float) BlowOf(int player)
        {
            MoveLedger ledger = MoveLedger.Current;
            int heavy = ledger.Times(player, GuardMove.Heavy) + ledger.Times(player, GuardMove.ChargedHeavy) + ledger.Times(player, GuardMove.JumpingHeavy);
            int runs = ledger.Times(player, GuardMove.RollingLunge) + ledger.Times(player, GuardMove.DashSlash), light = ledger.Times(player, GuardMove.LightCombo);
            return runs > heavy && runs > light ? ("Lunge", 0.12f) : heavy > light ? ("Heavy", 0.315f) : ("Slash1", 0.265f);
        }

        public void Show(KeeperBrain brain, IReadOnlyList<PlayerController> players, float dt)
        {
            for (int i = 0; i < _ghosts.Length; i++)
            {
                DoubleGhost ghost = _ghosts[i];
                if (ghost == null)
                {
                    continue;
                }

                KeeperMirror mirror = i < brain.Mirrors.Count ? brain.Mirrors[i] : null;
                if (mirror == null || mirror.Parried || mirror.Player >= players.Count)
                {
                    ghost.Hide();
                    continue;
                }

                bool begins = !ghost.IsShown;
                if (begins && brain.Time < KeeperMoves.MirrorStrikes)
                {
                    _came[i] = KeeperMoves.MirrorsCome;
                }
                else if (begins && brain.Time < mirror.StrikesAt)
                {
                    // One of those that follow.
                    _came[i] = brain.Time;
                }

                float left = mirror.StrikesAt - brain.Time, comes = Mathf.Clamp01((brain.Time - _came[i]) / 0.35f), goes = Mathf.Clamp01(1f + (left + 0.15f) / 0.3f);
                if (begins)
                {
                    _blows[i] = BlowOf(mirror.Player);
                    _was[i] = mirror.At;
                }

                // In its player's own colour, so that everybody knows which one is theirs.
                Color color = Color.Lerp(KeeperLight.Violet, players[mirror.Player].Color, 0.55f);
                ghost.Show(_middle.position + new Vector3(mirror.At.x, 0f, mirror.At.y), mirror.Heading, color, 0.85f * Mathf.Max(0.05f, comes) * goes, 0.1f);
                if (!ghost.IsShown)
                {
                    continue;
                }

                float speed = dt > 0f ? (mirror.At - _was[i]).magnitude / dt : 0f;
                _was[i] = mirror.At;
                if (left > Raises)
                {
                    ghost.Figure.Go(Mathf.Min(speed, 7f), dt);
                }
                else
                {
                    (string clip, float contact) = _blows[i];
                    ghost.Figure.Pose(new DoublePose(clip, left > 0f ? contact * (1f - left / Raises) : contact - left, 0.08f), dt, !begins);
                }
            }
        }
    }
}
