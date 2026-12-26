using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Progression;
using Echo.Session;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Level
{
    /// <summary>
    /// Everything in a stage that can be done and stays done (<see cref="IStageWork"/>). At a checkpoint the save asks what is
    /// done by then; after Continue each of them is put there again, at once and before anybody sees it. A thing is known by its
    /// kind and its place in the scene as the builders name it; what the save knows and the stage doesn't is left alone.
    /// One for each stage, made by itself wherever a party can play.
    /// </summary>
    [DefaultExecutionOrder(-32000)]
    public sealed class StageWorks : MonoBehaviour
    {
        PlayerJoinManager _party;
        SavedCheckpoint _from;
        List<KeyValuePair<string, IStageWork>> _works;

        /// <summary>Everything that can be done here, by its id.</summary>
        public IReadOnlyList<KeyValuePair<string, IStageWork>> All => _works ??= Find(gameObject.scene);

        public static StageWorks Attach(PlayerJoinManager party)
        {
            if (!party.TryGetComponent(out StageWorks there))
            {
                there = party.gameObject.AddComponent<StageWorks>();
                there._party = party;
            }

            return there;
        }

        /// <summary>The stage goes on from this checkpoint as soon as everything in it has started.</summary>
        public void GoOnFrom(SavedCheckpoint checkpoint)
        {
            _from = checkpoint;
            enabled = true;
        }

        /// <summary>What is done now.</summary>
        public List<SavedWork> Done() => DoneOf(All);

        void Update()
        {
            enabled = false;
            // Before anybody moves house: by its first place a thing is known.
            _works ??= Find(gameObject.scene);
            if (_from != null)
            {
                PutBack(_works, _from.Boss != null ? _from.Boss.WorksOf(_works.Select(work => work.Key)) : _from.Works);
                _from = null;
                _party.StandAtCheckpoint();
                SoundPlayer.EndWaking();
                SharedCameraRig rig = FindAnyObjectByType<SharedCameraRig>();
                if (rig != null)
                {
                    rig.Cut();
                }
            }
        }

        public static List<SavedWork> DoneOf(IEnumerable<KeyValuePair<string, IStageWork>> works)
        {
            var done = new List<SavedWork>();
            foreach (KeyValuePair<string, IStageWork> work in works)
            {
                int far = IsGone(work.Value) ? 0 : work.Value.Done;
                if (far != 0)
                {
                    done.Add(new SavedWork { Id = work.Key, Done = far });
                }
            }

            return done;
        }

        /// <summary>One that fails must not keep the others from it.</summary>
        public static void PutBack(IReadOnlyList<KeyValuePair<string, IStageWork>> works, IReadOnlyList<SavedWork> saved)
        {
            Dictionary<string, int> done = saved.Where(work => work != null && !string.IsNullOrEmpty(work.Id) && work.Done != 0)
                .GroupBy(work => work.Id).ToDictionary(same => same.Key, same => same.First().Done, StringComparer.Ordinal);
            foreach (KeyValuePair<string, IStageWork> work in works)
            {
                if (IsGone(work.Value) || !done.TryGetValue(work.Key, out int far))
                {
                    continue;
                }

                try
                {
                    work.Value.SetDone(far);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, work.Value as UnityEngine.Object);
                }
            }
        }

        static List<KeyValuePair<string, IStageWork>> Find(Scene scene)
        {
            var found = new List<KeyValuePair<string, IStageWork>>();
            var names = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (IStageWork work in root.GetComponentsInChildren<IStageWork>(true))
                {
                    string name = NameOf((Component)work);
                    names.TryGetValue(name, out int same);
                    names[name] = same + 1;
                    found.Add(new KeyValuePair<string, IStageWork>(same == 0 ? name : $"{name}#{same + 1}", work));
                }
            }

            return found;
        }

        static string NameOf(Component work)
        {
            string path = work.name;
            for (Transform above = work.transform.parent; above != null; above = above.parent)
            {
                path = above.name + "/" + path;
            }

            return $"{work.GetType().Name}:{path}";
        }

        static bool IsGone(IStageWork work) => work == null || work is UnityEngine.Object thing && thing == null;
    }
}
