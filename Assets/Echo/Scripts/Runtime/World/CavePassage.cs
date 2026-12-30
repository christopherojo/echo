using System;
using System.Collections;
using System.Collections.Generic;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.World
{
    /// <summary>
    /// A cave with an air of its own. Its doorways are only black from outside: once the whole party stands in one the screen
    /// goes dark, they come out on the other side, and it is the cave's light, haze and weather that they see. The party
    /// shares one camera, so it is always all in or all out; somebody who is put back on the other side brings it along.
    /// </summary>
    public sealed class CavePassage : MonoBehaviour
    {
        const int MostLamps = 24;

        static readonly int GloomId = Shader.PropertyToID("_EchoGloom");
        static readonly int CountId = Shader.PropertyToID("_EchoLampCount");
        static readonly int LampsId = Shader.PropertyToID("_EchoLamps");
        static readonly int LightId = Shader.PropertyToID("_EchoLampLight");
        static readonly int MistId = Shader.PropertyToID("_EchoMistColor");

        [Serializable]
        public struct Door
        {
            [Tooltip("Where the party gathers to go in, and to come out: x min, z min, width, depth.")]
            public Rect Outside;
            public Rect Inside;

            [Tooltip("Where they come to stand, and how far the second player stands from the first. A third and a fourth stand behind them (DoorRows).")]
            public Vector3 ToInside;
            public Vector3 ToOutside;
            public Vector3 Apart;
        }

        public enum LampKind
        {
            Fire,
            Ice,
            Day,
        }

        [Serializable]
        public struct Lamp
        {
            public Vector3 At;
            public float Reach;
            public LampKind Kind;
        }

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SharedCameraRig _rig;
        [SerializeField] Light _sun;
        [SerializeField] CaveLook _look;
        [SerializeField] Door[] _doors = new Door[0];

        [Tooltip("The cave's floor: x min, z min, width, depth.")]
        [SerializeField] Rect[] _cave = new Rect[0];

        [Tooltip("Shown only outside: the mountain over the cave, the sky, the snowfall.")]
        [SerializeField] GameObject[] _outdoors = new GameObject[0];

        [Tooltip("Shown only inside.")]
        [SerializeField] GameObject[] _indoors = new GameObject[0];

        [SerializeField] Lamp[] _lamps = new Lamp[0];

        [Tooltip("What the dark is drawn on.")]
        [SerializeField] Transform _hud;

        readonly List<Traveller> _party = new List<Traveller>();
        readonly Vector4[] _places = new Vector4[MostLamps];
        readonly Vector4[] _light = new Vector4[MostLamps];
        StageGate[] _in;
        StageGate[] _out;
        Image _cover;
        Camera _camera;
        CameraHaze _haze;
        Color _openHaze;
        Color _openSky;
        Color _openMist;
        Quaternion _openSun;
        float _openClosest;
        GlyphSign _sign;
        bool _peeking;

        /// <summary>The party is in the cave, and it is the cave's air that is seen.</summary>
        public bool InCave { get; private set; }

        /// <summary>On the way through a doorway.</summary>
        public bool IsPassing { get; private set; }

        /// <summary>0: clear. 1: all dark.</summary>
        public float Darkness { get; private set; }

        void Awake()
        {
            _in = Array.ConvertAll(_doors, door => new StageGate(door.Outside, _look.GatherTime));
            _out = Array.ConvertAll(_doors, door => new StageGate(door.Inside, _look.GatherTime));
            _cover = new GameObject("Cave Dark", typeof(RectTransform)).AddComponent<Image>();
            _cover.transform.SetParent(_hud, false);
            _cover.raycastTarget = false;
            var rect = (RectTransform)_cover.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Darken(0f);
        }

        void Start()
        {
            _camera = Camera.main;
            _haze = _camera.GetComponent<CameraHaze>();
            _openHaze = RenderSettings.fogColor;
            _openSky = _camera.backgroundColor;
            _openMist = Shader.GetGlobalColor(MistId);
            _openSun = _sun.transform.rotation;
            _openClosest = _rig.Closest;
            Wear(false);
        }

        void OnDisable() => Shader.SetGlobalVector(GloomId, Vector4.zero);

        void Update()
        {
            if (StageTravel.IsTravelling)
            {
                BeginWhereTheyStand();
                return;
            }

            if (GamePause.IsPaused || IsPassing)
            {
                return;
            }

            _party.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                _party.Add(new Traveller(player.transform.position, !player.IsDead, player.InputSource.Devices.Count > 0));
            }

            Follow();
            StageGate[] gates = InCave ? _out : _in;
            PlayerController missing = null;
            Vector3 door = Vector3.zero;
            for (int i = 0; i < gates.Length; i++)
            {
                if (gates[i].Tick(_party, Time.deltaTime))
                {
                    gates[i].Rearm();
                    Point(null, door);
                    StartCoroutine(Pass(_doors[i], !InCave));
                    return;
                }

                if (gates[i].Phase == GatePhase.Waiting)
                {
                    missing = _joinManager.Players[gates[i].Missing[0]];
                    Vector2 middle = (InCave ? _doors[i].Inside : _doors[i].Outside).center;
                    door = new Vector3(middle.x, missing.transform.position.y, middle.y);
                }
            }

            Point(missing, door);
        }

        void LateUpdate()
        {
            if (InCave)
            {
                LightLamps();
            }
        }

        /// <summary>A party that was put on the other side some other way (a wipe) takes the right air with it, and all of it goes.</summary>
        void Follow()
        {
            if (_peeking)
            {
                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player.IsDead)
                {
                    continue;
                }

                bool inside = IsInside(player.transform.position);
                if (inside != InCave)
                {
                    Wear(inside);
                    _rig.Cut();
                    StartCoroutine(Clear());
                }

                PartyFight.BringEveryoneIn(_joinManager.Players, at => IsInside(at) == InCave, player.transform.position);
                return;
            }
        }

        /// <summary>Whoever goes on from a checkpoint in the cave finds it as it is in there before the picture is faded in.</summary>
        void BeginWhereTheyStand()
        {
            if (!InCave && _joinManager.CameBackTo != null && _joinManager.Players.Count > 0 && IsInside(_joinManager.Players[0].transform.position))
            {
                Wear(true);
                _rig.Cut();
            }
        }

        bool IsInside(Vector3 at)
        {
            foreach (Rect area in _cave)
            {
                if (area.Contains(new Vector2(at.x, at.z)))
                {
                    return true;
                }
            }

            return false;
        }

        IEnumerator Pass(Door door, bool inward)
        {
            IsPassing = true;
            Hold(Vector2.zero);
            for (float t = 0f; t < _look.FadeTime; t += Time.deltaTime)
            {
                Darken(t / _look.FadeTime);
                yield return null;
            }

            Darken(1f);
            Wear(inward);
            int placed = 0, party = HandPlaces.Standing(_joinManager.Players);
            Vector3 first = inward ? door.ToInside : door.ToOutside;
            Vector2 doorway = (inward ? door.Inside : door.Outside).center;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (!player.IsDead)
                {
                    Vector3 place = DoorRows.PlaceOf(placed, party, first, door.Apart, new Vector3(doorway.x, first.y, doorway.y));
                    player.PlaceAt(placed < 2 ? place : OnGround(place) ?? first + door.Apart * placed);
                    placed++;
                }
            }

            for (float t = 0f; t < _look.DarkTime; t += Time.deltaTime)
            {
                _rig.Cut();
                yield return null;
            }

            Hold(null);
            IsPassing = false;
            yield return Clear();
        }

        /// <summary>The floor rises and falls between the rows; null: there is none.</summary>
        static Vector3? OnGround(Vector3 place) =>
            Physics.Raycast(place + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 2.4f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : (Vector3?)null;

        IEnumerator Clear()
        {
            for (float t = 0f; t < _look.FadeTime && !IsPassing; t += Time.deltaTime)
            {
                Darken(1f - t / _look.FadeTime);
                yield return null;
            }

            if (!IsPassing)
            {
                Darken(0f);
            }
        }

        /// <summary>Holds every player's stick here and drops their presses; null gives control back.</summary>
        void Hold(Vector2? stick)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                player.InputSource.Scripted = stick;
            }
        }

        void Darken(float dark)
        {
            Darkness = Mathf.Clamp01(dark);
            Color night = _look.Haze * 0.4f;
            _cover.color = new Color(night.r, night.g, night.b, Darkness);
            _cover.enabled = Darkness > 0f;
        }

        /// <summary>Temporarily reveals the outdoor mountain sky/gate during the winch gate-opening cutscene.</summary>
        public void PeekOutdoors(float duration)
        {
            if (!InCave || duration <= 0f)
            {
                return;
            }

            StartCoroutine(PeekRoutine(duration));
        }

        IEnumerator PeekRoutine(float duration)
        {
            _peeking = true;
            Wear(false);
            InCave = true; // keep logical state inside the cave while showing the outdoor sky/gate
            yield return new WaitForSeconds(duration);
            _peeking = false;
            bool stillIn = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead && IsInside(player.transform.position))
                {
                    stillIn = true;
                    break;
                }
            }

            if (!IsPassing)
            {
                Wear(stillIn);
            }
        }

        /// <summary>Puts on the cave's light and air, or takes them off.</summary>
        void Wear(bool cave)
        {
            InCave = cave;
            foreach (GameObject part in _outdoors)
            {
                part.SetActive(!cave);
            }

            foreach (GameObject part in _indoors)
            {
                part.SetActive(cave);
            }

            RenderSettings.fogColor = cave ? _look.Haze : _openHaze;
            _camera.backgroundColor = cave ? _look.Haze : _openSky;
            Shader.SetGlobalColor(MistId, cave ? _look.Haze : _openMist); // what lies far below is only dark
            _sun.transform.rotation = cave ? Quaternion.Euler(_look.LightAngles.x, _look.LightAngles.y, 0f) : _openSun;
            if (_haze != null)
            {
                _haze.Indoors = cave ? (_look.Level, _look.HazeStart, _look.HazeDepth) : ((float, float, float)?)null;
            }

            _rig.SetSceneFraming(cave ? _look.Closest : _openClosest, Vector2.zero);
            Color gloom = _look.Gloom.linear;
            Shader.SetGlobalVector(GloomId, cave ? new Vector4(gloom.r, gloom.g, gloom.b, 1f) : Vector4.zero);
            if (cave)
            {
                LightLamps();
            }
        }

        void LightLamps()
        {
            int count = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                Put(ref count, player.transform.position + Vector3.up * 2.6f, _look.PlayerReach, _look.Player);
            }

            for (int i = 0; i < _lamps.Length; i++)
            {
                Lamp lamp = _lamps[i];
                float beat = Time.time * 7f + i * 2.1f;
                float flicker = lamp.Kind == LampKind.Fire ? 1f + 0.07f * Mathf.Sin(beat) * Mathf.Sin(beat * 0.37f + i) : 1f;
                Color light = lamp.Kind == LampKind.Fire ? _look.Fire : lamp.Kind == LampKind.Ice ? _look.Ice : _look.Day;
                Put(ref count, lamp.At, lamp.Reach, light * flicker);
            }

            Shader.SetGlobalFloat(CountId, count);
            Shader.SetGlobalVectorArray(LampsId, _places);
            Shader.SetGlobalVectorArray(LightId, _light);
        }

        void Put(ref int count, Vector3 at, float reach, Color light)
        {
            if (count < MostLamps)
            {
                _places[count] = new Vector4(at.x, at.y, at.z, reach);
                _light[count++] = light;
            }
        }

        /// <summary>Shows who the others are waiting for at a doorway, and where they are; the same sign as at a stage's end.</summary>
        void Point(PlayerController missing, Vector3 door)
        {
            if (missing == null)
            {
                if (_sign != null)
                {
                    _sign.Hide();
                }

                return;
            }

            if (_sign == null)
            {
                _sign = GlyphSign.Create(transform, "Cave Sign", GlyphSign.UnderTheLevel);
            }

            _sign.Show(EchoGlyphs.Load().Guard, missing.Color, GlyphSign.Angle(_camera, door, missing.transform.position));
        }
    }
}
