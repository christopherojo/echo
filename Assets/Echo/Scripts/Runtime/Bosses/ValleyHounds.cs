using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The two Hounds of the Lost Valley as one fight: runs the <see cref="HoundsBrain"/>, hits through the players' normal defence,
    /// holds whoever is dragged along at the teeth, and throws up the dust. After the players' own movement, so that nobody trembles
    /// between the two.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class ValleyHounds : MonoBehaviour
    {
        /// <summary>In somebody's teeth: no walking, no striking. Attack shakes.</summary>
        sealed class Grip : ILoad
        {
            readonly Action<PlayerController> _shake;

            public Grip(Action<PlayerController> shake) => _shake = shake;
            public float SpeedShare => 0f;
            public void Use(PlayerController player, Vector2 way) => _shake(player);
        }

        [SerializeField] HoundsConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Dawn, then Dusk.")]
        [SerializeField] ValleyHound[] _hounds = new ValleyHound[0];

        [Header("The court (x, z)")]
        [SerializeField] Vector2 _middle;
        [SerializeField] float _radius = 17.5f;

        [Tooltip("The tops of the arches they leap in over.")]
        [SerializeField] Vector3[] _perches = new Vector3[0];

        [Tooltip("Under the pear tree, and the way they lie there (degrees).")]
        [SerializeField] Vector3 _home;
        [SerializeField] float _homeHeading;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] HoundsBar _bar;

        static readonly Color Dust = new Color(0.84f, 0.76f, 0.86f);
        static readonly Color DustShade = new Color(0.55f, 0.46f, 0.66f);

        /// <summary>Whoever is taken by the cloak is pulled to its teeth at most this fast (m/s).</summary>
        const float PullSpeed = 16f;

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly float[] _puff = new float[2];
        HoundsBrain _brain;
        DustCloud _dust;
        Grip _grip;
        PlayerController _held;
        float _floor;

        public HoundsBrain Brain => _brain;
        public HoundsConfig Config => _config;
        public ValleyHound this[int index] => _hounds[index];
        public Vector3 Middle => new Vector3(_middle.x, _floor, _middle.y);
        public Vector3 Home => _home;
        public float Radius => _radius;

        /// <summary>Players caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }
        public int[] HitsBy { get; } = new int[Enum.GetValues(typeof(HoundBlow)).Length];

        /// <summary>What happened in this frame.</summary>
        public event Action<HoundEvent> Happened;

        void Awake()
        {
            _floor = transform.position.y;
            _brain = new HoundsBrain(_config, _middle, _radius)
            {
                Perches = Array.ConvertAll(_perches, at => new Vector3(at.x, at.z, at.y - _floor)),
                Home = new Vector2(_home.x, _home.z),
                HomeHeading = _homeHeading,
            };
            _dust = new DustCloud(transform, _debrisMaterial, Dust, DustShade, 700);
            _grip = new Grip(player => _brain.Shake(IndexOf(player)));
            for (int i = 0; i < _hounds.Length; i++)
            {
                _hounds[i].Wake(_brain, i, _config);
            }

            _bar.Hide();
        }

        int IndexOf(PlayerController player)
        {
            for (int i = 0; i < _joinManager.Players.Count; i++)
            {
                if (_joinManager.Players[i] == player)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <param name="again">The party has been here before: no entrance.</param>
        public void Begin(bool again)
        {
            _brain.Together = _joinManager.Players.Count > 1;
            _brain.Begin(again);
        }

        /// <summary>After a wipe they lie in the court and wait.</summary>
        public void ResetFight()
        {
            LetGo();
            _brain.Reset(there: true);
            _bar.Hide();
            foreach (ValleyHound hound in _hounds)
            {
                hound.HideCue();
                hound.Present(0f);
            }
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            _targets.Clear();
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null)
                {
                    _targets.Add(new BossTarget(i, players[i].transform.position - Vector3.up * _floor, !players[i].IsDead));
                }
            }

            foreach (HoundHit hit in _brain.Tick(Time.deltaTime, _targets))
            {
                Strike(players[hit.Id], hit);
            }

            foreach (HoundEvent one in _brain.Events)
            {
                Show(one);
                Happened?.Invoke(one);
            }

            foreach (ValleyHound hound in _hounds)
            {
                hound.Present(Time.deltaTime);
                hound.Cue(_targets);
            }

            Hold(players);
            KeepClear(players);
            Stir(Time.deltaTime);
            ShowBar();
        }

        void Strike(PlayerController player, in HoundHit hit)
        {
            (float damage, float knockback) = hit.Blow switch
            {
                HoundBlow.Ring => (_config.HerdDamage, _config.HerdKnockback),
                HoundBlow.Landing => (_config.LandDamage, _config.LandKnockback),
                HoundBlow.Pounce => (_config.PounceDamage, _config.PounceKnockback),
                HoundBlow.Grab => (_config.GrabDamage, 0f),
                HoundBlow.Drag => (_config.TugDamage, 0f),
                HoundBlow.Fling => (_config.FlingDamage, _config.FlingKnockback),
                _ => (_config.BiteDamage, _config.BiteKnockback),
            };
            HitsDealt++;
            HitsBy[(int)hit.Blow]++;
            int dog = hit.Dog;
            bool held = hit.Blow == HoundBlow.Grab || hit.Blow == HoundBlow.Drag;
            bool parryable = hit.Blow == HoundBlow.Bite || hit.Blow == HoundBlow.Pounce || hit.Blow == HoundBlow.Grab;
            damage *= _brain.Together ? 1f : _config.AloneDamage;
            player.ReceiveHit(new IncomingHit(damage, new Vector3(hit.Push.x, 0f, hit.Push.y), knockback, parryable, parryable ? () => _brain.Parried(dog) : (Action)null, throws: !held));
        }

        /// <summary>Whoever is dragged along stays at its teeth, whatever they do.</summary>
        void Hold(IReadOnlyList<PlayerController> players)
        {
            if (_brain.Held < 0 || _brain.Held >= players.Count)
            {
                LetGo();
                return;
            }

            _held = players[_brain.Held];
            if (!ReferenceEquals(_held.Load, _grip))
            {
                _held.Take(_grip);
            }

            Vector3 to = Ground(_brain.Mouth(_brain.Holder)) - _held.transform.position;
            to.y = 0f;
            _held.Shove(Vector3.ClampMagnitude(to, PullSpeed * Time.deltaTime));
        }

        void LetGo()
        {
            if (_held != null)
            {
                _held.LetGo(_grip);
                _held = null;
            }
        }

        /// <summary>Nobody stands inside one while it is on the ground.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            for (int i = 0; i < _hounds.Length; i++)
            {
                Hound dog = _brain.Dog(i);
                if (!dog.Solid || dog.Height > 0.3f || dog.Act == HoundAct.Away || dog.Act == HoundAct.Charge || dog.Act == HoundAct.Bite)
                {
                    continue;
                }

                Vector2 ahead = dog.Forward;
                foreach (PlayerController player in players)
                {
                    if (player == null || player.IsDead || player == _held || player.transform.position.y > _floor + (dog.IsDown ? 0.7f : 1.4f))
                    {
                        continue;
                    }

                    Vector2 off = new Vector2(player.transform.position.x, player.transform.position.z) - dog.Position;
                    off -= ahead * Mathf.Clamp(Vector2.Dot(off, ahead), -_config.BodyBack, _config.BodyFront);
                    float inside = _config.BodyRadius + player.BodyRadius - off.magnitude;
                    if (inside > 0f)
                    {
                        Vector2 way = off.sqrMagnitude > 0.0004f ? off.normalized : dog.Right;
                        player.Shove(new Vector3(way.x, 0f, way.y) * Mathf.Min(inside, 10f * Time.deltaTime));
                    }
                }
            }
        }

        // ---- What they stir up ----------------------------------------------------------------------------------------------

        Vector3 Ground(Vector2 at) => new Vector3(at.x, _floor, at.y);

        void Show(in HoundEvent one)
        {
            Vector3 at = Ground(one.At);
            Hound dog = _brain.Dog(one.Dog);
            var ahead = new Vector3(dog.Forward.x, 0f, dog.Forward.y);
            Color light = _hounds[one.Dog].Light;
            float loud = dog.Solid ? 1f : 0.45f;
            switch (one.Kind)
            {
                case HoundEventKind.Growled:
                    SoundPlayer.PlayCue(lib => lib.ClawTell, volume: 0.75f * loud, pitchJitter: 0.05f, cooldown: 0.1f, worldPos: at);
                    break;
                case HoundEventKind.Started:
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.65f * loud, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    _dust.Fan(at, -ahead, 34f, 2.2f, 10, 0.4f);
                    break;
                case HoundEventKind.Snapped:
                    SoundPlayer.PlayCue(lib => lib.ClawSnap, volume: 0.8f * loud, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    break;
                case HoundEventKind.Leapt:
                    SoundPlayer.PlayCue(lib => lib.AirDrop, volume: 0.7f * loud, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    break;
                case HoundEventKind.Landed when dog.Solid:
                    SoundPlayer.PlayCue(lib => lib.HareLand, volume: 0.8f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    bool heavy = dog.Act == HoundAct.Vault || _brain.Figure == HoundsFigure.Arrive;
                    CameraShake.Add(heavy ? 0.4f : 0.18f);
                    _dust.Ring(at + ahead * (dog.Act == HoundAct.Pounce ? Hound.PounceAhead : 0f), heavy ? _config.LandRadius : _config.PounceRadius, heavy ? 30 : 16, heavy ? 0.5f : 0.36f);
                    break;
                case HoundEventKind.Skidded:
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.6f * loud, pitchJitter: 0.08f, cooldown: 0.05f, worldPos: at);
                    break;
                case HoundEventKind.Reeled:
                    SoundPlayer.PlayCue(lib => lib.ShellFlip, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    CameraShake.Add(0.2f);
                    break;
                case HoundEventKind.TookHold:
                    SoundPlayer.PlayCue(lib => lib.Hook, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    break;
                case HoundEventKind.LetGo:
                    SoundPlayer.PlayCue(lib => lib.Dissolve, volume: 0.5f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    break;
                case HoundEventKind.Fell:
                    SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.9f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: at);
                    CameraShake.Add(0.5f);
                    _dust.Ring(at, 1.8f, 26, 0.5f);
                    ShardBurst.Spawn(_debrisMaterial, _hounds[one.Dog].Heart, Vector3.up, light, Color.white, 26, 6f, 0.18f);
                    break;
                case HoundEventKind.Woke:
                    SoundPlayer.PlayCue(lib => lib.WakeReturn, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, _hounds[one.Dog].Heart, Vector3.up, Color.white, light, 20, 4f, 0.14f);
                    break;
                case HoundEventKind.Howled:
                    SoundPlayer.PlayCue(lib => lib.DistantCall, volume: 1f, pitchJitter: 0f, cooldown: 0.5f, worldPos: at, duckAmbience: true);
                    CameraShake.Add(0.35f);
                    break;
                case HoundEventKind.LightTurned:
                    SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.6f, pitchJitter: 0f, cooldown: 0.5f, worldPos: at);
                    break;
                case HoundEventKind.Won:
                    SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.9f, pitchJitter: 0f, cooldown: 0.5f, worldPos: at, duckAmbience: true);
                    break;
            }
        }

        void Stir(float dt)
        {
            for (int i = 0; i < _hounds.Length; i++)
            {
                Hound dog = _brain.Dog(i);
                _puff[i] += dt;
                bool runs = dog.Act == HoundAct.Go || dog.Act == HoundAct.Charge || dog.Act == HoundAct.Bite, slides = dog.Act == HoundAct.Skid || dog.Act == HoundAct.Reel;
                if (_puff[i] < 0.045f || dog.Speed < 4f || !dog.Solid || !runs && !slides)
                {
                    continue;
                }

                _puff[i] = 0f;
                Vector3 at = Ground(dog.Position);
                var way = new Vector3(dog.Forward.x, 0f, dog.Forward.y);
                Vector3 right = Vector3.Cross(Vector3.up, way);
                for (int n = 0; n < (slides ? 3 : 1); n++)
                {
                    Vector3 from = at + right * UnityEngine.Random.Range(-0.4f, 0.4f) + way * (slides ? 0.9f : -0.7f);
                    _dust.Throw(from, from + way * (slides ? UnityEngine.Random.Range(0.8f, 1.8f) : -UnityEngine.Random.Range(0.3f, 0.9f)) + Vector3.up * UnityEngine.Random.Range(0.2f, 0.6f), slides ? 0.42f : 0.3f, 0.5f);
                }
            }
        }

        void ShowBar()
        {
            bool fights = _brain.Figure != HoundsFigure.Away && _brain.Figure != HoundsFigure.Arrive && _brain.Figure != HoundsFigure.Lie && !_brain.IsWon;
            if (!fights)
            {
                if (_bar.IsShown)
                {
                    _bar.Hide();
                }

                return;
            }

            for (int i = 0; i < 2; i++)
            {
                Hound dog = _brain.Dog(i);
                _bar.Show(i, dog.IsDown ? _brain.Waking * _brain.WakesWith(dog) : dog.Share, dog.IsDown, dog.Solid);
            }
        }
    }
}
