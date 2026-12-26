using Echo.Audio;
using Echo.Bosses;
using Echo.Combat;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// The guard of light who does a move first, over and over, at the thing it is for; and the echo he leaves. He is only a
    /// picture: nothing of him hits, blocks or counts. One pair serves every lesson, as only one is near at a time.
    /// </summary>
    public sealed class RememberedGuard : MonoBehaviour
    {
        static readonly Color GuardLight = new Color(0.9f, 0.8f, 1f);
        static readonly Color EchoLight = new Color(0.62f, 0.34f, 1f);

        [SerializeField] DoubleGhost _guard;
        [SerializeField] DoubleGhost _echo;
        [SerializeField] Material _glintMaterial;

        TeachingLoop _guardLoop;
        TeachingLoop _echoLoop;
        Transform _place;
        float _time;
        float _shown;
        bool _wanted;

        /// <summary>The place he shows something at; null while he is gone.</summary>
        public Transform Place => _shown > 0f ? _place : null;

        /// <summary>The guard's blow that landed this frame, counted from 0; -1 for none.</summary>
        public int GuardBlow { get; private set; } = -1;

        /// <summary>True in the frame the echo's blow lands.</summary>
        public bool EchoBlow { get; private set; }

        /// <summary>Goes to a place and shows this there, from its beginning.</summary>
        public void Teach(Transform place, TeachingLoop guard, TeachingLoop echo = null)
        {
            if (_place != place)
            {
                _place = place;
                _guardLoop = guard;
                _echoLoop = echo;
                _time = 0f;
                _shown = 0f;
            }

            _wanted = true;
        }

        public void Leave() => _wanted = false;

        void Awake()
        {
            _guard.Hide();
            _echo.Hide();
        }

        /// <summary>Called once a frame by whoever teaches with him.</summary>
        public void Tick(float deltaTime)
        {
            GuardBlow = -1;
            EchoBlow = false;
            _shown = Mathf.MoveTowards(_shown, _wanted ? 1f : 0f, deltaTime * 3f);
            if (_shown <= 0f || _place == null)
            {
                _guard.Hide();
                _echo.Hide();
                _place = null;
                return;
            }

            float before = _time;
            _time += deltaTime;
            if (_time >= _guardLoop.Length)
            {
                _time = 0f;
                before = -1f;
            }

            if (_guardLoop.Lands(before, _time, out int blow))
            {
                GuardBlow = blow;
            }

            EchoBlow = _echoLoop != null && _echoLoop.Lands(before, _time, out _);
            Pose(_guard, _guardLoop, GuardLight, 0.92f, deltaTime);
            if (_echoLoop != null)
            {
                Pose(_echo, _echoLoop, EchoLight, 0.74f, deltaTime);
            }
            else
            {
                _echo.Hide();
            }

            Flash(before);
        }

        void Pose(DoubleGhost who, TeachingLoop loop, Color light, float alpha, float deltaTime)
        {
            if (!loop.At(_time, out TeachingStep step, out float since))
            {
                who.Hide();
                return;
            }

            Vector2 at = Vector2.Lerp(step.From, step.To, step.Length > 0f ? since / step.Length : 1f);
            Vector3 stands = _place.position + _place.right * at.x + _place.forward * at.y;
            who.Show(stands, _place.eulerAngles.y + step.Turn, light, alpha * _shown * loop.Fade(_time));
            if (!who.IsShown)
            {
                return;
            }

            AnimationClip clip = who.Figure.Clip(step.Clip);
            if (clip == null)
            {
                return;
            }

            float time = step.Use == ClipUse.Loops ? since % clip.length
                : step.Use == ClipUse.Fits ? Mathf.Clamp01(since / step.Length) * clip.length
                : Mathf.Min(since, clip.length - 0.001f);
            who.Figure.Pose(new DoublePose(step.Clip, time, 0.09f), deltaTime);
            bool cuts = step.Blow >= 0f && since > step.Blow - 0.1f && since < step.Blow + 0.12f;
            who.Figure.Trail.Dye(light, 0.7f);
            who.Figure.Trail.Follow(who.Figure.Grip, who.Figure.Tip, cuts);
        }

        /// <summary>The echo is planted with a violet light; the held blow gleams when it is ready, as yours does.</summary>
        void Flash(float before)
        {
            if (_echoLoop != null && _guard.IsShown && before < TeachingLoop.PlantTime && _time >= TeachingLoop.PlantTime)
            {
                StarFlash.Spawn(_glintMaterial, _guard.transform.position + Vector3.up * 1.2f, 1f, 0.35f);
                SoundPlayer.PlayCue(lib => lib.Record, volume: 0.35f, worldPos: _guard.transform.position);
            }

            if (!_guard.IsShown || !_guardLoop.At(_time, out TeachingStep step, out float since) || step.Use != ClipUse.Holds)
            {
                return;
            }

            float was = since - (_time - before);
            if (was < TeachingLoop.ChargeFlash && since >= TeachingLoop.ChargeFlash)
            {
                StarFlash.Spawn(_glintMaterial, _guard.Figure.Tip, 0.7f, 0.25f, StarHue.Gold);
                SoundPlayer.PlayCue(lib => lib.Windup, volume: 0.3f, worldPos: _guard.transform.position);
            }
        }
    }
}
