using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// A way shut by mist with petals in it. Whoever shuts it switches it on and whoever opens it switches it off: the way is clear at
    /// once, and what was there of the mist tears open and drifts away by itself (<see cref="MistLeaving"/>).
    /// </summary>
    public sealed class MistGate : MonoBehaviour
    {
        /// <summary>Shut for less than this, nobody has seen it yet and nothing needs to drift away (s).</summary>
        const float Seen = 0.2f;

        [Tooltip("The sheets of mist and the petals: only what one sees.")]
        [SerializeField] GameObject _mist;
        [SerializeField, Min(0.05f)] float _gathers = 0.6f;
        [SerializeField, Min(0.05f)] float _leaves = 1.6f;

        MistSheets _sheets;
        float _since;

        /// <summary>How much of the mist is there, 0 to 1. The way is shut from the beginning.</summary>
        public float Gathered => Mathf.Clamp01((Time.time - _since) / _gathers);

        void OnEnable()
        {
            _sheets ??= new MistSheets(_mist);
            _since = Time.time;
            _sheets.Fade(0f);
        }

        void Update()
        {
            _sheets.Fade(Gathered);
        }

        void OnDisable()
        {
            // Not when the scene goes: then nobody has switched it off.
            if (!gameObject.scene.isLoaded || !IsSwitchedOff() || Time.time - _since < Seen)
            {
                return;
            }

            GameObject left = Instantiate(_mist, _mist.transform.position, _mist.transform.rotation);
            left.name = $"{name} leaves";
            left.transform.localScale = _mist.transform.lossyScale;
            left.AddComponent<MistLeaving>().Leave(Gathered, _leaves);
        }

        /// <summary>Itself, or something it stands under: the Ram's way on is mist and bars together.</summary>
        bool IsSwitchedOff()
        {
            for (Transform one = transform; one != null; one = one.parent)
            {
                if (!one.gameObject.activeSelf)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>What is left of a gate's mist after it has opened: it tears, throws up its petals and is gone.</summary>
    public sealed class MistLeaving : MonoBehaviour
    {
        const int Petals = 26;

        MistSheets _sheets;
        float _from, _time, _leaves, _length;

        internal void Leave(float gathered, float length)
        {
            _sheets = new MistSheets(gameObject);
            _from = gathered;
            _leaves = _length = length;
            _sheets.Fade(gathered);
            foreach (ParticleSystem petals in GetComponentsInChildren<ParticleSystem>())
            {
                petals.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                petals.Emit(Petals);
                _length = Mathf.Max(_length, petals.main.startLifetime.constantMax);
            }
        }

        void Update()
        {
            _time += Time.deltaTime;
            _sheets.Fade(_from * (1f - Mathf.SmoothStep(0f, 1f, _time / _leaves)));
            if (_time >= _length)
            {
                Destroy(gameObject);
            }
        }
    }

    /// <summary>The sheets under an object, and how much of them is there.</summary>
    sealed class MistSheets
    {
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        readonly MeshRenderer[] _sheets;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        public MistSheets(GameObject mist)
        {
            _sheets = mist.GetComponentsInChildren<MeshRenderer>(true);
        }

        public void Fade(float there)
        {
            foreach (MeshRenderer sheet in _sheets)
            {
                sheet.GetPropertyBlock(_block);
                _block.SetFloat(FadeId, there);
                sheet.SetPropertyBlock(_block);
                sheet.enabled = there > 0.001f;
            }
        }
    }
}
