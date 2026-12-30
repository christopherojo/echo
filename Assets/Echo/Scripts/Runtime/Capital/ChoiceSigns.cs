using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Capital
{
    /// <summary>
    /// The last choice on the screen: over each place the picture of what one sees there, under it the button of whoever stands there, which fills
    /// while they hold it and is stamped once their sign is set; and in each player's own corner what they have chosen.
    /// </summary>
    public sealed class ChoiceSigns : MonoBehaviour
    {
        const int Order = 45, Players = PlayerDeviceRoster.MaxPlayers;
        const float Size = 176f, Mark = 82f, CornerIn = 636f, CornerDown = 84f, CornerSize = 104f;

        // So far from the edges the pictures stay on the screen, on a canvas of 1920 by 1080.
        const float EdgeX = 170f, EdgeTop = 260f, EdgeBottom = 230f;

        readonly RectTransform[] _signs = new RectTransform[2];
        readonly SidePicture[] _pictures = new SidePicture[2];
        readonly ReadyMark[,] _marks = new ReadyMark[2, Players];
        readonly float[,] _markShown = new float[2, Players];
        readonly RectTransform[] _corners = new RectTransform[Players];
        readonly SidePicture[,] _chosen = new SidePicture[Players, 2];
        readonly Image[] _rings = new Image[Players];
        readonly float[] _cornerShown = new float[Players];
        readonly Color[] _colors = new Color[Players];
        Canvas _canvas;

        /// <summary>The picture of a player's choice stands in their corner, for tests.</summary>
        public bool ShowsChoiceOf(int player) => _cornerShown[player] > 0.5f;

        public static ChoiceSigns Create(Transform parent, IReadOnlyList<PlayerController> players)
        {
            var made = new GameObject("Choice Signs").AddComponent<ChoiceSigns>();
            made.transform.SetParent(parent, false);
            made.Build(players);
            return made;
        }

        void Build(IReadOnlyList<PlayerController> players)
        {
            _canvas = InkUi.Screen(gameObject, Order);
            for (int p = 0; p < players.Count && p < Players; p++)
            {
                // Kept: somebody may leave while what they chose is still on the screen.
                _colors[p] = players[p].Color;
            }

            for (int i = 0; i < 2; i++)
            {
                _signs[i] = InkUi.Child<RectTransform>($"Sign {(Side)(i + 1)}", transform);
                InkUi.Place(_signs[i], 0f, 0f, 0f, 0f);
                _pictures[i] = SidePicture.Create(_signs[i], (Side)(i + 1), 0f, 0f, Size);
                for (int p = 0; p < players.Count && p < Players; p++)
                {
                    _marks[i, p] = ReadyMark.Create(_signs[i], players[p].Color, 0f, -Size * 0.86f, Mark);
                }
            }

            for (int p = 0; p < players.Count && p < Players; p++)
            {
                var corner = new HudCorner(transform, p, $"Chosen P{p + 1}");
                _corners[p] = InkUi.Child<RectTransform>("Chosen", corner.Root);
                Vector2 at = corner.At(CornerIn, CornerDown);
                InkUi.Place(_corners[p], at.x, at.y, 0f, 0f);
                for (int i = 0; i < 2; i++)
                {
                    _chosen[p, i] = SidePicture.Create(_corners[p], (Side)(i + 1), 0f, 0f, CornerSize);
                }

                _rings[p] = InkUi.Picture("Ring", _corners[p], EchoGlyphs.Load().Ring, players[p].Color, 0f, 0f, CornerSize * 1.24f, CornerSize * 1.24f);
            }
        }

        /// <param name="visible">0 to 1.</param>
        /// <param name="over">Whether the pictures over the places are still there. What everybody chose stays longer.</param>
        /// <param name="crown">They fight for the crown, or somebody has won it: then no corner shows a side any more but that of the king.</param>
        /// <param name="king">Their seat, -1 while there is none.</param>
        public void Show(LastChoice choice, IReadOnlyList<ChoiceSpot> spots, IReadOnlyList<PadInHand> onPad, float visible, bool over, bool crown, int king, float dt)
        {
            Camera view = Camera.main;
            for (int i = 0; i < 2; i++)
            {
                Place(i, view, spots[i].PictureAt, visible > 0.01f && over);
                var side = (Side)(i + 1);
                float glows = 0f;
                Color color = Color.black;
                int here = 0;
                for (int p = 0; p < choice.Players; p++)
                {
                    bool signed = choice.Sign(p) == side, stands = choice.At(p) == side;
                    if (signed || stands)
                    {
                        here++;
                        color += _colors[p];
                        glows = Mathf.Max(glows, signed ? 1f : 0.55f);
                    }

                    _markShown[i, p] = Mathf.MoveTowards(_markShown[i, p], signed || stands ? 1f : 0f, dt * 6f);
                    _marks[i, p].Show(dt, _markShown[i, p] * visible, signed, true, onPad[p], stands ? choice.Share(p) : 0f);
                }

                // Their buttons side by side, player 1's on the left; one alone in the middle.
                for (int p = 0, place = 0; p < choice.Players; p++)
                {
                    float x = here < 2 ? 0f : (place - (here - 1) * 0.5f) * Mark * 1.32f;
                    place += choice.Sign(p) == side || choice.At(p) == side ? 1 : 0;
                    RectTransform mark = (RectTransform)_marks[i, p].transform;
                    mark.anchoredPosition = new Vector2(Mathf.Lerp(mark.anchoredPosition.x, x, 1f - Mathf.Exp(-14f * dt)), mark.anchoredPosition.y);
                }

                // The colours of three or four cloaks together are none at all.
                _pictures[i].Show(visible, here > 2 ? SideLight.Of(side) : here > 0 ? color / here : InkUi.Gold, glows, dt);
                _signs[i].localScale = Vector3.one * Mathf.Lerp(_signs[i].localScale.x, here > 0 ? 1.12f : 0.9f, 1f - Mathf.Exp(-10f * dt));
            }

            for (int p = 0; p < choice.Players; p++)
            {
                Side sign = crown && p != king ? Side.None : choice.Sign(p);
                _cornerShown[p] = Mathf.MoveTowards(_cornerShown[p], sign != Side.None ? 1f : 0f, dt * 5f);
                _corners[p].localScale = Vector3.one * (0.6f + 0.4f * InkUi.OutBack(_cornerShown[p]));
                InkUi.Fade(_rings[p], _cornerShown[p] * visible);
                for (int i = 0; i < 2; i++)
                {
                    bool this_ = sign == (Side)(i + 1);
                    _chosen[p, i].gameObject.SetActive(this_);
                    if (this_)
                    {
                        // Beside their health: the ring is theirs, and with more than two the light behind it is that of the side they are on.
                        _chosen[p, i].Show(_cornerShown[p] * visible, choice.Players > 2 ? SideLight.Of(sign) : _colors[p], 0.7f, dt);
                    }
                }
            }
        }

        void Place(int sign, Camera view, Vector3 at, bool wanted)
        {
            Vector3 seen = view != null ? view.WorldToScreenPoint(at) : Vector3.back;
            bool shows = wanted && seen.z > 0.5f;
            if (_signs[sign].gameObject.activeSelf != shows)
            {
                _signs[sign].gameObject.SetActive(shows);
            }

            if (!shows)
            {
                return;
            }

            float scale = Mathf.Max(0.01f, _canvas.scaleFactor), wide = view.pixelWidth / scale, high = view.pixelHeight / scale;
            float x = seen.x / scale - wide * 0.5f, y = seen.y / scale - high * 0.5f;
            _signs[sign].anchoredPosition = new Vector2(Mathf.Clamp(x, EdgeX - wide * 0.5f, wide * 0.5f - EdgeX), Mathf.Clamp(y, EdgeBottom - high * 0.5f, high * 0.5f - EdgeTop));
        }
    }
}
