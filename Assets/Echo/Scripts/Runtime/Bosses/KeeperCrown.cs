using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// The six points of his crown. One that is struck out falls, rolls to the rim and lies there dark. Whenever he draws from the crown they fly
    /// back to him.
    /// </summary>
    public sealed class KeeperCrown
    {
        const float FallTime = 0.42f, RollTime = 1.9f, HomeTime = 0.75f;
        static readonly int AlbedoId = Shader.PropertyToID("_Albedo");

        sealed class Piece
        {
            public Transform Shape;
            public Renderer Renderer;
            public Vector3 From, Rest;
            public Quaternion Turned;
            public float Time;
            public float Comes;
            public bool Loose;
        }

        readonly Piece[] _pieces;
        readonly Transform[] _bones;
        readonly Transform _root;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        public KeeperCrown(Transform root, Mesh[] shapes, Material material, Transform[] bones, float radius)
        {
            _root = root;
            _bones = bones;
            _pieces = new Piece[shapes.Length];
            for (int i = 0; i < shapes.Length; i++)
            {
                var shape = new GameObject("Crown Piece " + (i + 1), typeof(MeshFilter), typeof(MeshRenderer));
                shape.transform.SetParent(root, false);
                shape.GetComponent<MeshFilter>().sharedMesh = shapes[i];
                var renderer = shape.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                float turn = (30f + 60f * i) * Mathf.Deg2Rad;
                _pieces[i] = new Piece { Shape = shape.transform, Renderer = renderer, Rest = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)) * (radius - 0.8f) };
                shape.SetActive(false);
            }
        }

        /// <summary>How many lie on the floor.</summary>
        public int Lying
        {
            get
            {
                int count = 0;
                foreach (Piece piece in _pieces)
                {
                    count += piece.Loose ? 1 : 0;
                }

                return count;
            }
        }

        /// <summary>He has given it away: nothing of it is with him any more.</summary>
        public bool IsGiven { get; set; }

        /// <summary>This piece has been struck out.</summary>
        /// <param name="size">How large he is.</param>
        public void Fall(int index, float size)
        {
            index %= _pieces.Length;
            Piece piece = _pieces[index];
            Transform bone = _bones[index];
            piece.Loose = true;
            piece.Time = piece.Comes = 0f;
            piece.From = _root.InverseTransformPoint(bone.position);
            piece.Turned = Quaternion.Inverse(_root.rotation) * bone.rotation;
            piece.Shape.localScale = Vector3.one * (1.15f * size);
            piece.Shape.gameObject.SetActive(true);
        }

        public void Restore()
        {
            foreach (Piece piece in _pieces)
            {
                piece.Loose = false;
                piece.Shape.gameObject.SetActive(false);
            }
        }

        /// <param name="spikes">He turns the points against somebody above him (0 to 1).</param>
        public void Present(KeeperBrain brain, float dt, float spikes)
        {
            bool home = brain.Drawing > 0f || brain.Stage != KeeperStage.Fight && brain.Stage != KeeperStage.Away;
            int first = 2 * (int)brain.Part % _pieces.Length;
            for (int i = 0; i < _pieces.Length; i++)
            {
                Piece piece = _pieces[i];
                if (IsGiven)
                {
                    _bones[i].localScale = Vector3.zero;
                    piece.Shape.gameObject.SetActive(false);
                    continue;
                }

                if (!piece.Loose)
                {
                    // Without a fall to see (a test begins later in the fight) it is only gone.
                    bool gone = brain.Stage == KeeperStage.Fight && i >= first && i < first + brain.PointsGone;
                    _bones[i].localScale = gone ? Vector3.zero : Vector3.one * (1f + 0.55f * spikes);
                    continue;
                }

                piece.Time += dt;
                _bones[i].localScale = Vector3.zero;
                if (home)
                {
                    piece.Comes = Mathf.Clamp01(piece.Comes + (piece.Time > 0.4f && brain.Time > 0.15f * i ? dt / HomeTime : 0f));
                    if (piece.Comes >= 1f)
                    {
                        piece.Loose = false;
                        piece.Shape.gameObject.SetActive(false);
                        _bones[i].localScale = Vector3.one;
                        continue;
                    }
                }

                Lay(piece, _bones[i], i);
            }
        }

        void Lay(Piece piece, Transform bone, int index)
        {
            float t = piece.Time, rolls = Mathf.Clamp01((t - FallTime * 0.5f) / RollTime), gone = 1f - (1f - rolls) * (1f - rolls);
            Vector3 way = piece.Rest - new Vector3(piece.From.x, 0f, piece.From.z);
            Vector3 at = new Vector3(piece.From.x, 0f, piece.From.z) + way * gone;
            float falls = Mathf.Clamp01(t / FallTime), height = piece.From.y * (1f - falls * falls);
            for (float from = FallTime, high = 0.65f, takes = 0.42f; high > 0.03f; from += takes, high *= 0.35f, takes *= 0.62f)
            {
                float hop = (t - from) / takes;
                height = hop > 0f && hop < 1f ? 4f * high * hop * (1f - hop) : height;
            }

            Vector3 axis = Vector3.Cross(Vector3.up, way).normalized;
            var lies = Quaternion.Euler(78f, index * 47f, 0f);
            Quaternion turned = Quaternion.AngleAxis(way.magnitude * gone * 150f, axis) * piece.Turned;
            turned = Quaternion.Slerp(turned, lies, Mathf.SmoothStep(0f, 1f, (rolls - 0.8f) / 0.2f));
            at.y = Mathf.Max(0.07f, height);
            float comes = Mathf.SmoothStep(0f, 1f, piece.Comes);
            if (comes > 0f)
            {
                at = Vector3.Lerp(at, _root.InverseTransformPoint(bone.position), comes) + Vector3.up * (1.6f * Mathf.Sin(comes * Mathf.PI));
                turned = Quaternion.Slerp(turned, Quaternion.Inverse(_root.rotation) * bone.rotation, comes);
            }

            piece.Shape.localPosition = at;
            piece.Shape.localRotation = turned;
            float dark = Mathf.Lerp(Mathf.Lerp(1f, 0.42f, rolls), 1f, comes);
            _block.Clear();
            _block.SetColor(AlbedoId, new Color(dark, dark * 0.95f, Mathf.Min(1f, dark * 1.1f)));
            piece.Renderer.SetPropertyBlock(_block);
        }
    }
}
