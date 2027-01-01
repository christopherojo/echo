using Echo.Audio;
using System;
using System.Collections.Generic;
using Echo.Combat;
using Echo.Vfx;
using UnityEngine;

namespace Echo.Echoes
{
    /// <summary>
    /// The visible echo: a translucent copy of the player's model that replays an <see cref="EchoRecording"/>, sword
    /// hits included. Nothing can hit it. While recording it stands faintly where the replay will start.
    /// </summary>
    public sealed class EchoGhost : MonoBehaviour
    {
        enum Mode
        {
            Hidden,
            Marker,
            Replaying,

            /// <summary>Its replay is over or something has hold of it: it stands still for a while.</summary>
            Held,
            Fading,
        }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        /// <summary>How fast it goes from the faint marker to full strength (per second).</summary>
        const float AppearSpeed = 2f;

        [Tooltip("Same hierarchy as the player's visual.")]
        [SerializeField] Transform _visual;

        readonly Collider[] _overlaps = new Collider[48];
        readonly HashSet<IHittable> _hitThisSwing = new HashSet<IHittable>();
        readonly List<SwingHitbox> _hits = new List<SwingHitbox>();
        Action<IHittable, Vector3> _onTargetHit;
        int _activeAttackerIndex = -1;
        MaterialPropertyBlock _block;
        Renderer[] _renderers;
        Transform[] _parts;
        Vector3[] _positions;
        Quaternion[] _rotations;
        EchoRecording _recording;
        EchoConfig _config;
        Mode _mode;
        Color _color;
        Vector3 _slide;
        float _alpha;
        float _time;
        int _swingId;
        float _stays;
        float _rushUntil;
        float _rushSpeed;

        /// <summary>It never hangs in the air before a blow for longer than this (s).</summary>
        const float LongestWait = 0.5f;

        Collider _prey;
        IHittable _foe;
        Vector3 _wanted;
        bool _seeks;
        float _waited;
        bool _isBait;

        public bool IsVisible => _mode != Mode.Hidden;
        public bool IsReplaying => _mode == Mode.Replaying;
        public bool IsHeld => _mode == Mode.Held;

        /// <summary>It stands where a boss has heard or seen it, its replay over or not.</summary>
        public bool IsBait => _isBait && (_mode == Mode.Replaying || _mode == Mode.Held);

        /// <summary>It is after a foe, wherever that has gone since.</summary>
        public bool IsSeeking => _seeks && IsReplaying;

        /// <summary>How often it has swung its sword, all replays together: somebody may hear it.</summary>
        public int Swings { get; private set; }

        /// <summary>
        /// Prepares the copy. <paramref name="playerParts"/> are the recorded transforms: the player itself, then
        /// everything in its visual.
        /// </summary>
        public void Initialize(EchoConfig config, EchoRecording recording, IReadOnlyList<Transform> playerParts)
        {
            _config = config;
            _recording = recording;
            _block = new MaterialPropertyBlock();
            _renderers = _visual.GetComponentsInChildren<Renderer>(true);
            _parts = new Transform[playerParts.Count];
            _positions = new Vector3[playerParts.Count];
            _rotations = new Quaternion[playerParts.Count];
            _parts[0] = transform;
            for (int i = 1; i < _parts.Length; i++)
            {
                _parts[i] = transform.Find(PathFrom(playerParts[0], playerParts[i]));
            }

            Hide();
        }

        /// <summary>Stands faintly at the recording's first moment; <paramref name="progress"/> 0 to 1 makes it clearer.</summary>
        public void ShowMarker(Color color, float progress)
        {
            if (_mode != Mode.Marker)
            {
                Show(Mode.Marker);
            }

            _color = color;
            SetAlpha(Mathf.Lerp(_config.MarkerAlpha, _config.ReplayAlpha * 0.6f, progress));
        }

        /// <summary>Replays the recording from its start, after the configured pause, then fades.</summary>
        /// <param name="atOnce">Without the pause, and clear from the first moment: it only lends a hand.</param>
        public void Replay(Color color, bool atOnce = false)
        {
            _color = color;
            _time = atOnce ? 0f : -_config.ReplayDelay;
            _swingId = -1;
            _hitThisSwing.Clear();
            _stays = 0f;
            Show(Mode.Replaying);
            Rush();
            if (atOnce)
            {
                SetAlpha(_config.ReplayAlpha);
            }
        }

        /// <summary>
        /// Blows on a foe come soon: it dashes through whatever was before the first of them. Where no foe is, it takes as long as
        /// its player did, because then somebody counts on its time or its place.
        /// </summary>
        void Rush()
        {
            _rushUntil = 0f;
            _rushSpeed = 1f;
            _prey = null;
            _foe = null;
            _seeks = false;
            _wanted = Vector3.zero;
            _waited = 0f;
            _isBait = false;
            float first = _recording.FirstHit;
            if (first < 0f)
            {
                return;
            }

            _recording.TryGetNextHit(-1f, out SwingHitbox blow);
            bool exact = _recording.StruckThing;
            _seeks = !exact && Find(blow, blow.Center, _config.SeekDistance);
            if (_seeks || Find(blow, blow.Center, _config.RushReach))
            {
                _rushSpeed = EchoRecording.RushSpeed(first, _config.RushKeeps, _config.RushTime, out _rushUntil);
            }
        }

        /// <summary>It is there for at least so much longer (s): once its replay is over it stands still, and only then does it fade.</summary>
        public void Linger(float seconds) => _stays = Mathf.Max(_stays, seconds);

        /// <summary>A boss has taken it for a player: it goes after nobody any more, and for so long (s) it can be found where it is.</summary>
        public void StandAsBait(float seconds)
        {
            Linger(seconds);
            _isBait = true;
            _seeks = false;
        }

        /// <summary>Something has hold of it: it stops where it is and stays there for so long (s).</summary>
        public void Hold(float seconds)
        {
            if (_mode == Mode.Replaying || _mode == Mode.Held)
            {
                _mode = Mode.Held;
                _stays = seconds;
            }
        }

        /// <summary>One that only stands there goes along with its player.</summary>
        public void StandAt(Vector3 position, Quaternion facing)
        {
            if (_mode == Mode.Held)
            {
                transform.SetPositionAndRotation(position, facing);
            }
        }

        /// <summary>It flies to pieces.</summary>
        public void Shatter()
        {
            if (_mode == Mode.Replaying || _mode == Mode.Held)
            {
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, transform.position + Vector3.up * 1.1f, Vector3.up, _color, Color.white, 24, 6f, 0.16f);
                Hide();
            }
        }

        /// <summary>Stops and fades from wherever it is.</summary>
        public void Dismiss()
        {
            if (_mode != Mode.Hidden)
            {
                _mode = Mode.Fading;
            }
        }

        void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            _stays -= deltaTime;
            if (_mode == Mode.Replaying)
            {
                TickReplay(deltaTime);
            }
            else if (_mode == Mode.Held)
            {
                SetAlpha(Mathf.MoveTowards(_alpha, _config.ReplayAlpha, AppearSpeed * deltaTime));
                if (_stays <= 0f)
                {
                    _mode = Mode.Fading;
                }
            }
            else if (_mode == Mode.Fading)
            {
                SetAlpha(_alpha - _config.ReplayAlpha * deltaTime / _config.FadeTime);
                if (_alpha <= 0f)
                {
                    Hide();
                }
            }
        }

        void TickReplay(float deltaTime)
        {
            float before = _time;
            float pace = _seeks && _time >= 0f ? _config.SeekPace : 1f;
            _time = _time >= 0f && _time < _rushUntil ? Mathf.Min(_time + deltaTime * Mathf.Max(_rushSpeed, pace), _rushUntil) : _time + deltaTime * pace;
            if (_seeks && before >= 0f && _waited < LongestWait && (_wanted - _slide).magnitude > 0.6f)
            {
                // The blow waits until it is there.
                _recording.GetHits(before <= 0f ? -1f : before, _time, _hits);
                if (_hits.Count > 0)
                {
                    _waited += deltaTime;
                    _time = before;
                }
            }

            SetAlpha(Mathf.MoveTowards(_alpha, _config.ReplayAlpha, AppearSpeed * deltaTime));
            if (_time < 0f)
            {
                return;
            }

            UpdateSlide(deltaTime);
            Pose(_time);
            // The first moment is at 0, so include it on the first step.
            _recording.GetHits(before <= 0f ? -1f : before, _time, _hits);
            foreach (SwingHitbox hitbox in _hits)
            {
                Strike(hitbox);
            }

            if (_time >= _recording.Duration)
            {
                _mode = _stays > 0f ? Mode.Held : Mode.Fading;
            }
        }

        void Strike(in SwingHitbox recorded)
        {
            if (recorded.SwingId != _swingId)
            {
                _swingId = recorded.SwingId;
                Swings++;
                _hitThisSwing.Clear();
                SoundPlayer.PlayCue(lib => lib.EchoSwing, volume: 0.85f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: transform.position);
            }

            HitInfo hit = recorded.Hit;
            IHittable foe = _foe != null || Find(recorded, recorded.Center + _slide, 0.5f) ? _foe : null;
            float scale = foe is Enemies.Enemy ? _config.DamageScale : _config.BossScale * (StruckTogether.IsOn(foe, Time.time) ? _config.TogetherScale : 1f);
            var echoed = new HitInfo(hit.Damage * scale, hit.Kind, hit.StepIndex, hit.Direction, hit.HitStop,
                hit.IsFinisher, hit.AttackerIndex, hit.ChargeLevel, isEcho: true);
            var hitbox = new SwingHitbox(recorded.SwingId, recorded.Center + _slide, recorded.Rotation, recorded.Size, echoed);
            _activeAttackerIndex = hit.AttackerIndex;
            _onTargetHit ??= OnTargetHit;
            hitbox.Apply(_overlaps, _hitThisSwing, out _, out _, out _, _onTargetHit);
        }

        void OnTargetHit(IHittable target, Vector3 targetPos)
        {
            if (_activeAttackerIndex >= 0)
            {
                EchoSynergyVfx.NotifyHit(target, targetPos, _activeAttackerIndex, isEcho: true, transform.position + Vector3.up * 1.05f);
            }
        }

        /// <summary>Aim help: drift toward an enemy just before and during a swing, and back to the recorded path after it.</summary>
        void UpdateSlide(float deltaTime)
        {
            if (_isBait)
            {
                return;
            }

            Vector3 wanted = Vector3.zero;
            float speed = _config.AimHelpSpeed;
            if (_seeks)
            {
                _recording.TryGetNextHit(_time - 0.001f, out SwingHitbox next);
                if (IsThere(_prey) || Find(next, next.Center + _slide, _config.SeekDistance))
                {
                    Vector3 place = EchoAim.PlaceOn(_prey.bounds, next.Center + _slide, next.Size);
                    _wanted = EchoAim.Slide(next.Center, next.Size, place, _config.SeekDistance * 2f);
                    _wanted.y = Mathf.Clamp(place.y - next.Center.y, -4f, 4f);
                }

                _slide = Vector3.MoveTowards(_slide, _wanted, _config.SeekSpeed * deltaTime);
                return;
            }

            if (_config.AimHelp)
            {
                _recording.GetHits(_time, _time + _config.AimHelpLead, _hits);
                if (_hits.Count == 0)
                {
                    speed *= 0.5f;
                }
                else if (Find(_hits[0], _hits[0].Center, _config.AimHelpDistance))
                {
                    wanted = EchoAim.Slide(_hits[0].Center, _hits[0].Size, _prey.bounds.center, _config.AimHelpDistance);
                }
            }

            _slide = Vector3.MoveTowards(_slide, wanted, speed * deltaTime);
        }

        static bool IsThere(Collider prey) => prey != null && prey.enabled && prey.gameObject.activeInHierarchy;

        /// <summary>The foe nearest to a place whom this blow could strike.</summary>
        bool Find(in SwingHitbox hitbox, Vector3 from, float within)
        {
            _prey = null;
            _foe = null;
            HitInfo own = hitbox.Hit;
            var hit = new HitInfo(own.Damage, own.Kind, own.StepIndex, own.Direction, own.HitStop, own.IsFinisher, own.AttackerIndex, own.ChargeLevel, isEcho: true);
            float radius = within + Mathf.Max(hitbox.Size.x, hitbox.Size.z) * 0.5f;
            int count = Physics.OverlapSphereNonAlloc(from, radius, _overlaps, Physics.AllLayers, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var candidate = _overlaps[i].GetComponentInParent<IHittable>();
                if (candidate == null || !candidate.IsFoe || !candidate.IsHitBy(hit))
                {
                    continue;
                }

                float distance = Vector3.ProjectOnPlane(_overlaps[i].bounds.center - from, Vector3.up).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    _prey = _overlaps[i];
                    _foe = candidate;
                }
            }

            return _foe != null;
        }

        void Pose(float time)
        {
            _recording.Sample(time, _positions, _rotations);
            transform.SetPositionAndRotation(_positions[0] + _slide, _rotations[0]);
            for (int i = 1; i < _parts.Length; i++)
            {
                if (_parts[i] != null)
                {
                    _parts[i].localPosition = _positions[i];
                    _parts[i].localRotation = _rotations[i];
                }
            }
        }

        /// <summary>Appears at the recording's first moment.</summary>
        void Show(Mode mode)
        {
            _mode = mode;
            _slide = Vector3.zero;
            _visual.gameObject.SetActive(true);
            Pose(0f);
        }

        void Hide()
        {
            _mode = Mode.Hidden;
            _alpha = 0f;
            _visual.gameObject.SetActive(false);
        }

        void SetAlpha(float alpha)
        {
            _alpha = Mathf.Clamp01(alpha);
            _block.SetColor(BaseColorId, _color);
            _block.SetFloat(AlphaId, _alpha);
            foreach (Renderer ghostRenderer in _renderers)
            {
                ghostRenderer.SetPropertyBlock(_block);
            }
        }

        static string PathFrom(Transform root, Transform part)
        {
            string path = part.name;
            for (Transform current = part.parent; current != root; current = current.parent)
            {
                path = current.name + "/" + path;
            }

            return path;
        }
    }
}
