using System.Collections.Generic;
using UnityEngine;

namespace Echo.Audio
{
    /// <summary>
    /// Strongly typed catalog of all 97 imported Echo WAV cues (84 SFX/ambient/UI + 5 biome ambience beds + 8 stereo music tracks), stored at
    /// <c>Assets/Echo/Resources/AudioLibrary.asset</c> so gameplay scenes can load it on demand without re-serializing
    /// every scene file.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Audio Library", fileName = "AudioLibrary")]
    public sealed class AudioLibrary : ScriptableObject
    {
        public const string ResourcePath = "AudioLibrary";
        public const int ExpectedClipCount = 97;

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
        [Tooltip("Ordinary echo defeat shatter.")]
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
        [Tooltip("Stereo looping dedicated Echo Title Screen theme — intimate harp, felt piano (Echo motif), choir, and night wind (D minor).")]
        public AudioClip MusicTitle;
        [Tooltip("Stereo looping Awakening theme — Apocalyptic Abyss (D minor / Dorian).")]
        public AudioClip MusicAwakening;
        [Tooltip("Stereo looping Highmarch & Buried Pass theme — Somber Piano (F# minor).")]
        public AudioClip MusicSnow;
        [Tooltip("Stereo looping Ashforge theme — Energetic Cello (D Phrygian).")]
        public AudioClip MusicFire;
        [Tooltip("Stereo looping Greenwood theme — Lyrical Violin & Harp (G Dorian).")]
        public AudioClip MusicGrass;
        [Tooltip("Stereo looping War Front & Saltcoast theme — Coastal Strings & Horn (E Dorian).")]
        public AudioClip MusicCoast;
        [Tooltip("Stereo looping Fenlight theme — Nocturnal Lantern Celesta (C minor).")]
        public AudioClip MusicDusk;
        [Tooltip("Stereo looping Orchestral Boss Fight theme (C harmonic minor).")]
        public AudioClip MusicBoss;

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

        public AudioClip StoneStep(int index) => index switch
        {
            0 => Stone1,
            1 => Stone2,
            _ => Stone3,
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
            _ => null,
        };

        /// <summary>Enumerates all 97 strongly typed clip fields for validation and tests.</summary>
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
        }
    }
}
