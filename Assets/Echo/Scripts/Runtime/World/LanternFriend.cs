using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The Lantern Keeper as one meets him on the way: hat, cloak, pole and his warm lamp. Only a figure, without a body to bump into; whoever
    /// places him says what he does. <see cref="Greet"/> is his greeting, and there is no other. Prefab: Prefabs/Characters/LanternFriend.
    /// </summary>
    public sealed class LanternFriend : MonoBehaviour
    {
        /// <summary>The ground speeds his gaits were drawn for (m/s), and how fast he turns on the spot (degrees a second).</summary>
        public const float WalkSpeed = 1.05f, StrideSpeed = 2.6f, TurnSpeed = 150f;

        const float LampReach = 7.5f, LampRest = 0.55f, LampMore = 0.95f;

        static readonly int StrengthId = Shader.PropertyToID("_Strength"), BaseColorId = Shader.PropertyToID("_BaseColor");

        // As bright as the shaders of a day take it; a dusk shows more of it.
        static readonly Color Warm = new Color(2.6f, 1.45f, 0.5f), Violet = new Color(1.25f, 0.6f, 2.5f);

        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;

        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        readonly LampGreeting _greeting = new LampGreeting();
        readonly List<(Renderer Mesh, int Slot, float Strength, Color Color)> _glass = new List<(Renderer, int, float, Color)>();
        ClipPoser _poser;
        SkinnedMeshRenderer _smallLamp;
        Transform _lamp, _hand, _head;
        SmallLight _shines;
        MeshRenderer _halo;
        Material _haloMaterial;
        MaterialPropertyBlock _block;
        AnimationClip _clip;
        string _now = "";
        float _time;
        float _pace = 1f;
        float _fade;
        float _lit;
        bool _loops;
        bool _wokenUp;
        bool _quiet;

        /// <summary>The lantern on his pole, his free left hand, and his head (world).</summary>
        public Vector3 Lamp => _lamp.position;
        public Vector3 LeftHand => _hand.position;
        public Vector3 Head => _head.position;

        public LampGreeting Greeting => _greeting;

        /// <summary>The clip he is in, how far in (s), and whether one that doesn't go round has ended.</summary>
        public string Now => _now;
        public float NowAt => _time;
        public bool IsOver => _clip != null && !_loops && _time >= _clip.length;

        /// <summary>0: as warm as one knows him. 1: violet, as on the night nobody saw him.</summary>
        public float Turned { get; set; }

        /// <summary>How much brighter than usual his lamp burns, on top of the greeting: 0 to 1.</summary>
        public float Brighter { get; set; }

        /// <summary>0: his lamp is out.</summary>
        public float Burns { get; set; } = 1f;

        void Awake() => WakeUp();

        void WakeUp()
        {
            if (_wokenUp)
            {
                return;
            }

            _wokenUp = true;
            foreach (AnimationClip clip in _clips)
            {
                _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            foreach (Transform bone in _animator.GetComponentsInChildren<Transform>(true))
            {
                _lamp = bone.name == "lamp" ? bone : _lamp;
                _hand = bone.name == "hand_l" ? bone : _hand;
                _head = bone.name == "head" ? bone : _head;
            }

            _block = new MaterialPropertyBlock();
            foreach (SkinnedMeshRenderer mesh in _animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (mesh.name.EndsWith("SmallLamp"))
                {
                    _smallLamp = mesh;
                    continue;
                }

                Material[] all = mesh.sharedMaterials;
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].HasProperty(StrengthId))
                    {
                        _glass.Add((mesh, i, all[i].GetFloat(StrengthId), all[i].GetColor(BaseColorId)));
                    }
                }
            }

            _haloMaterial = KeeperLight.Made(_light, 1, 0.3f, 0f, 0.12f);
            _halo = KeeperLight.Halo(transform, "Lamp Halo", _haloMaterial);
            _shines = new GameObject("Lamp Light").AddComponent<SmallLight>();
            _shines.transform.SetParent(transform, false);
            _poser = new ClipPoser(_animator, name);
            Play("Idle", fade: 0f);
            Present(0f);
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            Destroy(_haloMaterial);
        }

        // ---- What he does ---------------------------------------------------------------------------------------------------

        /// <summary>
        /// The greeting: lamp up, four notes, a nod, warm light. When it is over (<see cref="IsOver"/>) he stands
        /// as in "Idle", which is what to play next.
        /// </summary>
        /// <param name="quiet">Without the notes.</param>
        public void Greet(bool quiet = false)
        {
            WakeUp();
            _greeting.Begin();
            _quiet = quiet;
            Play("Hail", loops: false, fade: 0.2f);
        }

        /// <summary>Goes over into a clip of his. The one he is in already goes on.</summary>
        public void Play(string clip, bool loops = true, float fade = 0.25f, float pace = 1f)
        {
            WakeUp();
            _pace = pace;
            if (_now == clip && loops && _loops)
            {
                return;
            }

            if (!_byName.TryGetValue(clip, out AnimationClip found))
            {
                Debug.LogError($"[Echo] The friend has no clip {clip}.", this);
                return;
            }

            (_clip, _now, _loops, _fade, _time) = (found, clip, loops, fade, 0f);
        }

        /// <summary>One time through a clip, from the first call on; further calls change nothing.</summary>
        public void PlayOnce(string clip)
        {
            if (_now != clip)
            {
                Play(clip, loops: false, fade: 0.2f);
            }
        }

        /// <summary>Turns toward a place, with steps. True once he looks at it.</summary>
        public bool TurnTo(Vector3 at, float dt, float nearly = 4f)
        {
            Vector3 way = Vector3.ProjectOnPlane(at - transform.position, Vector3.up);
            if (way.sqrMagnitude < 0.01f)
            {
                return true;
            }

            float left = Vector3.SignedAngle(transform.forward, way, Vector3.up);
            if (Mathf.Abs(left) <= nearly)
            {
                return true;
            }

            transform.Rotate(0f, Mathf.Clamp(left, -TurnSpeed * dt, TurnSpeed * dt), 0f, Space.World);
            Play(left > 0f ? "TurnR" : "TurnL", pace: TurnSpeed / 110f);
            return false;
        }

        /// <summary>Goes to a place over the ground, at a walk or with long strides. True once he is there.</summary>
        /// <param name="ground">What he walks on: he stays on top of it.</param>
        public bool GoTo(Vector3 to, float speed, float dt, LayerMask ground)
        {
            Vector3 here = transform.position, way = Vector3.ProjectOnPlane(to - here, Vector3.up);
            float far = way.magnitude;
            if (far < 0.05f)
            {
                return true;
            }

            bool long_ = speed > (WalkSpeed + StrideSpeed) * 0.5f;
            Play(long_ ? "Stride" : "Walk", pace: speed / (long_ ? StrideSpeed : WalkSpeed));
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), 260f * dt);
            here += way / far * Mathf.Min(far, speed * dt);
            if (Physics.Raycast(here + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 3f, ground, QueryTriggerInteraction.Ignore))
            {
                here.y = Mathf.MoveTowards(here.y, hit.point.y, 6f * dt);
            }

            transform.position = here;
            return far <= speed * dt;
        }

        // ---- Every frame ----------------------------------------------------------------------------------------------------

        void LateUpdate()
        {
            if (!GamePause.IsPaused)
            {
                Present(Time.deltaTime);
            }
        }

        void Present(float dt)
        {
            _greeting.Tick(dt);
            while (_greeting.Sounds(out int note))
            {
                if (!_quiet)
                {
                    float pitch = LampGreeting.NotePitches[note];
                    SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.62f, pitchJitter: 0f, cooldown: 0f, worldPos: Lamp, pitch: pitch);
                }
            }

            _time += dt * _pace;
            _poser.Pose(_clip, _loops ? _time % _clip.length : Mathf.Min(_time, _clip.length), _fade, dt);
            if (_smallLamp != null)
            {
                // It comes out from under his cloak; once it hangs, it is the stage's own.
                float gone = _now == "HangLamp" ? KeeperMoves.LampHangs : _now == "Give" ? 40 / 30f : 0f;
                _smallLamp.enabled = _time > 8 / 30f && _time < gone;
            }

            Shine(dt);
        }

        void Shine(float dt)
        {
            float more = Mathf.Max(Mathf.Clamp01(Brighter), LampGreeting.Shine(_greeting.Time));
            _lit = dt > 0f ? Mathf.MoveTowards(_lit, more, dt * 4f) : more;
            float breathes = 1f + 0.05f * Mathf.Sin(Time.time * 2.3f), strength = (LampRest + LampMore * _lit) * breathes * Burns;
            Color light = Color.Lerp(KeeperLight.Warm, KeeperLight.Violet, Turned), pale = Color.Lerp(KeeperLight.WarmPale, KeeperLight.Pale, Turned);
            KeeperLight.FaceCamera(_halo.transform, Lamp, Mathf.Lerp(1.7f, 3.2f, _lit));
            KeeperLight.Shine(_halo, _block, light, pale, strength);
            foreach ((Renderer mesh, int slot, float usual, Color color) in _glass)
            {
                _block.Clear();
                _block.SetFloat(StrengthId, Mathf.Min(4f, usual * (0.9f + 0.6f * _lit) * Mathf.Lerp(0.12f, 1f, Burns)));
                _block.SetColor(BaseColorId, Color.Lerp(color, KeeperLight.Violet, Turned));
                mesh.SetPropertyBlock(_block, slot);
            }

            _shines.transform.position = Lamp;
            _shines.SetColor(Color.Lerp(Warm, Violet, Turned));
            _shines.SetReach(LampReach);
            _shines.Glow = (0.7f + 0.8f * _lit) * Burns;
        }
    }
}
