using System;
using System.Collections.Generic;
using Echo.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Echo.Session
{
    /// <summary>The lights on the pads of everybody who plays in this stage (<see cref="PadLights"/>). On the title it is <see cref="Echo.Menus.TitlePair"/> that shows them.</summary>
    [DefaultExecutionOrder(300)]
    public sealed class PartyLights : MonoBehaviour
    {
        readonly PadLights _lights = new PadLights();
        readonly List<IReadOnlyList<InputDevice>> _seats = new List<IReadOnlyList<InputDevice>>(PlayerDeviceRoster.MaxPlayers);
        PlayerJoinManager _party;
        Func<int, bool> _shakes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            PlayerJoinManager party = FindAnyObjectByType<PlayerJoinManager>();
            if (party != null && !party.TryGetComponent(out PartyLights _))
            {
                party.gameObject.AddComponent<PartyLights>()._party = party;
            }
        }

        void Awake() => _shakes = Shakes;

        void LateUpdate()
        {
            _seats.Clear();
            foreach (PlayerController player in _party.Players)
            {
                _seats.Add(player != null && player.InputSource != null ? player.InputSource.Devices : Array.Empty<InputDevice>());
            }

            _lights.Tick(_seats, _shakes, Time.unscaledDeltaTime);
        }

        bool Shakes(int player) => _party.Players[player] != null && _party.Players[player].TryGetComponent(out Rumble rumble) && rumble.Strength > 0f;

        void OnApplicationQuit() => _lights.Rest();
    }
}
