using Echo.Bosses;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>A second lantern on a hook, off the straight way. Whoever comes to it takes it along: once, water won't put the light out.</summary>
    public sealed class SpareLantern : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Flame _flame;
        [SerializeField] StageNotes _notes;
        [SerializeField] Transform _model;
        [SerializeField] Material _debrisMaterial;
        [SerializeField, Min(0.1f)] float _reach = 1.8f;

        public bool IsTaken { get; private set; }

        void Update()
        {
            if (IsTaken || GamePause.IsPaused)
            {
                return;
            }

            _model.localRotation = Quaternion.Euler(4f * Mathf.Sin(Time.time * 1.7f), Time.time * 24f, 0f);
            Vector3 here = transform.position;
            if (PartyFight.Anyone(_joinManager.Players, at => Mathf.Abs(at.y - here.y) < 2f && new Vector2(at.x - here.x, at.z - here.z).magnitude < _reach))
            {
                IsTaken = true;
                _model.gameObject.SetActive(false);
                _flame.Shield();
                _notes.Say("A second lantern. Once, it will keep the light dry.", 5f);
                ShardBurst.Spawn(_debrisMaterial, _model.position, Vector3.up, new Color(1f, 0.8f, 0.4f), Color.white, 20, 4f, 0.12f);
            }
        }
    }
}
