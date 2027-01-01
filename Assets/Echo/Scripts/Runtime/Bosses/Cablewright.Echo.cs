using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Cablewright's echo in the scene: a body of violet light that takes the other end of its line or throws a pin of light, and the
    /// splinters the players' own echoes leave on it.
    /// </summary>
    public sealed partial class Cablewright
    {
        static readonly Color MemoryLight = new Color(0.93f, 0.8f, 1f), MemoryViolet = new Color(0.7f, 0.36f, 1f);

        BossMemory _memory;
        BossStrain _strain;
        WrightPinBody _echoPin;
        WrightCable _echoCable;
        Vector2 _echoWas;
        float _echoStride;

        /// <summary>Its echo as it is seen, for tests and pictures.</summary>
        public BossMemory Memory => _memory;

        /// <summary>What the players' echoes have left on it.</summary>
        public BossStrain EchoStrain => _strain;

        /// <summary>Before anything is added to its body, or the copy would have it too.</summary>
        void MakeEcho()
        {
            _memory = new BossMemory(transform.parent, _animator.gameObject, 1, _glintMaterial);
            _strain = BossStrain.On(_bone["Torso"], 1.5f, () => _joinManager.Players.Count);
            _memory.Strain = _strain;
            var light = Resources.Load<Material>("BossMemory");
            _echoPin = Instantiate(_pins[0], _pins[0].transform.parent);
            _echoPin.name = "Echo Pin";
            foreach (Renderer part in _echoPin.GetComponentsInChildren<Renderer>(true))
            {
                var all = new Material[part.sharedMaterials.Length];
                System.Array.Fill(all, light);
                part.sharedMaterials = all;
            }

            _echoPin.Show(false);
            _echoCable = new WrightCable(transform.parent, "Echo Line", light, CableThick);
        }

        void ClearEcho()
        {
            _memory.Clear();
            _strain.Clear();
            _echoPin.Show(false);
            _echoCable.Hide();
        }

        /// <summary>Its echo's throw was turned: that breaks the echo, and what it remembers strikes back at the Cablewright.</summary>
        void EchoParried()
        {
            _memory.Break(0);
            _brain.EchoParried();
        }

        void ShowEcho(float dt)
        {
            WrightEchoDoes does = _brain.EchoDoes;
            if (does == WrightEchoDoes.Nothing)
            {
                _memory.Hide(0);
                _echoPin.Show(false);
                _echoCable.Hide();
                _memory.Tick(dt);
                return;
            }

            bool moves = (_brain.EchoAt - _echoWas).sqrMagnitude > 0.0004f;
            _echoWas = _brain.EchoAt;
            string clip = "Taut";
            float time = _clock;
            if (does == WrightEchoDoes.Throws)
            {
                clip = "Cast";
                time = _brain.EchoPin.State == PinState.Held || _brain.EchoPin.State == PinState.Flying ? _brain.EchoTime : float.MaxValue;
            }
            else if (does == WrightEchoDoes.Holds && !_brain.SpanRuns)
            {
                clip = "Lean" + Side;
                time = _brain.PhaseTime - _config.Span.Tell;
            }
            else if (moves)
            {
                clip = "Run" + (does == WrightEchoDoes.Holds ? Side : "");
                _echoStride += 1.4f * dt;
                time = Mathf.Repeat(_echoStride, _take[clip].length);
            }
            else
            {
                time = Mathf.Repeat(time, _take[clip].length);
            }

            var facing = new Vector3(_brain.EchoFacing.x, 0f, _brain.EchoFacing.y);
            _memory.Show(0, Ground(_brain.EchoAt), Quaternion.LookRotation(facing), _take[clip], Mathf.Clamp(time, 0f, _take[clip].length), 1f, 0.1f, dt);
            ShowEchoPin(does);
            _memory.Tick(dt);
        }

        void ShowEchoPin(WrightEchoDoes does)
        {
            WrightPin pin = _brain.EchoPin;
            bool flies = pin.State == PinState.Flying, there = does == WrightEchoDoes.Throws && (flies || pin.State == PinState.Held);
            _echoPin.Show(there);
            if (!there)
            {
                _echoCable.Hide();
                _memory.ShowParry(0, transform.position, 0f, _config.ParryCueTime);
                return;
            }

            Transform hand = _memory.Part(0, _bone["Hand_r"]), held = _memory.Part(0, _bone["Pin"]);
            var way = new Vector3(pin.Way.x, 0f, pin.Way.y);
            if (flies)
            {
                float left = Mathf.Clamp01(pin.Left / 6f);
                _echoPin.Carry(Ground(pin.Position) - way * 0.6f + Vector3.up * Mathf.Lerp(0.95f, 1.6f, left), (way + Vector3.down * Mathf.Lerp(0.9f, 0.05f, left)).normalized);
            }
            else
            {
                _echoPin.Carry(held.position, held.TransformDirection(_down));
            }

            _line.Clear();
            _line.Add(_echoPin.Eye);
            _line.Add(hand.position);
            _echoCable.Show(_line);
            _memory.ShowParry(0, _echoPin.Eye, BossNumbers.RealTime(_brain.EchoToParry), _config.ParryCueTime);
        }

        string Side => _brain.RoundWay > 0f ? "" : "Left";

        /// <summary>It throws to its echo, both lean into the line, and both run.</summary>
        void PoseSpan(float t, float dt)
        {
            if (_brain.Pins[0].State != PinState.Caught)
            {
                Take("Cast", _clock, Fade, dt);
                return;
            }

            if (!_brain.SpanRuns)
            {
                Take("Lean" + Side, t - _config.Span.Tell, 0.12f, dt);
                return;
            }

            float speed = _config.SpanSpeed * Mathf.Deg2Rad * Vector2.Distance(_brain.Position, _brain.EchoAt) * 0.5f;
            _stride += Mathf.Clamp(speed / RunPace, 0.6f, 1.7f) * dt;
            Loop("Run" + Side, _stride, 0.12f, dt);
        }
    }
}
