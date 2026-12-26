using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Player;
using Echo.Valley;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The two Hounds in the Lost Valley's court, fought through the players' own controls.</summary>
    public class ValleyHoundsTests : HandsOnTests
    {
        static readonly int Gloom = Shader.PropertyToID("_EchoGloom");
        static readonly HoundsFigure[] Attacks = { HoundsFigure.Hunt, HoundsFigure.Cross, HoundsFigure.Vault, HoundsFigure.Herd, HoundsFigure.Tug, HoundsFigure.Drive, HoundsFigure.Feint };

        ValleyHounds _pair;
        HoundsCourt _court;

        HoundsBrain Brain => _pair.Brain;
        Hound Dawn => Brain.Dog(HoundsBrain.Dawn);
        Hound Dusk => Brain.Dog(HoundsBrain.Dusk);

        [UnityTearDown]
        public IEnumerator Release()
        {
            Time.captureFramerate = 0;
            yield break;
        }

        static Vector2 Flat(Vector3 at) => new Vector2(at.x, at.z);
        Vector3 On(Vector2 at) => new Vector3(at.x, _pair.Middle.y, at.y);
        static float Health(PlayerController player) => player.Life.Health.Current;

        IEnumerator Come(bool two = false)
        {
            Time.captureFramerate = 60;
            yield return Load("LostValley");
            if (two)
            {
                yield return Join();
            }

            _court = Object.FindAnyObjectByType<HoundsCourt>();
            _pair = _court.Hounds;
            Put(One, _pair.Middle + new Vector3(-1f, 0f, -12f));
            if (two)
            {
                Put(Two, _pair.Middle + new Vector3(1f, 0f, -12f));
            }

            yield return Until(() => _court.Closed, 2f, "The way back closes");
        }

        /// <summary>Straight into the fight, with only one of the attacks if so wanted.</summary>
        IEnumerator Fight(HoundsFigure? only = null, bool two = false)
        {
            yield return Come(two);
            Put(One, _pair.Middle);
            if (two)
            {
                Put(Two, _pair.Middle + new Vector3(3f, 0f, -3f));
            }

            Brain.Wanted = only;
            _pair.Begin(again: true);
            yield return Until(() => Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go, 3f, "They stand");
        }

        void Walk(Vector2 way) => Pad.Stick = way.sqrMagnitude > 0.01f ? way.normalized : Vector2.zero;

        // ---- Coming ---------------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TheyLeapIn_LieDown_AndTheFightBeginsAtAStep()
        {
            yield return Come(two: true);
            Assert.That(Brain.Figure, Is.EqualTo(HoundsFigure.Arrive));
            Assert.That(_court.WayOnOpen, Is.False);
            yield return Until(() => Dusk.Height > 2f, 5f, "The second leaps in over the arch");
            yield return Until(() => Brain.Figure == HoundsFigure.Lie, 12f, "They lie before the party");
            Assert.That(Health(One) + Health(Two), Is.EqualTo(One.Life.Health.Max + Two.Life.Health.Max), "The entrance hurts nobody");
            yield return For(1f);
            Assert.That(Brain.Figure, Is.EqualTo(HoundsFigure.Lie));
            Pad.Stick = Vector2.up;
            yield return Until(() => Brain.Figure == HoundsFigure.Prowl, 2f, "They get up");
        }

        // ---- What they do ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator WhoeverStands_IsCaught([ValueSource(nameof(Attacks))] HoundsFigure attack)
        {
            yield return Fight(attack);
            yield return Until(() => Brain.Figure == attack, 8f, "It begins");
            float before = Health(One);
            yield return Until(() => _pair.HitsBy[(int)HoundBlow.Ring] + _pair.HitsBy[(int)HoundBlow.Bite] + _pair.HitsBy[(int)HoundBlow.Landing] + _pair.HitsBy[(int)HoundBlow.Pounce] + _pair.HitsBy[(int)HoundBlow.Grab] + _pair.HitsBy[(int)HoundBlow.Snap] > 0, 10f, "They catch whoever stands");
            yield return Frame();
            Assert.That(Health(One), Is.LessThan(before));
            if (attack == HoundsFigure.Hunt)
            {
                yield break; // it begins now with one thing, now with another
            }

            HoundBlow first = attack switch { HoundsFigure.Cross => HoundBlow.Bite, HoundsFigure.Drive => HoundBlow.Bite, HoundsFigure.Vault => HoundBlow.Landing, HoundsFigure.Tug => HoundBlow.Grab, _ => HoundBlow.Pounce };
            Assert.That(_pair.HitsBy[(int)first], Is.GreaterThan(0), first.ToString());
        }

        [UnityTest]
        public IEnumerator OverTheirBacks_BothRunPast()
        {
            yield return Fight(HoundsFigure.Cross);
            yield return Until(() => Dawn.Act == HoundAct.Charge && Dusk.Act == HoundAct.Charge, 12f, "They run");
            yield return Until(() =>
            {
                float left = Mathf.Max(Brain.TimeToBlow(HoundsBrain.Dawn, One.transform.position), Brain.TimeToBlow(HoundsBrain.Dusk, One.transform.position));
                Pad.Held = left > 0f && left < 0.24f || !One.IsGrounded ? Act.Jump : Act.None;
                return Dawn.Act == HoundAct.Skid && Dusk.Act == HoundAct.Skid;
            }, 4f, "Both skid past");
            Pad.Held = Act.None;
            Assert.That(_pair.HitsDealt, Is.Zero);
            Assert.That(Dawn.IsOpen && Dusk.IsOpen);
        }

        /// <summary>The owner's own way to beat them: they never hit anybody who only walked aside.</summary>
        [UnityTest]
        public IEnumerator WhoeverOnlyWalksAside_IsCaught([Values(HoundsFigure.Cross, HoundsFigure.Drive, HoundsFigure.Hunt)] HoundsFigure attack)
        {
            yield return Fight(attack);
            Vector2 way = Vector2.zero;
            yield return Until(() =>
            {
                Hound comes = Dawn.IsDangerous ? Dawn : Dusk.IsDangerous ? Dusk : null;
                Vector2 me = Flat(One.transform.position), off = comes != null ? (me - comes.Position).normalized : Vector2.zero;
                way = comes == null ? Vector2.zero : way != Vector2.zero ? way : new Vector2(off.y, -off.x);
                Vector2 middle = Flat(_pair.Middle) - me;
                Walk(middle.magnitude > _pair.Radius - 2.5f ? way + middle.normalized : way);
                return _pair.HitsDealt > 0;
            }, 20f, "It comes where they are going");
        }

        [UnityTest]
        public IEnumerator InUnderTheLeap_ItLandsBehind()
        {
            yield return Fight(HoundsFigure.Vault);
            yield return Until(() => Dawn.Act == HoundAct.Vault || Dusk.Act == HoundAct.Vault, 14f, "One leaps over the other");
            Hound over = Dawn.Act == HoundAct.Vault ? Dawn : Dusk, flat = Brain.Other(over);
            yield return Until(() =>
            {
                Vector2 me = Flat(One.transform.position), beside = flat.Position + flat.Right * (Vector2.Dot(me - flat.Position, flat.Right) >= 0f ? 1.7f : -1.7f);
                Walk((beside - me).magnitude > 0.3f ? beside - me : Vector2.zero);
                return over.Act != HoundAct.Vault || over.Time > Hound.VaultDown + 0.05f;
            }, 3f, "It lands");
            Assert.That(_pair.HitsDealt, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ShakingFrees_WhoeverIsDraggedAlong()
        {
            yield return Fight(HoundsFigure.Tug);
            yield return Until(() => Brain.Held == 0, 14f, "It takes hold");
            Vector3 from = One.transform.position;
            Walk(Brain.Holder.Position - Flat(from));
            yield return For(0.7f);
            Assert.That((One.transform.position - from).magnitude, Is.GreaterThan(0.8f), "They are dragged along");
            Assert.That((Flat(One.transform.position) - Brain.Mouth(Brain.Holder)).magnitude, Is.LessThan(0.35f), "At its teeth");
            Hound dog = Brain.Holder;
            Walk(Vector2.zero);
            yield return Tap(Pad, Act.Light, () => Brain.Held < 0, 2.5f, "Shaking frees them");
            Assert.That(dog.IsOpen);
            Assert.That(_pair.HitsBy[(int)HoundBlow.Fling], Is.Zero);
            from = One.transform.position;
            Pad.Stick = Vector2.right;
            yield return For(0.5f);
            Assert.That((One.transform.position - from).magnitude, Is.GreaterThan(1.5f), "And they can walk again");
        }

        // ---- Swords ---------------------------------------------------------------------------------------------------------

        IEnumerator Swing(Vector2 from, bool smash, bool parried = true)
        {
            if (parried)
            {
                Brain.Parried(HoundsBrain.Dawn);
                yield return For(0.12f);
            }

            Put(One, On(Dawn.Position + from));
            Walk(-from);
            yield return Frame();
            yield return Frame();
            if (smash)
            {
                yield return Do(Pad, Act.Jump, () => !One.IsGrounded, "Up");
                yield return For(0.12f);
                yield return Do(Pad, Act.Heavy, () => One.IsAttacking, "The smash");
            }
            else
            {
                yield return Do(Pad, Act.Light, () => One.IsAttacking, "The blow");
            }

            Walk(Vector2.zero);
            yield return For(0.5f);
        }

        [UnityTest]
        public IEnumerator OnItsGuardItRings_AndOpenItIsCut()
        {
            yield return Fight(HoundsFigure.Cross);
            ValleyHound dawn = _pair[HoundsBrain.Dawn];
            yield return Until(() => Dawn.Act == HoundAct.Stare, 8f, "It stares");
            yield return Swing(Dawn.Right * 1.8f, smash: false, parried: false);
            Assert.That(dawn.Rings, Is.GreaterThan(0), "On its guard it rings");
            Assert.That((dawn.Cuts, Dawn.Health), Is.EqualTo((0, Dawn.Strength)));
            yield return Swing(Dawn.Right * 1.8f, smash: false);
            float side = Dawn.Strength - Dawn.Health;
            Assert.That(dawn.Cuts, Is.EqualTo(1), "One swing counts once");
            Assert.That(side, Is.GreaterThan(0f));
            yield return Swing(Dawn.Right * 1.8f, smash: true);
            Assert.That(Dawn.Strength - Dawn.Health - side, Is.LessThan(side), "Hardly anything from above");
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator WhoeverOnlyJumpsAndSmashes_LosesBadly()
        {
            yield return Fight(two: true);
            float[] clock = { 0f, 0.4f };
            float least = 1f;
            for (float t = 0f; t < 150f && _court.Wipes == 0 && !Brain.IsWon; t += Time.deltaTime)
            {
                least = Mathf.Min(least, Brain.Share);
                for (int i = 0; i < 2; i++)
                {
                    (TestControls hands, PlayerController player) = i == 0 ? (Keys, One) : (Pad, Two);
                    Hound near = (Dawn.Position - Flat(player.transform.position)).sqrMagnitude < (Dusk.Position - Flat(player.transform.position)).sqrMagnitude ? Dawn : Dusk;
                    Vector2 to = near.Position - Flat(player.transform.position);
                    clock[i] = (clock[i] + Time.deltaTime) % 1f;
                    hands.Stick = to.normalized;
                    hands.Held = !player.IsGrounded && clock[i] > 0.22f ? Act.Heavy : clock[i] < 0.15f && to.magnitude < 5f ? Act.Jump : Act.None;
                }

                yield return Frame();
            }

            Keys.Held = Pad.Held = Act.None;
            Assert.That(_court.Wipes, Is.EqualTo(1), $"They are beaten; the Hounds had {least:P0} left at the least");
            Assert.That(least, Is.GreaterThan(0.75f));
        }

        // ---- Down, up, and home ---------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator AFallenOne_IsWokenByTheOther()
        {
            yield return Fight(two: true);
            Put(One, _pair.Middle + new Vector3(-9f, 0f, -12f));
            Put(Two, _pair.Middle + new Vector3(-7f, 0f, -12f));
            Brain.Hurt(HoundsBrain.Dusk, 9999f);
            yield return Until(() => Dawn.Act == HoundAct.Nudge, 5f, "The other nudges it");
            Assert.That((Dawn.Position - Dusk.Position).magnitude, Is.InRange(1.4f, 2.6f));
            yield return Until(() => _pair.Thread.IsWhole, 1f, "Its light runs across");
            yield return Until(() => !Dusk.IsDown, 25f, "It wakes");
            yield return Frame();
            Assert.That(_pair.Thread.IsWhole, Is.False);
            Assert.That(Dusk.Share, Is.EqualTo(_pair.Config.WakeStrength).Within(0.001f));
            Assert.That(Brain.IsWon, Is.False);
        }

        [UnityTest]
        public IEnumerator WhenBothAreDown_TheyGoAndRest_AndTheWayOnOpens([Values(false, true)] bool two)
        {
            yield return Fight(two: two);
            Assert.That(Dawn.Strength, Is.EqualTo(_pair.Config.Strength(two)));
            Put(One, _pair.Middle + new Vector3(-9f, 0f, -12f));
            Brain.Hurt(HoundsBrain.Dawn, 9999f);
            yield return For(1f);
            Brain.Hurt(HoundsBrain.Dusk, 9999f);
            Assert.That(Brain.IsWon, Is.False, "Not before one has got the other up once");
            yield return Until(() => !Dawn.IsDown, 25f, "It wakes");
            Brain.Hurt(HoundsBrain.Dawn, 9999f);
            Brain.Hurt(HoundsBrain.Dusk, 9999f);
            float health = Health(One);
            yield return Until(() => Brain.IsHome, 18f, "They rest under the tree");
            Put(One, _pair.Middle + Vector3.left * 6f);
            yield return Until(() => _court.Piece != null && _court.Piece.IsShown, 6f, "Their piece of the crown");
            yield return For(1f);
            Assert.That(_court.WayOnOpen, Is.False, "Not without it.");
            Put(One, _court.Piece.transform.position);
            yield return Until(() => _court.WayOnOpen, 3f, "The way on opens");
            Assert.That(Object.FindAnyObjectByType<ValleyMorning>().IsDay, "The haze goes");
            Assert.That((_pair[0].transform.position - _pair.Home).magnitude, Is.LessThan(0.5f));
            Assert.That(Health(One), Is.GreaterThanOrEqualTo(health));
        }

        [UnityTest]
        public IEnumerator AfterAWipe_AllIsAsBefore_AndTheyRiseAtOnce()
        {
            yield return Fight(two: true);
            Brain.Hurt(HoundsBrain.Dawn, Dawn.Strength * 0.4f);
            Brain.Hurt(HoundsBrain.Dusk, Dusk.Strength * 0.4f);
            yield return Until(() => Brain.Night > 0.9f, 40f, "Night");
            foreach (PlayerController player in new[] { One, Two })
            {
                player.Life.Health.Set(0f);
                player.ReceiveHit(new Combat.IncomingHit(500f, Vector3.forward, 0f, false, null));
            }

            yield return Until(() => _court.Wipes == 1, 5f, "Both are down");
            yield return For(0.2f);
            Assert.That(_court.Closed, Is.False);
            Assert.That(Dawn.Act == HoundAct.Lie && Dusk.Act == HoundAct.Lie);
            Assert.That(Dawn.Share + Dusk.Share, Is.EqualTo(2f));
            Assert.That(Shader.GetGlobalVector(Gloom).w, Is.LessThan(0.01f), "The night is gone");
            yield return Until(() => !One.IsDead && !Two.IsDead, 12f, "They are back");
            Put(One, _pair.Middle + new Vector3(0f, 0f, -12f));
            yield return Until(() => _court.Closed, 3f, "The fight begins again");
            Assert.That(Brain.Figure, Is.EqualTo(HoundsFigure.Prowl), "Without the entrance");
        }

        // ---- The light ------------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator AtNight_OnlyOneIsThere_AndAFallCallsTheOtherBack()
        {
            yield return Fight(two: true);
            Brain.Hurt(HoundsBrain.Dawn, Dawn.Strength * 0.4f);
            Brain.Hurt(HoundsBrain.Dusk, Dusk.Strength * 0.4f);
            yield return Until(() => Brain.Night > 0.99f, 40f, "Night");
            yield return Frame();
            Assert.That(Shader.GetGlobalVector(Gloom).w, Is.GreaterThan(0.5f));
            Assert.That(_pair[HoundsBrain.Dawn].GetComponentsInChildren<Collider>().Any(one => one.enabled), Is.False, "Blades go through a memory");
            Assert.That(_pair[HoundsBrain.Dusk].GetComponentsInChildren<Collider>().Count(one => one.enabled), Is.EqualTo(2));
            Brain.Hurt(HoundsBrain.Dusk, 9999f);
            yield return For(_pair.Config.TurnTime + 0.2f);
            Assert.That(Shader.GetGlobalVector(Gloom).w, Is.LessThan(0.01f));
            Assert.That(_pair[HoundsBrain.Dawn].GetComponentsInChildren<Collider>().All(one => one.enabled));
        }
    }
}
