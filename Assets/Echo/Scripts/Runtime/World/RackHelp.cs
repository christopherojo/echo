using Echo.Audio;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Fenlight, his home: a row of lamps, one for each he has lost, and one hook that stays empty. He takes one down and holds it out: round
    /// the party's own light it keeps the water off once (<see cref="SpareLantern"/>).
    /// </summary>
    public sealed class RackHelp : FriendHelp
    {
        /// <summary>He has it in his hand, and he lets go of it (frames of "Give").</summary>
        const float Takes = 8 / 30f, LetsGo = 40 / 30f;

        [SerializeField] GameObject _onHook;

        [Tooltip("The lamp once it is out for you: off until then.")]
        [SerializeField] SpareLantern _gift;
        [SerializeField] GameObject _giftModel;

        [Tooltip("The other one there is, in the boat house.")]
        [SerializeField] SpareLantern _other;
        [SerializeField] GameObject _otherModel;

        bool _giftWasTaken;
        bool _otherWasTaken;

        public SpareLantern Lamp => _gift;

        public override bool Help(float time, float dt)
        {
            Friend.PlayOnce("Give");
            if (_onHook.activeSelf && time >= Takes)
            {
                _onHook.SetActive(false);
            }

            if (!IsGiven && time >= LetsGo)
            {
                IsGiven = true;
                Transform he = Friend.transform;
                _gift.transform.position = he.position + he.forward * 1.3f;
                _gift.gameObject.SetActive(true);
                Sparks(_gift.transform.position + Vector3.up * 1.3f);
                SoundPlayer.PlayCue(lib => lib.LastFound, volume: 0.6f, worldPos: he.position);
            }

            return IsGiven && Friend.IsOver;
        }

        public override void Restore()
        {
            base.Restore();
            _onHook.SetActive(false);

            // He mourned with his back to them; now he stands as he did when he held it out, and it hangs where he let go of it.
            Transform he = Friend.transform;
            Vector3 toThem = By.Middle - he.position;
            toThem.y = 0f;
            if (toThem.sqrMagnitude > 0.01f)
            {
                he.rotation = Quaternion.LookRotation(toThem);
            }

            _gift.transform.position = he.position + he.forward * 1.3f;
            _gift.gameObject.SetActive(true);
        }

        public override void Go(float dt)
        {
            // Only one hangs round the light: whichever comes second takes the place of the first.
            bool gift = _gift.IsTaken, other = _other.IsTaken;
            if (gift && !_giftWasTaken && _otherWasTaken && _otherModel != null)
            {
                Destroy(_otherModel);
            }
            else if (other && !_otherWasTaken && _giftWasTaken && _giftModel != null)
            {
                Destroy(_giftModel);
            }

            (_giftWasTaken, _otherWasTaken) = (gift, other);
        }
    }
}
