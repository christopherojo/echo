using System;
using System.Collections.Generic;
using Echo.Bosses;
using Echo.Mile;
using Echo.Player;
using Echo.Session;
using Echo.Valley;
using Echo.World;
using UnityEngine;

namespace Echo.Level
{
    /// <summary>
    /// The riddles of a stage, and the next of them done for a party that can't work it out (N376, the testing page). It is done
    /// where it stands and in the middle of play: nobody is moved. The camera shows it if it is out of the picture, and it is
    /// saved, as nobody will do it again by themselves.
    /// </summary>
    public sealed class Riddles : MonoBehaviour
    {
        /// <summary>How long the camera shows one that is out of the picture (s).</summary>
        const float Shown = 2.2f;

        /// <summary>So long it waits whether the thing itself, or the gate it opens, wants to be looked at (s).</summary>
        const float LooksAfter = 0.12f;

        /// <summary>So close to the picture's edge it counts as out of it (share of the picture).</summary>
        const float Edge = 0.06f;

        /// <summary>
        /// Where the way north doesn't say what comes first. Ashforge winds round its hub; the salt gate's seals and the homes of
        /// the valley may be done in any order. The lessons of the couriers' road say it themselves (<see cref="IRiddleStep"/>).
        /// </summary>
        static readonly Dictionary<Type, int> Steps = new Dictionary<Type, int>
        {
            [typeof(HandWheel)] = 1, [typeof(SlagField)] = 2, [typeof(CastingYard)] = 3, [typeof(CastGear)] = 4,
            [typeof(BellSeal)] = 1, [typeof(LeverSeal)] = 1, [typeof(ValveSeal)] = 1,
            [typeof(MillHome)] = 1, [typeof(WashingHome)] = 1, [typeof(MarketHome)] = 1,
            [typeof(SealGate)] = 5,
        };

        /// <summary>One done for them, and how far it was when that was last saved.</summary>
        sealed class Helped
        {
            public IRiddle Riddle;
            public int Kept = int.MinValue;

            /// <summary>One that has fallen to nothing stays as it was.</summary>
            public int Done => Riddle is Component thing && thing == null ? Kept : Riddle is IStageWork work ? work.Done : 0;
        }

        readonly List<Helped> _helped = new List<Helped>();
        readonly HashSet<MechanismCameraFocus> _looksBefore = new HashSet<MechanismCameraFocus>();
        PlayerJoinManager _party;
        Vector3 _place;
        float _untilLook;

        /// <summary>The one of this party's stage, made when it is first asked for.</summary>
        public static Riddles Of(PlayerJoinManager party)
        {
            if (!party.TryGetComponent(out Riddles there))
            {
                there = party.gameObject.AddComponent<Riddles>();
                there._party = party;
            }

            return there;
        }

        /// <summary>All that stand in the stage, solved or not, in no particular order.</summary>
        public List<IRiddle> All()
        {
            var all = new List<IRiddle>();
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                all.AddRange(root.GetComponentsInChildren<IRiddle>(false));
            }

            return all;
        }

        /// <summary>The first one that still bars the way; null if nothing is left to work out.</summary>
        public IRiddle Next()
        {
            List<IRiddle> all = All();
            int next = RiddleOrder.Next(all.ConvertAll(riddle => new RiddleSpot(StepOf(riddle), riddle.Place.z, Away(riddle.Place), riddle.IsSolved)));
            return next < 0 ? null : all[next];
        }

        /// <summary>Does the next one for them.</summary>
        /// <returns>Which one it was; null if nothing is left.</returns>
        public IRiddle SolveNext()
        {
            IRiddle next = Next();
            if (next == null)
            {
                return null;
            }

            _looksBefore.Clear();
            _looksBefore.UnionWith(Looks());
            _place = next.Place;
            _untilLook = LooksAfter;
            next.Solve();
            _helped.Add(new Helped { Riddle = next });
            Keep();
            return next;
        }

        static int StepOf(IRiddle riddle) => riddle is IRiddleStep own ? own.Step : Steps.TryGetValue(riddle.GetType(), out int step) ? step : 0;

        /// <summary>How far the nearest of them who is on their feet has to go to it (m).</summary>
        float Away(Vector3 place)
        {
            float nearest = float.MaxValue;
            foreach (PlayerController player in _party.Players)
            {
                if (player != null && !player.IsDead)
                {
                    nearest = Mathf.Min(nearest, Vector3.Distance(player.transform.position, place));
                }
            }

            return nearest;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            Look();
            Keep();
        }

        /// <summary>Many show by themselves what they open; two looks at once would show neither.</summary>
        void Look()
        {
            if (_untilLook <= 0f || (_untilLook -= Time.deltaTime) > 0f)
            {
                return;
            }

            foreach (MechanismCameraFocus look in Looks())
            {
                if (!_looksBefore.Contains(look))
                {
                    return;
                }
            }

            if (!IsInPicture(_place))
            {
                MechanismCameraFocus.Play(this, _place, Shown);
            }
        }

        static MechanismCameraFocus[] Looks() => FindObjectsByType<MechanismCameraFocus>(FindObjectsSortMode.None);

        static bool IsInPicture(Vector3 place)
        {
            Camera view = Camera.main;
            if (view == null)
            {
                return true;
            }

            Vector3 at = view.WorldToViewportPoint(place);
            return at.z > 0f && at.x > Edge && at.x < 1f - Edge && at.y > Edge && at.y < 1f - Edge;
        }

        /// <summary>Some take a while until they stay done: a bridge has to be up, a pole has to stand. It is saved once more then.</summary>
        void Keep()
        {
            bool isNew = false;
            foreach (Helped one in _helped)
            {
                isNew |= one.Done != one.Kept && one.Riddle.IsSolved;
            }

            if (!isNew || PartyReturn.Here == null || PartyFight.EveryoneDown(_party.Players))
            {
                return;
            }

            foreach (Helped one in _helped)
            {
                one.Kept = one.Done;
            }

            PartyReturn.Here.Save();
        }
    }
}
