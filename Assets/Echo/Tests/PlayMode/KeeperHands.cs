using System;
using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Lantern Keeper's own hall, played through the players' controls.</summary>
    public abstract class KeeperHands : HandsOnTests
    {
        protected KeeperFight Fight { get; private set; }
        protected KeeperBrain Brain => Fight.Brain;

        [UnityTearDown]
        public IEnumerator Release()
        {
            Time.captureFramerate = 0;
            Fight = null; // every test comes into a fresh hall
            yield break;
        }

        protected static float Health(PlayerController player) => player.Life.Health.Current;
        protected Vector3 On(Vector2 at) => Fight.Middle + new Vector3(at.x, 0f, at.y);
        protected Vector2 At(PlayerController player) => new Vector2(player.transform.position.x - Fight.Middle.x, player.transform.position.z - Fight.Middle.z);

        /// <summary>A place seen from him: so far ahead, and to his right.</summary>
        protected Vector2 Off(float ahead, float right = 0f) => Brain.Position + Brain.Forward * ahead + Brain.Right * right;

        /// <summary>Into the hall, but not yet onto his floor.</summary>
        protected IEnumerator Enter(bool two)
        {
            Time.captureFramerate = 60;
            yield return Load("Assets/Echo/Scenes/KeeperHall.unity");
            if (two)
            {
                yield return Join();
            }

            Fight = Object.FindAnyObjectByType<KeeperFight>();
            Assert.That(Brain.Stage, Is.EqualTo(KeeperStage.Away));
        }

        /// <summary>Into one part of the fight, against only one of his attacks if so wanted.</summary>
        protected IEnumerator Into(KeeperPart part, KeeperAct? only = null, bool two = true, int fewer = 0)
        {
            if (Fight == null)
            {
                yield return Enter(two);
            }

            Heal();
            Fight.ComesAlone = true;
            Fight.SkipTo(part, fewer);
            Brain.Wanted = only;
            Put(One, On(new Vector2(-1.5f, -2f)));
            if (Party.Players.Count > 1)
            {
                Put(Two, On(new Vector2(1.5f, -2f)));
            }

            yield return Frame();
        }

        /// <summary>Where a blow that can be parried comes from: a player has to look there. Null: from himself.</summary>
        protected static Vector2? ComesFrom(KeeperBrain brain, int player)
        {
            if (brain.Act == KeeperAct.Mirror)
            {
                KeeperMirror next = brain.Mirrors.Where(one => one.Player == player && !one.Struck).OrderBy(one => one.StrikesAt).FirstOrDefault();
                return next?.At;
            }

            foreach (KeeperPast past in brain.Pasts)
            {
                // Somebody else's echo, wherever that stands.
                if (past.TargetId == player && past.CanBeParried && !past.Broken && past.Time < past.BlowAt)
                {
                    return past.At;
                }
            }

            return brain.Act == KeeperAct.Reap ? brain.Position : (Vector2?)null;
        }

        protected void Heal()
        {
            foreach (PlayerController player in Party.Players.Where(player => !player.IsDead))
            {
                player.Life.Health.Restore();
            }
        }

        /// <summary>Every frame until then.</summary>
        protected IEnumerator While(Func<bool> until, float longest, string what, Action each = null)
        {
            for (float t = 0f; t < longest && !until(); t += Time.deltaTime)
            {
                each?.Invoke();
                yield return Frame();
            }

            Assert.That(until(), Is.True, () => $"{what} (he: {Brain.Stage} {Brain.Part} {Brain.Act} {Brain.Time:F2} s at {Brain.Position}; player 1: {State(One)})");
        }

        /// <summary>He lies open, and one blow takes all of his piece: no blow ever costs him more than one.</summary>
        protected void FellAPiece() => Brain.Strike(0, -Brain.Forward, false, 9999f, out _);

        /// <summary>They have struck at him until only so much of him is left.</summary>
        protected void NearlyFells(float share)
        {
            for (int i = 0; i < 2000 && Brain.Share > share; i++)
            {
                Brain.Strike(0, Brain.Forward, false, 20f, out _);
            }

            Assert.That(Brain.Share, Is.LessThanOrEqualTo(share));
        }

        /// <summary>Which way to push the stick so that they look there, and nowhere once they do: whoever goes on walks into it, or in under it.</summary>
        internal static Vector2 Turns(PlayerController player, Vector2 way) =>
            way.sqrMagnitude > 0.01f && Vector3.Angle(player.transform.forward, new Vector3(way.x, 0f, way.y)) > 30f ? way.normalized : Vector2.zero;

        /// <summary>The one blow of each attack whose parry opens him: the lantern as it comes back, the last cut, the last stroke, the last round.</summary>
        protected IEnumerator ParryTheGreatOne(KeeperBlow blow, Action each = null)
        {
            switch (blow)
            {
                case KeeperBlow.Lantern:
                    yield return Act(KeeperAct.Swing, 0.3f, each);
                    Brain.Parried(blow, 0);
                    Assert.That(Brain.Act, Is.EqualTo(KeeperAct.Swing), "The first one is only stopped");
                    yield return Act(KeeperAct.SwingBack, 0.1f, each);
                    break;
                case KeeperBlow.Flail:
                    yield return Act(KeeperAct.Flail, KeeperMoves.Flail[KeeperMoves.Flail.Length - 1] + 0.01f, each);
                    break;
                case KeeperBlow.Reap:
                    yield return Act(KeeperAct.Reap, KeeperMoves.ReapFrom + KeeperMoves.ReapTakes * (KeeperMoves.ReapRounds - 1) + 0.05f, each);
                    break;
            }

            Brain.Parried(blow, 0);
            Assert.That(Brain.Act, Is.EqualTo(KeeperAct.Open), blow.ToString());
        }

        protected IEnumerator Act(KeeperAct act, float time, Action each = null) => While(() => Brain.Act == act && Brain.Time >= time, 40f, $"{act} at {time} s", each);
    }
}
