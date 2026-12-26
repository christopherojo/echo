using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A piece of the crown after its boss has fallen: it waits until the word that says so is off the screen, rises out of a
    /// light high enough to be seen from everywhere, and goes to whoever touches it. Then the crown shows it
    /// (<see cref="CrownProgressOverlay"/>).
    /// </summary>
    public sealed class CrownPiece : MonoBehaviour
    {
        readonly CrownPieceState _state = new CrownPieceState();

        Func<IReadOnlyList<PlayerController>> _party;
        CrownPieceView _view;
        PlayerController _taker;
        int _piece;
        float _radius;

        public CrownPieceState State => _state;
        public int Piece => _piece;

        /// <summary>Whether somebody has it.</summary>
        public bool IsTaken { get; private set; }

        public event Action Taken;

        /// <param name="host">Its place is where the piece will stand.</param>
        public static CrownPiece On(GameObject host, int piece, float radius, Func<IReadOnlyList<PlayerController>> party)
        {
            var made = host.AddComponent<CrownPiece>();
            made._piece = piece;
            made._radius = radius;
            made._party = party;
            return made;
        }

        /// <summary>
        /// A place on the ground beside a body, towards the nearest player, so that nothing lies over the piece. If there is no
        /// ground there it is tried to the sides, and at last the place itself is taken.
        /// </summary>
        public static Vector3 Beside(Vector3 body, IReadOnlyList<PlayerController> party)
        {
            Vector3 way = Vector3.back;
            float nearest = float.MaxValue;
            for (int i = 0; party != null && i < party.Count; i++)
            {
                if (party[i] == null || party[i].IsDead)
                {
                    continue;
                }

                Vector3 to = party[i].transform.position - body;
                to.y = 0f;
                if (to.sqrMagnitude < nearest && to.sqrMagnitude > 0.01f)
                {
                    nearest = to.sqrMagnitude;
                    way = to.normalized;
                }
            }

            Vector3 under = Ground(body);
            foreach (float turn in new[] { 0f, 50f, -50f, 110f, -110f, 180f })
            {
                Vector3 beside = under + Quaternion.Euler(0f, turn, 0f) * way * CrownArt.Load().Aside;
                if (Physics.Raycast(beside + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && Mathf.Abs(hit.point.y - under.y) < 0.8f && hit.normal.y > 0.7f && hit.collider.GetComponentInParent<PlayerController>() == null)
                {
                    return hit.point;
                }
            }

            return under;
        }

        /// <summary>The ground under a place, or the place itself.</summary>
        public static Vector3 Ground(Vector3 at)
        {
            RaycastHit[] hits = Physics.RaycastAll(at + Vector3.up * 1.5f, Vector3.down, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 ground = at;
            foreach (RaycastHit hit in hits)
            {
                bool somebody = hit.rigidbody != null || hit.collider is CharacterController;
                if (!somebody && hit.distance < best)
                {
                    best = hit.distance;
                    ground = hit.point;
                }
            }

            return ground;
        }

        public static float HeightOf(CrownPieceState state, CrownArt art) => art.Height * state.Height(art.Leap / Mathf.Max(0.1f, art.Height));

        /// <summary>It comes, at least <paramref name="delay"/> seconds from now.</summary>
        public void Call(float delay)
        {
            IsTaken = false;
            _taker = null;
            _state.Call(delay);
            Draw(0f);
        }

        /// <summary>It hangs there already, without coming.</summary>
        public void Stand()
        {
            IsTaken = false;
            _taker = null;
            _state.Stand();
            Draw(0f);
        }

        /// <summary>Somebody has had it for a long time.</summary>
        public void Gone()
        {
            _state.Hide();
            IsTaken = true;
            Draw(0f);
        }

        public void Hide()
        {
            IsTaken = false;
            _state.Hide();
            Draw(0f);
        }

        public void Take()
        {
            if (IsTaken)
            {
                return;
            }

            IsTaken = true;
            _taker = Nearest(float.MaxValue);
            _state.Take();
            SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.6f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position, duckAmbience: true);
            if (_taker != null)
            {
                StageStats.Current?.RecordCrownPiece(_taker.PlayerIndex);
            }

            CrownProgressOverlay.ShowShardRecovered(_piece);
            Taken?.Invoke();
        }

        void Update()
        {
            if (GamePause.IsPaused || _state.Phase == CrownPiecePhase.Hidden || _state.Phase == CrownPiecePhase.Gone)
            {
                return;
            }

            if (_state.Tick(Time.deltaTime, BossVictoryOverlay.IsOnScreen) && _state.Phase == CrownPiecePhase.Rising)
            {
                CrownArt art = CrownArt.Load();
                SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.8f, pitchJitter: 0f, cooldown: 0.1f, worldPos: transform.position, duckAmbience: true);
                MechanismCameraFocus.Play(this, transform.position + Vector3.up * art.Height, CrownPieceState.RiseTime + 0.6f, art.Look);
            }

            if (!IsTaken && _state.CanBeTaken && Nearest(_radius) != null)
            {
                Take();
            }

            Draw(Time.deltaTime);
        }

        void Draw(float deltaTime)
        {
            if (_view == null)
            {
                if (!_state.IsSeen)
                {
                    return;
                }

                _view = CrownPieceView.Create(transform, _piece);
            }

            CrownArt art = CrownArt.Load();
            float height = HeightOf(_state, art);
            if (_state.Phase == CrownPiecePhase.Going && _taker != null)
            {
                // Into the hand that reached for it.
                float t = Mathf.Clamp01(_state.Time / CrownPieceState.GoTime);
                Vector3 to = _taker.transform.position - transform.position;
                _view.transform.localPosition = new Vector3(to.x, 0f, to.z) * (t * t);
                height = Mathf.Lerp(height, to.y + 1.15f, t * t);
            }
            else
            {
                _view.transform.localPosition = Vector3.zero;
            }

            _view.Show(deltaTime, _state.Whole, _state.Light, height);
        }

        PlayerController Nearest(float within)
        {
            IReadOnlyList<PlayerController> party = _party?.Invoke();
            PlayerController nearest = null;
            for (int i = 0; party != null && i < party.Count; i++)
            {
                PlayerController player = party[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 to = player.transform.position - transform.position;
                float far = new Vector2(to.x, to.z).magnitude;
                if (far <= within && (within == float.MaxValue || Mathf.Abs(to.y) < 2.8f))
                {
                    within = far;
                    nearest = player;
                }
            }

            return nearest;
        }
    }
}
