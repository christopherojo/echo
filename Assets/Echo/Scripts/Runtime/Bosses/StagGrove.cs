using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Shows what the wood does while the Belfry Stag fights: the posts of its court, whole, torn out or remembered whole again;
    /// boughs with a lantern on them that come down on their own shade; roots that break through the floor one after the other.
    /// </summary>
    public sealed class StagGrove : MonoBehaviour
    {
        [SerializeField] BelfryStag _stag;

        [Tooltip("In the order of the Stag's posts: the post, and what is left of it.")]
        [SerializeField] GameObject[] _posts = new GameObject[0];
        [SerializeField] GameObject[] _stubs = new GameObject[0];

        [Tooltip("One bough and one claw of roots, switched off; copied as often as needed.")]
        [SerializeField] GameObject _bough;
        [SerializeField] GameObject _root;
        [SerializeField] Material _shadeMaterial;
        [SerializeField] Material _debrisMaterial;

        const float From = 12f, GoneTime = 0.25f, BurstTime = 0.07f, RiseTime = 0.9f;

        static readonly Color Leaf = new Color(0.5f, 0.64f, 0.26f);
        static readonly Color LeafDark = new Color(0.24f, 0.4f, 0.2f);
        static readonly Color Wood = new Color(0.55f, 0.36f, 0.26f);
        static readonly Color Heart = new Color(0.86f, 0.66f, 0.42f);
        static readonly Color Violet = new Color(0.66f, 0.42f, 1f);

        readonly List<Transform> _boughs = new List<Transform>();
        readonly List<FallShade> _shades = new List<FallShade>();
        readonly List<Transform> _roots = new List<Transform>();
        float[] _risen;
        int _shaking = -1;

        void Awake()
        {
            _risen = new float[_posts.Length];
            _bough.SetActive(false);
            _root.SetActive(false);
        }

        void OnEnable()
        {
            _stag.Happened += Show;
            _stag.Restored += Restore;
        }

        void OnDisable()
        {
            _stag.Happened -= Show;
            _stag.Restored -= Restore;
        }

        void OnDestroy()
        {
            foreach (FallShade shade in _shades)
            {
                shade.Remove();
            }
        }

        void Start() => Restore();

        // ---- The posts --------------------------------------------------------------------------------------------------------

        void Restore()
        {
            _shaking = -1;
            for (int i = 0; i < _posts.Length; i++)
            {
                Set(i, true);
                _risen[i] = _stag.IsGuest ? 0f : 1f;
                Stand(i);
            }
        }

        void Set(int post, bool stands)
        {
            _posts[post].SetActive(stands);
            _stubs[post].SetActive(!stands);
        }

        void Show(StagEvent one)
        {
            switch (one.Kind)
            {
                case StagEventKind.Snagged:
                    BossSounds.Do(lib => lib.StagSnag, _posts[one.Index].transform.position, 1f);
                    _shaking = one.Index;
                    CameraShake.Add(0.8f);
                    Splinter(one.Index, 1.4f, 14);
                    break;
                case StagEventKind.PostTorn:
                    BossSounds.Do(lib => lib.StagSnag, _posts[one.Index].transform.position, 0.95f, 0.8f);
                    _shaking = -1;
                    Stand(one.Index);
                    Set(one.Index, false);
                    CameraShake.Add(0.7f);
                    for (int i = 0; i < 4; i++)
                    {
                        Splinter(one.Index, 0.6f + i * 0.8f, 9);
                    }

                    _stag.Stirred.Ring(_posts[one.Index].transform.position, 2.4f, 22, 0.5f);
                    break;
                case StagEventKind.PostsRaised:
                    for (int i = 0; i < _posts.Length; i++)
                    {
                        if (!_posts[i].activeSelf)
                        {
                            Set(i, true);
                            _risen[i] = 0f;
                            ShardBurst.Spawn(_debrisMaterial, _posts[i].transform.position + Vector3.up * 0.5f, Vector3.up, Violet, Color.white, 16, 4f, 0.2f);
                        }
                    }

                    break;
            }
        }

        void Splinter(int post, float height, int count) =>
            ShardBurst.Spawn(_debrisMaterial, _posts[post].transform.position + Vector3.up * height, Vector3.up + Random.insideUnitSphere * 0.6f, Wood, Heart, count, 6f, 0.24f);

        /// <summary>A post that is remembered grows out of its own stub; one that has the stag's rack in it shakes.</summary>
        void Stand(int post)
        {
            float up = Mathf.SmoothStep(0f, 1f, _risen[post]);
            Transform timber = _posts[post].transform;
            timber.localScale = new Vector3(1f, Mathf.Max(0.02f, up), 1f);
            float lean = _shaking == post ? 3.5f : _risen[post] < 1f ? 1.5f : 0f;
            timber.localRotation = lean > 0f ? Quaternion.Euler(lean * Mathf.Sin(Time.time * 23f), 0f, lean * Mathf.Sin(Time.time * 31f)) : Quaternion.identity;
        }

        // ---- What falls and what breaks through ---------------------------------------------------------------------------------

        void LateUpdate()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_shaking >= 0 && _stag.Brain.Phase != StagPhase.Snag)
            {
                // Its rack is out of the post, or it was beaten with it still in there.
                int freed = _shaking;
                _shaking = -1;
                Stand(freed);
            }

            for (int i = 0; i < _posts.Length; i++)
            {
                if (_risen[i] < 1f || _shaking == i)
                {
                    _risen[i] = Mathf.MoveTowards(_risen[i], 1f, Time.deltaTime / RiseTime);
                    Stand(i);
                }
            }

            StagWood wood = _stag.Brain.Wood;
            for (int i = 0; i < StagWood.MostBoughs; i++)
            {
                StagWood.Thing bough = wood.Bough(i);
                if (bough.Used && bough.Age >= 0f)
                {
                    while (_boughs.Count <= i)
                    {
                        _boughs.Add(Copy(_bough));
                        _shades.Add(new FallShade(_shadeMaterial, "Bough's Shade"));
                    }

                    Fall(i, bough);
                }
                else if (i < _boughs.Count && _boughs[i].gameObject.activeSelf)
                {
                    _boughs[i].gameObject.SetActive(false);
                    _shades[i].Hide();
                }
            }

            for (int i = 0; i < StagWood.MostRoots; i++)
            {
                StagWood.Thing root = wood.Root(i);
                if (root.Used && root.Age >= 0f)
                {
                    while (_roots.Count <= i)
                    {
                        _roots.Add(Copy(_root));
                    }

                    Break(_roots[i], root, i);
                }
                else if (i < _roots.Count && _roots[i].gameObject.activeSelf)
                {
                    _roots[i].gameObject.SetActive(false);
                }
            }

            // Not one after the other when a whole strip comes down.
            IReadOnlyList<int> landed = wood.Landed;
            for (int i = 0; i < landed.Count; i++)
            {
                Vector3 at = Ground(wood.Bough(landed[i]).At);
                ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.4f, Vector3.up, i % 2 == 0 ? Leaf : LeafDark, i % 3 == 0 ? Heart : Leaf, landed.Count > 6 ? 6 : 14, 5.5f, 0.2f);
                _stag.Stirred.Ring(at, _stag.Config.BoughRadius, landed.Count > 6 ? 6 : 16, 0.4f);
            }

            if (landed.Count > 0)
            {
                CameraShake.Add(landed.Count > 6 ? 0.5f : 0.22f);
            }

            foreach (int root in wood.Broken)
            {
                Vector3 at = Ground(wood.Root(root).At);
                ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.2f, Vector3.up, Wood, Heart, 5, 5f, 0.18f);
                GreenCore.Spill(_debrisMaterial, at + Vector3.up * 0.2f, Vector3.up, 1, 5f, 0.16f);
                CameraShake.Add(0.07f);
            }
        }

        Vector3 Ground(Vector2 at) => new Vector3(at.x, _stag.Floor, at.y);

        Transform Copy(GameObject model)
        {
            Transform copy = Instantiate(model, transform).transform;
            copy.name = model.name;
            return copy;
        }

        /// <summary>Its shade grows until it is there; then it lies a moment and is gone.</summary>
        void Fall(int index, StagWood.Thing bough)
        {
            StagConfig config = _stag.Config;
            Transform model = _boughs[index];
            model.gameObject.SetActive(true);
            float u = Mathf.Clamp01(bough.Age / config.FallTime);
            float lies = bough.Age - config.FallTime;
            float left = config.BoughLies - lies;
            float turn = index * 77f + bough.At.x * 31f;
            model.SetPositionAndRotation(Ground(bough.At) + Vector3.up * (From * (1f - u * u) + 0.25f - Mathf.Clamp01(1f - left / GoneTime) * 0.8f),
                Quaternion.Euler(0f, turn + 40f * u, 0f) * Quaternion.Euler(26f * (1f - u) * Mathf.Sin(index * 1.7f), 0f, 24f * (1f - u)));
            model.localScale = Vector3.one * (lies < 0f ? 1f : 1f - 0.7f * Mathf.Clamp01(1f - left / GoneTime));
            if (lies < 0f)
            {
                _shades[index].Lay(Ground(bough.At) + Vector3.up * 1.2f, 3f, config.BoughRadius * Mathf.Lerp(0.3f, 1f, u));
            }
            else
            {
                _shades[index].Hide();
            }
        }

        /// <summary>The floor heaves; the claw shoots up, stands, and goes back.</summary>
        void Break(Transform model, StagWood.Thing root, int index)
        {
            StagConfig config = _stag.Config;
            float since = root.Age - config.RootWarning;
            float left = config.RootStands - since;
            if (since < 0f)
            {
                _stag.Stirred.Scuff(Ground(root.At), 0.6f, 1, 0.3f);
            }

            model.gameObject.SetActive(since > -0.05f);
            float up = since < 0f ? 0f : since < BurstTime ? since / BurstTime * 1.12f : left < GoneTime ? Mathf.Clamp01(left / GoneTime) : Mathf.Lerp(1.12f, 1f, (since - BurstTime) / 0.08f);
            float size = 0.82f + 0.1f * Mathf.Sin(index * 2.9f);
            model.SetPositionAndRotation(Ground(root.At) - Vector3.up * (1.9f * (1f - up)), Quaternion.Euler(0f, index * 67f, 0f));
            model.localScale = new Vector3(size, size, size);
        }
    }
}
