using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>What an enemy does on the word of its pack (<see cref="CrabPack"/>): whom it goes for, where to first, and up again from its back.</summary>
    public sealed partial class Enemy
    {
        /// <summary>An order nobody repeats is forgotten after this long (s).</summary>
        const float OrderLasts = 0.2f;

        PlayerController _prey;
        Vector2? _errand;
        float _errandHaste = 1f;
        float _pairedSpacing;
        float _orderedUntil = float.NegativeInfinity;

        /// <summary>It has a shell, and can be thrown on its back.</summary>
        public bool IsShelled => _melee != null && ((MeleeEnemyConfig)_config).HasShell;

        /// <summary>How much longer it lies there (s).</summary>
        public float TippedLeft => IsTipped ? _melee.StaggerLeft : 0f;

        /// <summary>It is on its feet and not in the middle of a blow.</summary>
        public bool IsFree => _melee != null && !IsDead && _arrival != ArrivalPhase.Pending && _arrival != ArrivalPhase.Arriving
            && (_melee.State == MeleeState.Idle || _melee.State == MeleeState.Chase);

        bool HasOrders => Time.time < _orderedUntil && _prey != null && !_prey.IsDead;

        /// <summary>From the pack, every frame.</summary>
        /// <param name="pairedSpacing">Above 0: it may strike together with one other, this long after that one at the soonest (s).</param>
        /// <param name="place">It goes here first (x, z), and strikes at nobody on the way.</param>
        /// <param name="haste">So many times faster than it walks, on that way.</param>
        public void Order(PlayerController prey, float pairedSpacing = 0f, Vector2? place = null, float haste = 1f)
        {
            _prey = prey;
            _pairedSpacing = pairedSpacing;
            _errand = place;
            _errandHaste = haste;
            _orderedUntil = Time.time + OrderLasts;
        }

        /// <summary>On its way somewhere for the pack: it only walks, however near anybody is.</summary>
        bool OnErrand(out EnemySenses way)
        {
            way = default;
            if (!HasOrders || !_errand.HasValue || !IsFree)
            {
                return false;
            }

            _melee.Haste = _errandHaste; // Gone again after this frame.
            Vector2 to = _errand.Value - new Vector2(transform.position.x, transform.position.z);
            Vector2 toward = to.sqrMagnitude > 0.0001f ? to.normalized : _melee.Facing;

            // Its rules see somebody just out of reach of its claws, that way.
            way = new EnemySenses(true, toward * (((MeleeEnemyConfig)_config).AttackRange + 1f));
            return true;
        }

        /// <summary>It clacks its claws at the one on its back, and sets off.</summary>
        public void CallOut()
        {
            SoundPlayer.PlayCue(lib => lib.ClawSnap, volume: 0.8f, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: transform.position, rank: SoundRank.Warning, pitch: 1.35f);
            if (_debrisMaterial != null)
            {
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * (_characterController.height + 0.2f), Vector3.up, ShellColor, Color.white, 8, 3.2f, 0.09f);
            }
        }

        /// <summary>Another heaves it over: it is getting up from now on.</summary>
        public void HeaveUp()
        {
            float early = TippedLeft - ((MeleeEnemyConfig)_config).RightingTime;
            if (IsDead || early <= 0f)
            {
                return;
            }

            _melee.Tick(early, EnemySenses.None);
            SoundPlayer.PlayCue(lib => lib.ShellFlip, volume: 0.7f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: transform.position, pitch: 1.2f);
            if (_debrisMaterial != null)
            {
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 0.2f, Vector3.up, ShellColor, Color.white, 10, 4f, 0.1f);
            }

            CameraShake.Add(0.12f);
        }
    }
}
