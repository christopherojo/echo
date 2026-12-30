using Echo.Combat;
using Echo.Tutorial;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// A dummy for the light chain. Over it hang as many small lights as the chain has cuts: each cut in its right turn lights the
    /// next one in the colour of whoever strikes, and the last one makes them all burst. Out of turn they go out.
    /// </summary>
    public sealed class ChainDummy : MonoBehaviour, IHittable
    {
        const float Holds = 1.1f, Apart = 0.42f, Size = 0.24f;

        [Tooltip("It sways and shows the damage. Without a collider of its own.")]
        [SerializeField] TrainingDummy _dummy;

        [Tooltip("The chain's cuts.")]
        [SerializeField] int _length = 3;
        [SerializeField] float _lightsAt = 2.55f;

        ComboChain _chain;
        HandLight[] _lights;
        int _blows;
        int _striker = -1;
        int _shown;
        float _since;

        /// <summary>How many whole chains it has taken.</summary>
        public int Chains { get; private set; }

        /// <summary>How many of its lights are lit.</summary>
        public int Lit => _shown;

        void Awake()
        {
            _lights = new HandLight[_length];
            for (int i = 0; i < _length; i++)
            {
                _lights[i] = new HandLight(transform, Size);
            }
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_striker != hit.AttackerIndex || _chain == null)
            {
                // Somebody else goes on: with a chain of their own.
                _striker = hit.AttackerIndex;
                _chain = new ComboChain(_length, _blows);
            }

            ComboEvent step = _chain.Observe(++_blows, hit.Kind, hit.StepIndex, true);
            _since = 0f;
            _shown = step == ComboEvent.Finished ? _length : _chain.Count;
            if (step == ComboEvent.Finished)
            {
                Chains++;
                PracticeCheer.Show(transform.position + Vector3.up * _lightsAt, _striker);
            }

            return _dummy.ReceiveHit(hit);
        }

        void Update()
        {
            _since += Time.deltaTime;
            if (_since > Holds)
            {
                _shown = 0;
                _chain = null;
            }

            Color color = PracticeCheer.ColourOf(_striker);
            for (int i = 0; i < _length; i++)
            {
                Vector3 at = HandLight.InRow(transform.position + Vector3.up * _lightsAt, i, _length, Apart);
                _lights[i].Tick(Time.deltaTime, true, at, i < _shown ? color : (Color?)null);
            }
        }
    }
}
