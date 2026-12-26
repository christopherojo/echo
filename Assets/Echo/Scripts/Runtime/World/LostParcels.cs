using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.World
{
    /// <summary>
    /// What was lost in a stage and lies about for whoever looks round (<see cref="StageCollectiblesCatalog"/>): lost parcels on the
    /// mountain, glass floats in the salt pans, and so on. Any player picks one up; it counts for the party, and the page at the
    /// stage's end knows who it was. Some lie in a box, one is handed over by somebody. Once all are found they become the
    /// stage's star. Found ones stay found after a wipe. Puts itself into every stage that has something to find.
    /// </summary>
    public sealed class LostParcels : MonoBehaviour, IStageWork
    {
        sealed class Thing
        {
            public FindSpot Spot;
            public Transform Body;
            public Transform Box;
            public BreakableCrate Crate;
            public SmallLight Glow;
            public Vector3 Ground;

            /// <summary>Where it hovers, and where it hops from to get there.</summary>
            public Vector3 Place;
            public Vector3 From;
            public float Hop = 1f;
            public bool Loose;
            public float Near;
            public int TakenBy = -1;
            public Transform Taker;
            public float Gone;
        }

        /// <summary>It flies to whoever picked it up in this time (s).</summary>
        const float TakeTime = 0.28f;

        /// <summary>It is a stage's ground and not a wall that something can lie on.</summary>
        const float LevelEnough = 0.6f;

        readonly List<Thing> _things = new List<Thing>();
        ThingsToFindConfig _config;
        StageFindLook _look;
        PlayerJoinManager _joinManager;
        SlagField _slag;
        Vector3 _lastPlace;
        float _untilStar = -1f;

        /// <summary>Those of the stage that is played now; null where there is nothing to find.</summary>
        public static LostParcels Current { get; private set; }

        public int Found { get; private set; }
        public int Total => _things.Count;
        public string Scene { get; private set; }
        public StageFindLook Look => _look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            Current = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ThingsToFindConfig config = ThingsToFindConfig.Load();
            StageFindLook look = config.LookOf(scene.name);
            StageCollectibleInfo stage = StageCollectiblesCatalog.ForStage(scene.name);
            PlayerJoinManager party = FindAnyObjectByType<PlayerJoinManager>();
            if (look == null || look.Model == null || !stage.HasCollectibles || party == null)
            {
                return;
            }

            // A scene built before they put themselves out has its own.
            foreach (LostParcels old in FindObjectsByType<LostParcels>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }

            var root = new GameObject("Things To Find");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<LostParcels>().PutOut(scene.name, config, look, party, stage.Spots);
        }

        /// <summary>Which player found that one; -1 while it is still out there.</summary>
        public int FinderOf(int thing) => _things[thing].TakenBy;

        /// <summary>Where that one hovers, or will once it is out of its box, hand or ground.</summary>
        public Vector3 PlaceOf(int thing) => _things[thing].Place;

        public FindKind KindOf(int thing) => _things[thing].Spot.Kind;

        /// <summary>It can be picked up by going there.</summary>
        public bool IsOut(int thing) => _things[thing].Loose && _things[thing].Hop >= 1f;

        /// <summary>The box it lies in; null for one that isn't in a box.</summary>
        public BreakableCrate BoxOf(int thing) => _things[thing].Crate;

        /// <summary>Two bits for each thing: 0 it lies where it was put, 1 and 2 who found it, 3 out of its box or the ground, and nobody has it.</summary>
        const int Bits = 2, Out = 3;

        public int Done
        {
            get
            {
                int done = 0;
                for (int i = 0; i < _things.Count; i++)
                {
                    Thing thing = _things[i];
                    bool isOut = thing.Loose && (thing.Spot.Kind == FindKind.Boxed || thing.Spot.Kind == FindKind.Sealed);
                    done |= (thing.TakenBy >= 0 ? thing.TakenBy + 1 : isOut ? Out : 0) << Bits * i;
                }

                return done;
            }
        }

        public void SetDone(int done)
        {
            for (int i = 0; i < _things.Count; i++)
            {
                Thing thing = _things[i];
                int how = done >> Bits * i & Out;
                if (how == 0)
                {
                    continue;
                }

                thing.Loose = true;
                if (thing.Box != null)
                {
                    Destroy(thing.Box.gameObject);
                }

                if (how == Out)
                {
                    thing.Body.position = thing.Place;
                }
                else
                {
                    thing.TakenBy = how - 1;
                    thing.Gone = 1f;
                    Found++;
                }

                thing.Body.gameObject.SetActive(how == Out);
            }
        }

        public void PutOut(string scene, ThingsToFindConfig config, StageFindLook look, PlayerJoinManager joinManager, IReadOnlyList<FindSpot> spots)
        {
            Current = this;
            Scene = scene;
            _config = config;
            _look = look;
            _joinManager = joinManager;
            Physics.SyncTransforms();
            for (int i = 0; i < spots.Count; i++)
            {
                _things.Add(Lay(spots[i], i));
            }
        }

        void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        // ---- Where they lie ---------------------------------------------------------------------------------------

        Thing Lay(FindSpot spot, int number)
        {
            bool held = spot.Kind == FindKind.Given;
            var thing = new Thing { Spot = spot, Ground = held ? GroundAt(spot.At, spot.At) : Free(spot.At), Loose = spot.Kind == FindKind.Open };
            thing.Place = thing.Ground + Vector3.up * _config.Hover;
            thing.Body = new GameObject($"Find {number + 1}").transform;
            thing.Body.SetParent(transform, false);
            thing.Body.position = held ? thing.Ground + Vector3.up * _config.HandHeight : thing.Place;
            Dress(_look.Model, thing.Body);
            if (_config.GlowReach > 0f)
            {
                thing.Glow = thing.Body.gameObject.AddComponent<SmallLight>();
                thing.Glow.SetColor(_look.Color * 1.4f);
                thing.Glow.SetReach(_config.GlowReach);
            }

            if (spot.Kind == FindKind.Boxed)
            {
                if (_config.Box != null)
                {
                    PutInBox(thing, number);
                }
                else
                {
                    thing.Loose = true;
                }
            }
            else if (spot.Kind == FindKind.Sealed)
            {
                _slag = FindAnyObjectByType<SlagField>();
                thing.Loose = _slag == null;
                thing.Body.gameObject.SetActive(thing.Loose);
            }

            return thing;
        }

        void PutInBox(Thing thing, int number)
        {
            thing.Box = new GameObject($"Box Of Find {number + 1}").transform;
            thing.Box.SetPositionAndRotation(thing.Ground, Quaternion.Euler(0f, 24f + number * 37f, 0f));
            SceneManager.MoveGameObjectToScene(thing.Box.gameObject, gameObject.scene);
            Dress(_config.Box, thing.Box);
            var solid = thing.Box.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, 0.4f, 0f);
            solid.size = new Vector3(0.88f, 0.8f, 0.8f);
            thing.Crate = thing.Box.gameObject.AddComponent<BreakableCrate>();
            thing.Body.gameObject.SetActive(false);
        }

        static void Dress(GameObject model, Transform holder)
        {
            GameObject body = Instantiate(model, holder, false);
            foreach (Renderer part in body.GetComponentsInChildren<Renderer>())
            {
                // Small, and many stages are close to what they may cost.
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>The nearest place somebody can stand; the spot's own ground if there is none.</summary>
        static Vector3 Free(Vector3 spot)
        {
            for (float far = 0f; far < 2.6f; far += 0.6f)
            {
                for (int turn = 0; turn < (far > 0f ? 8 : 1); turn++)
                {
                    Vector3 at = GroundAt(spot + Quaternion.Euler(0f, turn * 45f, 0f) * Vector3.forward * far, Vector3.positiveInfinity);
                    if (!float.IsInfinity(at.y) && !Physics.CheckCapsule(at + Vector3.up * 0.55f, at + Vector3.up * 1.4f, 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        return at;
                    }
                }
            }

            return GroundAt(spot, spot);
        }

        /// <summary>The level ground nearest in height to that place: there may be a roof above it, or a river below.</summary>
        static Vector3 GroundAt(Vector3 at, Vector3 otherwise)
        {
            Vector3 best = otherwise;
            float nearest = float.MaxValue;
            foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 2.2f, Vector3.down, 5.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                float off = Mathf.Abs(hit.point.y - at.y);
                if (hit.normal.y >= LevelEnough && !(hit.collider is CharacterController) && off < nearest)
                {
                    nearest = off;
                    best = hit.point;
                }
            }

            return best;
        }

        // ---- From day to day --------------------------------------------------------------------------------------

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            for (int i = 0; i < _things.Count; i++)
            {
                Thing thing = _things[i];
                if (thing.TakenBy >= 0)
                {
                    FlyToTaker(thing, deltaTime);
                    continue;
                }

                if (!thing.Loose)
                {
                    WaitForSomebody(thing, i, deltaTime);
                    continue;
                }

                if (thing.Hop < 1f)
                {
                    HopOut(thing, deltaTime);
                    continue;
                }

                PlayerController finder = SomebodyAt(thing.Place, _config.Reach, _config.ReachHeight);
                if (finder != null)
                {
                    Take(thing, i, finder);
                    continue;
                }

                Sway(thing, thing.Place, i);
            }

            if (_untilStar > 0f)
            {
                _untilStar -= deltaTime;
                if (_untilStar <= 0f)
                {
                    StageStarShow.Play(_lastPlace, _config, _look, Total);
                }
            }
        }

        void Sway(Thing thing, Vector3 place, int number)
        {
            // Each a little out of step with the next.
            float time = Time.time + number * 0.7f;
            thing.Body.SetPositionAndRotation(place + Vector3.up * (_config.Bob * Mathf.Sin(time * _config.BobRate * Mathf.PI * 2f)), Quaternion.Euler(0f, time * _config.Turn, 0f));
        }

        void WaitForSomebody(Thing thing, int number, float deltaTime)
        {
            switch (thing.Spot.Kind)
            {
                case FindKind.Boxed when thing.Crate == null || thing.Crate.IsBroken:
                    LetOut(thing, thing.Ground + Vector3.up * 0.35f);
                    break;
                case FindKind.Sealed when _slag == null || _slag.BottomMainRewardRevealed:
                    LetOut(thing, thing.Ground + Vector3.down * 0.4f);
                    ShardBurst.Spawn(_config.Chips, thing.Ground + Vector3.up * 0.2f, Vector3.up, _look.Color, Color.white, 26, 6f, 0.2f);
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.7f, pitchJitter: 0f, cooldown: 0f, worldPos: thing.Ground);
                    break;
                case FindKind.Given:
                    Vector3 hand = thing.Ground + Vector3.up * _config.HandHeight;
                    PlayerController near = SomebodyAt(hand, _config.GiveReach, _config.ReachHeight + 1f);
                    thing.Near = near != null ? thing.Near + deltaTime : 0f;
                    if (near != null && thing.Near >= _config.GiveAfter)
                    {
                        // Tossed to them, short of where they stand.
                        Vector3 to = near.transform.position - thing.Ground;
                        to.y = 0f;
                        Vector3 lands = GroundAt(thing.Ground + to * 0.7f, thing.Ground + to * 0.7f);
                        thing.Place = lands + Vector3.up * _config.Hover;
                        LetOut(thing, thing.Body.position);
                        SoundPlayer.PlayCue(lib => lib.Roll, volume: 0.4f, pitchJitter: 0f, cooldown: 0f, worldPos: hand);
                    }
                    else
                    {
                        Sway(thing, hand, number);
                    }

                    break;
            }
        }

        void LetOut(Thing thing, Vector3 from)
        {
            thing.Loose = true;
            thing.From = from;
            thing.Hop = 0f;
            thing.Body.gameObject.SetActive(true);
            HopOut(thing, 0f);
        }

        void HopOut(Thing thing, float deltaTime)
        {
            thing.Hop = Mathf.Min(1f, thing.Hop + deltaTime / _config.HopTime);
            float t = thing.Hop;
            Vector3 at = Vector3.Lerp(thing.From, thing.Place, t) + Vector3.up * (_config.HopHeight * 4f * t * (1f - t));
            thing.Body.SetPositionAndRotation(at, Quaternion.Euler(0f, t * 540f, 0f));
        }

        PlayerController SomebodyAt(Vector3 place, float reach, float height)
        {
            PlayerController nearest = null;
            float best = reach;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 offset = player.transform.position - place;
                float away = new Vector2(offset.x, offset.z).magnitude;
                if (Mathf.Abs(offset.y) <= height && away <= best)
                {
                    best = away;
                    nearest = player;
                }
            }

            return nearest;
        }

        // ---- Found ------------------------------------------------------------------------------------------------

        void Take(Thing thing, int number, PlayerController finder)
        {
            thing.TakenBy = finder.PlayerIndex;
            thing.Taker = finder.transform;
            thing.From = thing.Body.position;
            Found++;
            StageStats.Current?.RecordFind(finder.PlayerIndex);
            JourneySave.RecordHareCaught(StageStars.IdOf(Scene, number));
            Vector3 at = thing.Place;
            ShardBurst.Spawn(_config.Chips, at, Vector3.up, _look.Color, Color.Lerp(_look.Color, Color.white, 0.6f), 14, 3.6f, 0.13f);
            if (_look.Rings)
            {
                SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.7f, pitchJitter: 0.02f, cooldown: 0f, worldPos: at);
            }
            else
            {
                SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0f, worldPos: at);
            }

            FindCount.Show(at + Vector3.up * 0.7f, Found, Total, _look.Picture, finder.Color, _config.CountTime);
            if (Found == Total)
            {
                _lastPlace = thing.Ground;
                _untilStar = 0.5f;
            }
        }

        static void FlyToTaker(Thing thing, float deltaTime)
        {
            if (thing.Gone >= 1f)
            {
                return;
            }

            thing.Gone = Mathf.Min(1f, thing.Gone + deltaTime / TakeTime);
            if (thing.Gone >= 1f || thing.Taker == null)
            {
                thing.Gone = 1f;
                thing.Body.gameObject.SetActive(false);
                return;
            }

            thing.Body.position = Vector3.Lerp(thing.From, thing.Taker.position + Vector3.up, thing.Gone * thing.Gone);
            thing.Body.localScale = Vector3.one * (1f - 0.8f * thing.Gone);
        }
    }
}
