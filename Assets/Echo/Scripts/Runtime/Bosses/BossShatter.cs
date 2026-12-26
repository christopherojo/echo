using System.Collections;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The end of a beaten animal: when its fall is over, its body bursts into pieces that fly up and out, and nothing of it
    /// is left to hide the crown's piece. The figure stays in the scene, unseen, so that a fight can still be set back.
    /// </summary>
    public sealed class BossShatter : MonoBehaviour
    {
        const int Bursts = 7;

        Renderer[] _hidden = new Renderer[0];
        Collider[] _open = new Collider[0];
        Coroutine _run;

        /// <summary>True once the body is gone.</summary>
        public bool IsGone { get; private set; }

        /// <summary>Lets <paramref name="body"/> burst after <paramref name="delay"/> seconds, the time its fall takes. Called again it does nothing.</summary>
        public static BossShatter Play(GameObject body, Material shards, Color bright, Color dark, float delay)
        {
            if (!body.TryGetComponent(out BossShatter shatter))
            {
                shatter = body.AddComponent<BossShatter>();
            }

            if (shatter._run == null && !shatter.IsGone)
            {
                shatter._run = shatter.StartCoroutine(shatter.Run(shards, bright, dark, delay));
            }

            return shatter;
        }

        /// <summary>Puts the body back, for a fight that starts over.</summary>
        public void Restore()
        {
            if (_run != null)
            {
                StopCoroutine(_run);
                _run = null;
            }

            foreach (Renderer part in _hidden)
            {
                if (part != null)
                {
                    part.enabled = true;
                }
            }

            foreach (Collider part in _open)
            {
                if (part != null)
                {
                    part.enabled = true;
                }
            }

            _hidden = new Renderer[0];
            _open = new Collider[0];
            IsGone = false;
        }

        IEnumerator Run(Material shards, Color bright, Color dark, float delay)
        {
            for (float t = 0f; t < delay;)
            {
                yield return null;
                t += GamePause.IsPaused ? 0f : Time.deltaTime;
            }

            _hidden = System.Array.FindAll(GetComponentsInChildren<Renderer>(), part => part.enabled);
            _open = System.Array.FindAll(GetComponentsInChildren<Collider>(), part => part.enabled);
            Bounds body = BodyBounds();
            foreach (Renderer part in _hidden)
            {
                part.enabled = false;
            }

            foreach (Collider part in _open)
            {
                part.enabled = false;
            }

            IsGone = true;
            _run = null;
            Material material = shards != null ? shards : ShardBurst.DefaultMaterial;
            float size = Mathf.Clamp(body.extents.magnitude * 0.11f, 0.16f, 0.5f);
            for (int i = 0; i < Bursts; i++)
            {
                float turn = i * Mathf.PI * 2f / Bursts;
                Vector3 away = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                Vector3 at = body.center + Vector3.Scale(away, body.extents) * 0.45f;
                ShardBurst.Spawn(material, at, (away + Vector3.up * 1.3f).normalized, i % 2 == 0 ? bright : dark, dark, 14, 7.5f, size);
            }

            SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.9f, pitchJitter: 0.05f, cooldown: 0.1f, worldPos: body.center);
            CameraShake.Add(0.5f);
        }

        /// <summary>Only solid parts count: a streak of light far off would make the burst enormous.</summary>
        Bounds BodyBounds()
        {
            bool any = false;
            var bounds = new Bounds(transform.position + Vector3.up, Vector3.one);
            foreach (Renderer part in _hidden)
            {
                if (part is MeshRenderer || part is SkinnedMeshRenderer)
                {
                    if (any)
                    {
                        bounds.Encapsulate(part.bounds);
                    }
                    else
                    {
                        bounds = part.bounds;
                        any = true;
                    }
                }
            }

            return bounds;
        }
    }
}
