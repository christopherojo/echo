using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The times and ways of the Lantern Keeper's clips that his brain and his body share, from Art/Blender/Claude/LanternKeeper/contact.json.
    /// Frames are 30 a second; places are to his right, up, and ahead.
    /// </summary>
    public static class KeeperMoves
    {
        const float Rate = 30f;

        public const float HangLamp = 4f, LampHangs = 54 / Rate, TurnRound = 1.6f, Greet = 92 / Rate, Unveil = 5f, UnveilChange = 108 / Rate, HatDown = 64 / Rate, CrownShown = 70 / Rate;

        /// <summary>From the lamp on its hook until he fights.</summary>
        public const float Entrance = HangLamp + TurnRound + Greet + Unveil;

        public const float SwingNext = 48 / Rate, SwingGoesBack = 33 / Rate, SwingBackNext = 43 / Rate;
        public const float DropFrom = 30 / Rate, DropTo = 33 / Rate;

        /// <summary>The clip is drawn one frame quicker: that would be too short to see the sign and parry it.</summary>
        public const float ProdFrom = 14 / Rate, ProdTo = 16 / Rate;
        public const float ShutAt = 1.2f;
        public const float WardAt = 0.62f, WardEnds = 1.12f;
        public const float Reel = 20 / Rate, ReelOpens = 4 / Rate, Rally = 0.8f, CrownReel = 0.8f, CrownRally = 32 / Rate;

        /// <summary>He goes down on one knee, is open once it is on the floor, and gets up again: the same times for all of him.</summary>
        public const float Trip = 26 / Rate, TripOpens = 11 / Rate, TripEnd = 26 / Rate;
        public const float Break = 2.4f, BreakChange = 1f;
        public const float BothLeaves = 0.9f, BothLands = 1f, BothHome = 44 / Rate;

        /// <summary>
        /// So long after they have landed he has both hooks back in his hands (s). For three or four he throws once more: his arms go back to where he
        /// wound up, and from there it is the same throw, which lands after so long.
        /// </summary>
        public const float BothBack = 0.42f;
        public static float BothClip(float time, float again)
        {
            float from = again - (BothLands - ThrowWinds);
            return again <= 0f || time < ThrowEnds ? ThrowClip(time, BothLands, HookFlies)
                : time < from ? Mathf.Lerp(ThrowEnds, ThrowClip(ThrowWinds, BothLands, HookFlies), Mathf.SmoothStep(0f, 1f, (time - ThrowEnds) / (from - ThrowEnds))) : ThrowClip(BothLands + time - again, BothLands, HookFlies);
        }

        /// <summary>Where his arms are with a throw behind them, and wound up for it (s of the clip).</summary>
        const float ThrowEnds = 1.2f, ThrowWinds = 0.45f;

        /// <summary>His arms let go in the moment in which the hooks leave them, however long those fly.</summary>
        static float ThrowClip(float time, float lands, float flies) => time < lands - flies ? time / (lands - flies) * BothLeaves
            : time < lands ? Mathf.Lerp(BothLeaves, BothLands, (time - lands + flies) / flies) : BothLands + time - lands;

        /// <summary>A hook is in the air for so long, and stays so long where it has landed before he drags it home (s).</summary>
        public const float HookFlies = 0.22f, HookHolds = 0.1f;

        /// <summary>
        /// Where a thrown hook, or his lantern, is between his hand and the place it lands: in a low bow out there, and then home over the floor,
        /// slowly first, with all its weight, and off the floor again only before his feet.
        /// </summary>
        /// <param name="since">So long ago it has landed; below 0 it is on its way (s).</param>
        /// <param name="flies">So long it is in the air (s).</param>
        /// <param name="holds">So long it stays there, and so long after it has landed it is back in his hand (s).</param>
        /// <param name="floor">So high it is when it drags over the floor.</param>
        public static Vector3 ThrownAt(Vector3 hand, Vector3 lands, float since, float flies, float holds, float home, float floor)
        {
            if (since < 0f)
            {
                float goes = Mathf.Clamp01(1f + since / flies), far = (lands - hand).magnitude;
                return Vector3.Lerp(hand, lands, goes) + Vector3.up * ((0.35f + 0.04f * far) * 4f * goes * (1f - goes));
            }

            if (since < holds)
            {
                return lands;
            }

            float comes = Mathf.Clamp01((since - holds) / Mathf.Max(0.01f, home - holds)), share = comes * comes;
            Vector3 at = Vector3.Lerp(lands, hand, share);
            float drops = Mathf.Lerp(lands.y, Mathf.Min(lands.y, floor), Mathf.SmoothStep(0f, 1f, comes / 0.25f));
            at.y = Mathf.Lerp(drops, hand.y, Mathf.SmoothStep(0f, 1f, (share - 0.72f) / 0.28f));
            return at;
        }

        /// <summary>One hook, far out: it lands after so long and has flown for so long (s).</summary>
        public const float FetchLands = 1.05f, FetchFlies = 0.28f;
        public static float FetchClip(float time) => ThrowClip(time, FetchLands, FetchFlies);

        /// <summary>
        /// Both hooks go out past them and land; the chain between them lies there for a while; then he hauls it in (s). His arms go back to where he wound
        /// up while he does.
        /// </summary>
        public const float RakeLands = 1.2f, RakeFlies = 0.32f, RakeFrom = 1.85f, RakeEnds = 3.1f;
        public static float RakeClip(float time) => time < RakeLands + ThrowEnds - BothLands ? ThrowClip(time, RakeLands, RakeFlies)
            : Mathf.Lerp(ThrowEnds, ThrowWinds, Mathf.SmoothStep(0f, 1f, (time - RakeFrom) / (RakeEnds - RakeFrom)));

        /// <summary>How far the chain has come home (0 to 1): it takes him a moment to get it going.</summary>
        public static float RakeHome(float time)
        {
            float share = Mathf.Clamp01((time - RakeFrom) / (RakeEnds - RakeFrom));
            return share * share * (1.6f - 0.6f * share);
        }

        /// <summary>
        /// The thrown lantern: he whirls it over his head, lets it go, it lands, lies there, and he drags it home (s). The clip is the one in which it comes
        /// down before him.
        /// </summary>
        public const float CastLeaves = 0.9f, CastLands = 1.15f, CastHauls = 1.62f, CastHome = 2.15f;
        public static float CastClip(float time) => time < CastLeaves ? time : time < CastLands ? Mathf.Lerp(CastLeaves, DropTo, (time - CastLeaves) / (CastLands - CastLeaves))
            : time < CastHauls ? DropTo : time < CastHome ? Mathf.Lerp(DropTo, DropTo + 0.35f, (time - CastHauls) / (CastHome - CastHauls)) : DropTo + 0.35f + time - CastHome;

        /// <summary>How far the lantern has come home over the floor (0 to 1).</summary>
        public static float CastComes(float time)
        {
            float share = Mathf.Clamp01((time - CastHauls) / (CastHome - CastHauls));
            return share * share;
        }

        /// <summary>
        /// An echo of him does what he did once more: when its blow falls in that clip, and from where on it is shown (s). Before that it stands as it does
        /// at the start of it.
        /// </summary>
        public static (float From, float Strikes) SelfTimes(KeeperSelfKind kind) => kind == KeeperSelfKind.Swing ? (0f, 25.5f / Rate) : kind == KeeperSelfKind.Drop ? (0f, DropFrom + 0.5f / Rate) : (28f / Rate, 48.5f / Rate);
        public static string SelfClip(KeeperSelfKind kind) => kind == KeeperSelfKind.Cut ? "Dance" : kind.ToString();

        public const float SnatchFrom = 18 / Rate, SnatchTo = 22 / Rate;
        public const float BindAt = 1.42f;
        public const float Hop = 34 / Rate;
        public const float Rise = 92 / Rate, RiseDropsHooks = 13 / Rate, RiseShreds = 2f;
        public const float BeamStart = 1.2f, BeamEnd = 0.8f;
        public const float LampUp = 35 / Rate;
        public const float PullFrom = 27 / Rate, HandsClose = 93 / Rate, HandsClosed = 96 / Rate;

        /// <summary>
        /// It looks like the end (Art/Blender/Claude/LanternKeeper/echo.py): he staggers and falls, his lantern goes out, and he lies there for a
        /// while. His heart beats twice (as in its sound), he is pulled up by it, and then the echo comes (s).
        /// </summary>
        public const float GoesDark = 1.35f, FallenAt = 86 / Rate, HeartAt = 6.1f, HeartAgain = 0.714f, PulledAt = 7.3f, FalseEnd = PulledAt + 72 / Rate;

        /// <summary>His echo tears itself out of him, kicks him so long after, he flies to the rim in so long, and it stands there grown.</summary>
        public const float TearsOut = 0.25f, KickFrom = 1f, KickAt = KickFrom + 18 / Rate, KickEnds = KickFrom + 52 / Rate, Flung = 1.2f, Tear = 5f;

        /// <summary>In the clip in which he is torn up he stands bent from here on, and flings his arms open until here.</summary>
        public const float PulledUpright = 50 / Rate, PulledEnds = 72 / Rate;

        /// <summary>It roars, the lamps burst, and it goes on (s).</summary>
        public const float RouseAt = 1.2f, Rouse = 2.3f;

        /// <summary>The great echo: how long the lantern takes to come down, and back out of the floor.</summary>
        public const float StampAt = 1.4f, StampOut = 0.8f;

        /// <summary>The clip in which the lantern comes down, for the great echo: slower, and held as long as it sticks.</summary>
        public static float StampClip(float time, float sticks) => time < StampAt ? time / StampAt * DropFrom : time < StampAt + sticks ? DropFrom : DropFrom + time - StampAt - sticks;

        /// <summary>The hand sets out, crosses the floor in so long, and the second time comes back after so long. So far it goes (degrees).</summary>
        public const float PalmFrom = 36 / Rate, PalmTakes = 31 / Rate, PalmWaits = 0.6f, PalmTurn = 210f;

        /// <summary>
        /// The foot is down after so long, his and the great echo's; the other foot comes so much later. In the clip it is down at frame 27.
        /// </summary>
        public const float StompAt = 0.95f, GreatStompAt = 1.2f, StompAgain = 0.95f;
        const float StompClipAt = 27 / Rate, StompUp = 20 / Rate;

        /// <summary>Where the clip of the stomp is: the second time the knee only comes up again.</summary>
        public static float StompClip(float time, float at, bool twice)
        {
            if (time <= at)
            {
                return time / at * StompClipAt;
            }

            float since = time - at;
            if (!twice)
            {
                return StompClipAt + since;
            }

            return since < StompAgain * 0.35f ? StompClipAt + 0.1f * since / (StompAgain * 0.35f)
                : since < StompAgain * 0.8f ? Mathf.Lerp(StompClipAt + 0.1f, StompUp, (since / StompAgain - 0.35f) / 0.45f)
                : since < StompAgain ? Mathf.Lerp(StompUp, StompClipAt, (since / StompAgain - 0.8f) / 0.2f) : StompClipAt + since - StompAgain;
        }

        /// <summary>
        /// The king jumps, chooses his spot until so shortly after, and the lantern lands (s; the clip runs a little slower than drawn). Has it hit
        /// nobody, he reels so long after that.
        /// </summary>
        public const float PounceUp = 0.7f, PounceAims = 0.78f, PounceAt = 1.28f, PounceSticks = 0.15f, PounceHigh = 2.1f;

        public static float PounceClip(float time) => time < PounceUp ? time / PounceUp * (17 / Rate)
            : time < PounceAt ? Mathf.Lerp(17 / Rate, 33 / Rate, (time - PounceUp) / (PounceAt - PounceUp)) : 33 / Rate + time - PounceAt;

        /// <summary>
        /// The great echo leaps: it crouches, and goes up out of sight in so long (s), so high (m). How long it hangs there and falls is in
        /// the config. The second time it crouches for less.
        /// </summary>
        public const float LeapCrouch = 0.8f, LeapCrouchAgain = 0.65f, LeapRises = 0.4f, LeapHigh = 26f;

        /// <summary>Out over the edge and back again (s), and the lantern's way in from out there: it follows them, stays, lands.</summary>
        public const float AwayGoes = 1.5f, AwayUp = 0.75f, StrikeInAims = 0.75f, StrikeInAt = 1.25f, StrikeInOut = 1f;

        /// <summary>Where the clip of a leap is: crouched after so long, in the air until it lands.</summary>
        public static float LeapClip(float time, float up, float lands) => time < up ? time / up * (20 / Rate)
            : time < lands ? 20 / Rate + (time < lands - 0.22f ? Mathf.Min(18 / Rate, (time - up) * 0.6f) : Mathf.Lerp(18 / Rate, 24 / Rate, 1f - (lands - time) / 0.22f)) : 44 / Rate + time - lands;

        /// <summary>Between two leaps it stays down as it has landed, and only gathers itself at the end (0 to 1 of that time).</summary>
        public static float LeapAgainClip(float share) => share < 0.6f ? (44 + 12 * share / 0.6f) / Rate : Mathf.Lerp(14 / Rate, 20 / Rate, (share - 0.6f) / 0.4f);

        /// <summary>
        /// It lifts its arms, and so much later the first echo of a boss is there. So long at most it waits for each of them, and so long after
        /// the last one it lets its arms down (s).
        /// </summary>
        public const float CallAt = 0.85f, CallLongest = 3.2f, CallOut = 0.6f;

        /// <summary>
        /// He winds up for so long, then his weapon goes round, once in so long. At first only his arms come round, for so long; then he turns
        /// with them. In the wind-up his body is turned so far to his right (degrees).
        /// </summary>
        public const float SpinFrom = 1f, SpinRound = 0.75f, SpinLets = 0.3f, SpinBack = 35f;

        /// <summary>Where his weapon sets out (degrees from the way he looks, to his right): behind him.</summary>
        public const float SpinStart = SpinBack + 360f * SpinLets / SpinRound;

        /// <summary>Where the clip of it is: wound up at frame 24, his arms are round at 28, and he holds them out until the turns are over (s).</summary>
        public static float SpinClip(float time, float ends) => time < SpinFrom ? time / SpinFrom * (24 / Rate)
            : time < SpinFrom + SpinLets ? Mathf.Lerp(24 / Rate, 28 / Rate, (time - SpinFrom) / SpinLets)
            : time < ends ? Mathf.Lerp(28 / Rate, 48 / Rate, (time - SpinFrom - SpinLets) / Mathf.Max(0.01f, ends - SpinFrom - SpinLets)) : 48 / Rate + time - ends;

        /// <summary>The lantern is whirled overhead, then goes round so many times, each in so long, the last one faster.</summary>
        public const float ReapFrom = 1.55f, ReapTakes = 1.2f, ReapLast = 0.95f;
        public const int ReapRounds = 2;

        /// <summary>Their echoes stand there after so long and strike after so long; the other one's comes a little later; alone the second one does.</summary>
        public const float MirrorsCome = 0.4f, MirrorStrikes = 1.6f, MirrorLater = 0.25f, MirrorLaterAlone = 0.8f, MirrorAgain = 0.85f, MirrorDash = 0.3f, MirrorFrom = 3f;

        /// <summary>Among three or four the second one of each appears so long after the first has struck, and strikes so long after it (s).</summary>
        public const float MirrorFollowsIn = 0.1f, MirrorFollows = 1.25f;

        /// <summary>The great echo bursts after so long. Then they see him lying there, his lantern goes out, and it is over (s).</summary>
        public const float ShatterAt = 1.6f, ShowsHim = 2.9f, LampDies = 4.7f, Fall = 7f;

        /// <summary>The man, thrown out of it, stays on one knee for so long, gets up in so long, and at last goes down for good in so long (s).</summary>
        public const float ManStirs = 2.6f, ToCrawl = 44 / Rate, LieDown = 112 / Rate;
        public const float ManSetsOut = ManStirs + ToCrawl;

        /// <summary>One of his steps takes him so far (m), as the clip is drawn: two of them in so long (s). He limps, hardly able to stand.</summary>
        public const float Stroke = 0.42f, CrawlLoop = 2f;

        /// <summary>So far he drags himself, and it takes him so long.</summary>
        public const float Crawls = 14 * Stroke, CrawlTakes = 19f, LandsInside = 3.6f;

        /// <summary>How far he has come after so long: slower and slower, and after every step he stands for a moment.</summary>
        public static float Crawled(float time)
        {
            float far = Crawls * (1f - Mathf.Pow(1f - Mathf.Clamp01(time / CrawlTakes), 1.7f)), round = 2f * Mathf.PI / Stroke;
            return far - 0.6f / round * Mathf.Sin(far * round);
        }

        /// <summary>Where the clip in which he limps is after so many metres.</summary>
        public static float CrawlClip(float metres) => Mathf.Repeat(metres / (2f * Stroke), 1f) * CrawlLoop;

        /// <summary>From and to, for each cut of the dance: short, so that a parry meets it when the sign says so.</summary>
        public static readonly Vector2[] Dance = { new Vector2(14, 16) / Rate, new Vector2(25, 27) / Rate, new Vector2(48, 50) / Rate };

        /// <summary>
        /// The strokes of the flail: each strikes in one moment, when the lantern is right before him. Not evenly: he waits before the last one.
        /// The clip was drawn faster, with the lantern there at the times below.
        /// </summary>
        public static readonly float[] Flail = { 0.95f, 1.62f, 2.3f, 3.15f };
        static readonly float[] FlailDrawn = { 18.6f / Rate, 30.6f / Rate, 42.6f / Rate, 54.6f / Rate };

        /// <summary>He stands still for so long before each stroke, and no longer turns for so long (s).</summary>
        public const float FlailPlants = 0.24f, FlailSets = 0.12f;

        public static float FlailClip(float time)
        {
            float from = 0f, drawnFrom = 0f;
            for (int i = 0; i < Flail.Length; i++)
            {
                if (time < Flail[i])
                {
                    // It hangs back and then comes quickly: that is how one sees when.
                    float share = (time - from) / (Flail[i] - from);
                    return Mathf.Lerp(drawnFrom, FlailDrawn[i], share < 0.7f ? share / 0.7f * 0.55f : 0.55f + (share - 0.7f) / 0.3f * 0.45f);
                }

                (from, drawnFrom) = (Flail[i], FlailDrawn[i]);
            }

            return drawnFrom + time - from;
        }

        // The lantern's way, one place a frame.
        const int SwingFirst = 12, BackFirst = 8, DropFirst = 22;

        static readonly Vector3[] SwingWay =
        {
            At(1.22f, -1.36f, 1.26f), At(1.24f, -1.18f, 1.34f), At(1.24f, -1.10f, 1.36f), At(1.29f, -1.04f, 1.39f), At(1.36f, -1.01f, 1.40f), At(1.43f, -0.99f, 1.42f), At(1.49f, -0.99f, 1.43f),
            At(1.54f, -1.00f, 1.44f), At(1.79f, -0.79f, 1.46f), At(2.07f, -0.51f, 1.53f), At(2.24f, -0.12f, 1.45f), At(2.26f, 0.51f, 1.21f), At(1.92f, 1.67f, 0.91f), At(0.75f, 2.85f, 0.88f),
            At(-0.95f, 3.06f, 1.01f), At(-2.19f, 2.20f, 1.08f), At(-2.51f, 1.10f, 1.11f), At(-2.20f, 0.30f, 1.09f), At(-1.64f, -0.00f, 1.05f), At(-1.20f, 0.02f, 0.98f), At(-0.92f, 0.13f, 0.91f),
            At(-0.78f, 0.32f, 0.86f), At(-0.71f, 0.53f, 0.80f), At(-0.70f, 0.73f, 0.76f), At(-0.76f, 0.91f, 0.72f), At(-0.90f, 1.07f, 0.69f),
        };

        static readonly Vector3[] BackWay =
        {
            At(-1.61f, -1.23f, 1.48f), At(-1.12f, -1.41f, 1.24f), At(-1.00f, -1.02f, 1.19f), At(-1.08f, -0.84f, 1.31f), At(-1.22f, -0.85f, 1.48f), At(-1.40f, -0.92f, 1.67f), At(-1.41f, -1.25f, 1.73f),
            At(-1.43f, -0.58f, 1.20f), At(-1.44f, 0.19f, 0.67f), At(-1.67f, 1.04f, 0.34f), At(-1.67f, 1.90f, 0.61f), At(-0.62f, 2.70f, 1.36f), At(1.01f, 2.94f, 1.62f), At(2.32f, 2.24f, 1.35f),
            At(2.73f, 1.20f, 0.99f), At(2.47f, 0.42f, 0.70f), At(1.92f, 0.10f, 0.56f), At(1.45f, 0.12f, 0.54f), At(1.15f, 0.21f, 0.58f), At(0.99f, 0.38f, 0.67f), At(0.92f, 0.55f, 0.79f),
        };

        static readonly Vector3[] DropWay =
        {
            At(0.30f, -0.73f, 3.15f), At(0.29f, -0.86f, 2.97f), At(0.30f, -0.89f, 2.81f), At(0.36f, -0.91f, 2.58f), At(0.35f, -1.00f, 2.60f), At(0.29f, -0.75f, 3.13f), At(0.18f, 0.50f, 3.51f),
            At(0.10f, 1.73f, 3.22f), At(0.07f, 2.54f, 2.22f), At(0.09f, 2.80f, 1.11f), At(0.12f, 2.58f, 0.09f), At(0.14f, 1.97f, 0.06f), At(0.11f, 1.62f, 0.52f),
        };

        static Vector3 At(float right, float ahead, float up) => new Vector3(right, up, ahead);

        public static bool IsSwing(KeeperAct act) => act == KeeperAct.Swing || act == KeeperAct.SwingBack;

        /// <summary>The part of a swing that runs slower, so that pole and lantern can be told apart (s of the clip).</summary>
        static (float From, float To) Slow(KeeperAct act) => act == KeeperAct.Swing ? (22 / Rate, 30 / Rate) : (16 / Rate, 24.5f / Rate);

        /// <summary>Where in its clip an act is.</summary>
        public static float ClipTime(KeeperAct act, float time, float pace)
        {
            if (!IsSwing(act))
            {
                return act == KeeperAct.Prod ? time < ProdFrom ? time * 13f / 14f : time - 1 / Rate : act == KeeperAct.Flail ? FlailClip(time) : act == KeeperAct.Pounce ? PounceClip(time) : act == KeeperAct.Cast ? CastClip(time) : act == KeeperAct.Fetch ? FetchClip(time) : act == KeeperAct.Rake ? RakeClip(time) : time;
            }

            (float from, float to) = Slow(act);
            float takes = (to - from) / pace;
            return time <= from ? time : time < from + takes ? from + (time - from) * pace : to + time - from - takes;
        }

        /// <summary>The points go up at once and stay up until he bursts out; then he catches himself.</summary>
        public static float WardClip(float time) => time < 0.2f ? time : time < WardAt ? Mathf.Lerp(0.2f, 0.3f, (time - 0.2f) / (WardAt - 0.2f)) : 0.3f + (time - WardAt);

        /// <summary>And the other way round, for the swings.</summary>
        public static float ActTime(KeeperAct act, float clip, float pace)
        {
            if (!IsSwing(act))
            {
                return clip;
            }

            (float from, float to) = Slow(act);
            return clip <= from ? clip : clip < to ? from + (clip - from) / pace : clip + (to - from) * (1f / pace - 1f);
        }

        /// <summary>The frames of a swing in which the pole counts, and those in which the lantern does (on its own way).</summary>
        public static Vector2 PoleFrames(KeeperAct act) => act == KeeperAct.Swing ? new Vector2(22, 26) : new Vector2(16, 20);
        public static Vector2 LanternFrames(KeeperAct act) => act == KeeperAct.Swing ? new Vector2(23.2f, 28.6f) : new Vector2(17.2f, 22.7f);

        /// <summary>The way the pole points (degrees, to his right) at that frame.</summary>
        public static float PoleBearing(KeeperAct act, float frame) => act == KeeperAct.Swing
            ? Mathf.LerpUnclamped(77f, -16f, (frame - 22f) / 4f) : Mathf.LerpUnclamped(-75f, 22f, (frame - 16f) / 4f);

        /// <summary>By how many frames the lantern on its chain hangs back behind the pole.</summary>
        public static float Behind(KeeperAct act, float frame, float most)
        {
            if (!IsSwing(act))
            {
                return 0f;
            }

            float start = act == KeeperAct.Swing ? 20f : 14f;
            float away = Mathf.Clamp01((frame - start) / 4f), back = Mathf.Clamp01((frame - start - 11f) / 5f);
            return most * Mathf.SmoothStep(0f, 1f, away) * (1f - Mathf.SmoothStep(0f, 1f, back));
        }

        /// <summary>Where on its way the lantern is (frame of the way).</summary>
        public static float LanternFrame(KeeperAct act, float time, float pace, float behind)
        {
            float frame = ClipTime(act, time, pace) * Rate;
            return frame - Behind(act, frame, behind);
        }

        /// <summary>Where the lantern is at a frame of its way: to his right, up, ahead.</summary>
        public static Vector3 Lantern(KeeperAct act, float frame)
        {
            (Vector3[] way, int first) = act switch
            {
                KeeperAct.Swing => (SwingWay, SwingFirst),
                KeeperAct.SwingBack => (BackWay, BackFirst),
                _ => (DropWay, DropFirst),
            };
            float at = Mathf.Clamp(frame - first, 0f, way.Length - 1.001f);
            int i = (int)at;
            Vector3 a = way[Mathf.Max(0, i - 1)], b = way[i], c = way[i + 1], d = way[Mathf.Min(way.Length - 1, i + 2)];
            float t = at - i;
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        /// <summary>The frames of the way whose light stays behind in the air.</summary>
        public static Vector2 ArcFrames(KeeperAct act) => act switch
        {
            KeeperAct.Swing => new Vector2(22.6f, 28.8f),
            KeeperAct.SwingBack => new Vector2(16.6f, 23.2f),
            _ => new Vector2(27.6f, 31.9f),
        };

        /// <summary>The way it looks ahead (degrees, to his right).</summary>
        public static float Bearing(Vector3 place) => Mathf.Atan2(place.x, place.z) * Mathf.Rad2Deg;
    }
}
