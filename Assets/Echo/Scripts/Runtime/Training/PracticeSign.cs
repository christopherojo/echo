using Echo.Tutorial;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>What is to be done at this place, for <see cref="PracticeSigns"/> to show to whoever comes near.</summary>
    public sealed class PracticeSign : MonoBehaviour
    {
        [Tooltip("One of the moves that are put together from two buttons; otherwise the plain act below.")]
        [SerializeField] bool _isMove;
        [SerializeField] PlayerAbility _move;
        [SerializeField] SignAct _act;

        [Tooltip("Instead of the usual (m); 0 for the usual.")]
        [SerializeField] float _reach;

        public bool IsMove => _isMove;
        public PlayerAbility Move => _move;
        public SignAct Act => _act;
        public float Reach(float usual) => _reach > 0f ? _reach : usual;
    }
}
