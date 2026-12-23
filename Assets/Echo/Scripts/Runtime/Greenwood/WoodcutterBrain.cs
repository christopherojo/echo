using System.Collections.Generic;
using Echo.Bosses;
using Echo.Enemies;
using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>
    /// The woodcutter's timing and decisions, engine-free. He never leaves his spot. Alone he goes on felling a tree that is
    /// long gone; whoever comes near gets the same stroke, one player after another. While his axe is up he catches heavy
    /// blows and answers at once. A parry breaks his loop, and after a stroke he hangs over it for a moment.
    /// </summary>
    public sealed class WoodcutterBrain
    {
        readonly WoodcutterConfig _config;
        readonly Vector2 _position;
        readonly Vector2 _homeFacing;
        readonly float _floor;
        readonly List<int> _struck = new List<int>();
        readonly HashSet<int> _struckThisStroke = new HashSet<int>();
        int _targetId;
        int _cursor;
        float _haste;
        Vector2 _answerTo;

        public WoodcutterBrain(WoodcutterConfig config, Vector3 position, Vector3 facing)
        {
            _config = config;
            _position = Flat(position);
            _floor = position.y;
            _homeFacing = Flat(facing).normalized;
            Reset();
        }

        public WoodcutterPhase Phase { get; private set; }

        /// <summary>Seconds into the current phase. In a stroke it runs with the take, so an answer rushes it.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>Horizontal direction he faces (x, z).</summary>
        public Vector2 Facing { get; private set; }

        /// <summary>Whom he is turning to or striking at; -1 for his stump.</summary>
        public int TargetId => _targetId;

        public int Strokes { get; private set; }

        /// <summary>Heavy blows he caught and answered.</summary>
        public int Answers { get; private set; }

        /// <summary>This stroke answers a heavy blow.</summary>
        public bool Answering => Phase == WoodcutterPhase.Stroke && _haste > 0f;

        /// <summary>The axe is up: a heavy blow is caught.</summary>
        public bool AxeUp => Phase == WoodcutterPhase.Hone || Phase == WoodcutterPhase.Stroke && PhaseTime < _config.SwingFrom;

        /// <summary>A stroke is on its way, or going round.</summary>
        public bool Warning => Phase == WoodcutterPhase.Stroke && PhaseTime < _config.SwingTo;

        /// <summary>The blade is moving fast enough to hurt.</summary>
        public bool Swinging => Phase == WoodcutterPhase.Stroke && PhaseTime >= _config.SwingFrom && PhaseTime <= _config.SwingTo;

        /// <summary>Seconds until the blade passes straight ahead; 0 when none is coming.</summary>
        public float TimeToBlow
        {
            get
            {
                if (Phase != WoodcutterPhase.Stroke || PhaseTime >= _config.CentreTime)
                {
                    return 0f;
                }

                float draw = Mathf.Max(0f, _config.SwingFrom - PhaseTime) / Rate;
                return draw + _config.CentreTime - Mathf.Max(PhaseTime, _config.SwingFrom);
            }
        }

        float Rate => _haste > 0f ? _haste : 1f;

        public void Reset()
        {
            Enter(WoodcutterPhase.Away);
            Facing = _homeFacing;
            Strokes = Answers = 0;
            _targetId = -1;
            _cursor = 0;
            _haste = 0f;
            _struckThisStroke.Clear();
        }

        public void Rest() => Enter(WoodcutterPhase.Resting);

        /// <summary>His stroke was parried.</summary>
        public void Break()
        {
            if (Phase == WoodcutterPhase.Stroke)
            {
                Enter(WoodcutterPhase.Broken);
            }
        }

        /// <summary>
        /// A heavy blow from this direction (the way it travels). True if he caught it: it does nothing, and he swings back
        /// toward where it came from.
        /// </summary>
        public bool TryCatch(Vector2 blow)
        {
            if (!AxeUp)
            {
                return false;
            }

            float drawn = Phase == WoodcutterPhase.Stroke ? PhaseTime : 0f;
            if (Phase == WoodcutterPhase.Hone)
            {
                BeginStroke();
            }

            Answers++;
            PhaseTime = Mathf.Max(drawn, _config.AnswerFrom);
            _haste = Mathf.Max(1f, (_config.SwingFrom - PhaseTime) / _config.AnswerTime);
            _answerTo = blow.sqrMagnitude > 1e-6f ? -blow.normalized : Facing;
            return true;
        }

        /// <summary>Advances by <paramref name="deltaTime"/>; returns the ids of the players his blade catches now, each once per stroke.</summary>
        public IReadOnlyList<int> Tick(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _struck.Clear();
            switch (Phase)
            {
                case WoodcutterPhase.Away:
                    if (AnyoneWithin(players, _config.AppearRange))
                    {
                        Enter(WoodcutterPhase.Forming);
                    }

                    break;

                case WoodcutterPhase.Forming:
                    PhaseTime += deltaTime;
                    End(_config.FormTime);
                    break;

                case WoodcutterPhase.Hone:
                    PhaseTime += deltaTime;
                    Hone(deltaTime, players);
                    break;

                case WoodcutterPhase.Stroke:
                    Stroke(deltaTime, players);
                    break;

                case WoodcutterPhase.Broken:
                    PhaseTime += deltaTime;
                    End(_config.BrokenTime);
                    break;

                case WoodcutterPhase.Resting:
                    PhaseTime += deltaTime;
                    break;
            }

            return _struck;
        }

        void Hone(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, _targetId, out Vector2 toTarget) || toTarget.magnitude > _config.NoticeRange)
            {
                PickTarget(players);
            }

            bool someone = Find(players, _targetId, out toTarget);
            Vector2 toward = someone ? toTarget : _homeFacing;
            Facing = EnemySenses.TurnToward(Facing, toward, _config.TurnSpeed * deltaTime);
            if (PhaseTime >= (someone ? _config.Pause : _config.LoopPause) && Vector2.Angle(Facing, toward) <= _config.Aim)
            {
                BeginStroke();
            }
        }

        void BeginStroke()
        {
            Enter(WoodcutterPhase.Stroke);
            Strokes++;
            _haste = 0f;
            _struckThisStroke.Clear();
        }

        void Stroke(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            float before = PhaseTime;
            if (before < _config.SwingFrom)
            {
                // Rushed only up to the swing: the blade itself always comes round at its own speed.
                float left = (_config.SwingFrom - before) / Rate;
                PhaseTime = deltaTime < left ? before + deltaTime * Rate : _config.SwingFrom + (deltaTime - left);
            }
            else
            {
                PhaseTime += deltaTime;
            }

            if (Answering && before < _config.SwingFrom)
            {
                Facing = EnemySenses.TurnToward(Facing, _answerTo, _config.AnswerTurnSpeed * deltaTime);
            }
            else if (before < _config.TurnUntil && Find(players, _targetId, out Vector2 toTarget))
            {
                Facing = EnemySenses.TurnToward(Facing, toTarget, _config.DrawTurnSpeed * deltaTime);
            }

            if (PhaseTime >= _config.SwingFrom && before <= _config.SwingTo)
            {
                float from = SwingAngle(before), to = SwingAngle(PhaseTime);
                foreach (BossTarget player in players)
                {
                    if (player.Alive && Reaches(player.Position, from, to) && _struckThisStroke.Add(player.Id))
                    {
                        _struck.Add(player.Id);
                    }
                }
            }

            if (PhaseTime >= _config.StrokeTime)
            {
                _targetId = -1; // so that neither partner is ignored
            }

            End(_config.StrokeTime);
        }

        /// <summary>Whether the blade passes someone standing here on its way between two angles.</summary>
        public bool Reaches(Vector3 position, float fromAngle, float toAngle)
        {
            Vector2 offset = Flat(position) - _position;
            if (offset.magnitude > _config.Reach || position.y - _floor >= _config.ClearHeight)
            {
                return false;
            }

            float angle = -Vector2.SignedAngle(Facing, offset); // right is positive
            return angle <= Mathf.Max(fromAngle, toAngle) && angle >= Mathf.Min(fromAngle, toAngle);
        }

        /// <summary>Where the blade is in a stroke, in degrees from straight ahead (right is positive).</summary>
        public float SwingAngle(float phaseTime)
        {
            float frame = Mathf.Clamp((phaseTime - _config.SwingFrom) * _config.SwingRate, 0f, _config.SwingAngles.Length - 1);
            int i = Mathf.Min((int)frame, _config.SwingAngles.Length - 2);
            return Mathf.Lerp(_config.SwingAngles[i], _config.SwingAngles[i + 1], frame - i);
        }

        void End(float length)
        {
            if (PhaseTime >= length)
            {
                Enter(WoodcutterPhase.Hone);
            }
        }

        /// <summary>The next living player in turn among those near enough; nobody if none is.</summary>
        void PickTarget(IReadOnlyList<BossTarget> players)
        {
            _targetId = -1;
            for (int step = 0; step < players.Count; step++)
            {
                int index = (_cursor + step) % players.Count;
                if (players[index].Alive && Away(players[index]) <= _config.NoticeRange)
                {
                    _targetId = players[index].Id;
                    _cursor = index + 1;
                    return;
                }
            }
        }

        bool AnyoneWithin(IReadOnlyList<BossTarget> players, float reach)
        {
            foreach (BossTarget player in players)
            {
                if (player.Alive && Away(player) <= reach)
                {
                    return true;
                }
            }

            return false;
        }

        float Away(in BossTarget player) => (Flat(player.Position) - _position).magnitude;

        bool Find(IReadOnlyList<BossTarget> players, int id, out Vector2 offset)
        {
            foreach (BossTarget player in players)
            {
                if (player.Id == id && player.Alive)
                {
                    offset = Flat(player.Position) - _position;
                    return true;
                }
            }

            offset = Vector2.zero;
            return false;
        }

        void Enter(WoodcutterPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
    }
}
