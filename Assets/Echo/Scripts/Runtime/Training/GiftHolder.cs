using Echo.Audio;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Training
{
    public enum PracticeGift
    {
        Life,
        Flask,
        Echo,
    }

    /// <summary>
    /// A jar that shows by the light in it what it holds. Struck, it gives it; a while later it stands there again. An echo goes to
    /// whoever struck it, or to somebody near who has room for one.
    /// </summary>
    public sealed class GiftHolder : MonoBehaviour, IHittable
    {
        const float GrowTime = 0.5f, EchoReach = 7f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;
        [SerializeField] PracticeGift _gift;
        [SerializeField] Transform _body;

        [Tooltip("The light of what is in it; it breathes.")]
        [SerializeField] Transform _light;
        [SerializeField] Collider _solid;
        [SerializeField] Color _chips = Color.white;
        [SerializeField] Color _chipsLight = Color.white;

        Vector3 _size;
        Vector3 _lightSize;

        public MendState State { get; private set; }
        public PracticeGift Gift => _gift;

        /// <summary>It earns no echo by itself.</summary>
        public bool IsFoe => false;

        void Awake()
        {
            State = new MendState(_gift == PracticeGift.Echo ? _config.EchoGiftAfter : _config.GiftAfter);
            _size = _body.localScale;
            _lightSize = _light.localScale;
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!State.Break())
            {
                return false;
            }

            Vector3 at = transform.position + Vector3.up * 0.6f;
            _solid.enabled = false;
            _body.gameObject.SetActive(false);
            SoundPlayer.PlayCue(lib => lib.ShellShatter, volume: 0.6f, pitchJitter: 0.08f, worldPos: at);
            ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, hit.Direction + Vector3.up, _chips, _chipsLight, 18, 5f, 0.18f, settle: true);
            Give(at, hit.AttackerIndex);
            return false;
        }

        void Give(Vector3 at, int striker)
        {
            switch (_gift)
            {
                case PracticeGift.Life:
                    for (int i = 0; i < _config.LifeDrops; i++)
                    {
                        HealthOrb.SpawnSingle(transform.position, EchoFlaskLink.Load().HealthOrbHeal, _joinManager.Players);
                    }

                    break;
                case PracticeGift.Flask:
                    FlaskPickup.Spawn(transform.position, _joinManager.Players);
                    break;
                default:
                    GiveEcho(at, striker);
                    break;
            }
        }

        void GiveEcho(Vector3 at, int striker)
        {
            PlayerController taker = PracticeNear.Of(_joinManager, striker);
            for (int i = 0; !HasRoom(taker) && i < _joinManager.Players.Count; i++)
            {
                PlayerController player = _joinManager.Players[i];
                taker = HasRoom(player) && Vector3.Distance(player.transform.position, at) < EchoReach ? player : taker;
            }

            if (HasRoom(taker) && taker.TryGetComponent(out EchoCaster caster))
            {
                caster.Charges.AddCharge(1);
                PracticeCheer.Show(taker.transform.position + Vector3.up * 1.2f, taker.PlayerIndex, 1.8f, 1.15f);
            }
        }

        static bool HasRoom(PlayerController player) =>
            player != null && !player.IsDead && player.TryGetComponent(out EchoCaster caster) && caster.Charges.Ready < caster.Charges.Max;

        void Update()
        {
            if (State.Tick(Time.deltaTime, !State.IsWhole && PracticeNear.Anybody(_joinManager, transform.position, _config.MendRoom)))
            {
                _solid.enabled = true;
                _body.gameObject.SetActive(true);
            }

            if (State.IsWhole)
            {
                float grown = State.Times > 0 && State.Since < GrowTime ? Mathf.Max(0.01f, InkUi.OutBack(State.Since / GrowTime)) : 1f;
                _body.localScale = _size * grown;
                _light.localScale = _lightSize * (1f + 0.12f * Mathf.Sin(Time.time * 2.6f + transform.position.x));
            }
        }
    }
}
