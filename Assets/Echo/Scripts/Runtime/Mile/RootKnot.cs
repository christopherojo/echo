using System;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using Echo.Training;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// A knot of roots with a green core across the way (<see cref="KnotState"/>). Every blow bends it, and it springs back; a blade that an echo
    /// has struck breaks it. The one on the course also gives way to enough ordinary blows, and grows again behind the runners.
    /// </summary>
    public sealed class RootKnot : LessonWay, IHittable
    {
        const float BentFor = 0.22f, PiecesFly = 1.1f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color Green = new Color(0.45f, 1f, 0.5f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TangledMileConfig _config;

        [Tooltip("The knot as it is, bent by a blow, and what is left at the sides.")]
        [SerializeField] GameObject _whole;
        [SerializeField] GameObject _bent;
        [SerializeField] GameObject _broken;
        [SerializeField] GameObject _heart;
        [SerializeField] Renderer _core;
        [SerializeField] Collider _solid;

        [Tooltip("Torn pieces that fly off; they lie switched off until then.")]
        [SerializeField] Transform[] _pieces = Array.Empty<Transform>();

        KnotState _state;
        MaterialPropertyBlock _block;
        Vector3[] _pieceRest;
        Quaternion[] _pieceTurn;
        float _bentLeft;
        float _sinceBroken = float.PositiveInfinity;

        public KnotState State => _state;
        public override Vector3 Place => transform.position;

        /// <summary>An echo keeps to its recorded path beside it, and it earns nothing.</summary>
        public bool IsFoe => false;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _state = new KnotState(IsOnCourse ? _config.CourseKnotTough : 0f, IsOnCourse ? _config.CourseKnotGrows : 0f);
            _pieceRest = Array.ConvertAll(_pieces, piece => piece.localPosition);
            _pieceTurn = Array.ConvertAll(_pieces, piece => piece.localRotation);
            Look();
            Fly();
        }

        public bool IsHitBy(in HitInfo hit) => !_state.IsBroken;

        public bool ReceiveHit(in HitInfo hit)
        {
            KnotBlow blow = _state.Strike(hit.StruckByEcho, hit.IsHeavy);
            switch (blow)
            {
                case KnotBlow.Bends:
                    _bentLeft = hit.IsHeavy ? BentFor * 1.6f : BentFor;
                    SoundPlayer.PlayCue(lib => lib.KnotHolds, volume: hit.IsHeavy ? 1f : 0.7f, worldPos: transform.position);
                    ShardBurst.Spawn(ShardBurst.DefaultMaterial, _core.transform.position, -hit.Direction + Vector3.up * 0.5f, Green, Color.white, hit.IsHeavy ? 8 : 4, 3f, 0.08f);
                    Look();
                    break;
                case KnotBlow.Breaks:
                    PracticeCheer.Show(_core.transform.position, hit.AttackerIndex, 3.2f, 1.1f);
                    Burst();
                    if (!IsOnCourse)
                    {
                        Open();
                    }

                    break;
            }

            return false;
        }

        /// <summary>A new race: it stands there again for everybody.</summary>
        public void GrowAgain()
        {
            _state.Grow();
            Look();
        }

        void Burst()
        {
            _sinceBroken = 0f;
            CameraShake.Add(0.35f);
            SoundPlayer.PlayCue(lib => lib.KnotBreaks, volume: 1f, worldPos: transform.position);
            ShardBurst.Spawn(ShardBurst.DefaultMaterial, _core.transform.position, transform.forward + Vector3.up, Green, Color.white, 30, 7f, 0.16f);
            Look();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _bentLeft -= dt;
            _sinceBroken += dt;
            if (_state.Tick(dt, IsOnCourse && PracticeNear.Anybody(_joinManager, transform.position, 1.9f)))
            {
                SoundPlayer.PlayCue(lib => lib.BudRustle, volume: 0.5f, worldPos: transform.position);
            }

            Look();
            Fly();
        }

        void Look()
        {
            bool bent = !_state.IsBroken && _bentLeft > 0f;
            Set(_whole, !_state.IsBroken && !bent);
            Set(_bent, bent);
            Set(_broken, _state.IsBroken);
            Set(_heart, !_state.IsBroken);
            _solid.enabled = !_state.IsBroken;
            _block.SetColor(ColorId, Green);
            _block.SetFloat(AlphaId, 0.75f + 0.2f * Mathf.Sin(Time.time * 3.4f));
            _core.SetPropertyBlock(_block);
        }

        static void Set(GameObject part, bool shows)
        {
            if (part.activeSelf != shows)
            {
                part.SetActive(shows);
            }
        }

        /// <summary>The pieces fly on over the way and are gone.</summary>
        void Fly()
        {
            float t = _sinceBroken / PiecesFly;
            for (int i = 0; i < _pieces.Length; i++)
            {
                Set(_pieces[i].gameObject, t < 1f);
                if (t >= 1f)
                {
                    continue;
                }

                float aside = (i - (_pieces.Length - 1) * 0.5f) * 1.5f, time = _sinceBroken;
                _pieces[i].localPosition = _pieceRest[i] + new Vector3(aside * time, (4.4f + i % 2) * time - 9f * time * time, (4.5f + 0.7f * i) * time);
                _pieces[i].localRotation = _pieceTurn[i] * Quaternion.Euler(360f * time, 210f * time * (i % 2 == 0 ? 1f : -1f), 0f);
                _pieces[i].localScale = Vector3.one * Mathf.Clamp01((1f - t) * 3f);
            }
        }

        protected override void OnOpened(bool atOnce)
        {
            if (!_state.IsBroken)
            {
                _state.Break();
                if (!atOnce)
                {
                    Burst();
                }
            }

            Look();
        }
    }
}
