using Echo.Audio;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The two short scenes round the fight, without a word. Before it: the king of that night reaches for his crown, and somebody with
    /// your cloak and your walk goes from him, stops, turns round and becomes solid. After it: the mask falls, the cloak
    /// sinks down empty, and a lantern is lifted, and the hand that holds it. Each picture is one child object.
    /// </summary>
    public sealed class DoubleStory : MonoBehaviour
    {
        [Header("Before: the king and his crown")]
        [SerializeField] GameObject _night;
        [SerializeField] DoubleFigure _king;
        [SerializeField] Renderer[] _nightRenderers = new Renderer[0];

        [Tooltip("The one who goes from him, while it is a memory.")]
        [SerializeField] DoubleGhost _figure;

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

        // Before (s): the scene comes, he goes, he stops, the king fades, he turns, he is solid, his sword is up.
        const float Goes = 1.5f, Stops = 3.1f, Fades = 3f, Turns = 3.9f, Solid = 5f, Ready = 6f;

        // After (s): the mask, the cloak, the lantern, and it goes out.
        const float MaskFalls = 0.9f, Empties = 1.7f, LanternComes = 2.7f, GoesOut = 5.4f, Done = 6f;

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly Color Violet = new Color(0.62f, 0.4f, 1f);
        static readonly Vector2 Place = new Vector2(0.35f, 1.3f);

        MaterialPropertyBlock _block;
        StarFlash _star;
        float _time;
        int _done;

        public float EntranceTime => Ready;
        public bool ShowsNight => _night.activeSelf;
        public bool ShowsLantern => _lamp.activeSelf;

        void Awake() => Hide();

        public void Hide()
        {
            _night.SetActive(false);
            _lamp.SetActive(false);
            _figure.Hide();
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
        /// <param name="at">Where it will stand, and which way it looks (x, z, degrees).</param>
        public bool Enter(DoubleBody body, Vector3 middle, Vector3 party, Color color, float dt, out Vector2 at, out float heading)
        {
            _time += dt;
            if (Once(0, 0f))
            {
                _night.SetActive(true);
                body.Show(false);
                SoundPlayer.PlayCue(lib => lib.Record, volume: 0.8f, pitchJitter: 0f, cooldown: 0.5f, worldPos: middle, duckAmbience: true);
            }

            float walked = Mathf.Clamp01((_time - Goes) / (Stops - Goes)), way = Mathf.SmoothStep(0f, 1f, walked) * 1.5f;
            at = new Vector2(middle.x, middle.z) + Place + new Vector2(-0.4f * way, way);
            float turned = Mathf.SmoothStep(0f, 1f, (_time - Turns) / (Solid - 0.15f - Turns));
            var toParty = new Vector2(party.x - at.x, party.z - at.y);
            float faces = toParty.sqrMagnitude > 0.1f ? DoubleStroke.Heading(toParty) : 180f;
            heading = Mathf.LerpAngle(-14f, faces, turned);
            var stands = new Vector3(at.x, middle.y, at.y);

            if (_night.activeSelf)
            {
                float fade = Mathf.Clamp01(_time / 0.8f) * (1f - Mathf.SmoothStep(0f, 1f, (_time - Fades) / 1.1f));
                Fade(_nightRenderers, fade);
                _king.Pose(new DoublePose("Reach", Mathf.Max(0f, _time - 0.2f), 0f), dt);
                if (_time > Fades + 1.1f)
                {
                    _night.SetActive(false);
                }
            }

            if (Once(1, Fades))
            {
                SoundPlayer.PlayCue(lib => lib.Dissolve, volume: 0.8f, pitchJitter: 0f, cooldown: 0.5f, worldPos: middle);
            }

            if (_time < Solid)
            {
                _figure.Show(stands, heading, Violet, 0.8f * Mathf.Clamp01(_time / 0.8f), 0.1f);
                float pace = walked > 0f && walked < 1f ? 1.5f : turned > 0.02f && turned < 0.9f ? 0.9f : 0f;
                _figure.Figure.Go(pace, dt);
                return false;
            }

            if (Once(2, Solid))
            {
                _figure.Hide();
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

        // ---- After ----------------------------------------------------------------------------------------------------------

        /// <summary>Goes on by a frame, with the double on its knees. True when the lantern has gone out.</summary>
        /// <param name="lamp">Where the hand comes out of the dark.</param>
        public bool Leave(DoubleBody body, Vector3 lamp, float dt)
        {
            _time += dt;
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
