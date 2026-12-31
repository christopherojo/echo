using System.Collections;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Whoever hammers the button sees that it is too fast, and whoever keeps time never does (N391).</summary>
    public class TooFastTests : HandsOnTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator Hammering_ShowsTheSign_KeepingTimeDoesNot()
        {
            yield return Load("Arena");
            yield return For(0.5f);
            var sign = One.GetComponent<TooFastSign>();
            for (int swing = 0; swing < 3; swing++)
            {
                yield return Until(() => One.UntilPress <= 0f, 2f, "The sword is ready");
                yield return For(0.03f);
                Keys.Held = Act.Light;
                yield return For(0.06f);
                Keys.Held = Act.None;
                yield return For(0.06f);
            }

            Assert.That(sign.State.IsOn, Is.False, "Three blows in time");
            yield return For(1.5f);

            int frame = 0;
            yield return Until(() =>
            {
                Keys.Held = frame++ % 6 < 3 ? Act.Light : Act.None;
                return sign.State.IsOn && sign.State.InARow > 1 && sign.State.Alpha > 0.9f;
            }, 3f, "Hammering shows it");
            Keys.Held = Act.None;
            yield return Until(() => sign.State.IsReady, 2f, "It says when the sword is ready");
            yield return Until(() => sign.State.Alpha <= 0f, 2f, "And goes");
        }
    }
}
