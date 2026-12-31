using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Training
{
    /// <summary>
    /// Bows on posts that shoot along a lane in a beat, at chest height (<see cref="VolleyLane"/>): one rolls under the arrows, jumps
    /// high over them or parries them. The strings go back before they fly. They rest while nobody is in the lane or right beside it,
    /// and whoever has gone away hears nothing of the last ones (N405).
    /// </summary>
    public sealed class ArrowLane : MonoBehaviour
    {
        /// <summary>The string going back is quieter than the arrows leaving it.</summary>
        const float DrawShare = 0.6f;

        const float Radius = 0.4f, ArrowLength = 0.98f, Pull = 0.5f, StreakLength = 1.7f;

        /// <summary>Where the string is tied on, seen from the bow's grip.</summary>
        static readonly Vector3 Tip = new Vector3(0f, 0.74f, -0.17f);
        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color Light = new Color(1f, 0.84f, 0.5f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;

        [Tooltip("The bows' x and the x where the arrows end. The lane's ground and its middle are where this stands.")]
        [SerializeField] float _fromX;
        [SerializeField] float _toX;

        [Tooltip("How wide the lane is (m).")]
        [SerializeField] float _depth = 2.6f;

        [Tooltip("It belongs to the course: another beat.")]
        [SerializeField] bool _onCourse;

        [Tooltip("One bow beside the other, pointing along Z; the arrow on each string and the one it has in the air.")]
        [SerializeField] Transform[] _bows = new Transform[0];
        [SerializeField] Transform[] _nocked = new Transform[0];
        [SerializeField] Transform[] _flying = new Transform[0];

        [Tooltip("Only where it counts.")]
        [SerializeField] StreakRack _rack;
        [SerializeField] Material _glint;

        readonly HashSet<PlayerController> _met = new HashSet<PlayerController>();
        LineRenderer[] _strings;
        LineRenderer[] _streaks;
        bool[] _spent;
        StarFlash _gleam;
        MaterialPropertyBlock _block;

        public VolleyLane Lane { get; private set; }
        public int HitsDealt { get; private set; }
        public StreakRack Rack => _rack;

        float Ground => transform.position.y;

        void Awake()
        {
            Lane = new VolleyLane(transform.position.z, _depth, _fromX, _toX, 0.6f);
            _gleam = StarFlash.Create(transform, _glint, StarHue.Gold);
            _block = new MaterialPropertyBlock();
            _spent = new bool[_bows.Length];
            _strings = new LineRenderer[_bows.Length];
            _streaks = new LineRenderer[_bows.Length];
            for (int i = 0; i < _bows.Length; i++)
            {
                _bows[i].rotation = Quaternion.LookRotation(new Vector3(Lane.Way, 0f, 0f));
                _strings[i] = Line(_bows[i], "String", 0.014f, 0.014f, 3, 0.9f);
                _streaks[i] = Line(transform, "Streak", 0.075f, 0f, 2, 0.6f);
            }

            Present();
        }

        LineRenderer Line(Transform owner, string label, float width, float endWidth, int points, float alpha)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(owner, false);
            line.sharedMaterial = HandLight.Glow;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.useWorldSpace = true;
            line.positionCount = points;
            line.startWidth = width;
            line.endWidth = endWidth;
            _block.SetColor(ColorId, Light);
            _block.SetFloat(AlphaId, alpha);
            line.SetPropertyBlock(_block);
            return line;
        }

        /// <summary>Somebody is in the lane, or right beside it.</summary>
        bool IsWanted()
        {
            float heed = _config.ArrowHeed, low = Mathf.Min(_fromX, _toX) - heed, high = Mathf.Max(_fromX, _toX) + heed;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead)
                {
                    Vector3 at = player.transform.position;
                    if (at.x > low && at.x < high && Mathf.Abs(at.y - Ground) < 3f && !Lane.IsClearOf(at, heed))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            bool wanted = IsWanted();
            if (wanted || Lane.Flying || Lane.Drawing > 0f)
            {
                float volume = wanted ? _config.ArrowVolume : 0f;
                bool rested = Lane.Drawing <= 0f;
                if (Lane.Tick(dt, _onCourse ? _config.CourseArrowRest : _config.ArrowRest, _config.ArrowDraw, _config.ArrowSpeed))
                {
                    _met.Clear();
                    Array.Clear(_spent, 0, _spent.Length);
                    SoundPlayer.PlayCue(lib => lib.BowLoose, volume: volume, pitchJitter: 0.05f, worldPos: Bow);
                }

                if (rested && Lane.Drawing > 0f)
                {
                    SoundPlayer.PlayCue(lib => lib.BowDraw, volume: volume * DrawShare, pitchJitter: 0.05f, worldPos: Bow);
                }

                Meet();
            }

            Present();
            Gleam();
        }

        Vector3 Bow => new Vector3(_fromX, Ground + _config.ArrowHeight, transform.position.z);

        /// <summary>Each player meets a flight once: it hits, or it has gone by.</summary>
        void Meet()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead || player.InputSource.Scripted != null)
                {
                    continue;
                }

                Vector3 at = player.transform.position;
                if (Mathf.Abs(at.y - Ground) > 3f || !Lane.Passes(at, Radius) || !_met.Add(player))
                {
                    continue;
                }

                int index = player.PlayerIndex;
                bool clear = player.IsRolling || at.y - Ground > _config.ArrowClear;
                if (!clear)
                {
                    var along = new Vector3(Lane.Way, 0f, 0f);
                    clear = PracticeHarm.Offer(player, _config.PracticeDamage, along, _config.PracticeKnockback);
                    Spend(at, clear);
                }

                HitsDealt += clear ? 0 : 1;
                if (_rack != null && clear)
                {
                    _rack.Right(index, at + Vector3.up * _config.ArrowHeight);
                }
                else if (_rack != null)
                {
                    _rack.Wrong(index);
                }
            }
        }

        /// <summary>The arrow nearest to this place breaks on whoever stands there.</summary>
        void Spend(Vector3 at, bool parried)
        {
            int nearest = -1;
            for (int i = 0; i < _bows.Length; i++)
            {
                if (!_spent[i] && (nearest < 0 || Mathf.Abs(_bows[i].position.z - at.z) < Mathf.Abs(_bows[nearest].position.z - at.z)))
                {
                    nearest = i;
                }
            }

            if (nearest >= 0)
            {
                _spent[nearest] = true;
            }

            ShardBurst.Spawn(ShardBurst.DefaultMaterial, at + Vector3.up * _config.ArrowHeight, new Vector3(-Lane.Way, 0.5f, 0f), Light, Color.white, 8, 4.5f, 0.09f);
            if (!parried)
            {
                SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.5f, pitchJitter: 0.06f, worldPos: at);
                CameraShake.Add(0.12f);
            }
        }

        void Present()
        {
            var ahead = new Vector3(Lane.Way, 0f, 0f);
            Quaternion turn = Quaternion.LookRotation(ahead);
            float drawn = Mathf.Clamp01(Lane.Drawing / (_config.ArrowDraw * 0.8f));
            for (int i = 0; i < _bows.Length; i++)
            {
                Vector3 grip = _bows[i].position;
                Vector3 top = _bows[i].TransformPoint(Tip), bottom = _bows[i].TransformPoint(new Vector3(Tip.x, -Tip.y, Tip.z));
                Vector3 nock = (top + bottom) * 0.5f - ahead * (Pull * drawn);
                _strings[i].SetPosition(0, top);
                _strings[i].SetPosition(1, nock);
                _strings[i].SetPosition(2, bottom);
                _nocked[i].gameObject.SetActive(Lane.Drawing > 0f);
                _nocked[i].SetPositionAndRotation(nock, turn);

                bool shown = Lane.Flying && !_spent[i];
                _flying[i].gameObject.SetActive(shown);
                _streaks[i].enabled = shown;
                if (shown)
                {
                    var tip = new Vector3(Lane.ArrowX, Ground + _config.ArrowHeight, grip.z);
                    _flying[i].SetPositionAndRotation(tip - ahead * ArrowLength, turn);
                    _streaks[i].SetPosition(0, tip - ahead * 0.2f);
                    _streaks[i].SetPosition(1, tip - ahead * (0.2f + Mathf.Min(StreakLength, Mathf.Abs(Lane.ArrowX - _fromX))));
                }
            }
        }

        /// <summary>The sign on the arrows that come at the next player in their way: that they can be parried, and when.</summary>
        void Gleam()
        {
            float soonest = 0f;
            var at = new Vector3(Lane.ArrowX, Ground + _config.ArrowHeight, transform.position.z);
            foreach (PlayerController player in _joinManager.Players)
            {
                if (!Lane.Flying || player == null || player.IsDead || _met.Contains(player) || Lane.IsClearOf(player.transform.position, Radius))
                {
                    continue;
                }

                float comes = ((player.transform.position.x - Lane.ArrowX) * Lane.Way - Radius) / _config.ArrowSpeed;
                if (comes > 0f && (soonest <= 0f || comes < soonest))
                {
                    soonest = comes;
                    at.z = player.transform.position.z;
                }
            }

            ParryCue.Show(_gleam, at, soonest);
        }
    }
}
