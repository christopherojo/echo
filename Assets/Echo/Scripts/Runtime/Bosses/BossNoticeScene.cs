using System;
using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Capital;
using Echo.Player;
using Echo.Session;
using Unity.Cinemachine;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Bosses
{
    /// <summary>
    /// The first time a boss is met it notices the party: a look at it as it is when it is alone, until something of them reaches it; then
    /// one from behind it at them; then the fight's own view. A <see cref="ToldScene"/> holds the players and lends its camera, this one
    /// says where that camera stands. A cut lies between two pictures, never a swing round the boss.
    /// </summary>
    sealed class BossNoticeScene
    {
        /// <summary>Should nobody end it, it ends by itself so long after its time (s).</summary>
        const float Spare = 1f;

        /// <summary>The camera follows its head this gently (s), and stays so high above the ground (m) and so far from a wall (m).</summary>
        const float Follows = 0.15f, OffGround = 0.4f, OffWall = 0.25f;

        /// <summary>What it hears comes from so far before it, on the party's side (m).</summary>
        const float HeardFrom = 4f;

        /// <summary>The party's lights are in its eye for so long (s).</summary>
        const float GlintTime = 0.7f;

        /// <summary>Their steps come nearer: so long before it notices them (s), and so loud.</summary>
        static readonly Vector2[] Steps = { new Vector2(0.8f, 0.4f), new Vector2(0.4f, 0.6f), new Vector2(0f, 0.95f) };

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly RaycastHit[] Hits = new RaycastHit[24];
        static Material _light;

        readonly BossNotice _notice;
        readonly PlayerJoinManager _party;
        readonly Transform _boss;
        readonly Transform _head;
        readonly IBossNotice _own;
        readonly List<Vector3> _feet = new List<Vector3>();
        readonly List<Transform> _glints = new List<Transform>();
        readonly ToldScene _scene;
        readonly CinemachineCamera _camera;
        readonly CinemachineVirtualCameraBase _fight;
        readonly CinemachineVirtualCameraBase.StandbyUpdateMode _usual;

        /// <summary>The told scene looks at this every frame, so changing it moves its camera.</summary>
        readonly ToldScene.Shot[] _shot = new ToldScene.Shot[1];

        Action _begin;
        NoticeShot _shown;
        Vector3 _place, _eye, _eyeSpeed, _middle, _toParty, _ahead;

        public BossNoticeState State { get; }

        /// <param name="begin">Begins the fight.</param>
        public BossNoticeScene(Transform host, PlayerJoinManager party, Transform boss, BossNotice notice, Action begin)
        {
            _party = party;
            _boss = boss;
            _notice = notice;
            _begin = begin;
            _own = boss.GetComponent<IBossNotice>();
            State = new BossNoticeState(notice, _own != null ? _own.NoticesAt : 0f);
            _head = string.IsNullOrEmpty(notice.Bone) ? null : Find(boss, notice.Bone);

            Count();
            _place = boss.position + Quaternion.Euler(0f, boss.eulerAngles.y, 0f) * new Vector3(notice.Place.x, 0f, notice.Place.z);
            _place.y = _middle.y + notice.Place.y;

            SharedCameraRig rig = Object.FindAnyObjectByType<SharedCameraRig>();
            _fight = rig != null ? rig.GetComponent<CinemachineVirtualCameraBase>() : null;
            if (_fight != null)
            {
                // It isn't in the picture now, but has to be where it belongs at the cut.
                _usual = _fight.StandbyUpdate;
                _fight.StandbyUpdate = CinemachineVirtualCameraBase.StandbyUpdateMode.Always;
            }

            _scene = ToldScene.Create("Boss Notices", host, party);
            _camera = _scene.GetComponent<CinemachineCamera>();
            Cut();
            Look(0f);
            _scene.Begin(State.Back + Spare, _shot);
            if (_shown == NoticeShot.Over && Camera.main != null && Camera.main.TryGetComponent(out CinemachineBrain brain))
            {
                // From behind it at once: a flight there would swing round the whole ground.
                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            }

            Happen();
        }

        /// <param name="blow">Somebody strikes: once they can, that is worth more than a name.</param>
        public void Tick(float dt, bool blow)
        {
            State.Tick(dt);
            if (_scene.WasSkipped)
            {
                State.Skip();
            }

            Happen();
            Shine();
            if (State.Shot != NoticeShot.Fight)
            {
                Count();
                if (_shown != State.Shot)
                {
                    Cut();
                }

                Look(dt);
                return;
            }

            _scene.End();
            GoHome();
            if (blow && State.IsFree)
            {
                State.Finish();
            }
        }

        /// <summary>There is no fight any more.</summary>
        public void Stop()
        {
            _begin = null;
            _scene.End();
        }

        /// <summary>Leaves everything as it was.</summary>
        public void Leave()
        {
            if (_fight != null)
            {
                _fight.StandbyUpdate = _usual;
            }

            foreach (Transform glint in _glints)
            {
                if (glint != null)
                {
                    Object.Destroy(glint.gameObject);
                }
            }

            _glints.Clear();

            // While it still holds the players it has to let go of them itself.
            if (_scene != null && !_scene.Holds)
            {
                Object.Destroy(_scene.gameObject);
            }
        }

        // ---- What happens ---------------------------------------------------------------------------------------------------

        void Happen()
        {
            if (!State.WasSkipped)
            {
                Sound();
            }

            if (State.Passes(State.Notices))
            {
                _own?.Notice(_middle);
                if (!State.WasSkipped)
                {
                    Mirror();
                }
            }

            if (State.Passes(State.Wakes))
            {
                Action begin = _begin;
                _begin = null;
                begin?.Invoke();
            }
        }

        void Sound()
        {
            Vector3 at = _eye + _toParty * HeardFrom;
            if (_notice.Hears == PartySound.RollingStone)
            {
                if (State.Passes(State.Notices - Steps[1].x))
                {
                    BossSounds.Do(lib => lib.StoneSkid, at, 0.8f);
                }

                if (State.Passes(State.Notices))
                {
                    BossSounds.Do(lib => lib.StoneStep(2), at);
                }
            }
            else if (_notice.Hears != PartySound.None)
            {
                for (int i = 0; i < Steps.Length; i++)
                {
                    if (State.Passes(State.Notices - Steps[i].x))
                    {
                        int step = i;
                        BossSounds.Do(
                            lib => _notice.Hears == PartySound.StepsInWater ? lib.ShallowsStep(step) : _notice.Hears == PartySound.StepsOnWood ? lib.DeckStep(step) : lib.StoneStep(step),
                            at, Steps[i].y);
                    }
                }
            }

            if (State.Passes(State.Over))
            {
                // The same for all of them: it has seen you.
                BossSounds.Do(lib => lib.BossSeesYou, _eye);
            }
        }

        // ---- The camera -----------------------------------------------------------------------------------------------------

        /// <summary>Another picture. Its sides are settled now, so that a boss that turns or walks doesn't swing the camera round.</summary>
        void Cut()
        {
            _shown = State.Shot;
            _eye = Face();
            _eyeSpeed = Vector3.zero;
            _toParty = BossNoticeView.Flat(_middle - _eye, BossNoticeView.Flat(_boss.forward, Vector3.back));
            _ahead = _notice.ByParty ? _toParty : BossNoticeView.Flat(_boss.forward, _toParty);
        }

        void Look(float dt)
        {
            if (dt > 0f)
            {
                _eye = Vector3.SmoothDamp(_eye, Face(), ref _eyeSpeed, Follows, Mathf.Infinity, dt);
            }

            bool close = _shown == NoticeShot.Close;
            Vector3 from = Clear(_eye, close ? BossNoticeView.Close(_notice, _eye, _ahead, State.Share) : BossNoticeView.Over(_notice, _eye, _toParty, State.Share));
            from.y = Mathf.Max(from.y, _middle.y + OffGround);
            Vector3 aim = close ? _eye : _middle + Vector3.up;
            float wide = close ? _notice.Wide : BossNoticeView.Fit(from, aim, _feet, _notice.WideBehind, (float)Screen.width / Mathf.Max(1, Screen.height));
            _shot[0] = new ToldScene.Shot(0f, from, aim, wide);
        }

        /// <summary>
        /// The told camera takes the place of the fight's, so that its way home is no way at all: a cut, where a flight would lead round the
        /// boss, or through it.
        /// </summary>
        void GoHome()
        {
            if (_fight == null || !_scene.Holds)
            {
                return;
            }

            CameraState state = _fight.State;
            _scene.transform.SetPositionAndRotation(state.GetFinalPosition(), state.GetFinalOrientation());
            LensSettings lens = _camera.Lens;
            lens.FieldOfView = state.Lens.FieldOfView;
            _camera.Lens = lens;
        }

        Vector3 Face()
        {
            if (_head == null || (_notice.Hidden && State.Shot == NoticeShot.Close))
            {
                return _place;
            }

            Transform eye = _own?.Eye;
            return eye != null ? eye.position : _head.position;
        }

        /// <summary>The highest one of that name: what is mirrored in the water has the same bones, below it.</summary>
        static Transform Find(Transform boss, string bone)
        {
            Transform found = null;
            foreach (Transform one in boss.GetComponentsInChildren<Transform>(true))
            {
                if (one.name == bone && (found == null || one.position.y > found.position.y))
                {
                    found = one;
                }
            }

            return found;
        }

        /// <summary>Where the party stands. Whoever is down counts only if nobody is left.</summary>
        void Count()
        {
            _feet.Clear();
            for (int pass = 0; pass < 2 && _feet.Count == 0; pass++)
            {
                foreach (PlayerController player in _party.Players)
                {
                    if (player != null && (pass > 0 || !player.IsDead))
                    {
                        _feet.Add(player.transform.position);
                    }
                }
            }

            if (_feet.Count == 0)
            {
                return;
            }

            Vector3 sum = Vector3.zero;
            foreach (Vector3 foot in _feet)
            {
                sum += foot;
            }

            _middle = sum / _feet.Count;
        }

        /// <summary>Nothing of the stage stands between the camera and the face: it stays before a wall.</summary>
        Vector3 Clear(Vector3 eye, Vector3 from)
        {
            Vector3 way = from - eye;
            float far = way.magnitude, near = far;
            int hits = Physics.SphereCastNonAlloc(eye, OffWall, way / far, Hits, far, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                // At 0 it began inside of it: that is the boss itself, or what it lies on.
                if (Hits[i].distance > 0f && Hits[i].distance < near && !IsSomebody(Hits[i].collider))
                {
                    near = Hits[i].distance;
                }
            }

            return eye + way * (near / far);
        }

        bool IsSomebody(Collider one) => one.transform.IsChildOf(_boss) || one.GetComponentInParent<PlayerController>() != null;

        // ---- The party's lights in its eye ----------------------------------------------------------------------------------

        /// <summary>One small light for each of them, in their own colour.</summary>
        void Mirror()
        {
            Transform eye = _own?.Eye;
            if (eye == null || _notice.Glint <= 0f)
            {
                return;
            }

            if (_light == null)
            {
                _light = new Material(Shader.Find("Echo/Glow")) { name = "Lights in an Eye", hideFlags = HideFlags.DontSave };
            }

            foreach (PlayerController player in _party.Players)
            {
                if (player == null)
                {
                    continue;
                }

                GameObject glint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                glint.name = "Light in Its Eye";
                Object.Destroy(glint.GetComponent<Collider>());
                glint.transform.localScale = Vector3.zero;
                var look = glint.GetComponent<MeshRenderer>();
                look.sharedMaterial = _light;
                look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var color = new MaterialPropertyBlock();
                color.SetColor(BaseColorId, player.Color);
                look.SetPropertyBlock(color);
                _glints.Add(glint.transform);
            }
        }

        void Shine()
        {
            Transform eye = _own?.Eye;
            float share = (State.Elapsed - State.Notices) / GlintTime;
            float size = eye != null && share < 1f && State.Shot == NoticeShot.Close ? _notice.Glint * Mathf.Sin(Mathf.PI * share) : 0f;
            for (int i = 0; i < _glints.Count; i++)
            {
                _glints[i].localScale = Vector3.one * (size * 2f);
                if (size > 0f)
                {
                    Vector3 across = _scene.transform.right * ((i - (_glints.Count - 1) * 0.5f) * _notice.Glint * 2.4f);
                    _glints[i].position = eye.position - _scene.transform.forward * _notice.Glint + across;
                }
            }
        }
    }
}
