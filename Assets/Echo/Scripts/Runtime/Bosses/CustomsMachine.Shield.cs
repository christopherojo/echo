using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Vfx;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the machine does with its shield away from its arm, and its answers to people who wait, seen: its body coils, sinks or
    /// leans before anything comes, the shield itself flies (it is the model's own bone), and stones and dust run along the ground.
    /// </summary>
    public sealed partial class CustomsMachine
    {
        const float FlightHeight = 1f;
        const float SpinSpeed = 980f;
        const float StuckHeight = 0.78f;

        /// <summary>How far it lunges into a shove, and into a blow of its free arm (m): the arm alone is shorter than the blow.</summary>
        const float ShoveStep = 1.1f, SideStep = 0.95f;

        /// <summary>From standing to the whole lunge, how long it stays there, and back (s).</summary>
        const float LungeOut = 0.17f, LungeStays = 0.08f, LungeBack = 0.4f, LungeBackSoon = 0.2f;

        static readonly Collider[] Near = new Collider[64];

        Transform _freeArm;
        Vector3 _shieldRestLocal;
        Vector3 _shieldPivot;
        Vector3 _shieldCentre;
        Quaternion _shieldTurn = Quaternion.identity;
        Vector3 _awayAt;
        Quaternion _awayTurn = Quaternion.identity;
        float _away;
        float _spin;
        float _wary;
        float _stuckTime;
        bool _wasWary;
        Vector3 _leanOffset;
        Vector3 _leanTurn;
        Vector3 _easeOffset;
        Vector3 _easeTurn;
        float _ease;
        bool _between;

        /// <summary>Where the shield's bone is, also while it is away.</summary>
        public Vector3 ShieldPosition => _shieldBone.position;

        /// <summary>1 if it carries the shield on its right, -1 on its left.</summary>
        float ShieldSide => _shieldPivot.x >= 0f ? 1f : -1f;

        /// <summary>Finds the arm without the shield, and where the shield's plate is, seen from its bone, while it is held.</summary>
        void MeasureShield()
        {
            _freeArm = Bone(_animator.transform, "Arm-1");
            _shieldRestLocal = _shieldBone.localPosition;
            _poser.Pose(_brace, 0f);
            Quaternion back = Quaternion.Inverse(transform.rotation);
            _shieldPivot = back * (_shieldBone.position - transform.position);
            _shieldTurn = back * _shieldBone.rotation;

            // The bone sits in the hand at the plate's edge. The plate's middle is further in, and in front of it.
            _shieldCentre = new Vector3(_shieldPivot.x * 0.46f, _shieldPivot.y, _shieldPivot.z + 0.2f);
        }

        static Transform Bone(Transform within, string name)
        {
            foreach (Transform bone in within.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == name)
                {
                    return bone;
                }
            }

            return null;
        }

        Vector3 OnFloor(Vector2 at) => new Vector3(at.x, _homeY, at.y);

        /// <summary>How far something as wide as the shield gets this way before a wall. People and crates don't stop it.</summary>
        float FreeWay(Vector2 from, Vector2 way, float length)
        {
            Vector3 start = OnFloor(from) + Vector3.up * 1.1f;
            int hits = Physics.SphereCastNonAlloc(start, 0.4f, new Vector3(way.x, 0f, way.y), _rayHits, length, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            float free = length;
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = _rayHits[i];
                if (!IsSelfOrActor(hit.collider) && hit.normal.y < 0.55f && hit.collider.GetComponentInParent<BreakableCrate>() == null)
                {
                    free = Mathf.Min(free, hit.distance);
                }
            }

            return free;
        }

        void SendShieldOn(PlayerController player)
        {
            if (!_brain.ParryShield())
            {
                return;
            }

            Vector3 at = player.transform.position + Vector3.up * 1.1f;
            SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.85f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
            ShardBurst.Spawn(_debrisMaterial, at, player.transform.forward + Vector3.up * 0.4f, Gold, Color.white, 20, 8f, 0.16f);
            CameraShake.Add(0.35f);
        }

        // ---- Crates --------------------------------------------------------------------------------------------------------

        /// <summary>A crate is no shelter: the machine walks through it.</summary>
        void BreakCratesInItsWay()
        {
            Vector2 going = _brain.MoveVelocity;
            if (going.sqrMagnitude > 0.2f)
            {
                BreakCrates(transform.position + new Vector3(going.x, 0f, going.y).normalized * 0.5f + Vector3.up * 0.9f, _bodyRadius + 0.45f);
            }
        }

        void BreakCrates(Vector3 at, float radius)
        {
            int count = Physics.OverlapSphereNonAlloc(at, radius, Near, Physics.AllLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                BreakableCrate crate = Near[i].GetComponentInParent<BreakableCrate>();
                if (crate != null && !crate.IsBroken)
                {
                    Vector3 away = crate.Body.center - transform.position;
                    away.y = 0f;
                    crate.ReceiveHit(new HitInfo(30f, AttackKind.Heavy, -1, away.sqrMagnitude > 0.01f ? away.normalized : transform.forward, 0f));
                }
            }
        }

        // ---- What one hears and what the ground does -----------------------------------------------------------------------

        void HandleShieldAndAnswers(float dt, MachinePhase before)
        {
            Vector3 here = transform.position;
            bool wary = _brain.IsWary;
            if (wary && !_wasWary)
            {
                // It has seen the raised sword: the shield comes down in front of it with a clank.
                SoundPlayer.PlayCue(lib => lib.SpearBrace, volume: 0.7f, pitchJitter: 0.02f, cooldown: 0.3f, worldPos: here);
                _dust?.Scuff(here + transform.forward * 0.9f + Vector3.up * 0.05f, 0.7f, 8, 0.3f);
            }

            _wasWary = wary;
            _wary = Mathf.MoveTowards(_wary, wary ? 1f : 0f, dt * 6f);
            if (_brain.Phase != before)
            {
                AnnounceAnswer(here);
            }

            if (Passes(MachinePhase.Jabbing, _brain.JabHit, dt))
            {
                SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.8f, pitchJitter: 0.05f, cooldown: 0.1f, worldPos: here);
                _dust?.Line(here + transform.forward * 0.9f, here + transform.forward * _config.JabReach, 0.8f, 14, 0.4f);
                BreakCrates(here + transform.forward * 1.7f + Vector3.up * 0.8f, 1.2f);
            }

            if (Passes(MachinePhase.SideBlow, _config.SideHitTime, dt))
            {
                var side = new Vector3(_brain.SideWay.x, 0f, _brain.SideWay.y);
                SoundPlayer.PlayCue(lib => lib.SoldierSweep, volume: 0.85f, pitchJitter: 0.04f, cooldown: 0.08f, worldPos: here);
                _dust?.Fan(here + Vector3.up * 0.06f, side, _config.SideHalfAngle, _config.SideReach, 26, 0.45f);
                BreakCrates(here + side * 2f + Vector3.up * 0.8f, 1.4f);
                CameraShake.Add(0.22f);
            }

            if (Passes(MachinePhase.Bashing, _config.BashHitTime, dt))
            {
                BreakCrates(here + transform.forward * 1.8f + Vector3.up * 0.8f, 1.3f);
            }

            if (_brain.SlamLandedThisTick)
            {
                BreakCrates(here, _config.SlamRadius);
            }
            else if (_brain.Phase == MachinePhase.Spinning)
            {
                BreakCrates(here, _config.SpinRadius);
            }

            TickFurrowFeedback(here, dt);
            TickFlightFeedback(dt);
        }

        /// <summary>True on the frame this moment of a move goes by.</summary>
        bool Passes(MachinePhase phase, float moment, float dt) => _brain.Phase == phase && _brain.PhaseTime >= moment && _brain.PhaseTime - dt < moment;

        void AnnounceAnswer(Vector3 here)
        {
            switch (_brain.Phase)
            {
                case MachinePhase.ThrowWindup:
                    SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: here);
                    BossSounds.Warn(lib => lib.MachineTell, here, 1f, 1.1f);
                    break;
                case MachinePhase.Jabbing:
                    BossSounds.Warn(lib => lib.SpearBrace, here);
                    break;
                case MachinePhase.Furrow:
                    BossSounds.Warn(lib => lib.MachineSlamTell, here, 1f, 1.2f);
                    break;
                case MachinePhase.SideBlow:
                    BossSounds.Warn(lib => lib.Chain, here, 0.9f, 1.2f);
                    break;
            }
        }

        void TickFurrowFeedback(Vector3 here, float dt)
        {
            if (_brain.TimeToFurrow > 0f && Random.value < dt * 20f)
            {
                _dust?.Scuff(here + transform.forward * 0.8f + Vector3.up * 0.05f, 0.5f, 2, 0.3f);
            }

            if (_brain.FurrowStruckThisTick)
            {
                BossSounds.Do(lib => lib.MachineSlam, here, 0.95f, 1.1f);
                SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: here);
                CameraShake.Add(0.42f);
            }

            if (_brain.FurrowFront > 0f && dt > 0f)
            {
                Vector3 front = here + transform.forward * _brain.FurrowFront;
                _dust?.Scuff(front + Vector3.up * 0.08f, _config.FurrowHalfWidth, 5, 0.5f);
                _dust?.Throw(front + Vector3.up * 0.1f, front + transform.forward * 0.3f + Vector3.up * 1.1f, 0.42f, 0.4f);
                BreakCrates(front + Vector3.up * 0.5f, 0.8f);

                // Stones every metre or so.
                if (Mathf.FloorToInt(_brain.FurrowFront) != _furrowStones)
                {
                    _furrowStones = Mathf.FloorToInt(_brain.FurrowFront);
                    ShardBurst.Spawn(_debrisMaterial, front + Vector3.up * 0.1f, Vector3.up + transform.forward * 0.4f, Sand, Dust, 9, 5f, 0.28f, settle: true);
                }
            }
            else
            {
                _furrowStones = -1;
            }
        }

        int _furrowStones = -1;

        void TickFlightFeedback(float dt)
        {
            Vector3 floor = OnFloor(_brain.ShieldAt) + Vector3.up * 0.06f;
            Vector3 shield = OnFloor(_brain.ShieldAt) + Vector3.up * FlightHeight;
            if (_brain.ShieldLeftThisTick || _brain.ShieldTurnedThisTick)
            {
                BossSounds.Do(lib => lib.MachineSpin, shield, 0.95f, 1.15f);
                CameraShake.Add(0.2f);
            }

            if (_brain.ShieldStuckThisTick)
            {
                _stuckTime = 0f;
                SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: shield);
                SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.7f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: shield);
                _dust?.Ring(floor, 1.5f, 20, 0.45f);
                ShardBurst.Spawn(_debrisMaterial, floor + Vector3.up * 0.25f, Vector3.up, Sand, Navy, 16, 5.5f, 0.22f, settle: true);
                CameraShake.Add(0.4f);
            }

            if (_brain.ShieldCaughtThisTick)
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: transform.position);
                if (_brain.Phase == MachinePhase.Open && _brain.PhaseTime <= 0f)
                {
                    // Sent back too hard to catch.
                    CombatImpactVfx.SpawnGuardBreak(transform.position + transform.forward * 0.9f + Vector3.up * 1.15f, transform.forward, playAudio: true);
                    CameraShake.Add(0.6f);
                }
            }

            if (_brain.Shield == ShieldPlace.Stuck)
            {
                _stuckTime += dt;
                if (_brain.IsWrenching && Random.value < dt * 14f)
                {
                    _dust?.Scuff(floor, 0.5f, 3, 0.35f);
                }
            }
            else if (_brain.IsBare)
            {
                _spin += SpinSpeed * dt;
                BreakCrates(shield, 1.1f);
                if (Random.value < dt * 30f)
                {
                    var way = new Vector3(_brain.ShieldWay.x, 0f, _brain.ShieldWay.y);
                    _dust?.Throw(floor, floor - way * 0.7f + Vector3.up * 0.2f, 0.3f, 0.4f);
                }
            }
        }

        // ---- How it stands -------------------------------------------------------------------------------------------------

        void PoseAnswer(float t)
        {
            float drawn = _config.BashHitTime * 0.6f;
            switch (_brain.Phase)
            {
                case MachinePhase.Jabbing:
                    // After the quick one the shield is drawn back the way it came, for the bash.
                    float landed = _brain.JabHit;
                    _poser.Pose(_bash, t < landed ? t / landed * _config.BashHitTime
                        : _brain.IsLeadShove ? _config.BashHitTime * Mathf.SmoothStep(1f, 0f, (t - landed) / Mathf.Max(0.05f, _config.LeadGap))
                        : Recovery(_config.BashHitTime, _bash.length, t - landed, _brain.AttackLength - landed));
                    break;
                case MachinePhase.ThrowWindup:
                    PoseMove(_throw, 0f, ThrowGoes, _brain.ThrowWindupProgress);
                    break;
                case MachinePhase.Thrown:
                    _poser.Pose(_throw, Mathf.Min(ThrowGoes + t, _throw.length));
                    break;
                case MachinePhase.Furrow:
                    float held = _config.FurrowWindup + CustomsMachineBrain.FurrowHeld;
                    _poser.Pose(_bash, _brain.TimeToFurrow > 0f
                        ? _brain.FurrowWindupProgress * drawn
                        : Recovery(_config.BashHitTime, _bash.length, t - held, _brain.AttackLength - held));
                    break;
                case MachinePhase.Fetching when _brain.IsWrenching:
                    _poser.Pose(_bash, drawn);
                    break;
                default:
                    _poser.Pose(_brace, t % _brace.length, 0f, Time.deltaTime);
                    break;
            }
        }

        /// <summary>How far it is into a lunge (0 to 1): all the way as the blow lands.</summary>
        static float Lunge(float t, float lands, float back) => t < lands
            ? Mathf.SmoothStep(0f, 1f, (t - lands + LungeOut) / LungeOut)
            : Mathf.SmoothStep(1f, 0f, (t - lands - LungeStays) / back);

        /// <summary>
        /// How it leans now. What is left of it as an attack goes straight on to the next, or as somebody opens it in the middle of one, runs
        /// out over the beat instead of snapping back.
        /// </summary>
        void Lean(ref Vector3 offset, ref Vector3 lean)
        {
            Vector3 toOffset = Vector3.zero, toTurn = Vector3.zero;
            LeanForAnswers(ref toOffset, ref toTurn);
            bool between = _brain.Phase == MachinePhase.Guarding && _brain.Chain.IsRunning || _brain.Phase == MachinePhase.Open;
            if (between && !_between)
            {
                _easeOffset = _leanOffset - toOffset;
                _easeTurn = _leanTurn - toTurn;
                _ease = 1f;
            }

            _between = between;
            _ease = Mathf.MoveTowards(_ease, 0f, Time.deltaTime / RowFade);
            float left = Mathf.SmoothStep(0f, 1f, _ease);
            _leanOffset = toOffset + _easeOffset * left;
            _leanTurn = toTurn + _easeTurn * left;
            offset += _leanOffset;
            lean += _leanTurn;
        }

        void LeanForAnswers(ref Vector3 offset, ref Vector3 lean)
        {
            float t = _brain.PhaseTime;
            offset += new Vector3(0f, -0.13f, -0.08f) * _wary;
            lean += new Vector3(9f, 0f, 0f) * _wary;
            switch (_brain.Phase)
            {
                case MachinePhase.Bashing:
                    offset += new Vector3(0f, 0f, ShoveStep * Lunge(t, _config.BashHitTime, LungeBack));
                    break;
                case MachinePhase.Jabbing:
                    offset += new Vector3(0f, 0f, ShoveStep * Lunge(t, _brain.JabHit, _brain.IsLeadShove ? LungeBackSoon : LungeBack));
                    break;
                case MachinePhase.Thrown:
                    // An empty hand and a restless sway until the shield is back.
                    float waits = Mathf.Clamp01((t - 0.3f) / 0.3f);
                    lean += new Vector3(0f, 0f, 3f * Mathf.Sin(t * 5f)) * waits;
                    offset += new Vector3(0f, 0.03f * Mathf.Sin(t * 9f), 0f) * waits;
                    break;
                case MachinePhase.Fetching:
                    if (_brain.IsWrenching)
                    {
                        float pull = 0.5f + 0.5f * Mathf.Sin(t * 8f);
                        offset += new Vector3(0f, -0.14f, -0.2f * pull);
                        lean += new Vector3(6f - 17f * pull, 0f, 2.5f * Mathf.Sin(t * 13f));
                    }
                    else
                    {
                        lean += new Vector3(13f, 0f, 0f);
                    }

                    break;
                case MachinePhase.Furrow:
                    if (_brain.TimeToFurrow > 0f)
                    {
                        float lift = Mathf.SmoothStep(0f, 1f, _brain.FurrowWindupProgress);
                        offset += new Vector3(0f, 0.3f, -0.12f) * lift;
                        lean += new Vector3(-22f, 0f, -14f * ShieldSide) * lift;
                    }
                    else
                    {
                        float bent = Mathf.SmoothStep(1f, 0f, (t - _config.FurrowWindup - CustomsMachineBrain.FurrowHeld) / 0.4f);
                        offset += new Vector3(0f, -0.26f, 0.15f) * bent;
                        lean += new Vector3(24f, 0f, 0f) * bent;
                    }

                    break;
                case MachinePhase.SideBlow:
                    float draw = _brain.TimeToSide > 0f ? Mathf.SmoothStep(0f, 1f, t / _config.SideHitTime) : Mathf.SmoothStep(1f, 0f, (t - _config.SideHitTime) / 0.3f);
                    Vector3 sideWay = transform.InverseTransformDirection(new Vector3(_brain.SideWay.x, 0f, _brain.SideWay.y));
                    float toSide = Mathf.Sign(sideWay.x);
                    offset += sideWay * (SideStep * Lunge(t, _config.SideHitTime, LungeBackSoon));

                    // Away from them while it draws back, over them as the arm comes round.
                    lean += new Vector3(0f, 0f, (_brain.TimeToSide > 0f ? 10f : -15f) * toSide) * draw;
                    break;
            }
        }

        /// <summary>The free arm draws back, then sweeps across whoever stands beside or behind it.</summary>
        void SwingFreeArm()
        {
            if (_freeArm == null || _brain.Phase != MachinePhase.SideBlow)
            {
                return;
            }

            float t = _brain.PhaseTime, hit = _config.SideHitTime, draw = Mathf.Max(0.05f, hit - 0.1f);
            float toward = Vector3.SignedAngle(transform.forward, new Vector3(_brain.SideWay.x, 0f, _brain.SideWay.y), Vector3.up);
            float hand = toward >= 0f ? 1f : -1f;
            float drawn = toward - 70f * hand, swept = toward + 55f * hand;
            float yaw = t < draw ? Mathf.Lerp(0f, drawn, Mathf.SmoothStep(0f, 1f, t / draw))
                : t < hit + 0.06f ? Mathf.Lerp(drawn, swept, (t - draw) / (hit + 0.06f - draw))
                : Mathf.Lerp(swept, 0f, Mathf.SmoothStep(0f, 1f, (t - hit - 0.06f) / Mathf.Max(0.05f, _config.SideTime - hit - 0.06f)));
            float raise = t < hit ? 34f * Mathf.Clamp01(t / draw) : 0f;
            _freeArm.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(-raise, transform.right) * _freeArm.rotation;
        }

        /// <summary>While it is away, the shield's bone goes where the shield is. It eases out of the hand and back into it.</summary>
        void PlaceShield()
        {
            if (_brain.IsBare)
            {
                var way = new Vector3(_brain.ShieldWay.x, 0f, _brain.ShieldWay.y);
                Vector3 centre;
                Quaternion turn;
                if (_brain.Shield == ShieldPlace.Stuck)
                {
                    // On its edge, leaning on, still quivering.
                    float quiver = Mathf.Exp(-_stuckTime * 5f) * Mathf.Sin(_stuckTime * 48f) * 9f + (_brain.IsWrenching ? 5f * Mathf.Sin(_stuckTime * 13f) : 0f);
                    centre = OnFloor(_brain.ShieldAt) + Vector3.up * StuckHeight;
                    turn = Quaternion.LookRotation(way) * Quaternion.Euler(24f + quiver, 0f, 0f) * Quaternion.Euler(0f, 0f, 38f);
                }
                else
                {
                    // Flat, like a plate skimmed over the yard, a little banked.
                    centre = OnFloor(_brain.ShieldAt) + Vector3.up * FlightHeight;
                    turn = Quaternion.AngleAxis(11f, Vector3.Cross(Vector3.up, way)) * Quaternion.AngleAxis(_spin, Vector3.up) * Quaternion.Euler(-90f, 0f, 0f);
                }

                _awayTurn = turn * _shieldTurn;
                _awayAt = centre + turn * (_shieldPivot - _shieldCentre);
            }

            _away = Mathf.MoveTowards(_away, _brain.IsBare ? 1f : 0f, Time.deltaTime / (_brain.IsBare ? 0.08f : 0.16f));
            if (_away > 0f)
            {
                _shieldBone.SetPositionAndRotation(Vector3.Lerp(_shieldBone.position, _awayAt, _away), Quaternion.Slerp(_shieldBone.rotation, _awayTurn, _away));
            }
        }
    }
}
