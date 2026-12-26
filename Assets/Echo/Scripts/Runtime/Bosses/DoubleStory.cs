using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One of the players as the double knows them: where they stand, in which cloak, and what they strike with most.</summary>
    public readonly struct DoubleSelf
    {
        public readonly Vector3 At;
        public readonly float Heading;
        public readonly Color Color;
        public readonly GuardMove Move;

        public DoubleSelf(Vector3 at, float heading, Color color, GuardMove move)
        {
            At = at;
            Heading = heading;
            Color = color;
            Move = move;
        }
    }

    /// <summary>
    /// The two short scenes round the fight, without a word. Before it: a light in the players' own shape and colour steps out of each of
    /// them, turns violet, turns round and strikes as they do; then they become one, and it is solid. After it: the mask falls, the cloak sinks
    /// down empty, and what it took goes back into each of them; or, on its own, a lantern is lifted, and the hand that holds it.
    /// </summary>
    public sealed class DoubleStory : MonoBehaviour
    {
        [Header("After: the lantern")]
        [SerializeField] GameObject _lamp;
        [SerializeField] DoubleFigure _hand;
        [SerializeField] Renderer[] _lampRenderers = new Renderer[0];

        [Tooltip("It hangs from the hand by this much (m), and the light in it.")]
        [SerializeField] Transform _lantern;
        [SerializeField] float _hangs = 1.12f;
        [SerializeField] Transform _flame;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        // Before (s): it leaves them, stands before them, strikes as they do, goes together, is solid, its sword is up.
        const float Leaves = 0.35f, Stops = 1.75f, Repeats = 2.2f, Joins = 4.2f, Solid = 5f, Ready = 6f;

        /// <summary>The two stand so far apart, and look back at the players (m).</summary>
        const float Apart = 1.7f;

        // After (s): the mask, the cloak, the lantern, and it goes out.
        const float MaskFalls = 0.9f, Empties = 1.7f, LanternComes = 2.7f, GoesOut = 5.4f, Done = 6f;

        // Or it goes back into them (s).
        const float Arrives = 3.4f, GivenBack = 4f;

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly Color Violet = new Color(0.62f, 0.4f, 1f);
        static readonly Vector2 Place = new Vector2(0.35f, 1.3f);

        readonly Dictionary<GuardMove, DoubleStroke> _strokes = new Dictionary<GuardMove, DoubleStroke>();
        readonly List<Vector3> _from = new List<Vector3>();
        MaterialPropertyBlock _block;
        StarFlash _star;
        float _time;
        int _done;

        public float EntranceTime => Ready;

        /// <summary>Their own lights are out of them: before the fight, or on their way back.</summary>
        public bool ShowsSelves { get; private set; }
        public bool ShowsLantern => _lamp.activeSelf;

        void Awake() => Hide();

        public void Hide()
        {
            _lamp.SetActive(false);
            _from.Clear();
            ShowsSelves = false;
            _time = 0f;
            _done = 0;
            if (_star != null)
            {
                _star.Hide();
            }
        }

        bool Once(int step, float from)
        {
            if (_done != step || _time < from)
            {
                return false;
            }

            _done++;
            return true;
        }

        void Fade(Renderer[] renderers, float fade)
        {
            _block ??= new MaterialPropertyBlock();
            foreach (Renderer one in renderers)
            {
                one.GetPropertyBlock(_block);
                _block.SetFloat(FadeId, fade);
                one.SetPropertyBlock(_block);
            }
        }

        // ---- Before ---------------------------------------------------------------------------------------------------------

        /// <summary>Goes on by a frame. True when it stands there, solid and facing you.</summary>
        /// <param name="ghosts">Figures of light to show them with, one for each player.</param>
        /// <param name="at">Where it will stand, and which way it looks (x, z, degrees).</param>
        public bool Enter(DoubleBody body, DoubleConfig config, Vector3 middle, Vector3 party, Color color, IReadOnlyList<DoubleSelf> selves, IReadOnlyList<DoubleGhost> ghosts,
            float dt, out Vector2 at, out float heading)
        {
            _time += dt;
            at = new Vector2(middle.x, middle.z) + Place;
            var toParty = new Vector2(party.x - at.x, party.z - at.y);
            heading = toParty.sqrMagnitude > 0.1f ? DoubleStroke.Heading(toParty) : 180f;
            var stands = new Vector3(at.x, middle.y, at.y);
            if (Once(0, 0f))
            {
                body.Show(false);
                SoundPlayer.PlayCue(lib => lib.Record, volume: 0.9f, pitchJitter: 0f, cooldown: 0.5f, worldPos: party, duckAmbience: true);
            }

            if (Once(1, Repeats))
            {
                SoundPlayer.PlayCue(lib => lib.WakeReturn, volume: 0.8f, pitchJitter: 0f, cooldown: 0.5f, worldPos: stands);
            }

            if (_time < Solid)
            {
                ShowsSelves = true;
                int count = Mathf.Min(selves.Count, ghosts.Count);
                for (int i = 0; i < count; i++)
                {
                    Self(selves[i], ghosts[i], i, count, config, stands, heading, dt);
                }

                return false;
            }

            if (Once(2, Solid))
            {
                Gone(ghosts);
                body.Show(true);
                ShardBurst.Spawn(_debrisMaterial, stands + Vector3.up, Vector3.up, color, Color.white, 40, 6f, 0.17f);
                StarFlash.Spawn(_glintMaterial, stands + Vector3.up * 1.2f, 1.25f, 0.3f);
                SoundPlayer.PlayCue(lib => lib.Reform, volume: 1f, pitchJitter: 0f, cooldown: 0.5f, worldPos: stands, duckAmbience: true);
            }

            // It lifts your sword before its face, and the light comes on in it.
            float woken = Mathf.Clamp01((_time - Solid) / (Ready - Solid));
            body.Figure.Stand(stands, heading);
            body.Figure.Pose(new DoublePose("Turn", 0.6f * Mathf.Clamp01(woken * 1.25f), 0.15f), dt);
            body.Glow(color, Mathf.SmoothStep(0.1f, 1f, woken * 1.6f), dt);
            return _time >= Ready;
        }

        /// <summary>The light that comes out of one of them.</summary>
        void Self(in DoubleSelf self, DoubleGhost ghost, int index, int count, DoubleConfig config, Vector3 stands, float heading, float dt)
        {
            if (_from.Count <= index)
            {
                _from.Add(self.At);
            }

            Vector3 side = Quaternion.Euler(0f, heading, 0f) * Vector3.left * (count > 1 ? (index == 0 ? 1f : -1f) * Apart : 0f);
            float goes = Mathf.SmoothStep(0f, 1f, (_time - Leaves) / (Stops - Leaves)), joins = Mathf.SmoothStep(0f, 1f, (_time - Joins) / (Solid - Joins));
            Vector3 place = stands + side, at = Vector3.Lerp(Vector3.Lerp(_from[index], place, goes), stands, joins), way = place - _from[index];
            way.y = 0f;

            // On its way it looks ahead; then it turns round, and they see themselves.
            float ahead = way.sqrMagnitude > 0.1f ? DoubleStroke.Heading(new Vector2(way.x, way.z)) : self.Heading;
            float looks = Mathf.LerpAngle(Mathf.LerpAngle(self.Heading, ahead, Mathf.Clamp01(_time / Leaves)), heading, Mathf.SmoothStep(0f, 1f, (_time - Stops + 0.15f) / 0.45f));
            DoubleStroke stroke = StrokeOf(config, self.Move);
            float since = _time - Repeats;
            bool strikes = since > 0f && since < stroke.Length;
            if (strikes && (self.Move == GuardMove.JumpingHeavy || self.Move == GuardMove.Aerial))
            {
                at.y += 0.9f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(since / stroke.Windup));
            }

            Color light = Color.Lerp(self.Color, Violet, Mathf.SmoothStep(0f, 1f, (_time - Leaves) / (Repeats - Leaves)));
            ghost.Show(at, looks, light, 0.85f * Mathf.Clamp01(_time / Leaves), 0.1f);
            if (strikes)
            {
                ghost.Figure.Pose(DoublePoses.Of(stroke, since, config), dt);
            }
            else
            {
                float pace = _time > Leaves && _time < Stops ? Mathf.Clamp(way.magnitude / (Stops - Leaves), 1f, 7f) : _time > Joins && count > 1 ? 1.6f : 0f;
                ghost.Figure.Go(pace, dt);
            }
        }

        DoubleStroke StrokeOf(DoubleConfig config, GuardMove move)
        {
            if (!_strokes.TryGetValue(move, out DoubleStroke stroke))
            {
                _strokes[move] = stroke = new DoubleStroke(config, move, DoubleRhythm.Plain, 0, 0);
            }

            return stroke;
        }

        void Gone(IReadOnlyList<DoubleGhost> ghosts)
        {
            ShowsSelves = false;
            foreach (DoubleGhost ghost in ghosts)
            {
                ghost.Hide();
            }
        }

        // ---- After ----------------------------------------------------------------------------------------------------------

        /// <summary>Goes on by a frame, with the double on its knees. True when the lantern has gone out.</summary>
        /// <param name="lamp">Where the hand comes out of the dark.</param>
        public bool Leave(DoubleBody body, Vector3 lamp, float dt)
        {
            _time += dt;
            Empty(body, dt);
            return Lantern(lamp, dt);
        }

        /// <summary>The same, but what it took goes back into them. True when all of it is theirs again.</summary>
        public bool GiveBack(DoubleBody body, IReadOnlyList<DoubleSelf> selves, IReadOnlyList<DoubleGhost> ghosts, float dt)
        {
            _time += dt;
            Empty(body, dt);
            if (_time > Empties && _time < Arrives)
            {
                ShowsSelves = true;
                Vector3 there = body.transform.position;
                float goes = Mathf.SmoothStep(0f, 1f, (_time - Empties) / (Arrives - Empties));
                for (int i = 0; i < Mathf.Min(selves.Count, ghosts.Count); i++)
                {
                    DoubleSelf self = selves[i];
                    Vector3 way = self.At - there;
                    way.y = 0f;
                    float looks = way.sqrMagnitude > 0.1f ? DoubleStroke.Heading(new Vector2(way.x, way.z)) : self.Heading;
                    float alpha = 0.85f * Mathf.Clamp01((_time - Empties) / 0.4f);
                    ghosts[i].Show(Vector3.Lerp(there, self.At, goes), looks, Color.Lerp(Violet, self.Color, goes), alpha, 0.1f);
                    ghosts[i].Figure.Go(Mathf.Clamp(way.magnitude / (Arrives - Empties), 1f, 7f), dt);
                }
            }

            if (Once(3, Arrives))
            {
                Gone(ghosts);
                foreach (DoubleSelf self in selves)
                {
                    ShardBurst.Spawn(_debrisMaterial, self.At + Vector3.up, Vector3.up, self.Color, Color.white, 22, 3.6f, 0.13f);
                    StarFlash.Spawn(_glintMaterial, self.At + Vector3.up * 1.2f, 1f, 0.3f);
                }

                SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.9f, pitchJitter: 0f, cooldown: 0.5f, worldPos: body.transform.position, duckAmbience: true);
            }

            return _time >= GivenBack;
        }

        /// <summary>The mask falls, and nobody is in the cloak.</summary>
        void Empty(DoubleBody body, float dt)
        {
            Vector3 there = body.transform.position;
            if (Once(0, MaskFalls))
            {
                body.DropMask();
                SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: there);
            }

            if (Once(1, MaskFalls + 0.55f))
            {
                ShardBurst.Spawn(_debrisMaterial, there + Vector3.up * 0.1f + body.transform.forward * 0.5f, Vector3.up, Color.white, Violet, 20, 3.4f, 0.12f);
                SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.8f, pitchJitter: 0f, cooldown: 0.1f, worldPos: there);
            }

            if (Once(2, Empties))
            {
                body.Vanish();
                SoundPlayer.PlayCue(lib => lib.Dissolve, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: there);
            }

            body.Glow(Violet, 1f - Mathf.Clamp01((_time - 0.3f) / 1.2f), dt);
            if (_time > Empties)
            {
                body.Sink((_time - Empties) / 0.9f);
            }
        }

        bool Lantern(Vector3 lamp, float dt)
        {
            if (Once(3, LanternComes))
            {
                _lamp.SetActive(true);
                SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.7f, pitchJitter: 0f, cooldown: 0.5f, worldPos: lamp, duckAmbience: true);
            }

            if (_done > 3)
            {
                float comes = Mathf.SmoothStep(0f, 1f, (_time - LanternComes) / 1.1f), gone = Mathf.Clamp01((_time - GoesOut) / 0.45f);
                _hand.Stand(lamp + Vector3.down * (0.5f * (1f - comes)), 180f);
                _hand.Pose(new DoublePose("Lantern", (_time - LanternComes) % 2f, 0f), dt);
                _lantern.SetPositionAndRotation(_hand.Grip + Vector3.down * _hangs, Quaternion.Euler(4f * Mathf.Sin(_time * 2.3f), 20f, 5f * Mathf.Sin(_time * 1.9f)));
                Fade(_lampRenderers, comes * (1f - gone));
                float flicker = (1f + 0.08f * Mathf.Sin(_time * 11f) + 0.05f * Mathf.Sin(_time * 23f)) * comes * (1f - gone);
                _flame.localScale = Vector3.one * Mathf.Max(0.001f, flicker);
                _star = _star != null ? _star : StarFlash.Create(transform, _glintMaterial);
                Camera view = Camera.main;
                Vector3 at = _flame.position;
                _star.Show(view != null ? at + (view.transform.position - at).normalized * 0.3f : at, 0.36f * flicker, _time * 14f, 0.8f * flicker);
            }

            if (_time < Done)
            {
                return false;
            }

            _lamp.SetActive(false);
            _star.Hide();
            return true;
        }
    }
}
