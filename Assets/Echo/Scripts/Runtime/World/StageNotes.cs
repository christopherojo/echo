using System;
using Echo.Bosses;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The few lines a stage needs: at some places a sentence stands while somebody is there, until it has been there long enough
    /// to read, and anything that happens can say something for a moment. Silent on a boss's ground, which has words of its own.
    /// </summary>
    public sealed class StageNotes : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Caption _message;
        [SerializeField] Vector3[] _places = Array.Empty<Vector3>();
        [SerializeField] float[] _reaches = Array.Empty<float>();
        [SerializeField, TextArea] string[] _words = Array.Empty<string>();

        [Tooltip("Each has been read after so long (s).")]
        [Min(0f)] [SerializeField] float _readTime = 9f;

        [Tooltip("Not a word while this is being fought on (optional).")]
        [SerializeField] BossGround _ground;

        float[] _read;
        string _said = "";
        float _sayTime;
        string _own = "";

        void Awake() => _read = new float[_places.Length];

        /// <summary>For a moment, instead of what a place says.</summary>
        public void Say(string words, float time = 3.5f)
        {
            _said = words;
            _sayTime = time;
        }

        /// <summary>Updates the message shown for the place nearest to <paramref name="at"/>.</summary>
        public void SetWords(Vector3 at, string words)
        {
            if (_places.Length == 0)
            {
                return;
            }

            int nearest = 0;
            for (int i = 1; i < _places.Length; i++)
            {
                nearest = (_places[i] - at).sqrMagnitude < (_places[nearest] - at).sqrMagnitude ? i : nearest;
            }

            _words[nearest] = words;
        }

        /// <summary>What the place nearest to here says is no longer so. It keeps quiet from now on.</summary>
        public void Done(Vector3 at)
        {
            int nearest = 0;
            for (int i = 1; i < _places.Length; i++)
            {
                nearest = (_places[i] - at).sqrMagnitude < (_places[nearest] - at).sqrMagnitude ? i : nearest;
            }

            _read[nearest] = _readTime;
        }

        void Update()
        {
            if (GamePause.IsPaused || _ground != null && _ground.State == CourtState.Fighting)
            {
                _own = "";
                return;
            }

            _sayTime -= Time.deltaTime;
            string wanted = _sayTime > 0f ? _said : Here();
            if (wanted == _own)
            {
                return;
            }

            // Only its own words are wiped off again.
            if (wanted != "" || _message.Shown == _own)
            {
                _message.Show(wanted);
            }

            _own = wanted;
        }

        string Here()
        {
            for (int i = 0; i < _places.Length; i++)
            {
                Vector3 place = _places[i];
                float reach = _reaches[i];
                if (_read[i] < _readTime && PartyFight.Anyone(_joinManager.Players, at => (at - place).sqrMagnitude < reach * reach))
                {
                    _read[i] += Time.deltaTime;
                    return _words[i];
                }
            }

            return "";
        }
    }
}
