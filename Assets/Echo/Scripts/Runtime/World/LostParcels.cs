using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Parcels the carriers lost, or other small things lying about, for whoever looks round. Any player picks one up for the whole party, and the count shows
    /// for a moment. Found ones stay found after a wipe. They earn nothing: rewards are undecided (docs/DECISIONS.md).
    /// </summary>
    public sealed class LostParcels : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] HighmarchConfig _config;
        [SerializeField] Transform[] _parcels = new Transform[0];
        [SerializeField] Caption _message;

        [Tooltip("What one of them is called, and all of them.")]
        [SerializeField] string _one = "Lost parcel";
        [SerializeField] string _many = "lost parcels";

        [Header("Hovering")]
        [Tooltip("How far each one rises and falls (m).")]
        [SerializeField, Min(0f)] float _bob = 0.12f;

        [Tooltip("Rises per second.")]
        [SerializeField, Min(0f)] float _bobRate = 0.45f;

        [Tooltip("How fast it turns (degrees per second).")]
        [SerializeField] float _turn = 40f;

        Vector3[] _places;
        Quaternion[] _facings;
        bool[] _taken;
        string _words = "";
        float _messageLeft;

        public int Found { get; private set; }
        public int Total => _parcels.Length;

        void Awake()
        {
            _places = new Vector3[_parcels.Length];
            _facings = new Quaternion[_parcels.Length];
            _taken = new bool[_parcels.Length];
            for (int i = 0; i < _parcels.Length; i++)
            {
                _places[i] = _parcels[i].position;
                _facings[i] = _parcels[i].rotation;
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            for (int i = 0; i < _parcels.Length; i++)
            {
                if (_taken[i])
                {
                    continue;
                }

                if (AnyoneAt(_places[i]))
                {
                    Take(i);
                    continue;
                }

                // Each a little out of step with the next.
                float time = Time.time + i * 0.7f;
                _parcels[i].SetPositionAndRotation(_places[i] + Vector3.up * (_bob * Mathf.Sin(time * _bobRate * Mathf.PI * 2f)),
                    Quaternion.Euler(0f, time * _turn, 0f) * _facings[i]);
            }

            if (_messageLeft > 0f)
            {
                _messageLeft -= Time.deltaTime;

                // Another line may have taken the strip meanwhile.
                if (_messageLeft <= 0f && _message.Shown == _words)
                {
                    _message.Show("");
                }
            }
        }

        bool AnyoneAt(Vector3 place)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 offset = player.transform.position - place;
                if (!player.IsDead && Mathf.Abs(offset.y) <= _config.ParcelHeight
                    && new Vector2(offset.x, offset.z).magnitude <= _config.ParcelRadius)
                {
                    return true;
                }
            }

            return false;
        }

        void Take(int parcel)
        {
            _taken[parcel] = true;
            _parcels[parcel].gameObject.SetActive(false);
            Found++;
            if (_message != null)
            {
                _words = Found == Total ? $"All {Total} {_many} found" : $"{_one} \u00b7 {Found} of {Total}";
                _messageLeft = _config.MessageTime;
                _message.Show(_words);
            }
        }
    }
}
