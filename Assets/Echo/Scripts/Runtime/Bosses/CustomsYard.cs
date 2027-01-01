using Echo.Level;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The yard round the customs machine: walking in wakes it, a wipe puts it back to sleep, and the gate north opens for
    /// good once it is down. The way back stays open.
    /// </summary>
    public sealed class CustomsYard : MonoBehaviour, IStageWork
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CustomsMachine _machine;
        [SerializeField] LiftGate _gate;

        [Tooltip("x min, z min, width, depth.")]
        [SerializeField] Rect _yard;

        BossEntrance _entrance;

        public CustomsMachine Machine => _machine;
        public LiftGate Gate => _gate;
        public int Wipes { get; private set; }

        bool _fightActive;

        public int Done => _machine != null && _machine.IsDown ? 1 : 0;

        public void SetDone(int done)
        {
            _machine.Brain.Defeat();
            _machine.gameObject.SetActive(false);
            _gate.SetDone(1);
        }

        void Start()
        {
            _entrance = BossEntrance.Ensure(gameObject, _joinManager, "CUSTOMS MACHINE", _machine != null ? _machine.transform : transform);
        }

        bool IsInside(Vector3 position) => _yard.Contains(new Vector2(position.x, position.z));

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_machine.IsDown)
            {
                if (_fightActive)
                {
                    _fightActive = false;
                    BossGround.NotifyFightEnded();
                }

                return;
            }

            if (_machine.Brain.Phase == MachinePhase.Asleep)
            {
                // While it is still being told how it notices them it sleeps on, and must not begin twice.
                if ((_entrance == null || !_entrance.IsPlaying) && PartyFight.Anyone(_joinManager.Players, IsInside))
                {
                    bool notices = _entrance != null && _entrance.IsToldInFull;
                    if (!notices)
                    {
                        _machine.Begin();
                    }

                    _fightActive = true;
                    BossGround.NotifyFightStarted();
                    if (_entrance != null)
                    {
                        _entrance.Play("CUSTOMS MACHINE", _machine.transform, notices ? _machine.Begin : (System.Action)null);
                    }
                }
            }
            else if (PartyFight.EveryoneDown(_joinManager.Players))
            {
                Wipes++;
                if (_entrance != null)
                {
                    _entrance.Stop();
                }

                _machine.ResetFight();
                BreakableCrate.MendAll(IsInside);
                if (_fightActive)
                {
                    _fightActive = false;
                    BossGround.NotifyFightEnded();
                }
            }
        }

        void LateUpdate()
        {
            if (_machine.IsDown && !_gate.IsOpen)
            {
                _gate.Open();
            }
        }
    }
}
