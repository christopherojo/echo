using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Echo.Bosses
{
    /// <summary>
    /// The double that can be struck: poses the guard's model as the <see cref="DoubleBrain"/> says and takes the blades. Eyes, cracks and
    /// the broken ring round its feet shine in the colour of whoever's moves it has. While it is open the world loses hold of it: its picture
    /// tears (<see cref="DoubleGlitch"/>, N347); its back glows a little all the time. While it waits to parry its blade burns white and a fence of blades stands in front of it (<see cref="BladeFence"/>). A blow on its sword sends a ring along it, drives it back and loosens the
    /// light in the blade, until the sword is knocked aside. What it loses breaks out of it and stays gone.
    /// </summary>
    public sealed class DoubleBody : MonoBehaviour, IHittable
    {
        /// <summary>A piece that flew off and lies on the floor for a while.</summary>
        sealed class Loose
        {
            public Transform Body;
            public Mesh Mesh;
            public Vector3 Speed;
            public Vector3 Spin;
            public float Age;
            public float Lives;
        }

        [SerializeField] DoubleFigure _figure;
        [SerializeField] Collider _collider;

        [Header("Its light")]
        [Tooltip("Whatever shines in its player's colour.")]
        [SerializeField] Renderer[] _styled = new Renderer[0];
        [SerializeField] Renderer _heart;
        [SerializeField] int _heartSlot;

        [Tooltip("Where the light in its breast is, on its bones.")]
        [SerializeField] Transform _breast;

        [Tooltip("The cracks in its blade, from the grip to the tip.")]
        [SerializeField] Renderer[] _blade = new Renderer[0];
        [SerializeField] Transform _ring;

        [Header("What breaks out of it")]
        [Tooltip("One for each blow it doesn't know, in this order.")]
        [SerializeField] Renderer[] _small = new Renderer[0];

        [Tooltip("Gone from the second part on, and from the third.")]
        [SerializeField] Renderer[] _second = new Renderer[0];
        [SerializeField] Renderer[] _third = new Renderer[0];

        [Header("Its end")]
        [SerializeField] Renderer[] _mask = new Renderer[0];

        [Tooltip("What isn't cloak: all of it is gone when the cloak sinks down.")]
        [SerializeField] Renderer[] _limbs = new Renderer[0];
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        /// <summary>How strongly its breast shines.</summary>
        const float Covered = 0.3f;

        /// <summary>Slices of its picture for each metre, when it tears.</summary>
        const float Slices = 9f;
        const float StyleStrength = 2.6f, Gravity = 14f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), StrengthId = Shader.PropertyToID("_Strength"), TornId = Shader.PropertyToID("_Torn");
        static readonly Color Violet = new Color(0.62f, 0.4f, 1f), Pale = new Color(0.93f, 0.9f, 1f), Inside = new Color(0.8f, 0.62f, 1f);

        /// <summary>The number over a blow that its sword has taken most of.</summary>
        static readonly Color Dull = new Color(0.72f, 0.7f, 0.8f);

        readonly List<Loose> _loose = new List<Loose>();
        DoubleBrain _brain;
        DoubleConfig _config;
        Func<int, Color> _colorOf;
        Func<int, Vector3> _whereIs;
        IReadOnlyList<PlayerController> _players;
        BossHitZones _zones;
        BossHitZones.Zone _open, _back;
        HitReel _reel;
        StarFlash _glint, _ember;
        BladeFence _fence;
        DoubleAct _did;
        readonly DoubleGlitch _glitch = new DoubleGlitch(DoublePoses.Before.Length);
        Renderer[] _all;
        Vector3 _rest;
        bool _torn;
        DoublePose? _posed;
        MaterialPropertyBlock _block;
        Color _old = Violet, _new = Violet;
        float _floor;
        float _turned = 1f;
        float _beat;
        float _waits;
        float _burst;
        int _lost;
        int _part = 1;

        public DoubleFigure Figure => _figure;

        /// <summary>How its picture tears, and the pose it has now; null while it walks.</summary>
        public DoubleGlitch Glitch => _glitch;
        public DoublePose? Posed => _posed;

        /// <summary>For whoever shows the slices that are missing from it.</summary>
        public Vector4 Missing => new Vector4(_glitch.Torn, _glitch.Seed, Slices, 1f);
        public Vector3 Heart => _breast.position;
        public Transform Breast => _breast;

        /// <summary>What the players' echoes leave on it. Set by the fight.</summary>
        public BossStrain Strain { private get; set; }

        /// <summary>The blades that stand in front of it while it waits to parry.</summary>
        public BladeFence Fence => _fence;

        /// <summary>The colour it shines in; while it turns its sword over, the one that is coming.</summary>
        public Color Color => _new;

        /// <summary>For tests: blows on its sword, blows that got in, and those that broke something out.</summary>
        public int Rings { get; private set; }
        public int Cuts { get; private set; }
        public int PiecesOut { get; private set; }

        /// <summary>Which part of its blade already shines in the new colour (0 to 1).</summary>
        public float Turned => _turned;

        public void Wake(DoubleBrain brain, DoubleConfig config, Func<int, Color> colorOf, Func<int, Vector3> whereIs, IReadOnlyList<PlayerController> players, float floor)
        {
            _brain = brain;
            _config = config;
            _colorOf = colorOf;
            _whereIs = whereIs;
            _players = players;
            _floor = floor;
            if (_reel == null)
            {
                _reel = new HitReel(_figure.Model, white: 0.55f);
                _glint = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
                _ember = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Ember);
                _fence = BladeFence.Create(transform.parent, _glintMaterial);
                _block = new MaterialPropertyBlock();
                _zones = BossHitZones.Create(transform, _figure.Model, _debrisMaterial, Inside);
                _all = _figure.Model.GetComponentsInChildren<Renderer>(true);
                _rest = _figure.Model.transform.localPosition;

                // No light gets out of its breast: a star there would look like a blow to come (N347). That it is open shows in its picture.
                _open = _zones.Plate("breast", "spine_03", new Vector3(0f, 1.34f, 0.12f));
                _back = _zones.Weak("back", "spine_03", new Vector3(0f, 1.3f, -0.16f), 0.5f);
            }

            MakeWhole();
        }

        /// <summary>Visible, or not here.</summary>
        public void Show(bool here)
        {
            _figure.Model.SetActive(here);
            _ring.gameObject.SetActive(here);
            if (!here)
            {
                _collider.enabled = false;
                _glint.Hide();
                _ember.Hide();
                _fence.Hide();
            }
        }

        // ---- Swords ---------------------------------------------------------------------------------------------------------

        /// <summary>In the air and in a roll a blade goes right past it, and may still meet it a moment later.</summary>
        public bool IsHitBy(in HitInfo hit) => _brain != null && _brain.CanBeReached;

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_brain == null || hit.AttackerIndex < 0 || hit.AttackerIndex >= MoveLedger.Players || !MoveLedger.TryName(hit, out GuardMove move))
            {
                return false;
            }

            Vector3 where = _whereIs(hit.AttackerIndex);
            Vector2 from = hit.IsEcho ? _brain.Body.At - new Vector2(hit.Direction.x, hit.Direction.z) * 1.4f : new Vector2(where.x, where.z);
            float before = _brain.Health;
            bool bare = _brain.IsOpen;
            DoubleWound wound = _brain.Strike(hit.AttackerIndex, move, Mathf.Max(0, hit.StepIndex), hit.Damage, from, hit.IsHeavy, hit.HitStop, Time.time, hit.IsEcho);
            Color color = _colorOf(hit.AttackerIndex);
            Vector3 at = transform.position + Vector3.up * 1.15f - hit.Direction * 0.45f;
            if (wound.Taken == DoubleTaken.Missed)
            {
                return false;
            }

            Strain.Strike(hit);
            float damage = before - _brain.Health;
            bool onTheSword = wound.Taken == DoubleTaken.Guarded || wound.Taken == DoubleTaken.BrokeGuard || wound.Taken == DoubleTaken.Answered;
            StageStats.Current?.RecordDamageDone(hit.AttackerIndex, damage, _brain.IsDown);
            FloatingText.Spawn(at + Vector3.up * 1.1f, Mathf.Max(1, Mathf.RoundToInt(damage)).ToString(), onTheSword ? Dull : hit.DisplayColor);
            if (onTheSword)
            {
                // The clang of its sword, and under it what got through: a few chips fly.
                Rings++;
                bool answered = wound.Taken == DoubleTaken.Answered;
                SoundPlayer.PlayCue(lib => answered ? lib.Parry : lib.Shield, volume: 0.8f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: at);
                SwordSounds.Hit(hit, at, 0.4f);
                _zones.Ring(at, hit.Direction);
                ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up * 0.6f, answered ? color : Violet, Pale, answered ? 14 : 4, 4.5f, 0.1f);
                return answered || wound.Taken == DoubleTaken.BrokeGuard;
            }

            Cuts++;
            _reel.Hit(hit.HitStop);
            bool known = wound.Read == BlowRead.Known;
            SwordSounds.Hit(hit, at, known ? 0.8f : 1f);
            ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up * 0.6f, Violet, Pale, (bare ? 16 : 7) + (wound.Read == BlowRead.Unknown ? 10 : 0), bare ? 6.5f : 4.5f, bare ? 0.16f : 0.12f);
            if (known)
            {
                // It knew this one, and turns a little of it aside.
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.35f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: at);
                Sparks(at, color, 8, 5f);
            }

            if (bare && hit.IsHeavy)
            {
                CameraShake.Add(0.14f);
            }

            return wound.Taken == DoubleTaken.BrokeCharge;
        }

        void Sparks(Vector3 at, Color color, int count, float speed) =>
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up + Random.insideUnitSphere * 0.5f, color, Color.white, count, speed, 0.1f);

        // ---- Pieces ---------------------------------------------------------------------------------------------------------

        /// <summary>Everything back in its place.</summary>
        public void MakeWhole()
        {
            foreach (Renderer[] group in new[] { _small, _second, _third, _mask, _limbs })
            {
                foreach (Renderer one in group)
                {
                    one.enabled = true;
                }
            }

            foreach (Loose one in _loose)
            {
                Destroy(one.Body.gameObject);
                Destroy(one.Mesh);
            }

            _loose.Clear();
            _figure.transform.localScale = Vector3.one;
            _reel.Clear();
            _lost = PiecesOut = 0;
            _part = 1;
            _waits = 0f;
            _turned = 1f;
            Tear(0f, false);
        }

        /// <summary>Breaks out what is missing by now.</summary>
        void Break()
        {
            while (_lost < _brain.PiecesLost)
            {
                if (_lost < _small.Length && _small[_lost].enabled)
                {
                    Shed(_small[_lost], 3.4f);
                    PiecesOut++;
                    SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.8f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: Heart);
                }

                _lost++;
            }

            while (_part < _brain.Part)
            {
                _part++;
                foreach (Renderer one in _part == 2 ? _second : _third)
                {
                    PiecesOut += one.enabled ? 1 : 0;
                    Shed(one, 4.6f);
                }

                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.9f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: Heart);
                ShardBurst.Spawn(_debrisMaterial, Heart, Vector3.up, Violet, Pale, 34, 7f, 0.2f);
            }
        }

        /// <summary>A piece leaves it for good. What can be seen of it flies off, falls and lies there for a while.</summary>
        void Shed(Renderer piece, float speed, float lives = 2.6f)
        {
            if (!piece.enabled)
            {
                return;
            }

            piece.enabled = false;
            Transform from = piece.transform;
            Mesh mesh, baked = null;
            if (piece is SkinnedMeshRenderer skin)
            {
                mesh = baked = new Mesh { name = piece.name };
                skin.BakeMesh(mesh, useScale: true);
            }
            else
            {
                mesh = piece.GetComponent<MeshFilter>().sharedMesh;
            }

            // It tumbles about its own middle.
            Transform body = new GameObject("Broken " + piece.name).transform;
            var shape = new GameObject("Shape", typeof(MeshFilter), typeof(MeshRenderer));
            shape.GetComponent<MeshFilter>().sharedMesh = mesh;
            shape.GetComponent<MeshRenderer>().sharedMaterials = piece.sharedMaterials;
            shape.transform.SetParent(from, false);
            Vector3 scale = from.lossyScale;
            shape.transform.localScale = baked != null ? new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z) : Vector3.one;
            body.position = shape.transform.TransformPoint(mesh.bounds.center);
            shape.transform.SetParent(body, true);
            Vector3 way = body.position - (transform.position + Vector3.up * 0.95f);
            way.y = Mathf.Max(0.2f, way.y);
            _loose.Add(new Loose
            {
                Body = body, Mesh = baked, Lives = lives,
                Speed = (way.normalized + Vector3.up * 0.8f + Random.insideUnitSphere * 0.35f) * speed,
                Spin = Random.insideUnitSphere * 420f,
            });
        }

        void Fall(float dt)
        {
            for (int i = _loose.Count - 1; i >= 0; i--)
            {
                Loose one = _loose[i];
                one.Age += dt;
                one.Speed += Vector3.down * (Gravity * dt);
                one.Body.position += one.Speed * dt;
                one.Body.Rotate(one.Spin * dt, Space.World);
                if (one.Body.position.y < _floor + 0.06f)
                {
                    one.Body.position = new Vector3(one.Body.position.x, _floor + 0.06f, one.Body.position.z);
                    one.Speed = new Vector3(one.Speed.x * 0.4f, Mathf.Abs(one.Speed.y) > 1.6f ? -one.Speed.y * 0.3f : 0f, one.Speed.z * 0.4f);
                    one.Spin *= 0.3f;
                }

                float left = one.Lives - one.Age;
                one.Body.localScale = Vector3.one * Mathf.Clamp01(left / 0.5f);
                if (left <= 0f)
                {
                    Destroy(one.Body.gameObject);
                    Destroy(one.Mesh);
                    _loose.RemoveAt(i);
                }
            }
        }

        // ---- Looks ----------------------------------------------------------------------------------------------------------

        /// <summary>In the fight: where and how the brain has it, after the brain's tick.</summary>
        public void Present(float dt)
        {
            DoubleFighter who = _brain.Body;
            _reel.Tick(dt);
            Break();
            Fall(dt);
            _figure.Stand(new Vector3(who.At.x, _floor + who.Height, who.At.y), who.Heading);
            bool wasTorn = _glitch.Pose >= 0;
            Tear(dt, _brain.IsOpen);
            _posed = DoublePoses.Of(who, _config);
            if (_glitch.Pose >= 0)
            {
                _posed = DoublePoses.Before[_glitch.Pose];
                _figure.Pose(_posed.Value, dt, fades: false);
            }
            else if (_posed is DoublePose pose)
            {
                _figure.Pose(pose, dt, fades: !wasTorn);
            }
            else
            {
                _figure.Go(who.Velocity.magnitude, dt);
            }

            if (who.Act == DoubleAct.Slip && _brain.CanBeReached)
            {
                _figure.Lean(who.SlipsTo - who.At, 24f * Mathf.Clamp01(who.Time / _config.LeanTime));
            }

            bool reached = _brain.CanBeReached;
            _collider.enabled = reached;
            _open.Kind = !reached ? (BodyZoneKind?)null : _brain.IsOpen ? BodyZoneKind.Open : BodyZoneKind.Shielded;
            _open.Wide = _brain.IsOpen;
            _back.Kind = reached ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _zones.Tick(_brain.Health / _brain.MaxHealth, _players);
            // It raises its sword before its face in the colour of whoever it gives something back to.
            bool quotes = who.Act == DoubleAct.Quote, turns = who.Act == DoubleAct.TurnOver || quotes;
            Color style = _colorOf(who.Style);
            if (quotes && _did != DoubleAct.Quote && _new == style)
            {
                _old = _new;
            }

            if (turns && _new != style)
            {
                (_old, _new, _turned) = (_new, style, 0f);
            }
            else if (!turns && _new != style)
            {
                (_old, _new) = (style, style);
            }

            _turned = turns ? Mathf.Clamp01(who.Time / ((quotes ? who.Lasts : _config.TurnOverTime) * 0.85f)) : 1f;
            _waits = Mathf.MoveTowards(_waits, who.Act == DoubleAct.Stance ? 1f : 0f, dt / 0.1f);
            if (who.Act == DoubleAct.Riposte && _did != DoubleAct.Riposte)
            {
                _fence.Fly();
            }

            _did = who.Act;
            bool guarded = who.Act == DoubleAct.Attack && who.Stroke.IsGuarded && who.Stroke.CanBeBroken;
            _fence.Tick(who.Act == DoubleAct.Stance || guarded, new Vector3(who.At.x, _floor, who.At.y), who.Heading, _colorOf(who.Style), dt);
            Light(dt, _brain.IsOpen, who.Act == DoubleAct.Attack && who.Stroke.CanBeBroken ? who.Stroke.Time / who.Stroke.Windup : 0f);
        }

        /// <summary>Slices of it are missing, and it has jumped a little to one side.</summary>
        void Tear(float dt, bool on)
        {
            _glitch.Tick(dt, on);
            _figure.Model.transform.localPosition = _rest + Vector3.right * _glitch.Jump;
            if (_glitch.Torn <= 0f && !_torn)
            {
                return;
            }

            _torn = _glitch.Torn > 0f;
            foreach (Renderer one in _all)
            {
                one.GetPropertyBlock(_block);
                _block.SetVector(TornId, new Vector4(_glitch.Torn, _glitch.Seed, Slices, 0f));
                one.SetPropertyBlock(_block);
            }
        }

        /// <summary>In a scene: its light alone, all in one colour.</summary>
        /// <param name="awake">0: dark. 1: as in the fight.</param>
        public void Glow(Color color, float awake, float dt)
        {
            (_old, _new) = (_turned >= 1f ? color : _old, color);
            Light(dt, open: false, 0f, awake);
        }

        /// <param name="charge">How far a charge has come that can still be broken (0 to 1).</param>
        void Light(float dt, bool open, float charge, float awake = 1f)
        {
            // The light runs along the blade; eyes, cracks and ring follow when it has reached the tip.
            Color body = _turned >= 1f ? _new : _old;
            _burst = Mathf.Max(0f, _burst - dt * 3f);
            if (_turned < 1f)
            {
                _burst = 1f;
            }

            float worn = _brain != null ? 1f - _brain.Health / _brain.MaxHealth : 0f, strain = _brain != null && _brain.IsFighting ? _brain.Strain : 0f;
            foreach (Renderer one in _styled)
            {
                Dye(one, body, StyleStrength * (1f + 0.45f * worn) * awake * (1f + (_turned >= 1f ? _burst * 0.6f : 0f)));
            }

            for (int i = 0; i < _blade.Length; i++)
            {
                float at = (i + 0.5f) / _blade.Length, edge = Mathf.Clamp01(1f - Mathf.Abs(at - _turned) * 5f) * (_turned < 1f ? 1f : 0f);
                // While it charges, white climbs up the blade: at the tip it is too late to break it.
                bool charged = at < charge * 1.2f;

                // Where blows have loosened it, its light flickers; when that reaches the tip the sword is knocked aside.
                float loose = at < strain && !charged ? 0.5f + 0.5f * Mathf.Sin(Time.time * 34f + i * 2.4f) : 0f;
                Color color = charged ? Color.Lerp(_new, Color.white, 0.8f) : Color.Lerp(at < _turned ? _new : _old, Color.white, 0.6f * loose);

                // While it waits to parry, all of its blade burns white, and a gleam runs along it again and again.
                float gleam = _waits * Mathf.Clamp01(1f - Mathf.Abs(at - Mathf.Repeat(Time.time * 2.2f, 1.3f)) * 4f);
                color = Color.Lerp(color, Color.white, 0.85f * _waits);
                Dye(_blade[i], color, (StyleStrength + edge * 2.4f + (charged ? 1.4f : 0f) + 1.8f * loose + 1.4f * _waits + 3f * gleam) * awake);
            }

            _ring.SetPositionAndRotation(new Vector3(transform.position.x, _floor + 0.045f, transform.position.z), Quaternion.Euler(0f, Time.time * -38f, 0f));
            _beat = (_beat + dt * (open ? 2.6f : 0.9f)) % 1f;
            float pulse = 0.5f + 0.5f * Mathf.Cos(_beat * Mathf.PI * 2f);
            _block.Clear();
            _block.SetFloat(StrengthId, Covered * (0.75f + 0.25f * pulse) * awake);
            _heart.SetPropertyBlock(_block, _heartSlot);
            _figure.Trail.Dye(_new, 1f);
            _figure.Trail.Follow(_figure.Grip, _figure.Tip, _brain != null && DoublePoses.Cuts(_brain.Body, _config));
        }

        void Dye(Renderer one, Color color, float strength)
        {
            one.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _block.SetFloat(StrengthId, strength);
            one.SetPropertyBlock(_block);
        }

        /// <summary>At its tip just before a blow: gold for one that can be parried, red for one that has to be dodged.</summary>
        public void Cue(float timeToBlow, float timeToHeavy)
        {
            ParryCue.Show(_glint, _figure.Tip, timeToBlow, _config.ParryCueTime, _figure.Grip);
            ParryCue.ShowHeavy(_ember, _figure.Tip, timeToHeavy);
        }

        /// <summary>The flash on its blade while it charges.</summary>
        public void Flash(bool last) => StarFlash.Spawn(_glintMaterial, _figure.Tip, last ? 1.15f : 0.7f, last ? 0.3f : 0.2f);

        // ---- Its end --------------------------------------------------------------------------------------------------------

        public void DropMask()
        {
            foreach (Renderer one in _mask)
            {
                Shed(one, 1.6f, 1.1f);
            }
        }

        /// <summary>What was in the cloak is gone.</summary>
        public void Vanish()
        {
            foreach (Renderer one in _limbs)
            {
                one.enabled = false;
            }

            _collider.enabled = false;
            _ring.gameObject.SetActive(false);
            _glint.Hide();
            _ember.Hide();
            _fence.Hide();
            ShardBurst.Spawn(_debrisMaterial, Heart, Vector3.up, Violet, Pale, 46, 5.5f, 0.18f);
        }

        /// <summary>The empty cloak sinks down.</summary>
        /// <param name="share">0 to 1.</param>
        public void Sink(float share)
        {
            float down = Mathf.SmoothStep(0f, 1f, share);
            _figure.transform.localScale = new Vector3(1f + 0.7f * down, Mathf.Lerp(1f, 0.16f, down), 1f + 0.7f * down);
        }

        void OnDestroy()
        {
            foreach (Loose one in _loose)
            {
                if (one.Body != null)
                {
                    Destroy(one.Body.gameObject);
                }

                Destroy(one.Mesh);
            }
        }
    }
}
