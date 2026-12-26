using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Capital
{
    /// <summary>
    /// The last thing they do (<see cref="LastChoice"/>): a place before the throne and one before the young tree. Each lights up, and the
    /// thing behind it, in the colour of whoever stands there; holding the button sets their sign. If the two want different things, they fight
    /// for it (<see cref="LastDuel"/>). Before the players' own update: a button held in a place is no jump and no blow.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class CapitalChoice : MonoBehaviour
    {
        /// <summary>The camera needs so long to each of the two (s).</summary>
        const float Getting = 0.8f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalConfig _config;
        [SerializeField] StageTravelConfig _travel;
        [SerializeField] ToldScene _scene;
        [SerializeField] LastDuel _duel;

        [Tooltip("Hold on, let go.")]
        [SerializeField] ChoiceSpot[] _spots = Array.Empty<ChoiceSpot>();
        [SerializeField] ChoiceVision[] _visions = Array.Empty<ChoiceVision>();

        [Header("Where the camera looks at the throne and at the tree")]
        [SerializeField] Vector3[] _visionFrom = Array.Empty<Vector3>();
        [SerializeField] Vector3[] _visionAt = Array.Empty<Vector3>();

        readonly List<ConfirmButton> _buttons = new List<ConfirmButton>();
        readonly List<PlayerController> _held = new List<PlayerController>();
        readonly List<Color> _who = new List<Color>();
        readonly List<bool> _signed = new List<bool>(), _onPad = new List<bool>();
        readonly List<float> _share = new List<float>();
        LastChoice _choice;
        ChoiceSigns _signs;
        float _shown = -1f;
        float _there;
        float _since;
        bool _gone;

        /// <summary>Null until it is open.</summary>
        public LastChoice Choice => _choice;
        public LastDuel Duel => _duel;

        /// <summary>From the crown's breaking until one of the two has won.</summary>
        public bool IsDuel => _duel.Now == LastDuel.Part.Breaks || _duel.Now == LastDuel.Part.Fights;
        public Vector3 PlaceOf(Side side) => _spots[(int)side - 1].transform.position;
        public ChoiceSpot SpotOf(Side side) => _spots[(int)side - 1];
        public ChoiceVision VisionOf(Side side) => _visions[(int)side - 1];
        public ChoiceSigns Signs => _signs;

        /// <summary>Which story page tells an ending.</summary>
        public static string PageOf(Side ending) => ending == Side.HoldOn ? "EndHoldOn" : "EndLetGo";

        /// <summary>The camera shows what each of the two would become. When it is back with the players they can choose.</summary>
        public void Introduce()
        {
            if (_shown >= 0f || _choice != null)
            {
                return;
            }

            _shown = 0f;
            float each = _config.VisionTime + Getting;
            _scene.Begin(each * 2f, new ToldScene.Shot(0f, _visionFrom[0], _visionAt[0], 46f), new ToldScene.Shot(each, _visionFrom[1], _visionAt[1], 46f));
        }

        /// <summary>They can choose, at once.</summary>
        public void Open()
        {
            foreach (ChoiceVision vision in _visions)
            {
                if (!vision.IsShown)
                {
                    vision.Begin(_config.VisionTime);
                }
            }

            Again();
        }

        /// <summary>It was open before they left the game: nothing is shown again, and nothing is heard.</summary>
        public void StayOpen()
        {
            foreach (ChoiceVision vision in _visions)
            {
                vision.Stand(_config.VisionTime);
            }

            Again();
        }

        void Again()
        {
            _choice = new LastChoice(_config, _joinManager.Players.Count);
            if (_signs != null)
            {
                Destroy(_signs.gameObject);
            }

            _signs = ChoiceSigns.Create(transform, _joinManager.Players);
        }

        void Update()
        {
            if (_gone || GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_choice == null)
            {
                Look(dt);
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            if (!_choice.IsMade && _choice.Players != players.Count)
            {
                // Somebody has come or gone: they think it over once more.
                ReleaseAll();
                Again();
            }

            Listen(players);
            if (!_choice.IsMade)
            {
                Choose(players, dt);
            }
            else
            {
                Decide(players, dt);
            }

            Present(players, dt);
        }

        /// <summary>Each vision begins once the camera is there.</summary>
        void Look(float dt)
        {
            if (_shown < 0f)
            {
                return;
            }

            _shown += dt;
            for (int i = 0; i < _visions.Length; i++)
            {
                if (!_visions[i].IsShown && _shown > Getting * 0.7f + i * (_config.VisionTime + Getting))
                {
                    _visions[i].Begin(_config.VisionTime);
                }
            }

            if (!_scene.Holds)
            {
                Open();
            }
        }

        // ---- Choosing -------------------------------------------------------------------------------------------------------

        void Listen(IReadOnlyList<PlayerController> players)
        {
            while (_buttons.Count < players.Count)
            {
                _buttons.Add(new ConfirmButton());
            }

            _onPad.Clear();
            for (int i = 0; i < _buttons.Count; i++)
            {
                bool here = i < players.Count && players[i].InputSource != null;
                _buttons[i].Follow(here ? players[i].InputSource.Devices : Array.Empty<InputDevice>());
                _onPad.Add(_buttons[i].OnPad);
            }
        }

        void Choose(IReadOnlyList<PlayerController> players, float dt)
        {
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];

                // Somebody else leads them: a story, the camera.
                bool led = player.InputSource.Scripted != null && !_held.Contains(player);
                Side at = player.IsDead ? Side.None : SideAt(player.transform.position), was = _choice.At(i);
                bool pressed = !led && at != Side.None && _buttons[i].PressedThisFrame, holds = !led && _buttons[i].Held;
                SignChange change = _choice.Tick(i, at, pressed, holds, dt);
                if (pressed)
                {
                    Hold(player);
                }
                else if (!holds)
                {
                    Release(player);
                }

                if (at != was && at != Side.None)
                {
                    Sound(at, 0.35f, player);
                }

                if (change == SignChange.Set)
                {
                    _spots[(int)at - 1].Flash();
                    CameraShake.Add(0.18f);
                    Sound(at, 0.9f, player);
                }
                else if (change == SignChange.TakenBack)
                {
                    SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.6f, pitchJitter: 0f, cooldown: 0f, worldPos: player.transform.position);
                }
            }

            if (_choice.IsMade)
            {
                _since = 0f;
                SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f);
            }
        }

        static void Sound(Side side, float volume, PlayerController player) =>
            SoundPlayer.PlayCue(lib => side == Side.HoldOn ? lib.BellWest : lib.BellEast, volume: volume, pitchJitter: 0f, cooldown: 0f, worldPos: player.transform.position);

        Side SideAt(Vector3 at)
        {
            for (int i = 0; i < _spots.Length; i++)
            {
                Vector3 off = at - _spots[i].transform.position;
                if (off.x * off.x + off.z * off.z < _config.PlaceRadius * _config.PlaceRadius && Mathf.Abs(off.y) < 2.5f)
                {
                    return (Side)(i + 1);
                }
            }

            return Side.None;
        }

        // ---- What comes of it -----------------------------------------------------------------------------------------------

        void Decide(IReadOnlyList<PlayerController> players, float dt)
        {
            _choice.See(dt);
            _since += dt;
            if (_choice.Ending == Side.None)
            {
                Divided(players);
                return;
            }

            // They stand and see it: nothing can go wrong any more.
            HoldAll(players);
            bool fought = _duel.Now != LastDuel.Part.None;
            if (!_choice.IsSeen || fought && _duel.Now != LastDuel.Part.Over)
            {
                _since = 0f;
                return;
            }

            if (_since > (fought ? _config.EndAfter : 0f))
            {
                _gone = true;
                StageTravel.Begin(_travel, _joinManager, Menus.SceneNames.MainMenu, PartyHandoff.Current?.Shards ?? 0, ending: PageOf(_choice.Ending));
            }
        }

        void Divided(IReadOnlyList<PlayerController> players)
        {
            if (_duel.Now != LastDuel.Part.None)
            {
                if (_duel.Winner >= 0)
                {
                    _choice.Win(_duel.Winner);
                    _spots[(int)_choice.Ending - 1].Flash();
                }

                return;
            }

            if (players.Count < 2)
            {
                // Whoever wanted the other thing has left.
                _choice.Win(0);
                return;
            }

            if (!_choice.IsSeen)
            {
                HoldAll(players);
                return;
            }

            ReleaseAll();
            foreach (ChoiceVision vision in _visions)
            {
                vision.End();
            }

            _duel.Begin(_choice.Sign(0) == Side.HoldOn ? 0 : 1);
        }

        // ---- What one sees --------------------------------------------------------------------------------------------------

        void Present(IReadOnlyList<PlayerController> players, float dt)
        {
            _there = Mathf.MoveTowards(_there, 1f, dt / 0.8f);
            int count = Mathf.Min(players.Count, _choice.Players);
            for (int s = 0; s < _spots.Length; s++)
            {
                var side = (Side)(s + 1);
                _who.Clear();
                _signed.Clear();
                _share.Clear();
                for (int i = 0; i < count; i++)
                {
                    bool signed = _choice.Sign(i) == side, stands = !_choice.IsMade && _choice.At(i) == side;
                    if (signed || stands)
                    {
                        _who.Add(players[i].Color);
                        _signed.Add(signed);
                        _share.Add(stands ? _choice.Share(i) : 0f);
                    }
                }

                // The side that has lost goes out.
                bool lost = _choice.Ending != Side.None && _choice.Ending != side;
                _spots[s].Show(lost ? 0f : _there, _config.PlaceRadius, _who, _signed, _share, dt);
            }

            // The pictures over the places make room for the duel.
            _signs.Show(_choice, _spots, _onPad, _there, _duel.Now == LastDuel.Part.None && !_scene.Holds, dt);
        }

        void HoldAll(IReadOnlyList<PlayerController> players)
        {
            foreach (PlayerController player in players)
            {
                Hold(player);
            }
        }

        void Hold(PlayerController player)
        {
            if (player == null || player.InputSource == null || player.InputSource.Scripted != null)
            {
                return;
            }

            player.InputSource.Scripted = Vector2.zero;
            if (!_held.Contains(player))
            {
                _held.Add(player);
            }
        }

        void Release(PlayerController player)
        {
            if (_held.Remove(player) && player != null && player.InputSource != null)
            {
                player.InputSource.Scripted = null;
            }
        }

        void ReleaseAll()
        {
            for (int i = _held.Count - 1; i >= 0; i--)
            {
                Release(_held[i]);
            }
        }

        void OnDisable()
        {
            // Once they travel on, the way out leads them.
            if (!_gone)
            {
                ReleaseAll();
            }
        }

        void OnDestroy()
        {
            foreach (ConfirmButton button in _buttons)
            {
                button.Dispose();
            }

            _buttons.Clear();
        }
    }
}
