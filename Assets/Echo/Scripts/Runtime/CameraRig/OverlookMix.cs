using System.Collections.Generic;
using UnityEngine;

namespace Echo.CameraRig
{
    /// <summary>What the shared camera is asked for: how far it looks down, how far off it is, how low the party stands in the picture, how far the air is clear.</summary>
    public readonly struct OverlookPicture
    {
        public readonly float Pitch;
        public readonly float Distance;
        public readonly float Below;
        public readonly float ClearAir;

        public OverlookPicture(float pitch, float distance, float below, float clearAir)
        {
            Pitch = pitch;
            Distance = distance;
            Below = below;
            ClearAir = clearAir;
        }
    }

    /// <summary>
    /// All the views that want the shared camera at the same moment, made into one picture, engine-free. Each has a share of it; what
    /// is left over is the ordinary view, and more than one whole is divided among them, so nothing jumps when one comes, goes or is
    /// lost on the way. The order in which they report doesn't matter. One alone is simply its share of the way from the ordinary
    /// view to its own.
    /// </summary>
    public sealed class OverlookMix
    {
        /// <summary>A view that has been switched off makes room for one that is wanted now within this time, however slowly it fades by itself (s).</summary>
        public const float GiveWayTime = 0.35f;

        public sealed class View
        {
            public OverlookPicture Picture { get; set; }

            /// <summary>How much of the camera it asks for (0 to 1).</summary>
            public float Share
            {
                get => _share;
                set
                {
                    _share = value;
                    Room = value > 0f ? Room : 1f; // whoever is out of the picture owes nobody room
                }
            }

            /// <summary>It is switched on, and somebody stands where it counts.</summary>
            public bool Wanted { get; set; }

            /// <summary>It has been switched off, or whoever asked for it is gone.</summary>
            public bool Off { get; set; }

            internal float Room { get; set; } = 1f;

            float _share;
        }

        readonly List<View> _views = new List<View>();

        public View Add()
        {
            var view = new View();
            _views.Add(view);
            return view;
        }

        public void Remove(View view) => _views.Remove(view);

        /// <summary>Time passes for one view: it gives way, or takes its room again.</summary>
        public void Tick(View view, float deltaTime)
        {
            float step = deltaTime / GiveWayTime;
            if (!view.Off)
            {
                view.Room = Mathf.Min(1f, view.Room + step);
            }
            else if (AnotherIsWanted(view))
            {
                view.Room = Mathf.Max(0f, view.Room - step);
            }
        }

        /// <summary>The picture now, on top of the ordinary one.</summary>
        public OverlookPicture Over(OverlookPicture ordinary)
        {
            float all = 0f;
            foreach (View view in _views)
            {
                all += Weight(view);
            }

            float each = 1f / Mathf.Max(1f, all);
            float pitch = ordinary.Pitch, distance = ordinary.Distance, below = ordinary.Below, air = ordinary.ClearAir;
            foreach (View view in _views)
            {
                float weight = Weight(view) * each;
                pitch += (view.Picture.Pitch - ordinary.Pitch) * weight;
                distance += (view.Picture.Distance - ordinary.Distance) * weight;
                below += (view.Picture.Below - ordinary.Below) * weight;
                air += (view.Picture.ClearAir - ordinary.ClearAir) * weight;
            }

            return new OverlookPicture(pitch, distance, below, air);
        }

        static float Weight(View view) => view.Share * Mathf.SmoothStep(0f, 1f, view.Room);

        bool AnotherIsWanted(View than)
        {
            foreach (View view in _views)
            {
                if (view != than && view.Wanted && !view.Off)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
