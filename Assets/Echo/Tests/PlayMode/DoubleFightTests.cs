using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The players' own double, in a hall of its own, through the players' own buttons.</summary>
    public class DoubleFightTests : HandsOnTests
    {
        const string Hall = "Assets/Echo/Scenes/DoubleHall.unity";
        readonly List<DoubleEventKind> _told = new List<DoubleEventKind>();
        readonly List<DoubleHit> _struck = new List<DoubleHit>();
        DoubleFight _fight;

        DoubleBrain Brain => _fight.Brain;

        public override void Setup()
        {
            base.Setup();
            Time.captureFramerate = 60;
        }

        public override void TearDown()
        {
            Time.captureFramerate = 0;
            base.TearDown();
        }

        static float[] Only(params GuardMove[] moves)
        {
            var shares = new float[MoveLedger.Moves];
            foreach (GuardMove move in moves)
            {
                shares[(int)move] = 1f / moves.Length;
            }

            return shares;
        }

        /// <param name="plain">One attack after another and none of its tricks, for what has to come out the same every time.</param>
        IEnumerator Enter(float[] one, float[] two, bool plain = true)
        {
            yield return Load(Hall);
            _told.Clear();
            _struck.Clear();
            _fight = Object.FindAnyObjectByType<DoubleFight>();
            _fight.Pretend = new[] { one, two ?? one };
            _fight.Seed = 5;
            BossChain.Singly = plain;
            _fight.Happened += told => _told.Add(told.Kind);
            _fight.Struck += _struck.Add;
            if (two != null)
            {
                yield return Join();
            }
        }

        /// <summary>Begins and skips nothing: the entrance is part of it.</summary>
        IEnumerator Fight(Vector3 one, Vector3 two)
        {
            Put(One, one);
            if (Party.Players.Count > 1)
            {
                Put(Two, two);
            }

            _fight.Begin();
            yield return Until(() => _fight.Stage == DoubleStage.Fighting, 9f, "the entrance ends");
        }

        void Heal()
        {
            foreach (PlayerController player in Party.Players)
            {
                player.Life.Health.Restore();
            }
        }

        IEnumerator Unhurt(System.Func<bool> done, float maxSeconds, string what) => Until(() =>
        {
            Heal();
            return done();
        }, maxSeconds, what);

        /// <summary>Takes its health down to a share of it, with blows out of nowhere.</summary>
        void Wear(float share)
        {
            for (int i = 0; i < 400 && Brain.Health > Brain.MaxHealth * share; i++)
            {
                Brain.Strike(0, (GuardMove)(i % MoveLedger.Attacks), 0, 6f, Brain.Body.At - Brain.Body.Forward, false, 0f, Time.time, echo: true);
            }
        }

        [UnityTest]
        public IEnumerator It_comes_out_of_a_memory_when_somebody_walks_in()
        {
            yield return Enter(Only(GuardMove.Heavy), Only(GuardMove.Aerial));
            int started = 0;
            _fight.Started += () => started++;
            yield return For(0.5f);
            Assert.That(_fight.Stage, Is.EqualTo(DoubleStage.Waiting), "nobody is in yet");

            for (float t = 0f; t < 3f && _fight.Stage == DoubleStage.Waiting; t += Time.deltaTime)
            {
                Keys.Stick = Pad.Stick = Vector2.up;
                yield return Frame();
            }

            Keys.Stick = Pad.Stick = Vector2.zero;
            Assert.That(_fight.Stage, Is.EqualTo(DoubleStage.Entrance));
            Assert.That(started, Is.EqualTo(1));
            yield return For(1f);
            Assert.That(_fight.Story.ShowsSelves, Is.True, "a light of each of them steps out of them");
            Assert.That(_fight.Ghosts.Count(ghost => ghost.IsShown), Is.EqualTo(2), "one for each");
            yield return Until(() => _fight.Stage == DoubleStage.Fighting, 8f, "it fights");
            Assert.That(_fight.Story.ShowsSelves, Is.False);
            Assert.That(_fight.Ghosts.Any(ghost => ghost.IsShown), Is.False, "they have become it");
            Assert.That(_struck, Is.Empty, "the entrance hurts nobody");
            Assert.That(_fight.Body.PiecesOut, Is.Zero, "it comes whole");
            yield return For(0.1f);
            Assert.That(_fight.Bar.Shown, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator Whoever_stands_still_is_struck([Values(GuardMove.LightCombo, GuardMove.Heavy, GuardMove.ChargedHeavy, GuardMove.JumpingHeavy,
            GuardMove.RollingLunge, GuardMove.DashSlash, GuardMove.Aerial)] GuardMove move)
        {
            yield return Enter(Only(move), Only(move));
            yield return Fight(new Vector3(-2f, 0f, -6f), new Vector3(2f, 0f, -6f));
            float before = 100f;
            yield return Until(() =>
            {
                before = Mathf.Min(One.Life.Health.Current, Two.Life.Health.Current);
                return _struck.Count > 0;
            }, 8f, $"{move} lands");
            yield return Frame();
            float after = Mathf.Min(One.Life.Health.Current, Two.Life.Health.Current);
            Assert.That(_struck[0].Stroke.Move, Is.EqualTo(move));
            Assert.That(100f - after, Is.EqualTo(_struck.Where(hit => hit.Id == _struck[0].Id).Sum(hit => hit.Damage)).Within(0.01f), $"before {before}");
            yield return Unhurt(() => Brain.IsOpen, 4f, "and then it stands open");
        }

        [UnityTest]
        public IEnumerator Each_attack_has_its_answer([Values(GuardMove.LightCombo, GuardMove.Heavy, GuardMove.ChargedHeavy, GuardMove.JumpingHeavy,
            GuardMove.RollingLunge, GuardMove.DashSlash, GuardMove.Aerial)] GuardMove move)
        {
            yield return Enter(Only(move), null);
            yield return Fight(new Vector3(0f, 0f, -5f), default);
            yield return Until(() => Brain.Body.Act == DoubleAct.Attack && Brain.Body.Stroke.Rhythm == DoubleRhythm.Plain, 9f, "it attacks");
            DoubleStroke stroke = Brain.Body.Stroke;
            _struck.Clear();
            Heal();
            int pressed = -1;
            while (Brain.Body.Act == DoubleAct.Attack && Brain.Body.Stroke == stroke)
            {
                float left = stroke.AllBlows[stroke.Next].At - stroke.Time;
                Pad.Held = Act.None;
                Vector2 off = new Vector2(One.transform.position.x, One.transform.position.z) - Brain.Body.At;
                switch (move)
                {
                    case GuardMove.ChargedHeavy:
                        // Up to its second flash a heavy blow ends the charge.
                        Pad.Stick = -off.normalized * 0.3f;
                        Pad.Held = off.magnitude < 2.2f && pressed < 0 ? Act.Heavy : Act.None;
                        pressed = Pad.Held == Act.Heavy ? 0 : pressed;
                        break;
                    case GuardMove.JumpingHeavy:
                        // Under it, and out behind it.
                        Pad.Stick = left < 0.4f ? off.magnitude > 0.4f ? off.normalized : -Brain.Body.Forward : Vector2.zero;
                        break;
                    default:
                        // A parry has to face the blow, and the dash slash comes from behind.
                        Pad.Stick = left < (move == GuardMove.DashSlash ? 0.45f : 0.3f) && off.magnitude > 0.8f ? -off.normalized * 0.3f : Vector2.zero;
                        if (left < 0.1f && left > 0f && pressed != stroke.Next)
                        {
                            Pad.Held = Act.Parry;
                            pressed = stroke.Next;
                        }

                        break;
                }

                yield return Frame();
            }

            // What it tells comes with its next step.
            Pad.Stick = Vector2.zero;
            Pad.Held = Act.None;
            yield return Frame();
            Assert.That(One.Life.Health.Current, Is.EqualTo(100f).Within(0.01f), "the right answer keeps you whole");
            Assert.That(Brain.IsOpen, Is.True, $"it ends open, but does {Brain.Body.Act}");
            if (move == GuardMove.ChargedHeavy)
            {
                Assert.That(_told, Has.Member(DoubleEventKind.ChargeBroken));
                Assert.That(Brain.Body.Lasts, Is.GreaterThanOrEqualTo(_fight.Config.BrokenOpen));
            }
            else if (move != GuardMove.JumpingHeavy)
            {
                Assert.That(_told, Has.Member(DoubleEventKind.Parried));
            }
        }

        [UnityTest]
        public IEnumerator A_blow_on_its_sword_costs_it_something_and_one_sees_it()
        {
            yield return Enter(Only(GuardMove.LightCombo, GuardMove.Aerial), null);
            yield return Fight(new Vector3(0f, 0f, -4f), default);
            float before = Brain.Health, lost = 0f;
            yield return Unhurt(() =>
            {
                lost = before - Brain.Health;
                before = Brain.Health;
                Pad.Stick = (Brain.Body.At - new Vector2(One.transform.position.x, One.transform.position.z)).normalized * 0.4f;
                Pad.Held = !Brain.IsOpen && Time.time % 0.5f < 0.06f ? Act.Light : Act.None;
                return _fight.Body.Rings > 0;
            }, 25f, "a blade meets its sword");
            Pad.Stick = Vector2.zero;
            Pad.Held = Act.None;
            Assert.That(lost + before - Brain.Health, Is.GreaterThan(1f));
            Assert.That(Brain.Strain, Is.GreaterThan(0f), "its sword gets looser");
            yield return Frame();
            Assert.That(_fight.Bar.Shown, Is.LessThan(1f));
        }

        [UnityTest]
        public IEnumerator What_it_knows_does_less_and_what_it_does_not_know_breaks_a_piece_out()
        {
            yield return Enter(Only(GuardMove.LightCombo, GuardMove.Aerial), null);
            yield return Fight(new Vector3(0f, 0f, -4f), default);

            IEnumerator Blow(Act act)
            {
                yield return Unhurt(() => Brain.IsOpen && Brain.Body.Time < 0.05f, 25f, "it is open");
                Vector2 at = Brain.Body.At - (Brain.Body.At - new Vector2(One.transform.position.x, One.transform.position.z)).normalized * 1.4f;
                Put(One, new Vector3(at.x, 0f, at.y));
                yield return Frame();
                for (float t = 0f; t < 0.45f; t += Time.deltaTime)
                {
                    Pad.Stick = (Brain.Body.At - new Vector2(One.transform.position.x, One.transform.position.z)).normalized * 0.3f;
                    Pad.Held = t < 0.06f ? act : Act.None;
                    Heal();
                    yield return Frame();
                }

                Pad.Stick = Vector2.zero;
            }

            float health = Brain.Health;
            yield return Blow(Act.Light);
            float known = health - Brain.Health;
            Assert.That(known, Is.InRange(4f, 10f), "your usual cut gets through, but not all of it");
            Assert.That(_fight.Body.PiecesOut, Is.Zero);

            health = Brain.Health;
            yield return Blow(Act.Heavy);
            float unknown = health - Brain.Health;
            Assert.That(unknown, Is.GreaterThan(known * 1.5f));
            Assert.That(_told, Has.Member(DoubleEventKind.PieceLost));
            Assert.That(_fight.Body.PiecesOut, Is.GreaterThan(0), "and one sees where");
        }

        [UnityTest]
        public IEnumerator It_falls_apart_in_three_parts_and_leaves_a_lantern()
        {
            yield return Enter(Only(GuardMove.LightCombo, GuardMove.Heavy), Only(GuardMove.Aerial, GuardMove.DashSlash));
            int beaten = 0;
            _fight.Beaten += () => beaten++;
            yield return Fight(new Vector3(-3f, 0f, -5f), new Vector3(3f, 0f, -5f));
            Assert.That(Brain.MaxHealth, Is.EqualTo(_fight.Config.HealthTogether));
            Assert.That(Brain.Part, Is.EqualTo(1));

            yield return Unhurt(() => Brain.IsOpen, 20f, "it is open");
            Wear(0.6f);
            yield return Unhurt(() => Brain.Part == 2 && Brain.Body.Act == DoubleAct.Stalk, 5f, "the second part");
            int pieces = _fight.Body.PiecesOut;
            Assert.That(pieces, Is.GreaterThan(0));
            yield return Unhurt(() => Brain.Playing.Count > 0, 30f, "an echo repeats what it did");

            yield return Unhurt(() => Brain.IsOpen, 20f, "it is open again");
            Wear(0.3f);
            yield return Unhurt(() => Brain.Part == 3, 5f, "the last part");
            yield return Unhurt(() => Brain.Body.Act == DoubleAct.Attack && Brain.Twin.Act == DoubleAct.Attack, 30f, "both at once");
            Assert.That(Brain.Body.Target, Is.Not.EqualTo(Brain.Twin.Target), "one at each of you");
            Assert.That(Brain.Body.Style, Is.Not.EqualTo(Brain.Twin.Style));
            Assert.That(_fight.Body.PiecesOut, Is.GreaterThan(pieces));

            DoubleGhost echo = _fight.Ghosts[0];
            Physics.SyncTransforms();
            Assert.That(Physics.OverlapSphere(echo.transform.position + Vector3.up, 0.3f, Physics.AllLayers, QueryTriggerInteraction.Collide).Any(one => one.GetComponentInParent<DoubleGhost>() == echo), Is.True, "a blade can meet its echo");
            float health = Brain.Health;
            echo.ReceiveHit(new HitInfo(12f, AttackKind.Light, 0, Vector3.forward, 0f, attackerIndex: 0));
            Assert.That(Brain.Health, Is.LessThan(health), "and that costs it something");

            yield return Unhurt(() => Brain.IsOpen, 20f, "it stands still");
            Wear(0f);
            yield return Until(() => _fight.Stage == DoubleStage.Ending, 1f, "it falls");
            Assert.That(_fight.Ghosts.Any(ghost => ghost.gameObject.activeInHierarchy && ghost.GetComponentsInChildren<Renderer>().Any(one => one.enabled)), Is.False, "its echoes are gone");
            yield return Until(() => _fight.Story.ShowsLantern, 6f, "somebody holds a lantern over it");
            Assert.That(beaten, Is.Zero);
            yield return Until(() => beaten > 0, 8f, "the way is open");
            yield return For(1f);
            Assert.That(beaten, Is.EqualTo(1));
            Assert.That(_fight.Stage, Is.EqualTo(DoubleStage.Over));
            Assert.That(_fight.Bar.IsShown, Is.False);
        }

        [UnityTest]
        public IEnumerator Both_down_and_it_is_whole_again_without_a_second_entrance()
        {
            yield return Enter(Only(GuardMove.Heavy), Only(GuardMove.Heavy));
            yield return Fight(new Vector3(-3f, 0f, -5f), new Vector3(3f, 0f, -5f));
            yield return Unhurt(() => Brain.IsOpen, 20f, "it is open");
            Wear(0.6f);
            yield return Unhurt(() => Brain.Body.Act == DoubleAct.Stalk, 5f, "it goes on");
            foreach (PlayerController player in Party.Players)
            {
                player.Life.Health.Set(1f);
            }

            yield return Until(() => _fight.Wipes == 1, 30f, "both are down");
            yield return Until(() => !One.IsDead || !Two.IsDead, 12f, "somebody comes back");
            yield return Until(() => _fight.Stage != DoubleStage.Fighting || Brain.Health >= Brain.MaxHealth, 3f, "it starts over");
            yield return For(0.2f);
            Put(One, new Vector3(-3f, 0f, -5f));
            yield return Until(() => _fight.Stage == DoubleStage.Fighting, 1f, "at once, without a story");
            Assert.That(Brain.Health, Is.EqualTo(Brain.MaxHealth));
            Assert.That(Brain.Part, Is.EqualTo(1));
            Assert.That(_fight.Body.PiecesOut, Is.Zero);
        }

        [UnityTest]
        public IEnumerator One_player_alone_meets_half_of_it()
        {
            yield return Enter(Only(GuardMove.Heavy, GuardMove.Aerial, GuardMove.LightCombo), null);
            yield return Fight(new Vector3(0f, 0f, -5f), default);
            Assert.That(Brain.MaxHealth, Is.EqualTo(_fight.Config.HealthAlone));
            yield return Unhurt(() => Brain.IsOpen, 20f, "it is open");
            Assert.That(_fight.Body.Color.b, Is.GreaterThan(_fight.Body.Color.g), "it shines violet, in nobody's colour");
            Wear(0.3f);
            bool both = false;
            int echoes = 0;
            _told.Clear();
            for (float t = 0f; t < 36f; t += Time.deltaTime)
            {
                Heal();
                yield return Frame();
                echoes = Mathf.Max(echoes, _told.Count(one => one == DoubleEventKind.EchoPlays));
                both |= Brain.Body.Act == DoubleAct.Attack && Brain.Playing.Any(one => one.Act == DoubleAct.Attack
                    && Mathf.Abs(one.Stroke.AllBlows[one.Stroke.Next].At - one.Stroke.Time - Brain.Body.Stroke.AllBlows[Brain.Body.Stroke.Next].At + Brain.Body.Stroke.Time) < 0.05f);
            }

            Assert.That(echoes, Is.GreaterThan(1), $"it still repeats itself, after {_told.Count(one => one == DoubleEventKind.Began)} attacks");
            Assert.That(both, Is.False, "but never strikes from two places at once");
        }

        /// <summary>The stage puts it on a floor of its own, far from the origin and higher.</summary>
        [UnityTest]
        public IEnumerator It_fights_wherever_it_is_put()
        {
            yield return Enter(Only(GuardMove.JumpingHeavy, GuardMove.Heavy), Only(GuardMove.Heavy, GuardMove.Aerial));
            var middle = new Vector3(12f, 3f, 198f);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = middle + Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            var holder = new GameObject("Stage");
            holder.SetActive(false);
            GameObject copy = Object.Instantiate(_fight.gameObject, middle, Quaternion.identity, holder.transform);
            Object.Destroy(_fight.gameObject);
            _fight = copy.GetComponent<DoubleFight>();
            _fight.Pretend = new[] { Only(GuardMove.JumpingHeavy, GuardMove.Heavy), Only(GuardMove.Heavy, GuardMove.Aerial) };
            _fight.Seed = 5;
            _fight.Struck += _struck.Add;
            Put(One, middle + new Vector3(-2f, 0f, -5f));
            Put(Two, middle + new Vector3(2f, 0f, -5f));
            holder.SetActive(true);
            yield return Until(() => _fight.Stage == DoubleStage.Fighting, 9f, "somebody is in, and it wakes");
            Assert.That(_fight.Body.transform.position.y, Is.EqualTo(3f).Within(0.01f));
            yield return Unhurt(() => _struck.Count > 1, 20f, "it finds them there");
            foreach (float share in new[] { 0.6f, 0.3f, 0f })
            {
                yield return Unhurt(() => Brain.IsOpen, 20f, "it is open");
                Wear(share);
            }

            yield return Until(() => _fight.Stage == DoubleStage.Over, 9f, "and it ends there");
            Assert.That(Vector3.Distance(_fight.Body.transform.position, middle), Is.LessThan(_fight.Radius));
        }

        [UnityTest]
        public IEnumerator Three_ways_to_fight_make_three_fights()
        {
            var seen = new List<string>();
            foreach (float[] shares in new[] { Only(GuardMove.LightCombo, GuardMove.Heavy, GuardMove.Echo), Only(GuardMove.JumpingHeavy, GuardMove.Aerial, GuardMove.Roll),
                Only(GuardMove.ChargedHeavy, GuardMove.DashSlash, GuardMove.Parry) })
            {
                yield return Enter(shares, null);
                yield return Fight(new Vector3(0f, 0f, -5f), default);
                var moves = new SortedSet<string>();
                for (float t = 0f; t < 14f; t += Time.deltaTime)
                {
                    Heal();
                    yield return Frame();
                    if (Brain.Body.Act == DoubleAct.Attack)
                    {
                        moves.Add(Brain.Body.Stroke.Move.ToString());
                    }
                }

                seen.Add(string.Join(" ", moves));
            }

            Assert.That(seen.Distinct().Count(), Is.EqualTo(3), string.Join(" | ", seen));
        }

        // ---- Its tricks -----------------------------------------------------------------------------------------------------

        static Vector2 Flat(PlayerController player) => new Vector2(player.transform.position.x, player.transform.position.z);

        /// <summary>N347: no light that looks like a blow to come. It tears instead.</summary>
        [UnityTest]
        public IEnumerator Open_it_tears_and_nothing_shines_out_of_it()
        {
            yield return Enter(Only(GuardMove.Heavy), null);
            yield return Fight(new Vector3(0f, 0f, -5f), default);
            BossHitZones.Zone breast = _fight.Body.GetComponent<BossHitZones>().Zones.Single(zone => zone.Id == "breast");
            yield return Unhurt(() => Brain.IsOpen, 20f, "it is open");
            int torn = 0, beside = 0;
            while (Brain.IsOpen)
            {
                Heal();
                yield return Frame();
                torn += _fight.Body.Glitch.Torn > 0f ? 1 : 0;
                beside += _fight.Ghosts[1].IsShown && _fight.Ghosts[2].IsShown ? 1 : 0;
                Assert.That(breast.Bright, Is.Zero);
            }

            Assert.That(torn, Is.GreaterThan(15), "slices of it are missing");
            Assert.That(beside, Is.GreaterThan(15), "and stand beside it");
            yield return Unhurt(() => Brain.Body.Act == DoubleAct.Stalk, 2f, "it goes on");
            yield return Frame();
            Assert.That(_fight.Body.Glitch.Torn, Is.Zero, "whole again");
            Assert.That(_fight.Ghosts[1].IsShown, Is.False);
        }

        /// <summary>N352, through the real buttons: after your own heavy there is time for the parry, and only just.</summary>
        [UnityTest]
        public IEnumerator It_parries_a_heavy_and_strikes_back([Values] bool parries, [Values] bool pad)
        {
            yield return Enter(Only(GuardMove.Aerial, GuardMove.Heavy), null);
            yield return Fight(new Vector3(0f, 0f, -5f), default);
            TestControls hands = pad ? Pad : Keys;
            float lean = pad ? 0.2f : 1f; // keys know no halfway
            yield return Unhurt(() => Brain.IsOpen, 20f, "it is open");
            Vector2 at = Brain.Body.At + Brain.Body.Forward * 1.5f;
            Put(One, new Vector3(at.x, 0f, at.y));
            Brain.Tricks = 4f;

            // The blow meets it just after its opening is over.
            yield return Unhurt(() =>
            {
                float left = Brain.Body.Lasts - Brain.Body.Time;
                hands.Stick = left < 0.24f ? (Brain.Body.At - Flat(One)).normalized * lean : Vector2.zero;
                return left < 0.2f;
            }, 4f, "nearly over");
            hands.Held = Act.Heavy;
            yield return Frame();
            yield return Frame();
            hands.Held = Act.None;
            hands.Stick = Vector2.zero;
            yield return Unhurt(() => _told.Contains(DoubleEventKind.Answered) || Brain.Body.Act == DoubleAct.Riposte, 1f, "it parries the blow");
            Heal();
            float before = One.Life.Health.Current;
            bool pressed = false;
            while (Brain.Body.Act == DoubleAct.Riposte)
            {
                hands.Stick = pad ? (Brain.Body.At - Flat(One)).normalized * lean : Vector2.zero;
                bool now = parries && !pressed && Brain.Body.Lasts - Brain.Body.Time < ParryCue.StarLead - 0.03f;
                hands.Held = now ? Act.Parry : Act.None;
                pressed |= now;
                yield return Frame();
            }

            hands.Held = Act.None;
            hands.Stick = Vector2.zero;
            yield return Frame();
            if (parries)
            {
                Assert.That(One.Life.Health.Current, Is.EqualTo(before), "a press on the star holds");
                Assert.That(Brain.IsOpen, Is.True);
                Assert.That(Brain.Body.Lasts, Is.GreaterThanOrEqualTo(_fight.Config.CounterOpen));
            }
            else
            {
                Assert.That(One.Life.Health.Current, Is.LessThan(before));
            }
        }

        /// <summary>N355: one can see that it waits to parry, and that its back is free.</summary>
        [UnityTest]
        public IEnumerator While_it_waits_to_parry_blades_stand_in_front_of_it()
        {
            yield return Enter(Only(GuardMove.Heavy, GuardMove.Parry), null);
            yield return Fight(new Vector3(0f, 0f, -5f), default);
            BladeFence fence = _fight.Body.Fence;
            Assert.That(fence.IsShown, Is.False);
            yield return Unhurt(() => Brain.Body.Act == DoubleAct.Stance, 60f, "it waits to parry");
            yield return Unhurt(() => fence.Stands, 0.4f, "they are up while there is still time to see it");
            Assert.That(Brain.Body.Act, Is.EqualTo(DoubleAct.Stance));
            Assert.That(Brain.Body.Lasts - Brain.Body.Time, Is.GreaterThan(0.6f));
            foreach (Transform blade in fence.transform)
            {
                var off = new Vector2(blade.position.x, blade.position.z) - Brain.Body.At;
                Assert.That(Vector2.Angle(off, Brain.Body.Forward), Is.LessThan(80f), "none behind it");
            }

            yield return Unhurt(() => Brain.IsOpen, 2f, "nobody struck: it is open");
            yield return For(0.3f);
            Assert.That(fence.IsShown, Is.False);
        }

        /// <summary>N349: an echo of it runs after one of them until somebody parries it.</summary>
        [UnityTest]
        public IEnumerator An_echo_hunts_one_of_them_and_a_parry_sends_it_back_into_it()
        {
            yield return Enter(Only(GuardMove.Heavy, GuardMove.Aerial), Only(GuardMove.Heavy, GuardMove.LightCombo));
            yield return Fight(new Vector3(-3f, 0f, -5f), new Vector3(3f, 0f, -5f));
            yield return Unhurt(() => Brain.IsOpen, 20f, "it is open");
            Wear(0.6f);
            Brain.Tricks = 4f;
            yield return Unhurt(() => Brain.IsHunting, 20f, "it sends one");
            Brain.Tricks = 0f;
            yield return Frame();
            Assert.That(_fight.Ghosts.Last().IsShown, Is.True, "one sees it");
            Assert.That(_fight.Ghosts.Last().Is, Is.EqualTo(Brain.Hunter));
            PlayerController prey = Party.Players[Brain.Hunter.Target];
            TestControls hands = prey == One ? Keys : Pad;
            DoubleStroke pressed = null;
            for (float t = 0f; t < 9f && !_told.Contains(DoubleEventKind.GoesHome); t += Time.deltaTime)
            {
                Heal();
                DoubleFighter hunter = Brain.Hunter;
                hands.Stick = (hunter.At - Flat(prey)).normalized * 0.2f;
                bool now = hunter.Act == DoubleAct.Attack && hunter.Stroke != pressed && hunter.Stroke.AllBlows[0].At - hunter.Stroke.Time < 0.1f;
                hands.Held = now ? Act.Parry : Act.None;
                pressed = now ? hunter.Stroke : pressed;
                yield return Frame();
            }

            hands.Held = Act.None;
            hands.Stick = Vector2.zero;
            Assert.That(_told, Has.Member(DoubleEventKind.GoesHome));
            yield return Unhurt(() => _told.Contains(DoubleEventKind.StruckByItsEcho), 3f, "back into it like a blow");
            Assert.That(Brain.IsOpen, Is.True);
            yield return Frame();
            Assert.That(Brain.IsHunting, Is.False);
        }

        // ---- Whole fights, by simulated players -----------------------------------------------------------------------------

        /// <summary>Until it is beaten or both of them are down.</summary>
        IEnumerator Spar(DoubleSparring.Way way, float seconds, int seed = 3)
        {
            var hands = new[] { new DoubleSparring(_fight, 0, seed) { Fights = way }, new DoubleSparring(_fight, 1, seed) { Fights = way } };
            int wipes = _fight.Wipes;
            for (float t = 0f; t < seconds && _fight.Stage == DoubleStage.Fighting && _fight.Wipes == wipes; t += Time.deltaTime)
            {
                hands[0].Play(Keys, One, Two);
                hands[1].Play(Pad, Two, One);
                yield return Frame();
            }
        }

        [UnityTest]
        public IEnumerator Nobody_wins_with_a_single_move([Values(GuardMove.JumpingHeavy, GuardMove.LightCombo)] GuardMove move)
        {
            yield return Enter(Only(move), Only(move), plain: false);
            yield return Fight(new Vector3(-2f, 0f, -7f), new Vector3(2f, 0f, -7f));
            yield return Spar(move == GuardMove.LightCombo ? DoubleSparring.Way.Mash : DoubleSparring.Way.Smash, 150f);
            Assert.That(_fight.Wipes, Is.EqualTo(1), $"both should be down, but it has {Brain.Health:F0} of {Brain.MaxHealth}");
            Assert.That(Brain.Part, Is.EqualTo(1), "and it is hardly scratched");
        }

        /// <summary>They don't win every time, and the same dice don't give the same fight twice: up to three goes, as at home.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Two_good_players_beat_it_and_it_costs_them_something()
        {
            yield return Enter(Only(GuardMove.LightCombo, GuardMove.Heavy, GuardMove.Echo), Only(GuardMove.JumpingHeavy, GuardMove.Aerial, GuardMove.Parry), plain: false);
            float began = 0f;
            string lost = "";
            for (int go = 0; go < 3 && _fight.Wipes == go && _fight.Stage != DoubleStage.Ending; go++)
            {
                _fight.Seed = 5 + go;
                if (go > 0)
                {
                    yield return Until(() => !One.IsDead && !Two.IsDead, 15f, "both are back");
                    yield return For(0.2f);
                    Heal();
                }

                _struck.Clear();
                yield return Fight(new Vector3(-2f, 0f, -7f), new Vector3(2f, 0f, -7f));
                began = Time.time;
                yield return Spar(DoubleSparring.Way.Duel, 200f, 3 + go);
                lost += $"{Brain.Health:F0} left after {Time.time - began:F0} s; ";
            }

            Assert.That(_fight.Stage, Is.EqualTo(DoubleStage.Ending), $"wipes {_fight.Wipes}: {lost}");
            Assert.That(Time.time - began, Is.InRange(35f, 170f));
            Assert.That(_struck.Sum(hit => hit.Damage), Is.GreaterThan(40f));
        }
    }
}
