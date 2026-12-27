using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Player;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    public enum PairLevel
    {
        VerySkilled,
        Good,
    }

    /// <summary>
    /// How well somebody of the simulated pair plays. All the chances and times there are, in one table:
    ///
    ///                                                          VerySkilled   Good
    /// sees something new after (s)                    React       0.18       0.28    a move they know follows on another needs no new look
    /// deals rightly with a threat                     Skill       0.9        0.72    drawn once for each blow, for each of them; otherwise it lands
    /// strikes when it isn't quite safe                Bold        0.6        0.45
    /// a parry is off by (s, one standard deviation)   Off         0.035      0.06    the window is 0.15; pressed about 0.1 before the blow
    /// answers missed (Lantern Keeper's own bot)       Slips       0.1        0.35
    /// goes for the parry where one works              Parries     0.6        0.4     otherwise a jump over what is low, or out of the way
    /// starts no blow when one comes sooner than (s)   Minds       0.45       0.3
    /// plants an echo in a group, asked every 4 s      Echoes      0.7        0.4
    /// drinks below this share of health               Drinks      0.4        0.3     as soon as there is room; the other one holds them off meanwhile
    ///
    /// On top of that a press takes a frame (0.033 s) to arrive, whoever faces away has to turn first, and player 1 has only eight directions.
    /// </summary>
    sealed class PairSkill
    {
        public readonly float React;
        public readonly float Skill;
        public readonly float Bold;
        public readonly float Slips;
        public readonly float Off;
        public readonly float Parries;
        public readonly float Minds;
        public readonly float Echoes;
        public readonly float Drinks;

        PairSkill(float react, float skill, float bold, float slips, float off, float parries, float minds, float echoes, float drinks)
        {
            (React, Skill, Bold, Slips, Off) = (react, skill, bold, slips, off);
            (Parries, Minds, Echoes, Drinks) = (parries, minds, echoes, drinks);
        }

        /// <summary>They plant an echo where a boss falls for it, and they want different things at the end.</summary>
        public bool Plants => React < 0.2f;

        public static PairSkill Of(PairLevel level)
        {
            return level == PairLevel.VerySkilled
                ? new PairSkill(0.18f, 0.9f, 0.6f, 0.1f, 0.035f, 0.6f, 0.45f, 0.7f, 0.4f)
                : new PairSkill(0.28f, 0.72f, 0.45f, 0.35f, 0.06f, 0.4f, 0.3f, 0.4f, 0.3f);
        }
    }

    /// <summary>
    /// Where somebody of the pair looks. A parry only works against what one faces, and a blow goes the way one looks. A light push of the
    /// stick turns nobody on a keyboard, so whoever has to turn pushes it all the way for a moment.
    /// </summary>
    sealed class PairLook
    {
        const float ParriesWithin = 60f;
        const float StrikesWithin = 20f;
        const float StandsWithin = 40f;

        /// <summary>A parry that has to wait for the turn is still pressed so much later (s).</summary>
        const float StillParries = 0.13f;

        float _late;

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        public static float Off(PlayerController me, Vector2 way) => Vector2.Angle(Flat(me.transform.forward), way);

        /// <summary>After it is settled what they do in this frame, and before it is sent.</summary>
        /// <param name="threat">What they keep an eye on; null for nothing.</param>
        public void Turn(TestControls hands, PlayerController me, Vector2? threat)
        {
            _late -= Time.deltaTime;
            if (me.IsDead || !me.IsGrounded || me.IsRolling)
            {
                _late = 0f;
                return;
            }

            Vector2 to = threat.HasValue ? threat.Value - Flat(me.transform.position) : Vector2.zero;
            bool knows = to.magnitude > 0.3f, strikes = (hands.Held & (Act.Light | Act.Heavy)) != 0;
            if (knows && ((hands.Held & Act.Parry) != 0 || _late > 0f && hands.Held == Act.None))
            {
                bool faces = Off(me, to) < ParriesWithin;
                _late = faces ? 0f : _late > 0f ? _late : StillParries;
                hands.Held = faces ? Act.Parry : Act.None;
                hands.Stick = faces ? Vector2.zero : to.normalized;
                return;
            }

            EchoCaster echo = me.GetComponent<EchoCaster>();
            if (!strikes && echo != null && echo.Phase == EchoPhase.Armed || (hands.Held & (Act.Roll | Act.Jump | Act.Echo)) != 0)
            {
                // The first step would already be recorded.
                return;
            }

            float push = hands.Stick.magnitude;
            if (push > 0.01f && push < 0.5f)
            {
                hands.Stick = Off(me, hands.Stick) > (strikes ? StrikesWithin : 30f) ? hands.Stick.normalized : hands.Stick;
            }
            else if (push <= 0.01f && hands.Held == Act.None && knows && to.magnitude > 1f && Off(me, to) > StandsWithin)
            {
                hands.Stick = to.normalized;
            }
        }
    }

    /// <summary>One player's hands: those of the other tests, and the flask as well.</summary>
    sealed class PairHands
    {
        readonly InputDevice _device;

        public PairHands(TestControls body, InputDevice device)
        {
            Body = body;
            _device = device;
        }

        public TestControls Body { get; }

        /// <summary>Holds the flask; nothing else is pressed meanwhile.</summary>
        public bool Drinks { get; set; }

        public void Rest()
        {
            Body.Held = Act.None;
            Body.Stick = Vector2.zero;
            Drinks = false;
        }

        /// <summary>On a page: goes on, or readies up.</summary>
        public void Page(bool down) => OnTheWay.Set(_device, down);

        public void Send()
        {
            if (!Drinks)
            {
                Body.Send();
            }
            else if (_device is Gamepad)
            {
                InputSystem.QueueStateEvent(_device, new GamepadState().WithButton(GamepadButton.LeftShoulder));
            }
            else
            {
                InputSystem.QueueStateEvent(_device, new KeyboardState(Key.Q));
            }
        }
    }

    /// <summary>
    /// The way on foot from here to there: a nav mesh made at run time from what is solid around the players. It is made anew
    /// when they have gone far enough, or when somebody says that something has changed.
    /// </summary>
    sealed class PairWays : IDisposable
    {
        const float Reach = 45f;
        const float Height = 24f;
        const float MakeAgain = 24f;

        readonly NavMeshPath[] _paths = { new NavMeshPath(), new NavMeshPath(), new NavMeshPath(), new NavMeshPath() };
        readonly float[] _asked = { -9f, -9f, -9f, -9f };
        readonly Vector3[] _goals = new Vector3[4];
        readonly bool[] _whole = new bool[4];
        NavMeshDataInstance _mesh;
        Vector3 _middle;
        bool _made;

        public void Forget() => _made = false;

        void Make(Vector3 middle)
        {
            Dispose();
            var sources = new List<NavMeshBuildSource>();
            var around = new Bounds(middle, new Vector3(Reach * 2f, Height * 2f, Reach * 2f));
            NavMeshBuilder.CollectSources(around, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            sources.RemoveAll(one => one.component != null && (one.component.GetComponentInParent<PlayerController>() != null || one.component.GetComponentInParent<Enemy>() != null));
            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.45f;
            settings.agentHeight = 1.7f;
            settings.agentClimb = 0.35f;
            settings.agentSlope = 48f;
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, around, Vector3.zero, Quaternion.identity);
            if (data != null)
            {
                _mesh = NavMesh.AddNavMeshData(data);
            }

            _middle = middle;
            _made = true;
            Array.Fill(_asked, -9f);
        }

        /// <summary>Where to walk to now, on the way from one place to the other; as near as one can walk, and then the place itself.</summary>
        public Vector3 Next(int who, Vector3 from, Vector3 to)
        {
            if (!_made || Vector3.Distance(from, _middle) > MakeAgain)
            {
                Make(from);
            }

            if (Time.time - _asked[who] > 0.6f || (_goals[who] - to).sqrMagnitude > 0.25f)
            {
                _asked[who] = Time.time;
                _goals[who] = to;
                _whole[who] = NavMesh.SamplePosition(from, out NavMeshHit start, 1.6f, NavMesh.AllAreas) && NavMesh.SamplePosition(to, out NavMeshHit end, 2f, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, _paths[who]) && (_paths[who].status == NavMeshPathStatus.PathComplete || Nears(_paths[who], from, to));
            }

            if (!_whole[who])
            {
                return to;
            }

            // The piece of the way they are on, and then the first corner that is still ahead.
            Vector3[] corners = _paths[who].corners;
            int on = 0;
            float best = float.PositiveInfinity;
            for (int i = 0; i + 1 < corners.Length; i++)
            {
                float off = FromLine(from, corners[i], corners[i + 1]);
                if (off < best)
                {
                    best = off;
                    on = i;
                }
            }

            for (int i = on + 1; i < corners.Length; i++)
            {
                if (new Vector2(corners[i].x - from.x, corners[i].z - from.z).magnitude > 0.5f)
                {
                    return corners[i];
                }
            }

            return to;
        }

        /// <summary>It ends before the place, but clearly nearer to it: from there on it takes a jump.</summary>
        static bool Nears(NavMeshPath path, Vector3 from, Vector3 to)
        {
            Vector3[] corners = path.corners;
            return path.status == NavMeshPathStatus.PathPartial && corners.Length > 1 && Vector3.Distance(corners[corners.Length - 1], to) < Vector3.Distance(from, to) - 1f;
        }

        /// <summary>One can walk there from here, without a jump.</summary>
        public bool Reaches(Vector3 from, Vector3 to)
        {
            if (!_made || Vector3.Distance(from, _middle) > MakeAgain)
            {
                Make(from);
            }

            var path = new NavMeshPath();
            return NavMesh.SamplePosition(from, out NavMeshHit start, 1.6f, NavMesh.AllAreas) && NavMesh.SamplePosition(to, out NavMeshHit end, 2f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        static float FromLine(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 way = b - a;
            float t = way.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(point - a, way) / way.sqrMagnitude) : 0f;
            return Vector3.Distance(point, a + way * t);
        }

        public void Dispose()
        {
            if (_mesh.valid)
            {
                _mesh.Remove();
            }
        }
    }

    /// <summary>Writes the lines of what was measured, and the pictures beside them.</summary>
    sealed class PairNotes : IDisposable
    {
        const int Wide = 960;
        const int High = 540;

        readonly string _file;
        readonly string _pictures;
        readonly RenderTexture _target;
        readonly Texture2D _picture;
        readonly bool _draws;
        int _count;

        public PairNotes(string file, string run, bool draws)
        {
            _file = Path.GetFullPath(file);
            Directory.CreateDirectory(Path.GetDirectoryName(_file));
            _pictures = Path.Combine(Path.GetDirectoryName(_file), Path.GetFileNameWithoutExtension(_file) + "-pictures", run);
            _draws = draws && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            if (_draws)
            {
                Directory.CreateDirectory(_pictures);
                _target = new RenderTexture(Wide, High, 24);
                _picture = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            }
        }

        /// <summary>What the players see now, with what is written over it. Gives the name it was saved under.</summary>
        public string Picture(string name)
        {
            Camera camera = Camera.main;
            if (!_draws || camera == null)
            {
                return "";
            }

            // What lies over the screen isn't in what a camera draws: for this one picture it hangs before it.
            var overlays = new List<Canvas>();
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = camera.nearClipPlane + 0.05f;
                    overlays.Add(canvas);
                }
            }

            RenderTexture before = camera.targetTexture;
            camera.targetTexture = _target;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = _target;
            _picture.ReadPixels(new Rect(0f, 0f, Wide, High), 0, 0);
            _picture.Apply();
            RenderTexture.active = null;
            camera.targetTexture = before;
            foreach (Canvas canvas in overlays)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }

            var safe = new StringBuilder();
            foreach (char letter in name)
            {
                safe.Append(char.IsLetterOrDigit(letter) ? letter : '-');
            }

            string file = $"{_count++:0000}-{safe}.jpg";
            File.WriteAllBytes(Path.Combine(_pictures, file), _picture.EncodeToJPG(85));
            return file;
        }

        public void Line(params (string Key, object Value)[] what)
        {
            var text = new StringBuilder("{");
            for (int i = 0; i < what.Length; i++)
            {
                text.Append(i > 0 ? "," : "");
                Write(text, what[i].Key);
                text.Append(':');
                Write(text, what[i].Value);
            }

            text.Append('}');
            File.AppendAllText(_file, text + "\n");
            Debug.Log("[Pair] " + text);
        }

        static void Write(StringBuilder text, object value)
        {
            switch (value)
            {
                case null:
                    text.Append("null");
                    break;
                case bool yes:
                    text.Append(yes ? "true" : "false");
                    break;
                case float number:
                    text.Append(float.IsNaN(number) || float.IsInfinity(number) ? "null" : number.ToString("0.##", CultureInfo.InvariantCulture));
                    break;
                case int number:
                    text.Append(number.ToString(CultureInfo.InvariantCulture));
                    break;
                case string words:
                    Quote(text, words);
                    break;
                case IDictionary pairs:
                    string between = "{";
                    foreach (DictionaryEntry pair in pairs)
                    {
                        text.Append(between);
                        between = ",";
                        Quote(text, pair.Key.ToString());
                        text.Append(':');
                        Write(text, pair.Value);
                    }

                    text.Append(pairs.Count == 0 ? "{}" : "}");
                    break;
                case IEnumerable many:
                    text.Append('[');
                    bool begins = true;
                    foreach (object one in many)
                    {
                        text.Append(begins ? "" : ",");
                        begins = false;
                        Write(text, one);
                    }

                    text.Append(']');
                    break;
                default:
                    Quote(text, value.ToString());
                    break;
            }
        }

        static void Quote(StringBuilder text, string words)
        {
            text.Append('"');
            foreach (char letter in words)
            {
                if (letter == '"' || letter == '\\')
                {
                    text.Append('\\');
                }

                text.Append(letter < ' ' ? ' ' : letter);
            }

            text.Append('"');
        }

        public void Dispose()
        {
            if (_target != null)
            {
                Object.Destroy(_target);
                Object.Destroy(_picture);
            }
        }
    }
}
