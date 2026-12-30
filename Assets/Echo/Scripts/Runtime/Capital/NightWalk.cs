using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using Echo.Session;
using Echo.Tutorial;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// Over the lake to the isle: the night the king died, walked backwards. Three moments play round the players, each one forward, and
    /// feet to feet with each of them walks somebody who isn't them. Nothing here can be missed for good: a moment plays again while
    /// somebody stays.
    /// </summary>
    public sealed class NightWalk : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalIsle _isle;

        [Tooltip("North of the first and south of the second the lake shows somebody else in the players' place (z).")]
        [SerializeField] float _from = 136f;
        [SerializeField] float _to = 178f;

        [Tooltip("Whom it shows: taller, in a dark cloak, a small lamp in the hand. One for each player; for a third and a fourth the first is copied.")]
        [SerializeField] NightFigure[] _others = Array.Empty<NightFigure>();
        [SerializeField] AnimationClip _stand;
        [SerializeField] AnimationClip _walk;
        [SerializeField] AnimationClip _jog;
        [SerializeField] AnimationClip _sprint;

        [Header("Under the pear tree")]
        [SerializeField] MemoryReplay _duel;
        [SerializeField] Vector3 _duelAt;
        [SerializeField] float _duelYaw;

        [Header("The street")]
        [SerializeField] NightFigure _runner;
        [SerializeField] Vector3[] _road = Array.Empty<Vector3>();
        [SerializeField] float _runSpeed = 9f;
        [SerializeField] GameObject[] _windows = Array.Empty<GameObject>();
        [SerializeField] NightFigure[] _people = Array.Empty<NightFigure>();
        [SerializeField] AnimationClip[] _pointing = Array.Empty<AnimationClip>();

        [Header("The watch post")]
        [SerializeField] NightFigure _guard;
        [SerializeField] NightFigure _visitor;
        [SerializeField] NightFigure _pale;
        [SerializeField] Vector3 _comesFrom;
        [SerializeField] GameObject _lampLeft;
        [SerializeField] AnimationClip _reach;

        static readonly string[] Takes = { "Pursuit", "Combo", "Parry", "Death" };

        readonly Dictionary<PlayerController, List<(GameObject part, int layer)>> _hidden = new Dictionary<PlayerController, List<(GameObject, int)>>();
        readonly Vector3[] _last = new Vector3[PlayerDeviceRoster.MaxPlayers];
        readonly float[] _pace = new float[PlayerDeviceRoster.MaxPlayers];
        readonly float[] _time = { -1f, -1f, -1f };

        /// <summary>Which of the three moments has played, for tests.</summary>
        public bool Seen(int moment) => _time[moment] >= 0f;

        public bool ShowsOther(int player) => player < _others.Length && _others[player].Fade > 0.5f;

        void Start()
        {
            foreach (GameObject window in _windows)
            {
                window.SetActive(false);
            }

            _lampLeft.SetActive(false);
        }

        void OnDisable()
        {
            foreach (PlayerController player in new List<PlayerController>(_hidden.Keys))
            {
                Reflect(player, true);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            foreach (PlayerController player in _joinManager.Players)
            {
                Other(player, dt);
            }

            Duel(dt);
            Street(dt);
            Post(dt);
        }

        // ---- The one in the water ----------------------------------------------------------------------------------------

        void Other(PlayerController player, float dt)
        {
            int i = player.PlayerIndex;
            while (i >= _others.Length)
            {
                // Nobody sees themselves in this lake.
                Array.Resize(ref _others, _others.Length + 1);
                _others[_others.Length - 1] = Instantiate(_others[0], _others[0].transform.parent);
                _others[_others.Length - 1].name = $"Other {_others.Length - 1}";
            }

            Vector3 at = player.transform.position;
            NightFigure other = _others[i];
            bool there = _isle.IsDown && !player.IsDead && at.z > _from && at.z < _to && at.y < 1.5f;
            if (there == _hidden.ContainsKey(player) && !there && other.Fade <= 0f)
            {
                _last[i] = at;
                return;
            }

            if (there != _hidden.ContainsKey(player))
            {
                Reflect(player, !there);
            }

            other.Show(Mathf.MoveTowards(other.Fade, there ? 1f : 0f, dt * 2f));
            other.Carry(false, true);
            Vector3 way = at - _last[i];
            way.y = 0f;
            _last[i] = at;
            _pace[i] = Mathf.Lerp(_pace[i], dt > 0f ? way.magnitude / dt : 0f, 1f - Mathf.Exp(-9f * dt));
            other.transform.position = new Vector3(at.x, Mathf.Max(at.y, 0f), at.z);
            Quaternion looks = Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f);
            other.transform.rotation = Quaternion.Slerp(other.transform.rotation, looks, 1f - Mathf.Exp(-7f * dt));

            // It walks where they run: its steps are longer.
            other.Loop(_pace[i] < 0.6f ? _stand : _pace[i] < 5.5f ? _walk : _jog, dt, _pace[i] < 0.6f ? 0.7f : 1.15f);
        }

        void Reflect(PlayerController player, bool own)
        {
            if (own)
            {
                foreach ((GameObject part, int layer) in _hidden[player])
                {
                    if (part != null)
                    {
                        part.layer = layer;
                    }
                }

                _hidden.Remove(player);
                return;
            }

            var parts = new List<(GameObject, int)>();
            foreach (Renderer part in player.GetComponentsInChildren<Renderer>(true))
            {
                parts.Add((part.gameObject, part.gameObject.layer));
                part.gameObject.layer = CapitalLayers.NotMirrored;
            }

            _hidden[player] = parts;
        }

        // ---- The three moments --------------------------------------------------------------------------------------------

        bool Near(Vector3 place, float far)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (!player.IsDead && (player.transform.position - place).sqrMagnitude < far * far)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The clock of a moment: it starts when somebody comes near, and again after a pause as long as somebody stays.</summary>
        float Clock(int moment, Vector3 place, float far, float length, float dt)
        {
            bool near = _isle.IsDown && Near(place, far);
            if (_time[moment] < 0f || _time[moment] > length + 2.5f)
            {
                if (near)
                {
                    _time[moment] = 0f;
                }

                return _time[moment] < 0f ? -1f : _time[moment];
            }

            return _time[moment] += dt;
        }

        /// <summary>The fight with which it all began, from the other side: their own guard comes running at them, fights and falls.</summary>
        void Duel(float dt)
        {
            float whole = 0f;
            foreach (string take in Takes)
            {
                whole += _duel.LengthOf(take);
            }

            float t = Clock(0, _duelAt, 9f, whole + 1.6f, dt);
            if (t < 0f)
            {
                _duel.SetFade(0f);
                return;
            }

            _duel.SetFade(Mathf.Min(t * 2f, (whole + 1.6f - t) / 1.2f));
            foreach (string take in Takes)
            {
                float length = _duel.LengthOf(take);
                if (t <= length || take == Takes[Takes.Length - 1])
                {
                    _duel.Show(take, _duelAt, _duelYaw, Mathf.Min(t, length));
                    return;
                }

                t -= length;
            }
        }

        /// <summary>Somebody runs towards them and right through them; in the water the windows light up behind it, and people point.</summary>
        void Street(float dt)
        {
            float length = 0f;
            for (int i = 1; i < _road.Length; i++)
            {
                length += Vector3.Distance(_road[i - 1], _road[i]);
            }

            float whole = length / _runSpeed, was = _time[1], t = Clock(1, _road[_road.Length / 2], 10f, whole + 5f, dt);
            float run = t < 0f ? 0f : Mathf.Min(length, t * _runSpeed);
            _runner.Show(t < 0f ? 0f : Mathf.Min(t * 3f, (whole - t) * 3f));
            _runner.Carry(true, true);
            if (_runner.Fade > 0f)
            {
                float left = run;
                for (int i = 1; i < _road.Length; i++)
                {
                    Vector3 way = _road[i] - _road[i - 1];
                    if (left <= way.magnitude || i == _road.Length - 1)
                    {
                        _runner.transform.SetPositionAndRotation(_road[i - 1] + way.normalized * left, Quaternion.LookRotation(way));
                        break;
                    }

                    left -= way.magnitude;
                }

                _runner.Loop(_sprint, dt, 1.1f);
            }

            if (was < 0f && t >= 0f)
            {
                SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.7f, pitchJitter: 0f, cooldown: 0.2f, worldPos: _road[0]);
            }

            for (int i = 0; i < _windows.Length; i++)
            {
                bool lit = t >= 0f && t < whole + 4.6f && run > length * (i + 0.5f) / _windows.Length;
                if (_windows[i].activeSelf != lit)
                {
                    _windows[i].SetActive(lit);
                }
            }

            for (int i = 0; i < _people.Length; i++)
            {
                float since = t < 0f ? -1f : t - whole * (0.35f + 0.25f * i);
                _people[i].Show(since < 0f ? 0f : Mathf.Min(since * 2.4f, whole + 4.6f - t));
                if (_people[i].Fade > 0f)
                {
                    _people[i].At(_pointing[i], since / 1.6f, dt);
                }
            }
        }

        /// <summary>A guard sleeps on his feet. A hand sets a lamp down beside him, gently, and takes his sword.</summary>
        void Post(float dt)
        {
            const float Comes = 2.6f, Sets = 4.4f, Grabs = 6.2f, Leaves = 9.4f;
            Vector3 post = _guard.transform.position;
            float t = Clock(2, post, 9f, Leaves + 1.4f, dt);
            float fade = t < 0f ? 0f : Mathf.Min(t * 1.4f, Leaves + 1.4f - t);
            _guard.Show(fade);
            _pale.Show(fade * 0.8f);
            if (fade <= 0f)
            {
                _visitor.Show(0f);
                _lampLeft.SetActive(false);
                return;
            }

            _guard.Loop(_stand, dt, 0.35f);
            _guard.Carry(t < Grabs, false);
            _pale.Loop(_stand, dt, 0.5f);
            _pale.Carry(false, false);

            Vector3 beside = post + (_comesFrom - post).normalized * 1.15f;
            bool leaves = t > Grabs + 0.7f;
            float share = leaves ? 1f - Mathf.Clamp01((t - Grabs - 0.7f) / Comes) : Mathf.Clamp01(t / Comes);
            _visitor.Show(Mathf.Min(fade, leaves ? share * 2f : 1f));
            _visitor.transform.position = Vector3.Lerp(_comesFrom, beside, share);
            _visitor.transform.rotation = Quaternion.LookRotation(leaves ? _comesFrom - post : post - _comesFrom);
            if (share < 1f)
            {
                _visitor.Loop(_walk, dt);
            }
            else
            {
                float bow = Mathf.Sin(Mathf.Clamp01(Mathf.InverseLerp(Comes, Grabs + 0.7f, t)) * Mathf.PI);
                _visitor.At(_reach, 0.1f + 0.35f * bow, dt);
            }

            _visitor.Carry(t >= Grabs, t < Sets);
            bool set = t >= Sets && fade > 0.05f;
            if (_lampLeft.activeSelf != set)
            {
                _lampLeft.SetActive(set);
                if (set)
                {
                    SoundPlayer.PlayCue(lib => lib.BudRustle, volume: 0.6f, pitchJitter: 0f, cooldown: 0.1f, worldPos: beside);
                }
            }
        }
    }
}
