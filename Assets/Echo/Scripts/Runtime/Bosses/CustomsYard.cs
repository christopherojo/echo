using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The yard round the customs machine: walking in wakes it, a wipe puts it back to sleep, and the gate north opens for
    /// good once it is down. The way back stays open.
    /// </summary>
    public sealed class CustomsYard : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CustomsMachine _machine;
        [SerializeField] LiftGate _gate;

        [Tooltip("x min, z min, width, depth.")]
        [SerializeField] Rect _yard;

        public CustomsMachine Machine => _machine;
        public LiftGate Gate => _gate;
        public int Wipes { get; private set; }

        bool _fightActive;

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
                if (PartyFight.Anyone(_joinManager.Players, position => _yard.Contains(new Vector2(position.x, position.z))))
                {
                    _machine.Begin();
                    _fightActive = true;
                    BossGround.NotifyFightStarted();
                }
            }
            else if (PartyFight.EveryoneDown(_joinManager.Players))
            {
                Wipes++;
                _machine.ResetFight();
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
