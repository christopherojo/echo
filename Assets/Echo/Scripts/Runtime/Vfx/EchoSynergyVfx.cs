using Echo.Audio;
using Echo.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Vfx
{
    /// <summary>
    /// Renders luminous cyan-gold jagged energy arcs when two distinct attackers (Player 1 + Player 2, or a player +
    /// their planted echo) strike the same foe within the 1.2 s crossfire window. Uses a fixed pool of lightweight
    /// <see cref="LineRenderer"/>s, a spark burst, and a subtle harmonic chime with zero text popups.
    /// </summary>
    public sealed class EchoSynergyVfx : MonoBehaviour
    {
        public const float ArcDuration = 0.28f;
        const int HalfSegments = 8;
        const int PointCount = HalfSegments * 2 + 1;
        const int PoolSize = 4;

        static readonly Color CyanCore = new Color(0.22f, 0.96f, 1f, 1f);
        static readonly Color WhiteGold = new Color(1f, 0.94f, 0.56f, 1f);
        static readonly Color WarmGold = new Color(1f, 0.78f, 0.22f, 1f);

        static EchoSynergyVfx _current;

        sealed class ArcSlot
        {
            public LineRenderer Line;
            public Vector3 Start;
            public Vector3 Mid;
            public Vector3 End;
            public float Timer;
            public float Seed;
        }

        readonly EchoSynergyState _state = new EchoSynergyState();
        readonly Gradient _gradient = new Gradient();
        readonly GradientColorKey[] _colorKeys = new GradientColorKey[3];
        readonly GradientAlphaKey[] _alphaKeys = new GradientAlphaKey[4];

        ArcSlot[] _slots;
        Material _material;
        int _nextSlot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _current = null;
        }

        /// <summary>Ensures a scene host carries <see cref="EchoSynergyVfx"/>.</summary>
        public static EchoSynergyVfx Attach(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            if (!host.TryGetComponent(out EchoSynergyVfx vfx))
            {
                vfx = host.AddComponent<EchoSynergyVfx>();
            }

            _current = vfx;
            return vfx;
        }

        /// <summary>Records a foe hit from a player or planted echo and plays the crossfire arc if synergy triggers.</summary>
        public static void NotifyHit(IHittable target, Vector3 targetPosition, int playerIndex, bool isEcho, Vector3 attackerPosition)
        {
            if (!Application.isPlaying || target == null || !target.IsFoe || playerIndex < 0)
            {
                return;
            }

            int attackerId = EchoSynergyState.MakeAttackerId(playerIndex, isEcho);
            int targetId = target is Component component && component != null
                ? component.gameObject.GetInstanceID()
                : target.GetHashCode();

            EchoSynergyVfx vfx = EnsureCurrent();
            if (vfx != null)
            {
                vfx.HandleHit(targetId, attackerId, attackerPosition, targetPosition);
            }
        }

        static EchoSynergyVfx EnsureCurrent()
        {
            if (_current != null)
            {
                return _current;
            }

            var host = new GameObject("Echo Synergy VFX");
            return host.AddComponent<EchoSynergyVfx>();
        }

        void Awake()
        {
            Shader shader = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Color");
            _material = new Material(shader) { name = "EchoSynergyArc", color = Color.white, hideFlags = HideFlags.DontSave };

            _slots = new ArcSlot[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var obj = new GameObject($"Synergy Arc {i + 1}");
                obj.transform.SetParent(transform, false);
                var line = obj.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.loop = false;
                line.positionCount = PointCount;
                line.sharedMaterial = _material;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.alignment = LineAlignment.View;
                line.numCapVertices = 2;
                line.enabled = false;
                _slots[i] = new ArcSlot { Line = line };
            }

            _colorKeys[0] = new GradientColorKey(CyanCore, 0f);
            _colorKeys[1] = new GradientColorKey(WhiteGold, 0.5f);
            _colorKeys[2] = new GradientColorKey(WarmGold, 1f);

            _current = this;
        }

        void HandleHit(int targetId, int attackerId, Vector3 attackerPosition, Vector3 targetPosition)
        {
            if (!_state.RegisterHit(targetId, attackerId, attackerPosition, targetPosition, Time.time, out EchoSynergyState.Trigger trigger))
            {
                return;
            }

            SpawnArc(trigger);
            Material shardMat = ShardBurst.DefaultMaterial;
            if (shardMat != null)
            {
                ShardBurst.Spawn(shardMat, trigger.TargetPosition, Vector3.up, CyanCore, WarmGold, 14, 5.8f, 0.11f);
            }

            SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.45f, pitchJitter: 0.04f, cooldown: 0.12f, worldPos: trigger.TargetPosition);
        }

        void SpawnArc(in EchoSynergyState.Trigger trigger)
        {
            if (_slots == null || _slots.Length == 0)
            {
                return;
            }

            ArcSlot slot = _slots[_nextSlot % _slots.Length];
            _nextSlot++;
            slot.Start = trigger.FirstAttackerPosition;
            slot.Mid = trigger.TargetPosition;
            slot.End = trigger.SecondAttackerPosition;
            slot.Timer = ArcDuration;
            slot.Seed = Random.Range(0f, 100f);
            slot.Line.enabled = true;
            UpdateSlot(slot, 0f);
        }

        void Update()
        {
            if (_slots == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            for (int i = 0; i < _slots.Length; i++)
            {
                ArcSlot slot = _slots[i];
                if (slot.Timer <= 0f)
                {
                    continue;
                }

                slot.Timer -= deltaTime;
                if (slot.Timer <= 0f)
                {
                    slot.Timer = 0f;
                    slot.Line.enabled = false;
                    continue;
                }

                float progress = 1f - slot.Timer / ArcDuration;
                UpdateSlot(slot, progress);
            }
        }

        void UpdateSlot(ArcSlot slot, float progress)
        {
            // Bright snap on impact, then quick electric crackle decay.
            float fade = progress < 0.2f ? 1f : Mathf.Clamp01(1f - (progress - 0.2f) / 0.8f);
            fade *= fade;
            float width = Mathf.Lerp(0.20f, 0.02f, progress);
            slot.Line.startWidth = width * 0.7f;
            slot.Line.endWidth = width * 0.7f;

            _alphaKeys[0] = new GradientAlphaKey(fade * 0.55f, 0f);
            _alphaKeys[1] = new GradientAlphaKey(fade, 0.45f);
            _alphaKeys[2] = new GradientAlphaKey(fade, 0.55f);
            _alphaKeys[3] = new GradientAlphaKey(fade * 0.55f, 1f);
            _gradient.SetKeys(_colorKeys, _alphaKeys);
            slot.Line.colorGradient = _gradient;

            float flicker = slot.Seed + Mathf.Floor(progress * 10f) * 3.17f;
            WriteJaggedHalf(slot.Line, 0, slot.Start, slot.Mid, flicker, progress);
            WriteJaggedHalf(slot.Line, HalfSegments, slot.Mid, slot.End, flicker + 19.3f, progress);
        }

        static void WriteJaggedHalf(LineRenderer line, int startIndex, Vector3 from, Vector3 to, float seed, float progress)
        {
            Vector3 segment = to - from;
            float length = segment.magnitude;
            Vector3 forward = length > 1e-4f ? segment / length : Vector3.forward;
            Vector3 side = Vector3.Cross(forward, Vector3.up);
            if (side.sqrMagnitude < 1e-4f)
            {
                side = Vector3.right;
            }
            else
            {
                side.Normalize();
            }

            Vector3 up = Vector3.Cross(side, forward).normalized;
            float amplitude = Mathf.Clamp(length * 0.14f, 0.14f, 0.55f) * Mathf.Lerp(1.1f, 0.45f, progress);

            for (int i = 0; i <= HalfSegments; i++)
            {
                float t = i / (float)HalfSegments;
                Vector3 pos = Vector3.Lerp(from, to, t);
                if (i > 0 && i < HalfSegments)
                {
                    float envelope = Mathf.Sin(t * Mathf.PI);
                    float jitterSide = (Mathf.PerlinNoise(seed + i * 1.9f, 0.37f) - 0.5f) * 2f;
                    float jitterUp = (Mathf.PerlinNoise(0.71f, seed + i * 2.3f) - 0.5f) * 2f;
                    pos += side * (jitterSide * amplitude * envelope) + up * ((jitterUp * 0.65f + 0.35f) * amplitude * envelope);
                }

                line.SetPosition(startIndex + i, pos);
            }
        }

        void OnDestroy()
        {
            if (_current == this)
            {
                _current = null;
            }

            if (_material != null)
            {
                Destroy(_material);
            }
        }
    }
}
