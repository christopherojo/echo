using System.Collections.Generic;
using UnityEngine;

namespace Echo.Audio
{
    /// <summary>
    /// Strongly typed catalog of all imported Echo WAV cues, stored at
    /// <c>Assets/Echo/Resources/AudioLibrary.asset</c> so gameplay scenes can load it on demand without re-serializing
    /// every scene file.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Audio Library", fileName = "AudioLibrary")]
    public sealed class AudioLibrary : ScriptableObject
    {
        public const string ResourcePath = "AudioLibrary";
        public const int ExpectedClipCount = 453;

        static AudioLibrary _cached;
        static bool _triedLoad;

        [Header("Player Swings & Movement")]
        [Tooltip("Light combo swing 1.")]
        public AudioClip Light1;
        [Tooltip("Light combo swing 2.")]
        public AudioClip Light2;
        [Tooltip("Light combo finisher swing.")]
        public AudioClip Finisher;
        [Tooltip("General lateral cut (Saltcoast kit).")]
        public AudioClip Cut;
        [Tooltip("Charged heavy release swing.")]
        public AudioClip Heavy;
        [Tooltip("Charged heavy wind-up.")]
        public AudioClip Windup;
        [Tooltip("Dash slash / rolling lunge.")]
        public AudioClip Lunge;
        [Tooltip("Aerial slash / plunging drop.")]
        public AudioClip AirDrop;
        [Tooltip("Dodge roll on release.")]
        public AudioClip Roll;

        [Header("Footsteps")]
        [Tooltip("Stone footstep variant 1.")]
        public AudioClip Stone1;
        [Tooltip("Stone footstep variant 2.")]
        public AudioClip Stone2;
        [Tooltip("Stone footstep variant 3.")]
        public AudioClip Stone3;
        [Tooltip("Timber deck footstep variant 1.")]
        public AudioClip Deck1;
        [Tooltip("Timber deck footstep variant 2.")]
        public AudioClip Deck2;
        [Tooltip("Timber deck footstep variant 3.")]
        public AudioClip Deck3;
        [Tooltip("Shallow water footstep variant 1.")]
        public AudioClip Shallows1;
        [Tooltip("Shallow water footstep variant 2.")]
        public AudioClip Shallows2;
        [Tooltip("Shallow water footstep variant 3.")]
        public AudioClip Shallows3;

        [Header("Combat Impacts & Defense")]
        [Tooltip("Confirmed sword hit on an open target.")]
        public AudioClip BladeHit;
        [Tooltip("Blocked, shelled or deflected hit.")]
        public AudioClip Shield;
        [Tooltip("Shield or guard break.")]
        public AudioClip ShieldCrack;
        [Tooltip("Successful parry deflect.")]
        public AudioClip Parry;

        [Header("Planted Echo")]
        [Tooltip("Planted echo recording started.")]
        public AudioClip Record;
        [Tooltip("Planted echo ghost replay started.")]
        public AudioClip Replay;

        [Header("Lock, Bells, Tide & Yard")]
        [Tooltip("West lock bell (D4).")]
        public AudioClip BellWest;
        [Tooltip("East lock bell (A4).")]
        public AudioClip BellEast;
        [Tooltip("Heavy chain draw / lock opening.")]
        public AudioClip Chain;
        [Tooltip("Gate latch at full opening.")]
        public AudioClip GateLatch;
        [Tooltip("Winch wheel turning.")]
        public AudioClip Winch;
        [Tooltip("Dry tide rising / drawing in.")]
        public AudioClip TideDraw;
        [Tooltip("Dry tide wave surge.")]
        public AudioClip Surge;
        [Tooltip("Dry tide foam draining.")]
        public AudioClip FoamFall;

        [Header("Enemies — Quay Crab")]
        [Tooltip("Quay crab foot cluster scuttle.")]
        public AudioClip Scuttle;
        [Tooltip("Quay crab jaw lift telegraph.")]
        public AudioClip ClawTell;
        [Tooltip("Quay crab claw closure.")]
        public AudioClip ClawSnap;
        [Tooltip("Quay crab flipped onto its back.")]
        public AudioClip ShellFlip;
        [Tooltip("Quay crab scraping upright.")]
        public AudioClip StoneSkid;
        [Tooltip("Quay crab shell shatter on defeat.")]
        public AudioClip ShellShatter;

        [Header("Enemies — Growth / Spitter")]
        [Tooltip("Spitter bud warning rustle.")]
        public AudioClip BudRustle;
        [Tooltip("Spitter shot launch.")]
        public AudioClip SeedFlight;
        [Tooltip("Spitter shot impact.")]
        public AudioClip SeedImpact;
        [Tooltip("Growth emergence root tear.")]
        public AudioClip RootTear;

        [Header("Enemies — Soldiers & Echoes")]
        [Tooltip("Hollow echo melee rush / lunge.")]
        public AudioClip EchoRush;
        [Tooltip("Soldier low sweep cut.")]
        public AudioClip SoldierSweep;
        [Tooltip("Spear brace telegraph.")]
        public AudioClip SpearBrace;
        [Tooltip("Heavy plate guard / bash.")]
        public AudioClip PlateClose;
        [Tooltip("An echo or a body flies to pieces (Sfx_EchoBurst; the first version, EchoBreak.wav, swelled up only after half a second).")]
        public AudioClip EchoBreak;

        [Header("Bosses — Mill Hare")]
        [Tooltip("Mill Hare emergence dig.")]
        public AudioClip HareDig;
        [Tooltip("Mill Hare back kick release.")]
        public AudioClip HareKick;
        [Tooltip("Mill Hare leap landing.")]
        public AudioClip HareLand;
        [Tooltip("Mill Hare violet echo landing warning (stop on defeat/wipe).")]
        public AudioClip RepeatWarning;

        [Header("Bosses — Customs Machine & Guard-lord")]
        [Tooltip("Customs machine rear bell hit.")]
        public AudioClip RearBell;
        [Tooltip("Guard-lord hook air sweep.")]
        public AudioClip Hook;
        [Tooltip("Guard-lord low hook arc.")]
        public AudioClip HookLow;
        [Tooltip("Guard-lord hook lunge thrust.")]
        public AudioClip HookThrust;
        [Tooltip("Guard-lord ward rising.")]
        public AudioClip WardRise;
        [Tooltip("Guard-lord ward broken open.")]
        public AudioClip WardOpen;
        [Tooltip("Guard-lord disarmed.")]
        public AudioClip GuardDisarm;

        [Header("Bosses — Mirror Ray")]
        [Tooltip("Mirror Ray reveal call.")]
        public AudioClip DistantCall;
        [Tooltip("Mirror Ray dive submerge.")]
        public AudioClip RayDive;
        [Tooltip("Mirror Ray wing skim / rake.")]
        public AudioClip RaySkim;
        [Tooltip("Mirror Ray water breach.")]
        public AudioClip Breach;
        [Tooltip("Mirror Ray open relay hit.")]
        public AudioClip RelayBreak;
        [Tooltip("Mirror Ray reflection armed warning (stop on break/wipe).")]
        public AudioClip WakeReturn;
        [Tooltip("Mirror Ray reflection cancelled.")]
        public AudioClip WakeCancel;

        [Header("Recovery & World")]
        [Tooltip("Player fall or death dissolve.")]
        public AudioClip Dissolve;
        [Tooltip("Player respawn reform.")]
        public AudioClip Reform;
        [Tooltip("Crown shard pickup.")]
        public AudioClip Shard;
        [Tooltip("Stage travel card transition.")]
        public AudioClip Travel;
        [Tooltip("Checkpoint / echo spring refuge activation.")]
        public AudioClip Refuge;
        [Tooltip("Saltcoast sentry alarm bell.")]
        public AudioClip Alarm;

        [Header("Ambient Beds & Gulls")]
        [Tooltip("Stereo 16 s coastal harbour bed.")]
        public AudioClip Harbour;
        [Tooltip("Stereo 16 s high wind bed.")]
        public AudioClip HighWind;
        [Tooltip("Stereo 16 s under-salt / tangled bed.")]
        public AudioClip UnderSalt;
        [Tooltip("Stereo 16 s restored harbour bed.")]
        public AudioClip ReturnHarbour;
        [Tooltip("Coastal gull call 1.")]
        public AudioClip Gull1;
        [Tooltip("Coastal gull call 2.")]
        public AudioClip Gull2;

        [Header("Echo Flask & Healing")]
        [Tooltip("Tactile Echo Flask uncork, liquid shimmer, and warm jade bloom.")]
        public AudioClip FlaskDrink;
        [Tooltip("Cascading crystalline chime + golden swell when refilling/gaining a flask charge.")]
        public AudioClip FlaskRefill;
        [Tooltip("Bright emerald-gold dewdrop chime on health mote pickup.")]
        public AudioClip HealthMote;

        [Header("Menu & UI")]
        [Tooltip("Gentle muted crystal-wood tick when focusing/cycling a menu item.")]
        public AudioClip MenuFocus;
        [Tooltip("Warm golden bell-glass chime with soft fifth overtone on menu confirm.")]
        public AudioClip MenuConfirm;
        [Tooltip("Soft descending muted cello-wood / stone drop tone on menu back.")]
        public AudioClip MenuBack;

        [Header("Living Biome Ambience")]
        [Tooltip("Stereo 16 s seamless meadow breeze, rustling leaves, and subtle distant birdsong (Awakening, Greenwood).")]
        public AudioClip AmbienceMeadowWind;
        [Tooltip("Stereo 16 s seamless rhythmic ocean swells, salty breeze, and distant surf hiss (WarFront, SaltPans, TideLock).")]
        public AudioClip AmbienceCoastSurf;
        [Tooltip("Stereo 16 s seamless crisp high-altitude wind gusts and crystalline snow shimmer (Highmarch, BuriedPass).")]
        public AudioClip AmbienceAlpineWind;
        [Tooltip("Stereo 16 s seamless distant kiln furnace rumble, warm updrafts, and crackling embers (Ashforge).")]
        public AudioClip AmbienceForgeEmbers;
        [Tooltip("Stereo 16 s seamless calm lapping dark water, soft night breeze, and sparse dusk crickets (Fenlight).")]
        public AudioClip AmbienceMarshNight;

        [Header("Low-HP Tension")]
        [Tooltip("Warm, muffled, non-fatiguing double-thump lub-dub heartbeat cue (~0.85 s) for critical low-HP tension.")]
        public AudioClip SfxHeartbeat;

        [Header("Biome & Boss Music")]
        [Tooltip("Stereo looping dedicated Echo Title Screen theme — intimate harp, felt piano (Echo motif) and a little air (D minor).")]
        public AudioClip MusicTitle;
        [Tooltip("Stereo looping Awakening theme — Apocalyptic Abyss (D minor / Dorian).")]
        public AudioClip MusicAwakening;
        [Tooltip("Stereo looping Highmarch & Buried Pass theme — Somber Piano (F# minor).")]
        public AudioClip MusicSnow;
        [Tooltip("Stereo looping Ashforge theme — piano in octaves over short low strings (D Phrygian).")]
        public AudioClip MusicFire;
        [Tooltip("Stereo looping Greenwood theme — lute and harp (G Dorian).")]
        public AudioClip MusicGrass;
        [Tooltip("Stereo looping War Front & Saltcoast theme — harp and piano over low strings (E Dorian).")]
        public AudioClip MusicCoast;
        [Tooltip("Stereo looping Fenlight theme — Nocturnal Lantern Celesta (C minor).")]
        public AudioClip MusicDusk;
        [Tooltip("Stereo looping Orchestral Boss Fight theme (C harmonic minor).")]
        public AudioClip MusicBoss;

        [Header("Claude's Sounds (Art/Audio/Claude)")]
        [Tooltip("A row of archers bends its bows (0.9 s).")]
        public AudioClip BowDraw;
        [Tooltip("A row of archers lets go: strings, wood, arrows leaving.")]
        public AudioClip BowLoose;
        [Tooltip("Water shoots up out of the ground and comes down in drops.")]
        public AudioClip WaterSpout;
        [Tooltip("A huge wing goes by close to the ground; nearest after 0.55 s.")]
        public AudioClip WingSweep;
        [Tooltip("A slab moves over stone and settles after 1.8 s.")]
        public AudioClip StoneGrind;
        [Tooltip("Heavy stone comes down.")]
        public AudioClip StoneSlam;
        [Tooltip("A great old cracked bell, far bigger than those of the lock.")]
        public AudioClip BellHollow;
        [Tooltip("The sword goes into the ground and quivers.")]
        public AudioClip SwordStuck;
        [Tooltip("It is jerked out; free after 0.3 s.")]
        public AudioClip SwordPull;
        [Tooltip("What stays in the air after a parry; lies under Parry.")]
        public AudioClip ParryRing;
        [Tooltip("A boss is beaten (played by the music once its fight is won).")]
        public AudioClip BossFall;
        [Tooltip("The last thing to find in a stage: six glass bells climb within a second.")]
        public AudioClip LastFound;
        [Tooltip("A player comes apart.")]
        public AudioClip SoftDeath;
        [Tooltip("The fog draws together into somebody; they are whole after 4.2 s.")]
        public AudioClip WakingGather;
        [Tooltip("Steel is raised for a blow (0.5 s).")]
        public AudioClip BladeTell;
        [Tooltip("The gold gleam just before a blow that can be parried.")]
        public AudioClip Gleam;
        [Tooltip("Life is pulled out of somebody (2.4 s, ends abruptly).")]
        public AudioClip LifeDraw;
        [Tooltip("Stereo loop, 16 s: wind in the fog of the waking.")]
        public AudioClip AmbienceFogWind;
        [Tooltip("Stereo loop, 32 s: hollow notes in the fog of the waking (D minor, like the Awakening's own).")]
        public AudioClip MusicWaking;
        [Tooltip("Stereo loop: the tense layer over MusicAwakening, half as long, same key and beat.")]
        public AudioClip MusicTenseAwakening;
        [Tooltip("Stereo loop: the tense layer over MusicSnow, half as long, same key and beat.")]
        public AudioClip MusicTenseSnow;
        [Tooltip("Stereo loop: the tense layer over MusicFire, half as long, same key and beat.")]
        public AudioClip MusicTenseFire;
        [Tooltip("Stereo loop: the tense layer over MusicGrass, half as long, same key and beat.")]
        public AudioClip MusicTenseGrass;
        [Tooltip("Stereo loop: the tense layer over MusicCoast, half as long, same key and beat.")]
        public AudioClip MusicTenseCoast;
        [Tooltip("Stereo loop: the tense layer over MusicDusk, half as long, same key and beat.")]
        public AudioClip MusicTenseDusk;
        [Tooltip("Stereo loop: the tense layer over MusicBoss, half as long, same key and beat.")]
        public AudioClip MusicTenseBoss;

        [Header("The Fighting: Players")]
        [Tooltip("Heavy strike let go at full charge.")]
        public AudioClip HeavyFull;
        [Tooltip("A held heavy strike reaches its first level.")]
        public AudioClip ChargeLevel1;
        [Tooltip("It reaches its last level.")]
        public AudioClip ChargeLevel2;
        [Tooltip("Heavy strike out of a roll.")]
        public AudioClip LungeHeavy;
        [Tooltip("Heavy strike in the air: falling point first.")]
        public AudioClip Plunge;
        [Tooltip("The blade goes up for a parry, caught or not.")]
        public AudioClip ParryRaise;
        [Tooltip("A player lands after a jump or a fall.")]
        public AudioClip Touchdown;
        [Tooltip("A planted echo strikes.")]
        public AudioClip EchoSwing;
        [Tooltip("A finisher, a heavy or a charged strike goes in.")]
        public AudioClip HitHeavy;
        [Tooltip("A player and an echo strike the same enemy together.")]
        public AudioClip EchoBite;
        [Tooltip("A blow strikes a player.")]
        public AudioClip HurtLight;
        [Tooltip("A blow throws a player off their feet.")]
        public AudioClip HurtHeavy;
        [Header("The Fighting: Enemies")]
        [Tooltip("A soldier's lunge.")]
        public AudioClip SpearThrust;
        [Tooltip("A hollow man draws breath: warning.")]
        public AudioClip HollowTell;
        [Tooltip("A hook goes round overhead: warning.")]
        public AudioClip ChainTell;
        [Tooltip("The hook flies.")]
        public AudioClip HookFling;
        [Tooltip("A small ram scrapes and snorts: warning.")]
        public AudioClip HoofTell;
        [Tooltip("It runs.")]
        public AudioClip Stampede;
        [Tooltip("Runners bite into salt: warning.")]
        public AudioClip SaltTell;
        [Tooltip("A skater comes over the salt.")]
        public AudioClip SaltRush;
        [Tooltip("Slag flares up: warning.")]
        public AudioClip EmberTell;
        [Tooltip("A fin of fire comes through the slag.")]
        public AudioClip EmberRush;
        [Tooltip("Wings get quick: warning.")]
        public AudioClip WingTell;
        [Tooltip("It dives.")]
        public AudioClip WingDive;
        [Tooltip("A root pulls tight: warning.")]
        public AudioClip WoodTell;
        [Tooltip("It lashes out.")]
        public AudioClip WoodLash;
        [Tooltip("The mouth of a living bell lifts: warning.")]
        public AudioClip BellTell;
        [Tooltip("Its stroke goes out as a ring.")]
        public AudioClip BellToll;
        [Tooltip("A false lantern shivers: warning.")]
        public AudioClip LightTell;
        [Tooltip("It snaps.")]
        public AudioClip LightSnap;
        [Tooltip("Three frozen bells: warning of the shards.")]
        public AudioClip IceTell;
        [Tooltip("The shards fly.")]
        public AudioClip IceShot;
        [Tooltip("A belly full of slag boils: warning.")]
        public AudioClip PotTell;
        [Tooltip("It spits a lump in an arc.")]
        public AudioClip PotLob;
        [Tooltip("The lump lands and hisses.")]
        public AudioClip SlagLand;
        [Header("The Fighting: Bosses")]
        [Tooltip("One notch of the Clockhorn Ram's spring; one for every run to come. The game raises the pitch.")]
        public AudioClip RamClick;
        [Tooltip("The ram runs.")]
        public AudioClip RamRun;
        [Tooltip("It lowers its horns to sweep.")]
        public AudioClip RamSweepTell;
        [Tooltip("The horns sweep.")]
        public AudioClip RamSweep;
        [Tooltip("Hooves or a landing.")]
        public AudioClip RamHooves;
        [Tooltip("It runs into a wall and lies there.")]
        public AudioClip RamCrash;
        [Tooltip("It calls down the rocks.")]
        public AudioClip RamRoar;
        [Tooltip("The Belfry Stag scrapes its hoof.")]
        public AudioClip StagScrape;
        [Tooltip("It runs, and its bells with it.")]
        public AudioClip StagRun;
        [Tooltip("The antlers creak: warning.")]
        public AudioClip StagRakeTell;
        [Tooltip("They rake.")]
        public AudioClip StagRake;
        [Tooltip("A hoof or a landing.")]
        public AudioClip StagHoof;
        [Tooltip("The antlers are caught.")]
        public AudioClip StagSnag;
        [Tooltip("One of its great bells; a ring goes out.")]
        public AudioClip StagPeal;
        [Tooltip("Its call.")]
        public AudioClip StagCall;
        [Tooltip("The Kiln Pangolin's plates fold in: warning of the roll.")]
        public AudioClip PangolinCurl;
        [Tooltip("It rolls.")]
        public AudioClip PangolinRoll;
        [Tooltip("It bounces, or is sent back.")]
        public AudioClip PangolinBounce;
        [Tooltip("It bursts open.")]
        public AudioClip PangolinCrack;
        [Tooltip("Its blades stand up: warning of tail and throw.")]
        public AudioClip PangolinRattle;
        [Tooltip("The tail.")]
        public AudioClip PangolinWhip;
        [Tooltip("A paw.")]
        public AudioClip PangolinClaw;
        [Tooltip("Blades fly.")]
        public AudioClip PangolinThrow;
        [Tooltip("One sticks in the ground.")]
        public AudioClip BladeStick;
        [Tooltip("A press before the sword could take it: the blade knocks against its guard.")]
        public AudioClip TooFast;
        [Tooltip("The ladle above tips: warning.")]
        public AudioClip PourTell;
        [Tooltip("Slag runs out.")]
        public AudioClip PangolinPour;
        [Tooltip("The Lantern Heron clatters with its beak: warning of the spear.")]
        public AudioClip HeronTell;
        [Tooltip("The beak comes down.")]
        public AudioClip HeronSpear;
        [Tooltip("Its wings go up: warning.")]
        public AudioClip HeronWingsTell;
        [Tooltip("They beat.")]
        public AudioClip HeronWings;
        [Tooltip("Its call.")]
        public AudioClip HeronCall;
        [Tooltip("Water draws together over the Mirror Ray: warning.")]
        public AudioClip RayTell;
        [Tooltip("Its tail.")]
        public AudioClip RayLash;
        [Tooltip("The guard-lord lifts his weapon: warning.")]
        public AudioClip LordTell;
        [Tooltip("He lands.")]
        public AudioClip LordLand;
        [Tooltip("The Customs Machine's chain goes tight: warning of the charge.")]
        public AudioClip MachineTell;
        [Tooltip("It charges.")]
        public AudioClip MachineCharge;
        [Tooltip("It goes up on its winch: warning.")]
        public AudioClip MachineSlamTell;
        [Tooltip("It comes down.")]
        public AudioClip MachineSlam;
        [Tooltip("Three turns with all it has.")]
        public AudioClip MachineSpin;
        [Tooltip("The Mill Hare drums: warning.")]
        public AudioClip HareTell;
        [Tooltip("A hound growls: warning.")]
        public AudioClip HoundGrowl;
        [Tooltip("It bites.")]
        public AudioClip HoundSnap;
        [Tooltip("It leaps.")]
        public AudioClip HoundLeap;
        [Tooltip("Both howl.")]
        public AudioClip HoundHowl;
        [Tooltip("The Lantern Keeper gathers light: warning.")]
        public AudioClip KeeperTell;
        [Tooltip("His pole.")]
        public AudioClip KeeperPole;
        [Tooltip("Your own steel backwards: the Double is about to strike.")]
        public AudioClip DoubleTell;
        [Tooltip("The woodcutter plants his feet: warning.")]
        public AudioClip AxeTell;
        [Tooltip("The long axe.")]
        public AudioClip AxeSwing;
        [Header("The Last Fight and the Island")]
        [Tooltip("The castle's island goes down: a long groan of stone, then the crash into the water (the crash comes 2.6 s in).")]
        public AudioClip IsleCrash;
        [Tooltip("The island has settled: one deep clunk with a long tail.")]
        public AudioClip IsleLock;
        [Tooltip("The Keeper seems beaten: everything goes quiet, and the lantern breathes out for the last time.")]
        public AudioClip KeeperFalseEnd;
        [Tooltip("Two heavy beats of a heart.")]
        public AudioClip KeeperHeart;
        [Tooltip("The Keeper gets up again and draws everything into himself.")]
        public AudioClip KeeperRise;
        [Tooltip("The star of a parry: short and clear, it rises until the moment has come, 0.35 s after its start.")]
        public AudioClip ParryStar;
        [Header("Music of the Last Fights")]
        [Tooltip("The Old Capital's two fights: the boss's beat and key, with voices and piano.")]
        public AudioClip MusicLastFight;
        [Tooltip("The credits: the only piece with an end.")]
        public AudioClip MusicCredits;

        [Header("The Last Span")]
        [Tooltip("He sets his feet and draws the cable tight: a blow is coming.")]
        public AudioClip WrightTell;
        [Tooltip("A pin flies, and the cable runs out after it.")]
        public AudioClip WrightCast;
        [Tooltip("The line goes by at the height of a knee.")]
        public AudioClip WrightHum;
        [Tooltip("A line snaps tight.")]
        public AudioClip WrightTaut;
        [Tooltip("A line holds a great load.")]
        public AudioClip WrightStrain;
        [Tooltip("A pin drives into the stone.")]
        public AudioClip WrightPinLand;
        [Tooltip("A blow on a pin; played higher the deeper it is in.")]
        public AudioClip WrightPinBlow;
        [Tooltip("A pin is nailed fast.")]
        public AudioClip WrightPinFast;
        [Tooltip("A pin comes out of the stone.")]
        public AudioClip WrightPinTorn;
        [Tooltip("A pin on its way home over the stones.")]
        public AudioClip WrightPinDrag;
        [Tooltip("The wheel on his back takes the line in.")]
        public AudioClip WrightDrum;
        [Tooltip("The great drum winds up a bridge.")]
        public AudioClip WrightWinch;
        [Tooltip("He whips himself along his line.")]
        public AudioClip WrightZip;
        [Tooltip("A wave runs along the cable.")]
        public AudioClip WrightRipple;
        [Tooltip("His fist, or his whole shoulder.")]
        public AudioClip WrightBlow;
        [Tooltip("His boots.")]
        public AudioClip WrightStep;
        [Tooltip("He breathes.")]
        public AudioClip WrightBreath;
        [Tooltip("He lets go of everything and falls.")]
        public AudioClip WrightFall;
        [Tooltip("A rope bridge catches and holds.")]
        public AudioClip BridgeUp;
        [Tooltip("The great bridge comes to rest in its cables.")]
        public AudioClip BridgeRests;
        [Tooltip("Stereo loop: wind out of the deep and creaking ropes.")]
        public AudioClip AmbienceGorge;
        [Tooltip("The Cablewright: a hauling song in a quick three, with a hammer in it.")]
        public AudioClip MusicWright;
        [Tooltip("Stereo loop: the tense layer over MusicWright, half as long as a part of it, same key and beat.")]
        public AudioClip MusicTenseWright;

        [Header("The reworked bosses")]
        [Tooltip("Belfry Stag: thorns shoot out of the ground.")]
        public AudioClip ThornBurst;
        [Tooltip("Belfry Stag: the ground heaves, thorns are on their way.")]
        public AudioClip ThornCreep;
        [Tooltip("Belfry Stag: it tears itself loose.")]
        public AudioClip StagTearLoose;
        [Tooltip("Clockhorn Ram: it stamps on its perch, and the mountain answers. Three, each deeper and louder; after the third the snow comes.")]
        public AudioClip RamPerchStomp1;
        public AudioClip RamPerchStomp2;
        public AudioClip RamPerchStomp3;
        [Tooltip("Clockhorn Ram: it draws the wind in, for 2.6 s, until it lets go.")]
        public AudioClip RamGale;
        [Tooltip("Clockhorn Ram: the gale bursts.")]
        public AudioClip RamBlast;
        [Tooltip("Clockhorn Ram: a stroke with its horns, which ring like bells.")]
        public AudioClip RamToll;
        [Tooltip("Clockhorn Ram: its echo charges.")]
        public AudioClip RamEchoRun;
        [Tooltip("Ferry Warden: the echo's foot comes down on the deck.")]
        public AudioClip FerryEchoStamp;
        [Tooltip("Ferry Warden: the echo runs along the boat.")]
        public AudioClip FerryEchoRun;
        [Tooltip("Ferry Warden: the oar stays up; this blow comes late.")]
        public AudioClip FerryOarHold;
        [Tooltip("Lantern Heron: it tears its bill out of the floor.")]
        public AudioClip HeronTear;
        [Tooltip("Lantern Heron: its legs give way.")]
        public AudioClip HeronBuckle;
        [Tooltip("Mirror Ray: a straight wave rushes over the water.")]
        public AudioClip RayFront;
        [Tooltip("Guard-lord: the guard is broken.")]
        public AudioClip LordStagger;
        [Tooltip("Every boss: it has noticed the players.")]
        public AudioClip BossSeesYou;
        [Tooltip("The Double: two echoes' blades meet.")]
        public AudioClip DoubleEchoClash;
        [Tooltip("The Double: a sword goes up before the face, and something remembered comes.")]
        public AudioClip DoubleSwordUp;
        [Tooltip("The Double: the two change places.")]
        public AudioClip DoubleSwap;
        [Tooltip("Cablewright: a pin is down, but the plate still gives.")]
        public AudioClip WrightPinHalf;
        [Tooltip("Cablewright: an end of the cable slips.")]
        public AudioClip WrightEndSlips;
        [Tooltip("Cablewright: an end of the cable grips.")]
        public AudioClip WrightEndGrips;
        [Tooltip("Cablewright: up into the cables.")]
        public AudioClip WrightHoist;
        [Tooltip("Cablewright: a swing on the long line.")]
        public AudioClip WrightSwing;
        [Tooltip("Cablewright: down out of the cables. The ground is another sound.")]
        public AudioClip WrightComesDown;
        [Tooltip("Cablewright: the echo catches the pin.")]
        public AudioClip WrightEchoCatch;
        [Tooltip("Kiln Pangolin: a violet body steps out of it.")]
        public AudioClip PangolinEchoOut;
        [Tooltip("Kiln Pangolin: the echo rolls itself up, and will come.")]
        public AudioClip PangolinEchoGathers;
        [Tooltip("Kiln Pangolin: the echo rolls. A circle of one second, silent at its seam.")]
        public AudioClip PangolinEchoRoll;
        [Tooltip("Kiln Pangolin: an echo's pieces strike it.")]
        public AudioClip PangolinPieces;
        [Tooltip("Kiln Pangolin: it draws breath and holds its paw; this blow comes late.")]
        public AudioClip PangolinPaw;
        [Tooltip("Kiln Pangolin: it tears itself loose.")]
        public AudioClip PangolinLoose;
        [Tooltip("Lantern Keeper: the lantern goes round and flies, 1.15 s from his first move to the floor.")]
        public AudioClip KeeperCast;
        [Tooltip("Lantern Keeper: the lantern crashes down.")]
        public AudioClip KeeperCastLands;
        [Tooltip("Lantern Keeper: he hauls the chain in over the floor (1.25 s).")]
        public AudioClip KeeperChainDrag;
        [Tooltip("Lantern Keeper: one hook alone goes round and flies, 1.05 s from his first move to where it lands.")]
        public AudioClip KeeperHook;
        [Tooltip("Lantern Keeper: his violet echo steps out.")]
        public AudioClip KeeperEchoOut;
        [Tooltip("Lantern Keeper: a lamp is struck down to a glimmer.")]
        public AudioClip KeeperLampDims;
        [Tooltip("Lantern Keeper: a lamp burns again.")]
        public AudioClip KeeperLampWakes;

        [Header("The Tangled Mile")]
        [Tooltip("Tangled Mile: the first lamp over the start burns. Three notes that climb; also a medal's light at the sealed gate.")]
        public AudioClip MileLamp1;
        public AudioClip MileLamp2;
        public AudioClip MileLamp3;
        [Tooltip("Tangled Mile: the gate drops. The fourth note, higher and longer, with a horn.")]
        public AudioClip MileGo;
        [Tooltip("Tangled Mile: the post house's bell at the end of the course.")]
        public AudioClip MileBell;
        [Tooltip("Tangled Mile: what the run was worth, three short fanfares that grow.")]
        public AudioClip MileMedalBronze;
        public AudioClip MileMedalSilver;
        public AudioClip MileMedalGold;
        [Tooltip("Tangled Mile: too slow for a medal. Kind and short.")]
        public AudioClip MileMissed;
        [Tooltip("Tangled Mile: two big roots snap shut.")]
        public AudioClip SnatcherSnap;
        [Tooltip("Tangled Mile: they draw themselves tight, somebody comes near.")]
        public AudioClip SnatcherCreak;
        [Tooltip("Tangled Mile: a knot of roots bursts.")]
        public AudioClip KnotBreaks;
        [Tooltip("Tangled Mile: a blade bounces off a knot of roots.")]
        public AudioClip KnotHolds;
        [Tooltip("Tangled Mile: both post hammers strike the iron plate.")]
        public AudioClip HammerFalls;
        [Tooltip("Tangled Mile: they swing back. 1.2 s, then they hang still until they fall.")]
        public AudioClip HammerCreak;
        [Tooltip("Tangled Mile: an echo's shove on a back, with wind in it.")]
        public AudioClip MilePush;
        [Tooltip("Stereo loop: the beat of a race. It and the next three have one length and run together, half a part of MusicSnow long and twice as fast.")]
        public AudioClip MusicMileBeat;
        [Tooltip("Stereo loop: comes in with bronze's pace.")]
        public AudioClip MusicMileBronze;
        [Tooltip("Stereo loop: comes in with silver's pace.")]
        public AudioClip MusicMileSilver;
        [Tooltip("Stereo loop: comes in with gold's pace.")]
        public AudioClip MusicMileGold;
        [Tooltip("The Tangled Mile: wind in slack wires, and now and then a far horn that is answered.")]
        public AudioClip AmbienceMile;

        [Header("Takes")]
        [Tooltip("Sounds that exist more than once (Light1, Light1_2 ...). Filled by the builder from the names of the files.")]
        public ClipTakes[] Takes = System.Array.Empty<ClipTakes>();

        [Header("Mix")]
        [Tooltip("How the sounds make room for each other.")]
        public SoundMix Mix;

        [System.NonSerialized] Dictionary<AudioClip, AudioClip[]> _takesOf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache()
        {
            _cached = null;
            _triedLoad = false;
        }

        /// <summary>Loads the library from Resources once per play session; returns null if not yet built.</summary>
        public static AudioLibrary Load()
        {
            if (!_triedLoad)
            {
                _triedLoad = true;
                _cached = Resources.Load<AudioLibrary>(ResourcePath);
            }

            return _cached;
        }

        /// <summary>All takes of a sound, itself among them, or null if there is only the one.</summary>
        public AudioClip[] TakesOf(AudioClip clip)
        {
            if (_takesOf == null)
            {
                _takesOf = new Dictionary<AudioClip, AudioClip[]>();
                foreach (ClipTakes takes in Takes)
                {
                    if (takes.Clips != null && takes.Clips.Length > 0 && takes.Clips[0] != null)
                    {
                        _takesOf[takes.Clips[0]] = takes.Clips;
                    }
                }
            }

            return clip != null && _takesOf.TryGetValue(clip, out AudioClip[] found) ? found : null;
        }

        public AudioClip StoneStep(int index) => index switch
        {
            0 => Stone1,
            1 => Stone2,
            _ => Stone3,
        };

        /// <summary>The Clockhorn Ram on its perch: 0, 1, and 2 before the snow comes.</summary>
        public AudioClip PerchStomp(int index) => index switch
        {
            0 => RamPerchStomp1,
            1 => RamPerchStomp2,
            _ => RamPerchStomp3,
        };

        /// <summary>The lamps over the Tangled Mile's start: 1 to 3, each higher.</summary>
        public AudioClip MileLamp(int lamp) => lamp switch
        {
            <= 1 => MileLamp1,
            2 => MileLamp2,
            _ => MileLamp3,
        };

        /// <summary>What a run on the Tangled Mile was worth: 0 none, 1 bronze, 2 silver, 3 gold.</summary>
        public AudioClip MileMedal(int medal) => medal switch
        {
            <= 0 => MileMissed,
            1 => MileMedalBronze,
            2 => MileMedalSilver,
            _ => MileMedalGold,
        };

        /// <summary>The voices of a race's beat: 0 from the start, 1 to 3 with the pace of bronze, silver and gold.</summary>
        public AudioClip MileVoice(int voice) => voice switch
        {
            0 => MusicMileBeat,
            1 => MusicMileBronze,
            2 => MusicMileSilver,
            _ => MusicMileGold,
        };

        public AudioClip DeckStep(int index) => index switch
        {
            0 => Deck1,
            1 => Deck2,
            _ => Deck3,
        };

        public AudioClip ShallowsStep(int index) => index switch
        {
            0 => Shallows1,
            1 => Shallows2,
            _ => Shallows3,
        };

        public AudioClip Gull(int index) => index == 0 ? Gull1 : Gull2;

        public AudioClip BedClip(AmbienceBed bed) => bed switch
        {
            AmbienceBed.Harbour => Harbour,
            AmbienceBed.HighWind => HighWind,
            AmbienceBed.UnderSalt => UnderSalt,
            AmbienceBed.ReturnHarbour => ReturnHarbour,
            _ => null,
        };

        public AudioClip BiomeAmbienceClip(BiomeAmbienceKind kind) => kind switch
        {
            BiomeAmbienceKind.MeadowWind => AmbienceMeadowWind,
            BiomeAmbienceKind.CoastSurf => AmbienceCoastSurf,
            BiomeAmbienceKind.AlpineWind => AmbienceAlpineWind,
            BiomeAmbienceKind.ForgeEmbers => AmbienceForgeEmbers,
            BiomeAmbienceKind.MarshNight => AmbienceMarshNight,
            BiomeAmbienceKind.Gorge => AmbienceGorge,
            BiomeAmbienceKind.PostRoad => AmbienceMile,
            _ => null,
        };

        public AudioClip MusicClip(MusicTrack track) => track switch
        {
            MusicTrack.Menu => MusicTitle,
            MusicTrack.Awakening => MusicAwakening,
            MusicTrack.Snow => MusicSnow,
            MusicTrack.Fire => MusicFire,
            MusicTrack.Grass => MusicGrass,
            MusicTrack.Coast => MusicCoast,
            MusicTrack.Dusk => MusicDusk,
            MusicTrack.Boss => MusicBoss,
            MusicTrack.Waking => MusicWaking,
            MusicTrack.LastFight => MusicLastFight,
            MusicTrack.Wright => MusicWright,
            MusicTrack.Credits => MusicCredits,
            _ => null,
        };

        /// <summary>The tense layer that fits over a piece; none for the title, the waking and the credits.</summary>
        public AudioClip TenseClip(MusicTrack under) => under switch
        {
            MusicTrack.Awakening => MusicTenseAwakening,
            MusicTrack.Snow => MusicTenseSnow,
            MusicTrack.Fire => MusicTenseFire,
            MusicTrack.Grass => MusicTenseGrass,
            MusicTrack.Coast => MusicTenseCoast,
            MusicTrack.Dusk => MusicTenseDusk,
            MusicTrack.Boss => MusicTenseBoss,
            MusicTrack.LastFight => MusicTenseBoss,
            MusicTrack.Wright => MusicTenseWright,
            _ => null,
        };

        /// <summary>Enumerates all strongly typed clip fields for validation and tests.</summary>
        public IEnumerable<(string Name, AudioClip Clip)> AllEntries()
        {
            // Combat (33)
            yield return (nameof(AirDrop), AirDrop);
            yield return (nameof(BudRustle), BudRustle);
            yield return (nameof(ClawSnap), ClawSnap);
            yield return (nameof(ClawTell), ClawTell);
            yield return (nameof(DistantCall), DistantCall);
            yield return (nameof(EchoBreak), EchoBreak);
            yield return (nameof(EchoRush), EchoRush);
            yield return (nameof(Finisher), Finisher);
            yield return (nameof(FlaskDrink), FlaskDrink);
            yield return (nameof(FlaskRefill), FlaskRefill);
            yield return (nameof(HareDig), HareDig);
            yield return (nameof(HareKick), HareKick);
            yield return (nameof(HareLand), HareLand);
            yield return (nameof(HealthMote), HealthMote);
            yield return (nameof(HookLow), HookLow);
            yield return (nameof(HookThrust), HookThrust);
            yield return (nameof(Light1), Light1);
            yield return (nameof(Light2), Light2);
            yield return (nameof(Lunge), Lunge);
            yield return (nameof(PlateClose), PlateClose);
            yield return (nameof(RayDive), RayDive);
            yield return (nameof(RepeatWarning), RepeatWarning);
            yield return (nameof(Roll), Roll);
            yield return (nameof(RootTear), RootTear);
            yield return (nameof(Scuttle), Scuttle);
            yield return (nameof(SeedFlight), SeedFlight);
            yield return (nameof(SeedImpact), SeedImpact);
            yield return (nameof(ShellFlip), ShellFlip);
            yield return (nameof(ShellShatter), ShellShatter);
            yield return (nameof(SoldierSweep), SoldierSweep);
            yield return (nameof(SpearBrace), SpearBrace);
            yield return (nameof(StoneSkid), StoneSkid);
            yield return (nameof(WardRise), WardRise);

            // Saltcoast (47)
            yield return (nameof(Alarm), Alarm);
            yield return (nameof(BellEast), BellEast);
            yield return (nameof(BellWest), BellWest);
            yield return (nameof(BladeHit), BladeHit);
            yield return (nameof(Breach), Breach);
            yield return (nameof(Chain), Chain);
            yield return (nameof(Cut), Cut);
            yield return (nameof(Deck1), Deck1);
            yield return (nameof(Deck2), Deck2);
            yield return (nameof(Deck3), Deck3);
            yield return (nameof(Dissolve), Dissolve);
            yield return (nameof(FoamFall), FoamFall);
            yield return (nameof(GateLatch), GateLatch);
            yield return (nameof(GuardDisarm), GuardDisarm);
            yield return (nameof(Gull1), Gull1);
            yield return (nameof(Gull2), Gull2);
            yield return (nameof(Harbour), Harbour);
            yield return (nameof(Heavy), Heavy);
            yield return (nameof(HighWind), HighWind);
            yield return (nameof(Hook), Hook);
            yield return (nameof(Parry), Parry);
            yield return (nameof(RaySkim), RaySkim);
            yield return (nameof(RearBell), RearBell);
            yield return (nameof(Record), Record);
            yield return (nameof(Reform), Reform);
            yield return (nameof(Refuge), Refuge);
            yield return (nameof(RelayBreak), RelayBreak);
            yield return (nameof(Replay), Replay);
            yield return (nameof(ReturnHarbour), ReturnHarbour);
            yield return (nameof(Shallows1), Shallows1);
            yield return (nameof(Shallows2), Shallows2);
            yield return (nameof(Shallows3), Shallows3);
            yield return (nameof(Shard), Shard);
            yield return (nameof(Shield), Shield);
            yield return (nameof(ShieldCrack), ShieldCrack);
            yield return (nameof(Stone1), Stone1);
            yield return (nameof(Stone2), Stone2);
            yield return (nameof(Stone3), Stone3);
            yield return (nameof(Surge), Surge);
            yield return (nameof(TideDraw), TideDraw);
            yield return (nameof(Travel), Travel);
            yield return (nameof(UnderSalt), UnderSalt);
            yield return (nameof(WakeCancel), WakeCancel);
            yield return (nameof(WakeReturn), WakeReturn);
            yield return (nameof(WardOpen), WardOpen);
            yield return (nameof(Winch), Winch);
            yield return (nameof(Windup), Windup);

            // UI (3)
            yield return (nameof(MenuFocus), MenuFocus);
            yield return (nameof(MenuConfirm), MenuConfirm);
            yield return (nameof(MenuBack), MenuBack);

            // Music (8)
            yield return (nameof(MusicTitle), MusicTitle);
            yield return (nameof(MusicAwakening), MusicAwakening);
            yield return (nameof(MusicSnow), MusicSnow);
            yield return (nameof(MusicFire), MusicFire);
            yield return (nameof(MusicGrass), MusicGrass);
            yield return (nameof(MusicCoast), MusicCoast);
            yield return (nameof(MusicDusk), MusicDusk);
            yield return (nameof(MusicBoss), MusicBoss);

            // Living Biome Ambience (5) & Low-HP Heartbeat (1)
            yield return (nameof(AmbienceMeadowWind), AmbienceMeadowWind);
            yield return (nameof(AmbienceCoastSurf), AmbienceCoastSurf);
            yield return (nameof(AmbienceAlpineWind), AmbienceAlpineWind);
            yield return (nameof(AmbienceForgeEmbers), AmbienceForgeEmbers);
            yield return (nameof(AmbienceMarshNight), AmbienceMarshNight);
            yield return (nameof(SfxHeartbeat), SfxHeartbeat);

            // Claude's sounds, the waking and the tense layers
            yield return (nameof(BowDraw), BowDraw);
            yield return (nameof(BowLoose), BowLoose);
            yield return (nameof(WaterSpout), WaterSpout);
            yield return (nameof(WingSweep), WingSweep);
            yield return (nameof(StoneGrind), StoneGrind);
            yield return (nameof(StoneSlam), StoneSlam);
            yield return (nameof(BellHollow), BellHollow);
            yield return (nameof(SwordStuck), SwordStuck);
            yield return (nameof(SwordPull), SwordPull);
            yield return (nameof(ParryRing), ParryRing);
            yield return (nameof(BossFall), BossFall);
            yield return (nameof(LastFound), LastFound);
            yield return (nameof(SoftDeath), SoftDeath);
            yield return (nameof(WakingGather), WakingGather);
            yield return (nameof(BladeTell), BladeTell);
            yield return (nameof(Gleam), Gleam);
            yield return (nameof(LifeDraw), LifeDraw);
            yield return (nameof(AmbienceFogWind), AmbienceFogWind);
            yield return (nameof(MusicWaking), MusicWaking);
            yield return (nameof(MusicTenseAwakening), MusicTenseAwakening);
            yield return (nameof(MusicTenseSnow), MusicTenseSnow);
            yield return (nameof(MusicTenseFire), MusicTenseFire);
            yield return (nameof(MusicTenseGrass), MusicTenseGrass);
            yield return (nameof(MusicTenseCoast), MusicTenseCoast);
            yield return (nameof(MusicTenseDusk), MusicTenseDusk);
            yield return (nameof(MusicTenseBoss), MusicTenseBoss);

            // The fighting
            yield return (nameof(HeavyFull), HeavyFull);
            yield return (nameof(ChargeLevel1), ChargeLevel1);
            yield return (nameof(ChargeLevel2), ChargeLevel2);
            yield return (nameof(LungeHeavy), LungeHeavy);
            yield return (nameof(Plunge), Plunge);
            yield return (nameof(ParryRaise), ParryRaise);
            yield return (nameof(Touchdown), Touchdown);
            yield return (nameof(EchoSwing), EchoSwing);
            yield return (nameof(HitHeavy), HitHeavy);
            yield return (nameof(EchoBite), EchoBite);
            yield return (nameof(HurtLight), HurtLight);
            yield return (nameof(HurtHeavy), HurtHeavy);
            yield return (nameof(SpearThrust), SpearThrust);
            yield return (nameof(HollowTell), HollowTell);
            yield return (nameof(ChainTell), ChainTell);
            yield return (nameof(HookFling), HookFling);
            yield return (nameof(HoofTell), HoofTell);
            yield return (nameof(Stampede), Stampede);
            yield return (nameof(SaltTell), SaltTell);
            yield return (nameof(SaltRush), SaltRush);
            yield return (nameof(EmberTell), EmberTell);
            yield return (nameof(EmberRush), EmberRush);
            yield return (nameof(WingTell), WingTell);
            yield return (nameof(WingDive), WingDive);
            yield return (nameof(WoodTell), WoodTell);
            yield return (nameof(WoodLash), WoodLash);
            yield return (nameof(BellTell), BellTell);
            yield return (nameof(BellToll), BellToll);
            yield return (nameof(LightTell), LightTell);
            yield return (nameof(LightSnap), LightSnap);
            yield return (nameof(IceTell), IceTell);
            yield return (nameof(IceShot), IceShot);
            yield return (nameof(PotTell), PotTell);
            yield return (nameof(PotLob), PotLob);
            yield return (nameof(SlagLand), SlagLand);
            yield return (nameof(RamClick), RamClick);
            yield return (nameof(RamRun), RamRun);
            yield return (nameof(RamSweepTell), RamSweepTell);
            yield return (nameof(RamSweep), RamSweep);
            yield return (nameof(RamHooves), RamHooves);
            yield return (nameof(RamCrash), RamCrash);
            yield return (nameof(RamRoar), RamRoar);
            yield return (nameof(StagScrape), StagScrape);
            yield return (nameof(StagRun), StagRun);
            yield return (nameof(StagRakeTell), StagRakeTell);
            yield return (nameof(StagRake), StagRake);
            yield return (nameof(StagHoof), StagHoof);
            yield return (nameof(StagSnag), StagSnag);
            yield return (nameof(StagPeal), StagPeal);
            yield return (nameof(StagCall), StagCall);
            yield return (nameof(PangolinCurl), PangolinCurl);
            yield return (nameof(PangolinRoll), PangolinRoll);
            yield return (nameof(PangolinBounce), PangolinBounce);
            yield return (nameof(PangolinCrack), PangolinCrack);
            yield return (nameof(PangolinRattle), PangolinRattle);
            yield return (nameof(PangolinWhip), PangolinWhip);
            yield return (nameof(PangolinClaw), PangolinClaw);
            yield return (nameof(PangolinThrow), PangolinThrow);
            yield return (nameof(BladeStick), BladeStick);
            yield return (nameof(TooFast), TooFast);
            yield return (nameof(PourTell), PourTell);
            yield return (nameof(PangolinPour), PangolinPour);
            yield return (nameof(HeronTell), HeronTell);
            yield return (nameof(HeronSpear), HeronSpear);
            yield return (nameof(HeronWingsTell), HeronWingsTell);
            yield return (nameof(HeronWings), HeronWings);
            yield return (nameof(HeronCall), HeronCall);
            yield return (nameof(RayTell), RayTell);
            yield return (nameof(RayLash), RayLash);
            yield return (nameof(LordTell), LordTell);
            yield return (nameof(LordLand), LordLand);
            yield return (nameof(MachineTell), MachineTell);
            yield return (nameof(MachineCharge), MachineCharge);
            yield return (nameof(MachineSlamTell), MachineSlamTell);
            yield return (nameof(MachineSlam), MachineSlam);
            yield return (nameof(MachineSpin), MachineSpin);
            yield return (nameof(HareTell), HareTell);
            yield return (nameof(HoundGrowl), HoundGrowl);
            yield return (nameof(HoundSnap), HoundSnap);
            yield return (nameof(HoundLeap), HoundLeap);
            yield return (nameof(HoundHowl), HoundHowl);
            yield return (nameof(KeeperTell), KeeperTell);
            yield return (nameof(KeeperPole), KeeperPole);
            yield return (nameof(DoubleTell), DoubleTell);
            yield return (nameof(AxeTell), AxeTell);
            yield return (nameof(AxeSwing), AxeSwing);
            yield return (nameof(IsleCrash), IsleCrash);
            yield return (nameof(IsleLock), IsleLock);
            yield return (nameof(KeeperFalseEnd), KeeperFalseEnd);
            yield return (nameof(KeeperHeart), KeeperHeart);
            yield return (nameof(KeeperRise), KeeperRise);
            yield return (nameof(ParryStar), ParryStar);
            yield return (nameof(MusicLastFight), MusicLastFight);
            yield return (nameof(MusicCredits), MusicCredits);

            // The Last Span
            yield return (nameof(WrightTell), WrightTell);
            yield return (nameof(WrightCast), WrightCast);
            yield return (nameof(WrightHum), WrightHum);
            yield return (nameof(WrightTaut), WrightTaut);
            yield return (nameof(WrightStrain), WrightStrain);
            yield return (nameof(WrightPinLand), WrightPinLand);
            yield return (nameof(WrightPinBlow), WrightPinBlow);
            yield return (nameof(WrightPinFast), WrightPinFast);
            yield return (nameof(WrightPinTorn), WrightPinTorn);
            yield return (nameof(WrightPinDrag), WrightPinDrag);
            yield return (nameof(WrightDrum), WrightDrum);
            yield return (nameof(WrightWinch), WrightWinch);
            yield return (nameof(WrightZip), WrightZip);
            yield return (nameof(WrightRipple), WrightRipple);
            yield return (nameof(WrightBlow), WrightBlow);
            yield return (nameof(WrightStep), WrightStep);
            yield return (nameof(WrightBreath), WrightBreath);
            yield return (nameof(WrightFall), WrightFall);
            yield return (nameof(BridgeUp), BridgeUp);
            yield return (nameof(BridgeRests), BridgeRests);
            yield return (nameof(AmbienceGorge), AmbienceGorge);
            yield return (nameof(MusicWright), MusicWright);
            yield return (nameof(MusicTenseWright), MusicTenseWright);

            // The reworked bosses
            yield return (nameof(ThornBurst), ThornBurst);
            yield return (nameof(ThornCreep), ThornCreep);
            yield return (nameof(StagTearLoose), StagTearLoose);
            yield return (nameof(RamPerchStomp1), RamPerchStomp1);
            yield return (nameof(RamPerchStomp2), RamPerchStomp2);
            yield return (nameof(RamPerchStomp3), RamPerchStomp3);
            yield return (nameof(RamGale), RamGale);
            yield return (nameof(RamBlast), RamBlast);
            yield return (nameof(RamToll), RamToll);
            yield return (nameof(RamEchoRun), RamEchoRun);
            yield return (nameof(FerryEchoStamp), FerryEchoStamp);
            yield return (nameof(FerryEchoRun), FerryEchoRun);
            yield return (nameof(FerryOarHold), FerryOarHold);
            yield return (nameof(HeronTear), HeronTear);
            yield return (nameof(HeronBuckle), HeronBuckle);
            yield return (nameof(RayFront), RayFront);
            yield return (nameof(LordStagger), LordStagger);
            yield return (nameof(BossSeesYou), BossSeesYou);
            yield return (nameof(DoubleEchoClash), DoubleEchoClash);
            yield return (nameof(DoubleSwordUp), DoubleSwordUp);
            yield return (nameof(DoubleSwap), DoubleSwap);
            yield return (nameof(WrightPinHalf), WrightPinHalf);
            yield return (nameof(WrightEndSlips), WrightEndSlips);
            yield return (nameof(WrightEndGrips), WrightEndGrips);
            yield return (nameof(WrightHoist), WrightHoist);
            yield return (nameof(WrightSwing), WrightSwing);
            yield return (nameof(WrightComesDown), WrightComesDown);
            yield return (nameof(WrightEchoCatch), WrightEchoCatch);
            yield return (nameof(PangolinEchoOut), PangolinEchoOut);
            yield return (nameof(PangolinEchoGathers), PangolinEchoGathers);
            yield return (nameof(PangolinEchoRoll), PangolinEchoRoll);
            yield return (nameof(PangolinPieces), PangolinPieces);
            yield return (nameof(PangolinPaw), PangolinPaw);
            yield return (nameof(PangolinLoose), PangolinLoose);
            yield return (nameof(KeeperCast), KeeperCast);
            yield return (nameof(KeeperCastLands), KeeperCastLands);
            yield return (nameof(KeeperChainDrag), KeeperChainDrag);
            yield return (nameof(KeeperHook), KeeperHook);
            yield return (nameof(KeeperEchoOut), KeeperEchoOut);
            yield return (nameof(KeeperLampDims), KeeperLampDims);
            yield return (nameof(KeeperLampWakes), KeeperLampWakes);
            yield return (nameof(MileLamp1), MileLamp1);
            yield return (nameof(MileLamp2), MileLamp2);
            yield return (nameof(MileLamp3), MileLamp3);
            yield return (nameof(MileGo), MileGo);
            yield return (nameof(MileBell), MileBell);
            yield return (nameof(MileMedalBronze), MileMedalBronze);
            yield return (nameof(MileMedalSilver), MileMedalSilver);
            yield return (nameof(MileMedalGold), MileMedalGold);
            yield return (nameof(MileMissed), MileMissed);
            yield return (nameof(SnatcherSnap), SnatcherSnap);
            yield return (nameof(SnatcherCreak), SnatcherCreak);
            yield return (nameof(KnotBreaks), KnotBreaks);
            yield return (nameof(KnotHolds), KnotHolds);
            yield return (nameof(HammerFalls), HammerFalls);
            yield return (nameof(HammerCreak), HammerCreak);
            yield return (nameof(MilePush), MilePush);
            yield return (nameof(MusicMileBeat), MusicMileBeat);
            yield return (nameof(MusicMileBronze), MusicMileBronze);
            yield return (nameof(MusicMileSilver), MusicMileSilver);
            yield return (nameof(MusicMileGold), MusicMileGold);
            yield return (nameof(AmbienceMile), AmbienceMile);

            // The further takes of all of them, under the names of their files
            foreach (ClipTakes takes in Takes)
            {
                for (int i = 1; i < takes.Clips.Length; i++)
                {
                    yield return (takes.Clips[i] != null ? takes.Clips[i].name : "take", takes.Clips[i]);
                }
            }
        }
    }
}
