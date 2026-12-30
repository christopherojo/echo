using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Drum Captain, the Cablewright with his winch, and the Ferry Warden with more than two players: there is something for everybody to do.</summary>
    public class GuardBossPartyTests : PartyHands
    {
        const string Muster = "Assets/Echo/Scenes/MusterGround.unity", Span = "Assets/Echo/Scenes/LastSpan.unity", Ferry = "Assets/Echo/Scenes/FenFerry.unity";

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        void Heal()
        {
            foreach (PlayerController player in Party.Players.Where(one => !one.IsDead))
            {
                player.Life.Health.Set(player.Life.Health.Max);
            }
        }

        void LetGo()
        {
            foreach (TestControls hands in Hands)
            {
                hands.Stick = Vector2.zero;
                hands.Held = Act.None;
            }
        }

        /// <summary>All of them on foot from here on, until the way back shuts behind them.</summary>
        IEnumerator WalkIn(BossGround ground, Vector2 way, float most)
        {
            Assert.That(ground.State, Is.EqualTo(CourtState.Waiting));
            yield return AllUntil(() =>
            {
                for (int i = 0; i < Hands.Count; i++)
                {
                    // Back to the middle of the way, which goes through the middle of each of these places.
                    Vector2 at = Flat(Player(i).transform.position), aside = at - way * Vector2.Dot(at, way);
                    Hands[i].Stick = way - aside.normalized * (aside.magnitude > 1.6f ? 0.8f : 0f);
                }

                return ground.State == CourtState.Fighting;
            }, most, "The fight begins");
            LetGo();
        }

        IEnumerator HealedUntil(Func<bool> done, float most, string what)
        {
            yield return AllUntil(() =>
            {
                Heal();
                return done();
            }, most, what);
        }

        /// <summary>Goes to a thing on the ground and strikes it.</summary>
        void StrikeAt(int who, Vector2 at, int frame)
        {
            PlayerController player = Player(who);
            Vector2 to = at - Flat(player.transform.position);
            bool faces = Vector2.Angle(Flat(player.transform.forward), to) < 40f, near = to.magnitude < 1.15f;
            Hands[who].Stick = near && faces ? Vector2.zero : to.normalized;
            Hands[who].Held = near && faces && frame % 6 < 3 ? Act.Light : Act.None;
        }

        // ---- the winch ----------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(180000)]
        public IEnumerator TheWinch_HasAPinForEachOfFour_AndHoldsOnlyWithAll()
        {
            yield return LoadFor(Span, 4);
            SendGuardsAway();
            var winch = Object.FindAnyObjectByType<RunawayWinch>();
            WinchRiddle riddle = winch.Riddle;
            Assert.That(winch.Pins.Count, Is.EqualTo(4), "The scene has been built with four pins.");
            yield return AllUntil(() => riddle.Grown(3) >= 1f && riddle.Speed > 40f, 6f, "It swings a cross of lines");
            Assert.That(winch.Pins.All(pin => pin.CanBeStruck), Is.True);

            riddle.Pins[0].Hammer(riddle.Pins[0].Needed);
            riddle.Pins[1].Hammer(riddle.Pins[1].Needed);
            yield return AllUntil(() => riddle.State == WinchState.Strains, 6f, "Two pins catch two lines");
            // The two others are nearly done with theirs, and finish them with their own blades while it strains.
            for (int who = 2; who < 4; who++)
            {
                riddle.Pins[who].Hammer(riddle.Pins[who].Needed - 1 - riddle.Pins[who].Notches);
                Vector3 at = winch.transform.position + new Vector3(riddle.Pins[who].Position.x, 0f, riddle.Pins[who].Position.y) * 1.2f;
                Put(Player(who), at);
            }

            int frame = 0;
            yield return AllUntil(() =>
            {
                frame++;
                for (int who = 2; who < 4; who++)
                {
                    StrikeAt(who, Flat(winch.transform.position) + riddle.Pins[who].Position, frame);
                }

                return riddle.State != WinchState.Strains;
            }, 5f, "It ends");
            LetGo();
            Assert.That(riddle.State, Is.EqualTo(WinchState.Held), $"Pins at {string.Join(" ", riddle.Pins.Select(pin => pin.Notches))}; {State(Player(2))}; {State(Player(3))}");
            yield return AllUntil(() => winch.Hauled >= 1f, 6f, "The bridge comes up");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheWinch_IsForTwoAsItWas()
        {
            yield return LoadFor(Span, 2);
            var winch = Object.FindAnyObjectByType<RunawayWinch>();
            yield return AllUntil(() => winch.Riddle.Grown(1) >= 1f, 4f, "Two lines");
            Assert.That(winch.Riddle.Lines, Is.EqualTo(2));
            Assert.That(winch.Pins.Count(pin => pin.CanBeStruck), Is.EqualTo(2), "The two other pins aren't there.");
        }

        // ---- the fights ---------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator TheCablewright_ThrowsBothPinsAtFour_AndBothMustBeNailed()
        {
            yield return LoadFor(Span, 4);
            SendGuardsAway();
            var wright = Object.FindAnyObjectByType<Cablewright>();
            for (int i = 0; i < 4; i++)
            {
                Put(Player(i), new Vector3(-1.5f + i, 9.4f, 88f - i % 2 * 1.2f));
            }

            yield return AllFor(0.3f);
            yield return WalkIn(Object.FindAnyObjectByType<CablewrightArena>(), Vector2.up, 9f);
            Assert.That(wright.Health.Max, Is.EqualTo(BossNumbers.Health(wright.Config.MaxHealth, wright.Config.PartnerHealth, 4)).Within(0.1f));
            CablewrightBrain brain = wright.Brain;
            yield return HealedUntil(() => brain.Pins[0].Holds && brain.Pins[1].Holds, 40f, "Both pins stick, in the first stage");
            Assert.That(brain.Stage, Is.Zero);
            Assert.That(brain.Pins[0].Needed, Is.GreaterThan(Mathf.RoundToInt(wright.Config.NotchesTogether * wright.Config.NotchesOfTwo)));
            while (brain.Pins[0].State == PinState.Stuck && brain.Hammer(0, heavy: true))
            {
            }

            Assert.That(brain.Pins[0].State, Is.EqualTo(PinState.Nailed));
            Assert.That(brain.IsOpen, Is.False, "One of them doesn't hold him.");
            while (brain.Pins[1].State == PinState.Stuck && brain.Hammer(1, heavy: true))
            {
            }

            yield return AllFrame();
            Assert.That(brain.IsOpen, Is.True);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheDrumCaptain_CallsHerCompanyAgainstFour_FromTheFirstStageOn()
        {
            yield return LoadFor(Muster, 4);
            var captain = Object.FindAnyObjectByType<DrumCaptain>();
            yield return AllFor(0.3f);
            yield return WalkIn(Object.FindAnyObjectByType<DrumCaptainArena>(), Vector2.up, 12f);
            DrumCaptainBrain brain = captain.Brain;
            yield return HealedUntil(() => brain.Fighting, 8f, "She takes up the beat");
            Assert.That(brain.NotesNeeded, Is.EqualTo(captain.Config.NotesTogether[0] + 2 * captain.Config.NotesForEach));
            yield return HealedUntil(() => brain.Ranks.Count > 0, 70f, "Her company comes");
            Assert.That(brain.Stage, Is.Zero);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheFerryWarden_GoesForAllOfFour_AndNobodyFallsThrough()
        {
            yield return LoadFor(Ferry, 4);
            var warden = Object.FindAnyObjectByType<FerryWarden>();
            yield return AllFor(0.3f);
            yield return WalkIn(Object.FindAnyObjectByType<FerryArena>(), Vector2.right, 8f);
            yield return HealedUntil(() => warden.Brain.Fighting, 10f, "She takes in the oar and comes");
            var hurt = new HashSet<int>();
            for (int i = 0; i < 4; i++)
            {
                Put(Player(i), warden.Middle + new Vector3(i < 2 ? -9f : 9f, 0.1f, i % 2 == 0 ? 4f : -4f));
            }

            Heal();
            var home = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                home[i] = Flat(Player(i).transform.position);
            }

            yield return AllUntil(() =>
            {
                for (int i = 0; i < 4; i++)
                {
                    PlayerController player = Player(i);
                    // Everybody walks back to their own corner. Whoever only slides along with the deck ends up on one heap, and holds her down there.
                    Vector2 back = home[i] - Flat(player.transform.position);
                    Hands[i].Stick = back.magnitude > 0.7f ? back.normalized : Vector2.zero;
                    Assert.That(player.transform.position.y, Is.GreaterThan(warden.Middle.y - 2.5f), () => $"Fell through: {State(player)}");
                    if (player.Life.Health.Fraction < 0.999f)
                    {
                        hurt.Add(i);
                    }
                }

                Heal();
                return hurt.Count == 4;
            }, 90f, "She leaves nobody alone");
        }
    }
}
