using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Cablewright up between its cables (N413), as it is seen and heard: the pins that fly to the rim, the cables from there to its
    /// wheel, the yellow light on their ends (D93). A struck end hums, slips and lets its cable sag while the other is still tight. Two pins
    /// in the ground use the same light: while only one is nailed fast, it shows the other.
    /// </summary>
    public sealed partial class Cablewright
    {
        const int MostEnds = 3;

        // A pin needs this much of the time it takes to get up (share), one a little after the other (s).
        const float FlightShare = 0.42f, OneAfterAnother = 0.09f;

        /// <summary>The ends are back at its wheel this long after it has begun to fall (s).</summary>
        const float BackIn = 0.7f;

        readonly WrightPinBody[] _ends = new WrightPinBody[MostEnds];
        readonly StrikeGlow[] _endGlows = new StrikeGlow[MostEnds];
        readonly StrikeGlow[] _pinGlows = new StrikeGlow[2];
        readonly List<WrightCable> _upCables = new List<WrightCable>();
        readonly float[] _slack = new float[MostEnds], _hums = new float[MostEnds];
        readonly bool[] _landed = new bool[MostEnds];
        float _back = 1f, _lowered, _hangs, _humSound;
        bool _endsShown;

        /// <summary>Where the two cables come from that take it up: high in the towers behind its ground. None: only those from the ground are drawn.</summary>
        public IReadOnlyList<Vector3> Masts { get; set; } = Array.Empty<Vector3>();

        /// <summary>The pins that hold its cables at the rim, for tests and pictures.</summary>
        public IReadOnlyList<WrightPinBody> EndBodies => _ends;

        /// <summary>It hangs, and is never quite still.</summary>
        Quaternion Sway => Quaternion.Euler(3f * _hangs * Mathf.Sin(Time.time * 1.7f), 0f, 4f * _hangs * Mathf.Sin(Time.time * 1.25f));

        void MakeEnds()
        {
            for (int i = 0; i < _ends.Length; i++)
            {
                int end = i;
                _ends[i] = Instantiate(_pins[0], _pins[0].transform.parent);
                _ends[i].name = $"Cable End {i + 1}";
                _ends[i].Own(hit => EndStruck(end, hit));
                _ends[i].Show(false);
                _endGlows[i] = Glow(_ends[i]);
            }

            for (int i = 0; i < _pinGlows.Length; i++)
            {
                _pinGlows[i] = Glow(_pins[i]);
            }

            for (int i = 0; i < MostEnds + 2; i++)
            {
                _upCables.Add(new WrightCable(transform.parent, $"Cable {i + 1}", _cableMaterial, CableThick));
            }
        }

        StrikeGlow Glow(WrightPinBody pin) => new StrikeGlow(transform.parent, pin.GetComponentsInChildren<Renderer>(true), ShardBurst.DefaultMaterial);

        void HideEnds()
        {
            _back = 1f;
            _lowered = _hangs = 0f;
            if (!_endsShown)
            {
                return;
            }

            _endsShown = false;
            for (int i = 0; i < _ends.Length; i++)
            {
                _ends[i].Show(false);
                _endGlows[i].Tick(1f, false, transform.position, 1f, false);
                _slack[i] = _hums[i] = 0f;
                _landed[i] = false;
            }

            foreach (WrightCable cable in _upCables)
            {
                cable.Hide();
            }
        }

        /// <summary>No light on the pins it throws.</summary>
        void DimPins()
        {
            foreach (StrikeGlow glow in _pinGlows)
            {
                glow.Tick(1f, false, transform.position, 1f, false);
            }
        }

        /// <summary>Somebody, or somebody's echo, strikes where one of its cables is fixed.</summary>
        bool EndStruck(int index, HitInfo hit)
        {
            bool was = index < _brain.Ends.Count && _brain.Ends[index].IsLoose;
            if (!_brain.StrikeEnd(index, hit.IsHeavy))
            {
                return false;
            }

            CablewrightEnd end = _brain.Ends[index];
            Vector3 at = _ends[index].Eye;
            _hums[index] = 1f;
            BossSounds.Do(lib => lib.WrightPinBlow, at, 0.9f, 1.15f);
            BossSounds.Do(lib => lib.WrightHum, at, 0.8f, 1.3f);
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up - hit.Direction * 0.4f, Gold, Color.white, 9, 5f, 0.13f);
            CameraShake.Add(0.12f);
            if (end.IsLoose && !was)
            {
                BossSounds.Do(lib => lib.WrightEndSlips, at);
                _dust.Scuff(Ground(end.Position), 0.5f, 8, 0.4f);
                CameraShake.Add(0.2f);
                _endGlows[index].Burst(at, NextTight());
            }

            return true;
        }

        Vector3? NextTight()
        {
            for (int i = 0; i < _brain.Ends.Count; i++)
            {
                if (!_brain.Ends[i].IsLoose)
                {
                    return _ends[i].Eye;
                }
            }

            return null;
        }

        void PlaceEnds(float dt)
        {
            bool holds = _brain.EndsHold, comes = _brain.Phase == WrightPhase.Hoist;
            _back = holds || comes ? 0f : Mathf.MoveTowards(_back, 1f, dt / BackIn);
            _hangs = Mathf.MoveTowards(_hangs, holds && !_brain.Swings ? 1f : 0f, 2f * dt);
            bool low = _brain.Phase == WrightPhase.Low && (_brain.Sweeps || _brain.PhaseTime > 0.2f && _brain.PhaseTime < _config.Low.Tell);
            _lowered = Mathf.MoveTowards(_lowered, low ? 1f : 0f, dt / 0.35f);
            if (_back >= 1f || _brain.Ends.Count == 0)
            {
                HideEnds();
                return;
            }

            _endsShown = true;
            Vector3 wheel = _bone["Wheel"].position, hook = Ground(_brain.Hook) + Vector3.up * 1.35f;
            if (_lowered > 0f && _brain.Phase == WrightPhase.Low)
            {
                _pins[0].Carry(Vector3.Lerp(_pins[0].Eye, hook, _lowered), Vector3.down);
            }

            Vector3 to = Vector3.Lerp(wheel, Ground(_brain.Hook) + Vector3.up * KneeHigh, _lowered);
            for (int i = 0; i < _ends.Length; i++)
            {
                bool there = i < _brain.Ends.Count;
                _ends[i].Show(there);
                if (!there)
                {
                    _upCables[i].Hide();
                    _endGlows[i].Tick(dt, false, transform.position, 0.3f, false);
                    continue;
                }

                CablewrightEnd end = _brain.Ends[i];
                Vector3 ground = Ground(end.Position), home = Vector3.ProjectOnPlane(wheel - ground, Vector3.up).normalized;
                float flown = comes ? Mathf.Clamp01((_brain.PhaseTime - OneAfterAnother * i) / (FlightShare * _config.HoistTime)) : 1f;
                _ends[i].Tick(dt);
                if (flown < 1f)
                {
                    Vector3 hand = _bone["Hand_r"].position;
                    _ends[i].Carry(Vector3.Lerp(hand, ground + Vector3.up * 0.88f, flown) + Vector3.up * (14f * flown * (1f - flown)), (-home + Vector3.up * (1f - 2.6f * flown)).normalized);
                    _landed[i] = false;
                }
                else if (_back > 0f)
                {
                    // Nothing holds them any more: they jump out of the ground and after it.
                    _ends[i].Carry(Vector3.Lerp(ground + Vector3.up * 0.6f, wheel, _back * _back) + Vector3.up * (5f * _back * (1f - _back)), -home);
                }
                else
                {
                    _ends[i].Stand(ground, home, end.IsLoose ? 0f : 0.55f - 0.35f * Mathf.Clamp01(end.Struck / (float)_brain.EndNeeds), holds, dt);
                    if (!_landed[i])
                    {
                        _landed[i] = true;
                        BossSounds.Do(lib => lib.WrightPinLand, ground, 1f, 0.95f + 0.06f * i);
                        _dust.Ring(ground, 1.1f, 14, 0.34f);
                        CameraShake.Add(0.16f);
                    }
                }

                _slack[i] = Mathf.MoveTowards(_slack[i], end.IsLoose || _back > 0f ? 1f : 0f, dt * (end.IsLoose ? 5f : 7f));
                _hums[i] = Mathf.MoveTowards(_hums[i], 0f, 1.6f * dt);
                Stretch(_upCables[i], _ends[i].Eye, to, _slack[i], _hums[i], _lowered);
                _endGlows[i].Tick(dt, holds && !end.IsLoose, _ends[i].Eye + Vector3.up * 0.2f, 0.3f, false);
            }

            for (int i = 0; i < 2; i++)
            {
                WrightCable cable = _upCables[MostEnds + i];
                if (i >= Masts.Count || comes && _brain.PhaseTime < FlightShare * _config.HoistTime || _back > 0.4f)
                {
                    cable.Hide();
                    continue;
                }

                Stretch(cable, Masts[i], wheel, _back, 0f, 0f);
            }
        }

        /// <summary>From one place to another: tight with a hum in it, or sagging to the ground.</summary>
        /// <param name="low">1: it lies at the height of a knee all the way.</param>
        void Stretch(WrightCable cable, Vector3 from, Vector3 to, float slack, float hum, float low)
        {
            _line.Clear();
            float far = Vector3.Distance(from, to), sag = far * Mathf.Lerp(0.008f, 0.2f, slack);
            int steps = Mathf.Clamp(Mathf.CeilToInt(far / 0.35f), 2, 90);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, belly = 4f * t * (1f - t);
                Vector3 at = Vector3.Lerp(from, to, t);
                at.y = Mathf.Lerp(at.y, _middle.y + KneeHigh, low * Mathf.Clamp01(far * t / 1.2f));
                at.y += belly * ((0.02f + 0.14f * hum) * Mathf.Sin(Time.time * 75f + t * 8f) - sag);
                at.y = Mathf.Max(at.y, _middle.y + CableThick);
                _line.Add(at);
            }

            cable.Show(_line);
        }

        void PoseUp(float t, float dt)
        {
            switch (_brain.Phase)
            {
                case WrightPhase.Hoist when t < FlightShare * _config.HoistTime:
                    // The throw of its cast, begun with the pin already on its way.
                    Take("Cast", 0.55f + t, Fade, dt);
                    break;
                case WrightPhase.Hang when _brain.Dangles:
                    Loop("Reel", t, 0.1f, dt);
                    break;
                case WrightPhase.Swing when _brain.Swings:
                    Loop("ZipFly", _clock, 0.1f, dt);
                    break;
                case WrightPhase.Swing when t < _config.Swing.Tell:
                    Take("Zip", t * _config.Zip.Tell / _config.Swing.Tell, Fade, dt);
                    break;
                case WrightPhase.Drop:
                    Take("Cast", _clock * _config.Cast.Tell / _config.Drop.Tell, Fade, dt);
                    break;
                case WrightPhase.Low:
                    if (_brain.Sweeps)
                    {
                        Loop("HaulPull", _clock, 0.1f, dt);
                    }
                    else
                    {
                        Take("Haul", Mathf.Min(t, _config.Haul.Tell), Fade, dt);
                    }

                    break;
                case WrightPhase.Fall:
                    Take("Reel", 0.05f, 0.05f, dt);
                    break;
                default:
                    Loop("Hold", _clock, 0.25f, dt);
                    break;
            }
        }

        void HearUp(WrightPhase phase)
        {
            Vector3 here = transform.position;
            if (phase == WrightPhase.Hoist)
            {
                BossSounds.Do(lib => lib.WrightHoist, here, 1f);
                _spinning = 1400f;
                return;
            }

            BossSounds.Do(lib => lib.WrightComesDown, here, 1f);
            BossSounds.Do(lib => lib.WrightBreath, here, 1f, 0.85f);
            CameraShake.Add(0.3f);
        }

        void HearMore(WrightEvent one)
        {
            Vector3 here = transform.position;
            switch (one)
            {
                case WrightEvent.Hoisted:
                    BossSounds.Do(lib => lib.WrightTaut, here, 1f, 0.8f);
                    CameraShake.Add(0.25f);
                    break;
                case WrightEvent.Gripped:
                    BossSounds.Do(lib => lib.WrightEndGrips, here);
                    break;
                case WrightEvent.Swung:
                    BossSounds.Do(lib => lib.WrightSwing, here, 1f);
                    break;
                case WrightEvent.Lowered:
                    BossSounds.Do(lib => lib.WrightTaut, here, 1f, 0.7f);
                    foreach (CablewrightEnd end in _brain.Ends)
                    {
                        if (!end.IsLoose)
                        {
                            _dust.Line(Ground(end.Position), Ground(_brain.Hook), 0.3f, 14, 0.32f);
                        }
                    }

                    break;
                case WrightEvent.Landed:
                    BossSounds.Do(lib => lib.LordLand, here, 1f, 0.85f);
                    BossSounds.Do(lib => lib.StoneSlam, here, 0.9f, 0.9f);
                    _dust.Ring(here, 3f, 28, 0.5f);
                    CameraShake.Add(0.7f);
                    break;
                case WrightEvent.Caught:
                    BossSounds.Do(lib => lib.WrightEchoCatch, Ground(_brain.EchoAt), 1f);
                    ShardBurst.Spawn(ShardBurst.DefaultMaterial, Ground(_brain.EchoAt) + Vector3.up * 1.4f, Vector3.up, MemoryLight, MemoryViolet, 12, 5f, 0.14f);
                    CameraShake.Add(0.25f);
                    break;
                case WrightEvent.EchoThrown:
                    BossSounds.Do(lib => lib.WrightCast, Ground(_brain.EchoAt), 0.75f, 0.8f);
                    break;
                case WrightEvent.EchoLanded:
                    Vector3 at = Ground(_brain.EchoPin.Position);
                    SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.45f, pitchJitter: 0.04f, cooldown: 0.1f, worldPos: at);
                    ShardBurst.Spawn(ShardBurst.DefaultMaterial, at + Vector3.up * 0.3f, Vector3.up, MemoryLight, MemoryViolet, 16, 5f, 0.15f);
                    break;
            }
        }

        /// <summary>What it stirs up from above, and with its echo at the other end of the line.</summary>
        void StirMore(Vector3 feet)
        {
            if (_brain.Swings && _brain.Lift < 1.6f)
            {
                _dust.Throw(feet, feet - Ahead * 1.4f + Vector3.up * 0.3f, 0.5f, 0.6f);
                _dust.Scuff(feet, 0.6f, 2, 0.4f);
            }

            bool spans = _brain.SpanRuns;
            if (spans)
            {
                DustAlong(Ground(_brain.EchoAt), feet);
            }

            if (_brain.Sweeps)
            {
                foreach (CablewrightEnd end in _brain.Ends)
                {
                    if (!end.IsLoose)
                    {
                        DustAlong(Ground(end.Position), Ground(_brain.Hook));
                    }
                }
            }

            _humSound -= 0.045f;
            if ((spans || _brain.Sweeps) && _humSound <= 0f)
            {
                _humSound = 0.42f;
                BossSounds.Do(lib => lib.WrightHum, spans ? feet : Ground(_brain.Hook), 1f, spans ? 0.88f : 0.8f);
            }
        }

        void DustAlong(Vector3 from, Vector3 to)
        {
            for (int k = 0; k < 3; k++)
            {
                Vector3 at = Vector3.Lerp(from, to, UnityEngine.Random.Range(0.08f, 1f));
                _dust.Throw(at, at + Vector3.up * 0.25f, 0.3f, 0.45f);
            }
        }
    }
}
