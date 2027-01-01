using System;
using Echo.Audio;
using Echo.Player;
using Echo.Session;
using Echo.Training;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// What a race leaves behind: a wreath of light over the head of whoever rang the bell first, and on the post by the start a mark in their
    /// colour, in the row of the medal their time was worth. The marks stay as long as the party is here.
    /// </summary>
    public sealed class RaceMarks : MonoBehaviour
    {
        const int Rows = 3;
        const float WreathOver = 2.75f, WreathGrows = 0.4f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TangledMileConfig _config;

        [Tooltip("The pegs of the post, row by row from bronze up, each row from its first peg.")]
        [SerializeField] Renderer[] _pegs = Array.Empty<Renderer>();
        [SerializeField] SpriteRenderer _wreath;

        MaterialPropertyBlock _block;
        int[] _hung;
        Vector3 _wreathSize;
        int _wearer = -1;
        float _worn;

        /// <summary>Who wears the wreath; -1 for nobody.</summary>
        public int Wearer => _wearer;

        /// <summary>How many marks hang there.</summary>
        public int Hung { get; private set; }

        int PerRow => _pegs.Length / Rows;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _hung = new int[Rows];
            _wreathSize = _wreath.transform.localScale;
            _wreath.enabled = false;
            foreach (Renderer peg in _pegs)
            {
                peg.enabled = false;
            }
        }

        /// <summary>Whoever was first, alone or not. Without a medal the mark hangs in the lowest row. A full row begins anew.</summary>
        public void Hang(int player, CourseMedal medal)
        {
            int row = Mathf.Max(0, (int)medal - 1);
            Renderer peg = _pegs[row * PerRow + _hung[row]++ % PerRow];
            Hung++;
            peg.enabled = true;
            _block.SetColor(ColorId, PracticeCheer.ColourOf(player));
            _block.SetFloat(AlphaId, 1f);
            peg.SetPropertyBlock(_block);
        }

        public void Crown(int player)
        {
            _wearer = player;
            _worn = 0f;
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.7f, pitchJitter: 0f, pitch: 1.5f); // in the key of the medals
        }

        /// <summary>A new race: it is anybody's again.</summary>
        public void TakeWreath() => _wearer = -1;

        void LateUpdate()
        {
            PlayerController wearer = _wearer >= 0 ? PracticeNear.Of(_joinManager, _wearer) : null;
            _worn += Time.deltaTime;
            bool shows = wearer != null && !wearer.IsDead && _worn < _config.WreathStays;
            _wreath.enabled = shows;
            Camera view = Camera.main;
            if (!shows || view == null)
            {
                return;
            }

            float size = Mathf.Clamp01(_worn / WreathGrows) * Mathf.Clamp01((_config.WreathStays - _worn) / WreathGrows);
            _wreath.color = Color.Lerp(PracticeCheer.ColourOf(_wearer), Color.white, 0.25f);
            _wreath.transform.SetPositionAndRotation(wearer.transform.position + Vector3.up * (WreathOver + 0.06f * Mathf.Sin(_worn * 2.5f)), view.transform.rotation);
            _wreath.transform.localScale = _wreathSize * size;
        }
    }
}
