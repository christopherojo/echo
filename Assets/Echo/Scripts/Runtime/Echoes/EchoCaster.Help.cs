using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.Vfx;
using UnityEngine;

namespace Echo.Echoes
{
    /// <summary>
    /// The other thing an echo can do (N419): called in the middle of a move it doesn't repeat, it lends a hand at once. A second figure
    /// does it, so that an echo that is out goes on undisturbed. What it shows is one of its player's own earlier blows.
    /// </summary>
    public sealed partial class EchoCaster
    {
        /// <summary>Whoever only steps off a kerb is not in the air yet (s).</summary>
        const float AirborneAfter = 0.09f;

        /// <summary>It strikes this many times as fast as its player once did.</summary>
        const float HandSpeed = 1.6f;

        static readonly Color Grey = new Color(0.62f, 0.62f, 0.66f);

        EchoHelp _help;
        EchoGhost _helper;
        EchoRecording _hand;
        EchoRecording _blow;
        EchoRecording _draft;
        int _draftSwing = -1;
        float _draftTime;
        float _airborne;
        bool _standsGuard;

        public EchoHelp Help => _help;

        /// <summary>The figure that lends a hand.</summary>
        public EchoGhost Helper => _helper;

        /// <summary>What it did last, for whoever teaches it.</summary>
        public EchoHelpKind LastHelp { get; private set; }

        /// <summary>How often each of them was called.</summary>
        public int Helps { get; private set; }

        /// <summary>How many blows it met for its player, with the blade or as the one left behind.</summary>
        public int BlowsTaken { get; private set; }

        void AwakeHelp()
        {
            _help = new EchoHelp(_config);
            _hand = new EchoRecording(_parts.Length);
            _blow = new EchoRecording(_parts.Length);
            _draft = new EchoRecording(_parts.Length);
            _helper = Instantiate(_ghostPrefab);
            _helper.name = _ghostPrefab.name + " Helper";
            _helper.Initialize(_config, _hand, _parts);
        }

        /// <summary>The button was pressed with no recording on. True if it was used up here.</summary>
        bool TryHelp()
        {
            if (_player.IsDead || _player.IsStunned || _player.Holder != null)
            {
                return false;
            }

            ComboState combo = _combat.Combo;
            EchoHelpKind kind = _help.Which(_airborne >= AirborneAfter && !_player.IsAttacking, _player.IsRolling, combo.IsWindingHeavy,
                _player.Parry.IsBusy && !_player.Parry.Succeeded);
            if (kind == EchoHelpKind.None || !EchoHelpLock.IsOpen(kind))
            {
                return false;
            }

            bool held = kind == EchoHelpKind.Push && !EchoHelpLock.PushesAt(transform.position);
            if (held || !_help.CanDo(kind) || !Charges.TrySpendParts(_help.Cost(kind)))
            {
                Sputter();
                return true;
            }

            _help.Begin(kind);
            LastHelp = kind;
            Helps++;
            MoveLedger.Current.CountEcho(_player.PlayerIndex);
            Vector3 at = transform.position;
            Vector3 ahead = transform.forward;
            _standsGuard = false;
            switch (kind)
            {
                case EchoHelpKind.Push:
                    // From behind and a little below, and with its blade.
                    Vector3 way = _player.EchoPushes(_config.PushSpeed, _config.PushUp, _config.PushTime);
                    way = way.sqrMagnitude > 0.01f ? way.normalized : ahead;
                    Lend(at - way * 1.1f + Vector3.down * 0.35f, way, still: false);
                    Sparks(at + Vector3.up * 0.7f - way * 0.4f, way + Vector3.up * 0.4f, 12);
                    Sound(lib => lib.EchoSwing, 0.8f);
                    break;
                case EchoHelpKind.Dodge:
                    // It stays as they were.
                    Lend(at, ahead, still: true);
                    _helper.Linger(_config.DodgeSafeTime + 0.15f);
                    _player.EchoRollsOn();
                    Sound(lib => lib.Record, 0.8f);
                    break;
                case EchoHelpKind.Strike:
                    // Face to face with them, on the side of the blade.
                    Vector3 aside = at - ahead * 0.5f + transform.right * 1.25f;
                    Lend(aside, at - aside, still: false);
                    combo.StrikeBlade(_config.StrikeLunge);
                    Sparks(at + Vector3.up * 1.5f + transform.right * 0.45f, Vector3.up - ahead, 16);
                    CameraShake.Add(0.22f);
                    Sound(lib => lib.ParryRing, 0.7f);
                    break;
                case EchoHelpKind.Guard:
                    Lend(at + ahead * 0.85f, ahead, still: true);
                    _helper.Linger(_config.GuardTime);
                    _standsGuard = true;
                    _player.EchoTakesOver();
                    Sound(lib => lib.ParryRaise, 0.9f);
                    break;
            }

            return true;
        }

        /// <summary>A blow is about to strike the player. True if their echo meets it.</summary>
        /// <param name="held">It was held with the blade: whoever struck is parried.</param>
        public bool TakesBlow(bool parryable, Vector3 from, out bool held)
        {
            if (!_help.Takes(parryable, out held))
            {
                return false;
            }

            BlowsTaken++;
            Vector3 at = _helper.transform.position + Vector3.up * 1.1f;
            if (held)
            {
                Sound(lib => lib.Parry, 0.9f);
                CameraShake.Add(0.24f);
                CombatImpactVfx.SpawnParry(at + from * 0.4f, from);
            }
            else
            {
                // It really took one: that was well timed.
                Charges.Earn(_config.DodgeBack);
                Sound(lib => lib.Dissolve, 0.8f);
            }

            Sparks(at, from + Vector3.up * 0.5f, 14);
            _standsGuard = false;
            _helper.Shatter();
            return true;
        }

        void TickHelp(float deltaTime)
        {
            _airborne = _player.IsGrounded ? 0f : _airborne + deltaTime;
            _help.Tick(deltaTime, _player.IsGrounded);
            RememberBlow(deltaTime);
            if (_player.IsDead || _player.TeleportCount != _teleports)
            {
                _help.End();
                _helper.Dismiss();
                _standsGuard = false;
            }
            else if (_standsGuard)
            {
                _standsGuard = _help.GuardLeft > 0f;
                _helper.StandAt(transform.position + transform.forward * 0.85f, transform.rotation);
            }
        }

        /// <summary>Their last light cut, from beginning to end: that is what it strikes with.</summary>
        void RememberBlow(float deltaTime)
        {
            ComboState combo = _combat.Combo;
            bool cutting = combo.Kind == AttackKind.Light && _player.IsGrounded;
            if (cutting)
            {
                if (_draftSwing != combo.SwingId)
                {
                    _draft.Clear();
                    _draftSwing = combo.SwingId;
                    _draftTime = 0f;
                }

                ReadPose();
                _draft.AddFrame(_draftTime, _positions, _rotations);
                _draftTime += deltaTime;
            }
            else if (_draftSwing >= 0)
            {
                _draftSwing = -1;
                if (_draft.Duration > 0.1f)
                {
                    (_blow, _draft) = (_draft, _blow);
                }
            }
        }

        /// <param name="still">As they are now; otherwise it strikes the way they last did.</param>
        void Lend(Vector3 at, Vector3 towards, bool still)
        {
            towards.y = 0f;
            Quaternion facing = towards.sqrMagnitude > 0.001f ? Quaternion.LookRotation(towards) : transform.rotation;
            if (still || _blow.Duration <= 0f)
            {
                ReadPose();
                _positions[0] = at;
                _rotations[0] = facing;
                _hand.Clear();
                _hand.AddFrame(0f, _positions, _rotations);
            }
            else
            {
                _hand.Move(_blow, at, facing * Quaternion.Inverse(_blow.FirstFacing), HandSpeed);
            }

            _helper.Replay(_player.Color, atOnce: true);
            _helper.Linger(_config.HelpShows);
        }

        /// <summary>Nothing left to make one of.</summary>
        void Sputter() => ShardBurst.Spawn(ShardBurst.DefaultMaterial, transform.position + Vector3.up * 1.1f, Vector3.down, Grey, Grey, 4, 1.6f, 0.07f);

        void Sparks(Vector3 at, Vector3 way, int count) => ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, way, _player.Color, Color.white, count, 4.6f, 0.1f);

        void Sound(System.Func<AudioLibrary, AudioClip> cue, float volume) =>
            SoundPlayer.PlayCue(cue, volume: volume, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
    }
}
