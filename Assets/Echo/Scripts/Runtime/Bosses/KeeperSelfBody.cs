using System;
using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Bosses
{
    /// <summary>
    /// The echo of himself as one sees it (<see cref="KeeperSelf"/>): one body of violet light as he was with the pole, and one with the hooks. A
    /// sword goes through it, a parry breaks it, and so does an echo of theirs (<see cref="BossMemory"/>).
    /// </summary>
    public sealed class KeeperSelfBody
    {
        /// <summary>It takes shape in so long, and fades so long after its blow (s).</summary>
        const float Comes = 0.55f, Goes = 0.4f;

        readonly Transform _hall;
        readonly Func<string, AnimationClip> _clip;
        readonly BossMemory[] _bodies = new BossMemory[2];
        readonly Transform[] _tips = new Transform[2];
        int _shown = -1;

        /// <param name="hall">Its place is the middle of the floor.</param>
        /// <param name="model">The Keeper's own, before anything hangs on it.</param>
        /// <param name="size">How large he is while he has the hooks.</param>
        /// <param name="glint">What the sign before a blow is made of.</param>
        public KeeperSelfBody(Transform hall, GameObject model, Func<string, AnimationClip> clip, float size, Material glint)
        {
            _hall = hall;
            _clip = clip;
            (_bodies[0], _tips[0]) = Made(model, glint, "lamp", 1f, "Body", "FightFace", "FightCloak", "Lantern", "Pole");
            (_bodies[1], _tips[1]) = Made(model, glint, "hook_r", size, "Body", "FightFace", "FightCloak", "Hooks");
        }

        (BossMemory, Transform) Made(GameObject model, Material glint, string tip, float size, params string[] wears)
        {
            // Only with what he wore then: everything on a body of memory is seen.
            GameObject like = Object.Instantiate(model, _hall, false);
            like.name = "Keeper";
            like.transform.localScale = model.transform.lossyScale;
            var worn = new HashSet<string>(wears);
            foreach (SkinnedMeshRenderer mesh in like.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!worn.Contains(mesh.name.Substring(mesh.name.IndexOf('_') + 1)))
                {
                    Object.DestroyImmediate(mesh);
                }
            }

            var body = new BossMemory(_hall, like, 1, glint);
            Object.Destroy(like);
            body.Root(0).localScale = Vector3.one * size;
            return (body, Array.Find(body.Root(0).GetComponentsInChildren<Transform>(true), one => one.name == tip));
        }

        /// <summary>What the splinters of a broken one stick to.</summary>
        public BossStrain Strain
        {
            set
            {
                foreach (BossMemory body in _bodies)
                {
                    body.Strain = value;
                }
            }
        }

        /// <summary>It can be seen, for tests.</summary>
        public bool IsShown => _bodies[0].Shown + _bodies[1].Shown > 0;

        public void Present(KeeperBrain brain, float dt)
        {
            KeeperSelf self = brain.Self;
            if (self == null)
            {
                foreach (BossMemory body in _bodies)
                {
                    body.Hide(0);
                }
            }
            else
            {
                Show(brain, self, dt);
            }

            foreach (BossMemory body in _bodies)
            {
                body.Tick(dt);
            }
        }

        void Show(KeeperBrain brain, KeeperSelf self, float dt)
        {
            int which = self.HasHooks ? 1 : 0;
            BossMemory body = _bodies[which];
            if (_shown != self.Number)
            {
                // The next one is whole again.
                _shown = self.Number;
                body.Hide(0);
                _bodies[1 - which].Hide(0);
            }
            else if (body.IsBroken(0))
            {
                brain.BreakSelf();
                return;
            }

            (float from, float strikes) = KeeperMoves.SelfTimes(self.Kind);
            float since = self.Time - self.StrikesAt, shown = Mathf.Clamp01(self.Time / Comes) * Mathf.Clamp01(1f - (since - 0.15f) / Goes);
            body.Show(0, _hall.position + new Vector3(self.At.x, 0f, self.At.y), Quaternion.Euler(0f, self.Heading, 0f), _clip(KeeperMoves.SelfClip(self.Kind)), Mathf.Max(from, strikes + since), 0.9f * shown, 0f, dt);
        }

        /// <summary>The sign on what strikes, just before it reaches one of them.</summary>
        /// <param name="parry">Seconds until a blow that a blade holds; 0 for none.</param>
        /// <param name="heavy">And until one that none does.</param>
        public void Cue(KeeperSelf self, float parry, float heavy)
        {
            if (self == null)
            {
                return;
            }

            int which = self.HasHooks ? 1 : 0;
            _bodies[which].ShowParry(0, _tips[which].position, parry, ParryCue.Lead);
            _bodies[which].ShowHeavy(0, _tips[which].position, heavy);
        }

        /// <summary>A parry has broken it, or his own fall.</summary>
        public void Break()
        {
            foreach (BossMemory body in _bodies)
            {
                body.Break(0);
            }
        }

        public void Clear()
        {
            _shown = -1;
            foreach (BossMemory body in _bodies)
            {
                body.Clear();
            }
        }

        public void Destroy()
        {
            foreach (BossMemory body in _bodies)
            {
                body.Destroy();
            }
        }
    }
}
