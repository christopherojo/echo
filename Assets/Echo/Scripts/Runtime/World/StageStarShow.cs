using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The last thing of a stage is found: all of them come up out of the ground round that place, circle closer and higher and
    /// become the stage's star, which spins there for a moment and flies up.
    /// </summary>
    public sealed class StageStarShow : MonoBehaviour
    {
        const float Wide = 2.1f;
        const float High = 3.1f;
        const float Turns = 1.6f;

        ThingsToFindConfig _config;
        StageFindLook _look;
        Transform[] _things;
        Transform _star;
        SmallLight _glow;
        float _time;

        public static StageStarShow Play(Vector3 ground, ThingsToFindConfig config, StageFindLook look, int count)
        {
            StageStarShow show = new GameObject("Stage Star").AddComponent<StageStarShow>();
            show.transform.position = ground;
            show._config = config;
            show._look = look;
            show._things = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                show._things[i] = Instantiate(look.Model, show.transform, false).transform;
            }

            show._star = new GameObject("Star").transform;
            show._star.SetParent(show.transform, false);
            show._star.localPosition = Vector3.up * High;
            if (config.Star != null)
            {
                Instantiate(config.Star, show._star, false);
            }

            show._star.gameObject.SetActive(false);
            show._glow = show._star.gameObject.AddComponent<SmallLight>();
            show._glow.SetColor(new Color(2.2f, 1.6f, 0.7f));
            show._glow.SetReach(8f);
            SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.8f, pitchJitter: 0f, cooldown: 0f, worldPos: ground);
            show.Turn();
            return show;
        }

        void Update()
        {
            float before = _time;
            _time += Time.deltaTime;
            float gather = _config.GatherTime;
            if (before < gather && _time >= gather)
            {
                Shine();
            }

            if (_time < gather)
            {
                Turn();
            }
            else if (_time < gather + _config.StarTime)
            {
                Stand((_time - gather) / _config.StarTime);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        void Turn()
        {
            float t = Mathf.Clamp01(_time / _config.GatherTime);
            float eased = t * t * (3f - 2f * t);
            float wide = Wide * (1f - eased * eased);
            for (int i = 0; i < _things.Length; i++)
            {
                float angle = (i / (float)_things.Length + Turns * t * t) * Mathf.PI * 2f;
                _things[i].localPosition = new Vector3(Mathf.Cos(angle) * wide, Mathf.Lerp(0.2f, High, eased), Mathf.Sin(angle) * wide);
                _things[i].localRotation = Quaternion.Euler(0f, 300f * t + i * 60f, 0f);
                _things[i].localScale = Vector3.one * Mathf.Min(1f, t * 6f) * Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(t * 3f - 2f));
            }
        }

        void Shine()
        {
            foreach (Transform thing in _things)
            {
                thing.gameObject.SetActive(false);
            }

            _star.gameObject.SetActive(true);
            Vector3 at = _star.position;
            ShardBurst.Spawn(_config.Chips, at, Vector3.up, new Color(1f, 0.85f, 0.45f), _look.Color, 36, 6.5f, 0.2f);
            SoundPlayer.PlayCue(lib => lib.LastFound, volume: 0.85f, pitchJitter: 0f, cooldown: 0f, worldPos: at, duckAmbience: true);
            CameraShake.Add(0.1f);
        }

        void Stand(float t)
        {
            // Out a little too far, still for a while, and away upward.
            float left = Mathf.Clamp01(t / 0.2f) - 1f;
            float size = 1f + 2.7f * left * left * left + 1.7f * left * left;
            float leave = Mathf.Clamp01((t - 0.72f) / 0.28f);
            _star.localPosition = Vector3.up * (High + leave * leave * 9f);
            Camera view = Camera.main;
            Quaternion facing = view != null ? view.transform.rotation : Quaternion.identity;
            _star.rotation = facing * Quaternion.Euler(0f, 360f * (1f - Mathf.Pow(1f - Mathf.Min(1f, t * 1.7f), 3f)), 0f);
            _star.localScale = Vector3.one * (1.9f * size * (1f - 0.5f * leave));
            _glow.Glow = 1f - leave;
        }
    }
}
