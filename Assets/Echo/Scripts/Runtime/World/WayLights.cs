using Echo.Bosses;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Fenlight's strings of small lamps say what hangs together. From the net yard's beacon they go down through the lagoon's bed to the
    /// sluice's, from there to the footbridge and to both wheels: each lights up lamp by lamp once its beacon burns. And whoever stands
    /// before the bridge while it is up sees a light leave it, run to the beacon it waits for, and on along the way that leads there.
    /// </summary>
    public sealed class WayLights : MonoBehaviour
    {
        /// <summary>So near the shut bridge somebody wants to go over (m), and so long between two lights that leave it (s).</summary>
        const float Near = 8f, Pause = 1.1f, LookTime = 1.7f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] LanternTown _town;
        [SerializeField] FireSpot _yard;
        [SerializeField] FireSpot _sluice;

        [Tooltip("From the first beacon to the second, from there to the footbridge, and from there to each wheel.")]
        [SerializeField] LampRun _toSluice;
        [SerializeField] LampRun _toBridge;
        [SerializeField] LampRun[] _toWheels = new LampRun[0];

        [Tooltip("Where they stand before the bridge while it is up.")]
        [SerializeField] Vector3 _before;

        bool _looked, _further;
        float _rest;
        float _time;

        public LampRun ToSluice => _toSluice;
        public LampRun ToBridge => _toBridge;

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            // What burns as the stage begins has burnt for long.
            bool long_ = _time <= 0f;
            _time += Time.deltaTime;
            if (_yard.Burns)
            {
                Light(_toSluice, long_);
            }

            if (_sluice.Burns)
            {
                Light(_toBridge, long_);
                foreach (LampRun run in _toWheels)
                {
                    Light(run, long_);
                }

                return;
            }

            Ask();
        }

        static void Light(LampRun run, bool long_)
        {
            if (run.Wave.Runs)
            {
                return;
            }

            if (long_)
            {
                run.LightUp();
            }
            else
            {
                run.Wave.Start();
            }
        }

        void Ask()
        {
            if (_toBridge.Wave.IsCalling || _toSluice.Wave.IsCalling)
            {
                return;
            }

            if (_further)
            {
                // It has reached the beacon that is dark: on, to where one can go down.
                _further = false;
                _rest = Pause;
                _toSluice.Wave.Call();
                return;
            }

            _rest -= Time.deltaTime;
            bool waits = !_town.IsBridged && PartyFight.Anyone(_joinManager.Players, at => Mathf.Abs(at.y - _before.y) < 3f && new Vector2(at.x - _before.x, at.z - _before.z).magnitude < Near);
            if (!waits || _rest > 0f)
            {
                return;
            }

            _further = true;
            _toBridge.Wave.Call();
            if (!_looked)
            {
                _looked = true;
                MechanismCameraFocus.Play(this, _sluice.transform.position, LookTime);
            }
        }
    }
}
