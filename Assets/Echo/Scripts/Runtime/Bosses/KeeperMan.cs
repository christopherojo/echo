using System;
using System.Collections.Generic;
using Echo.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Bosses
{
    /// <summary>
    /// He himself, once his echo has torn itself out of him: a man of his own size in his own colours. It kicks him aside; he goes down on one knee,
    /// gets up, limps out of the hall, slower and slower, over its edge, falls on his knee again and then on his face. He never gets up any more.
    /// Nothing meets him.
    /// </summary>
    public sealed class KeeperMan
    {
        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly HashSet<string> Wears = new HashSet<string> { "Body", "FightFace", "FightCloak", "FightLight", "Lantern" };

        /// <summary>His body is so long on the ground, for how it leans over a stone (m).</summary>
        const float Long = 1.1f;

        readonly Transform _root;
        readonly Transform _hall;
        readonly ClipPoser _poser;
        readonly Func<string, AnimationClip> _clip;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly List<SkinnedMeshRenderer> _lights = new List<SkinnedMeshRenderer>();
        KeeperWay _out;
        float _way = float.NaN;

        /// <param name="hall">Its place is the middle of the floor.</param>
        /// <param name="model">The Keeper's own, before anything hangs on it.</param>
        public KeeperMan(Transform hall, GameObject model, Func<string, AnimationClip> clip)
        {
            _clip = clip;
            _hall = hall;
            _root = new GameObject("The Man").transform;
            _root.SetParent(hall, false);
            GameObject body = Object.Instantiate(model, _root, false);
            body.name = "Body";
            foreach (Collider one in body.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(one);
            }

            foreach (SkinnedMeshRenderer mesh in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string name = mesh.name.Substring(mesh.name.IndexOf('_') + 1);
                mesh.enabled = Wears.Contains(name);
                if (name == "Lantern" || name == "FightLight")
                {
                    _lights.Add(mesh);
                }
            }

            _poser = new ClipPoser(body.GetComponent<Animator>(), "The Man");
            _root.gameObject.SetActive(false);
        }

        /// <summary>The ways out there are here.</summary>
        public IReadOnlyList<KeeperWay> Ways { get; set; } = Array.Empty<KeeperWay>();

        /// <summary>From where the camera sees him as he lies now, and where it has to look (world).</summary>
        public (Vector3 from, Vector3 aim) View(KeeperBrain brain)
        {
            Vector3 way = Quaternion.Euler(0f, brain.ManHeading, 0f) * Vector3.forward;
            return (_hall.position + _out.View(brain.ManCrawled), KeeperWayOut.Middle(Position, way));
        }

        public bool IsShown => _root.gameObject.activeSelf;
        public Vector3 Position => _root.position;
        public string Clip { get; private set; }
        public void Destroy() => _poser.Destroy();

        public void Present(KeeperBrain brain, float dt)
        {
            bool shown = brain.HasMan, appears = shown && !IsShown;
            if (_root.gameObject.activeSelf != shown)
            {
                _root.gameObject.SetActive(shown);
            }

            if (!shown)
            {
                return;
            }

            if (_out == null || brain.ManHeading != _way)
            {
                _way = brain.ManHeading;
                _out = Nearest(_way);
            }

            float far = brain.Man.magnitude, time = brain.ManTime, lands = Mathf.Clamp01((time - 0.5f * KeeperMoves.Flung) / (0.5f * KeeperMoves.Flung));
            float low = Under(far - Long * 0.5f), high = Under(far + Long * 0.5f);
            _root.localPosition = new Vector3(brain.Man.x, Under(far) * lands, brain.Man.y);
            // On his feet he is upright; only where he lies he leans with the ground.
            float lies = Mathf.SmoothStep(0f, 1f, (time - brain.ManLies - 0.55f * KeeperMoves.LieDown) / (0.35f * KeeperMoves.LieDown));
            _root.localRotation = Quaternion.Euler(-Mathf.Atan2(high - low, Long) * Mathf.Rad2Deg * lies, _way, 0f);
            _root.localScale = Vector3.one * brain.ManSize;
            Pose(brain, appears ? 0f : 1f, dt);

            // It never burns as it did, and it gutters before it goes out.
            float lamp = brain.ManLamp, gutters = lamp < 1f ? 0.65f + 0.35f * Mathf.Sin(Time.time * 37f) : 0.88f + 0.12f * Mathf.Sin(Time.time * 7f);
            _block.SetFloat(StrengthId, 0.04f + 1.5f * lamp * gutters);
            foreach (SkinnedMeshRenderer light in _lights)
            {
                light.SetPropertyBlock(_block);
            }
        }

        KeeperWay Nearest(float heading)
        {
            KeeperWay nearest = Ways[0];
            foreach (KeeperWay one in Ways)
            {
                nearest = Mathf.Abs(Mathf.DeltaAngle(one.Heading, heading)) < Mathf.Abs(Mathf.DeltaAngle(nearest.Heading, heading)) ? one : nearest;
            }

            return nearest;
        }

        float Under(float far)
        {
            float[] ground = _out.Ground;
            float at = Mathf.Clamp(far * 10f, 0f, ground.Length - 1.001f);
            return Mathf.Lerp(ground[(int)at], ground[(int)at + 1], at - (int)at);
        }

        /// <param name="fades">0: at once.</param>
        void Pose(KeeperBrain brain, float fades, float dt)
        {
            float time = brain.ManTime, down = time - brain.ManLies;
            if (brain.IsStillHeld)
            {
                // It has torn itself out of him, and he still stands there as it left him.
                Pose("Pulled", KeeperMoves.PulledEnds, 0f, dt);
            }
            else if (time < KeeperMoves.Trip)
            {
                Pose("HooksKneeDown", time, 0.05f * fades, dt);
            }
            else if (time < KeeperMoves.ManStirs)
            {
                Pose("HooksKnee", (time - KeeperMoves.Trip) % _clip("HooksKnee").length, 0.2f * fades, dt);
            }
            else if (time < KeeperMoves.ManSetsOut)
            {
                Pose("ToLimp", time - KeeperMoves.ManStirs, 0.3f * fades, dt);
            }
            else if (down < 0f)
            {
                Pose("Limp", KeeperMoves.CrawlClip(brain.ManCrawled), 0.1f * fades, dt);
            }
            else if (down < KeeperMoves.LieDown)
            {
                // In the middle of a step he comes to it a little more slowly.
                Pose("GoDown", down, 0.45f * fades, dt);
            }
            else
            {
                Pose("Dead", 0f, 0.3f * fades, dt);
            }
        }

        void Pose(string name, float time, float fade, float dt)
        {
            Clip = name;
            _poser.Pose(_clip(name), time, fade, dt);
        }
    }
}
