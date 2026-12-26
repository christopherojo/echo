using System.Collections.Generic;
using Echo.World;
using UnityEngine;

namespace Echo.CameraRig
{
    /// <summary>
    /// The one place that turns the shared camera to a view: it holds the scene's <see cref="OverlookMix"/>, lives on the rig itself and
    /// goes with it. A view that is lost while it is still in the picture fades out here.
    /// </summary>
    public sealed class OverlookMixer : MonoBehaviour
    {
        sealed class Lost
        {
            public OverlookMix.View View;
            public float Smoothing;
            public float Speed;
        }

        /// <summary>A boss's entrance is short: while it runs, every view comes and goes at least this quickly (s).</summary>
        const float Hurried = 0.3f;

        readonly List<Lost> _lost = new List<Lost>();
        SharedCameraRig _rig;
        CameraHaze _haze;
        Quaternion _level;
        float _distance;
        float _hurryUntil = float.NegativeInfinity;

        public OverlookMix Mix { get; } = new OverlookMix();

        /// <summary>The rig's own one. Asked for the first time it remembers the ordinary view, so ask before turning the rig.</summary>
        public static OverlookMixer For(SharedCameraRig rig)
        {
            if (rig.TryGetComponent(out OverlookMixer mixer))
            {
                return mixer;
            }

            mixer = rig.gameObject.AddComponent<OverlookMixer>();
            mixer._rig = rig;
            mixer._level = rig.transform.rotation;
            mixer._distance = rig.Closest;
            mixer._haze = Camera.main != null ? Camera.main.GetComponent<CameraHaze>() : null;
            return mixer;
        }

        /// <summary>For this long (s) the views don't take their time.</summary>
        public void Hurry(float seconds) => _hurryUntil = Time.time + seconds;

        /// <summary>How slowly a view comes and goes now (s).</summary>
        public float Pace(float smoothing) => Time.time < _hurryUntil ? Mathf.Min(smoothing, Hurried) : smoothing;

        /// <summary>Turns the camera to what is asked for now.</summary>
        public void Show()
        {
            Vector3 angles = _level.eulerAngles;
            OverlookPicture picture = Mix.Over(new OverlookPicture(angles.x, _distance, 0f, 0f));
            _rig.transform.rotation = Quaternion.Euler(picture.Pitch, angles.y, angles.z);
            _rig.SetSceneFraming(picture.Distance, new Vector2(0f, -picture.Below));
            if (_haze != null)
            {
                _haze.Further = picture.ClearAir;
            }
        }

        /// <summary>Whoever asked for this view is gone. What is left of it in the picture fades out.</summary>
        public void LetGo(OverlookMix.View view, float smoothing)
        {
            view.Wanted = false;
            view.Off = true;
            if (view.Share <= 0f)
            {
                Mix.Remove(view);
                return;
            }

            _lost.Add(new Lost { View = view, Smoothing = smoothing });
        }

        void LateUpdate()
        {
            if (_lost.Count == 0)
            {
                return;
            }

            for (int i = _lost.Count - 1; i >= 0; i--)
            {
                Lost lost = _lost[i];
                float share = Mathf.SmoothDamp(lost.View.Share, 0f, ref lost.Speed, Pace(lost.Smoothing));
                lost.View.Share = share < 0.002f ? 0f : share;
                Mix.Tick(lost.View, Time.deltaTime);
                if (lost.View.Share <= 0f)
                {
                    Mix.Remove(lost.View);
                    _lost.RemoveAt(i);
                }
            }

            Show();
        }
    }
}
