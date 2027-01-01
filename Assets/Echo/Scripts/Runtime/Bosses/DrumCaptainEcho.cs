using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Drum Captain's echo, to be seen: a copy of her in violet light where <see cref="DrumCaptainBrain"/> says it is, with her own takes
    /// and her own signs. When a player parries it, or an echo of theirs strikes it, it flies to pieces.
    /// </summary>
    public sealed class DrumCaptainEcho
    {
        /// <summary>As clear as it gets; while it only marks time it is fainter.</summary>
        const float Whole = 1f, Faint = 0.6f;

        readonly BossMemory _memory;
        readonly DrumCaptainLimbs _limbs;
        readonly DrumCaptainBody _body;
        readonly Quaternion _model;
        readonly Transform[] _fists = new Transform[2];

        /// <param name="animator">Her own, before anything was added to it.</param>
        public DrumCaptainEcho(Transform parent, Animator animator, DrumCaptainBody body, Vector3[] tips, Material glint, BossStrain strain)
        {
            _body = body;
            _model = animator.transform.localRotation;
            _memory = new BossMemory(parent, animator.gameObject, 1, glint) { Strain = strain };
            _limbs = new DrumCaptainLimbs(_memory.Root(0), tips);
            _fists[0] = _memory.Part(0, body["Hand_r"]);
            _fists[1] = _memory.Part(0, body["Hand_l"]);

            // It comes when she has thrown the mantle off long ago.
            _memory.Part(0, body.Part("DC_Mantle").transform).gameObject.SetActive(false);
        }

        /// <summary>It can be seen now, for tests.</summary>
        public bool IsShown => _memory.Shown > 0;
        public Vector3 Chest => _memory.Root(0).position + Vector3.up * 2f;

        /// <summary>An echo of a player has struck it since the last frame. Ask before it strikes anybody.</summary>
        public bool IsBroken => _memory.IsBroken(0);

        /// <summary>Somebody has parried it.</summary>
        public void Break() => _memory.Break(0);

        /// <param name="ground">How high her ground is (m).</param>
        /// <param name="heavy">How soon a blow of it that no blade holds meets somebody (s), 0 for none.</param>
        public void Show(DrumCaptainBrain brain, float ground, float heavy, float tell, float dt)
        {
            if (!brain.EchoIsThere)
            {
                _memory.Hide(0);
                _memory.Tick(dt);
                return;
            }

            var ahead = new Vector3(brain.EchoFacing.x, 0f, brain.EchoFacing.y);
            Quaternion facing = Quaternion.LookRotation(ahead) * _model;
            var at = new Vector3(brain.EchoPosition.x, ground, brain.EchoPosition.y);
            DrumCue cue = brain.EchoCue;
            if (brain.EchoActs)
            {
                (string take, float time) = DrumCaptainBody.TakeOf(cue, brain.Clock.Beats);
                _memory.Show(0, at, facing, _body.Clip(take), time, Whole, 0.1f, dt);
                _limbs.Strike(cue, brain.Clock.Beats, ahead, ground);
            }
            else
            {
                _memory.Show(0, at, facing, _body.Clip("Mark"), DrumCaptainBody.InStep(brain.Clock), Faint, 0.12f, dt);
            }

            _memory.ShowParry(0, _limbs.Tip(cue.Left), BossNumbers.RealTime(brain.EchoTimeToParry, tell), ParryCue.Lead);
            _memory.ShowHeavy(0, (_fists[0].position + _fists[1].position) * 0.5f + Vector3.up * 0.4f, BossNumbers.RealTime(heavy, tell));
            _memory.Tick(dt);
        }

        public void Clear() => _memory.Clear();
        public void Destroy() => _memory.Destroy();
    }
}
