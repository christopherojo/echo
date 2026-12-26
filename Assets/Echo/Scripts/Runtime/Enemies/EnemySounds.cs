using Echo.Audio;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>Which clips belong to an <see cref="EnemyVoice"/>.</summary>
    public static class EnemySounds
    {
        /// <summary>It is about to strike.</summary>
        public static AudioClip Tell(AudioLibrary lib, EnemyVoice voice) => voice switch
        {
            EnemyVoice.Hollow => lib.HollowTell,
            EnemyVoice.Chain => lib.ChainTell,
            EnemyVoice.Hooves => lib.HoofTell,
            EnemyVoice.Salt => lib.SaltTell,
            EnemyVoice.Ember => lib.EmberTell,
            EnemyVoice.Wings => lib.WingTell,
            EnemyVoice.Wood => lib.WoodTell,
            EnemyVoice.Bell => lib.BellTell,
            EnemyVoice.Lantern => lib.LightTell,
            EnemyVoice.Bud => lib.BudRustle,
            EnemyVoice.Ice => lib.IceTell,
            EnemyVoice.Pot => lib.PotTell,
            _ => lib.BladeTell,
        };

        /// <summary>It strikes.</summary>
        /// <param name="cut">From the side; otherwise straight ahead.</param>
        public static AudioClip Strike(AudioLibrary lib, EnemyVoice voice, bool cut) => voice switch
        {
            EnemyVoice.Hollow => cut ? lib.SoldierSweep : lib.EchoRush,
            EnemyVoice.Chain => lib.HookFling,
            EnemyVoice.Hooves => lib.Stampede,
            EnemyVoice.Salt => lib.SaltRush,
            EnemyVoice.Ember => lib.EmberRush,
            EnemyVoice.Wings => lib.WingDive,
            EnemyVoice.Wood => lib.WoodLash,
            EnemyVoice.Bell => lib.SoldierSweep,
            EnemyVoice.Lantern => lib.LightSnap,
            EnemyVoice.Bud => lib.SeedFlight,
            EnemyVoice.Ice => lib.IceShot,
            EnemyVoice.Pot => lib.PotLob,
            _ => cut ? lib.SoldierSweep : lib.SpearThrust,
        };
    }
}
