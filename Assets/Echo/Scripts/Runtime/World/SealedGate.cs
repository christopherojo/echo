using System.Linq;
using Echo.Bosses;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>A gate that opens when all its seals are broken, in any order. It shows and says how many are, and passes on their hints.</summary>
    public sealed class SealedGate : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SaltPansConfig _config;
        [SerializeField] Seal[] _seals = new Seal[0];

        [Tooltip("One light over the gate for each seal, lit once it is broken.")]
        [SerializeField] GameObject[] _lights = new GameObject[0];

        [SerializeField] LiftGate _gate;

        [Tooltip("In front of the gate: x min, z min, width, depth.")]
        [SerializeField] Rect _before;

        [SerializeField] Caption _message;
        [SerializeField] string _openWords = "";

        CaptionVoice _voice;
        int _known;
        float _newsLeft;

        public int Broken { get; private set; }
        public int Total => _seals.Length;
        public bool IsOpen => Broken == _seals.Length;

        void Awake()
        {
            _voice = new CaptionVoice(_message);
        }

        void Start()
        {
            Present();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            Broken = _seals.Count(seal => seal.IsDone);
            _newsLeft -= Time.deltaTime;
            if (Broken != _known)
            {
                _known = Broken;
                _newsLeft = _config.MessageTime;
                Present();
                if (IsOpen)
                {
                    _gate.Open();
                }
            }

            _voice.Say(Line(), news: _newsLeft > 0f);
        }

        string Line()
        {
            if (_newsLeft > 0f)
            {
                return IsOpen ? _openWords : $"A seal breaks \u00b7 {Broken} of {Total}";
            }

            foreach (Seal seal in _seals)
            {
                string hint = seal.IsDone ? "" : seal.Hint;
                if (hint.Length > 0)
                {
                    return hint;
                }
            }

            return !IsOpen && PartyFight.Anyone(_joinManager.Players, at => _before.Contains(new Vector2(at.x, at.z)))
                ? $"Three seals hold it \u00b7 {Broken} of {Total} broken" : "";
        }

        void Present()
        {
            for (int i = 0; i < _lights.Length; i++)
            {
                _lights[i].SetActive(_seals[i].IsDone);
            }
        }
    }
}
