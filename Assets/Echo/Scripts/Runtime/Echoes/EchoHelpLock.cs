using System;
using System.Collections.Generic;
using Echo.Menus;
using Echo.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Echoes
{
    /// <summary>
    /// Which helping hands an echo can lend yet (N431). Players learn them on the Tangled Mile, halfway through the journey: in the stages
    /// before it none is open, there each opens at its own lesson, and after it, and wherever one only practises, all are. That goes by the
    /// stage and not by the journey, because the stages before were built without the longer jump.
    /// </summary>
    public static class EchoHelpLock
    {
        static int _stage;
        static int _open;

        /// <summary>A lesson has just opened this one, for everybody.</summary>
        public static event Action<EchoHelpKind> Opened;

        public static bool IsOpen(EchoHelpKind kind)
        {
            Scene stage = SceneManager.GetActiveScene();
            return IsOpenIn(stage.name) || (_stage == stage.handle && (_open & Bit(kind)) != 0);
        }

        /// <summary>From now on, as long as this stage is loaded.</summary>
        public static void Open(EchoHelpKind kind)
        {
            if (kind == EchoHelpKind.None || IsOpen(kind))
            {
                return;
            }

            int stage = SceneManager.GetActiveScene().handle;
            _open = (_stage == stage ? _open : 0) | Bit(kind);
            _stage = stage;
            Opened?.Invoke(kind);
        }

        static readonly List<Func<Vector3, bool>> Still = new List<Func<Vector3, bool>>();

        /// <summary>Over some ground no echo can push anybody, because its riddle is the way across. Take it back with <see cref="Free"/>.</summary>
        public static void Hold(Func<Vector3, bool> ground) => Still.Add(ground);

        public static void Free(Func<Vector3, bool> ground) => Still.Remove(ground);

        public static bool PushesAt(Vector3 place)
        {
            foreach (Func<Vector3, bool> ground in Still)
            {
                if (ground(place))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>All of them are open there from the start.</summary>
        public static bool IsOpenIn(string scene)
        {
            string[] journey = JourneySaveData.CampaignStages;
            int at = Array.IndexOf(journey, scene), lessons = Array.IndexOf(journey, SceneNames.TangledMile);
            return at < 0 || at > lessons;
        }

        static int Bit(EchoHelpKind kind) => 1 << (int)kind;
    }
}
