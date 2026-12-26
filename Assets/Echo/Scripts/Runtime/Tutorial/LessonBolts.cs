using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// The bolts across a thing in the way, one for each player in the colour of their cloak. Whoever has done their part sees
    /// their own fall; it rattles under blows that are not for it.
    /// </summary>
    public sealed class LessonBolts : MonoBehaviour
    {
        const float FallTime = 0.5f;
        const float LieTime = 1.4f;
        const float ShrinkTime = 0.3f;
        const float RattleTime = 0.35f;

        static readonly int AlbedoId = Shader.PropertyToID("_Albedo");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int StrengthId = Shader.PropertyToID("_Strength");

        [Tooltip("One for each player, the first player's on top.")]
        [SerializeField] Transform[] _bolts = new Transform[0];

        [Tooltip("How far the lowest one falls (m).")]
        [SerializeField] float _low = 0.6f;

        sealed class Bolt
        {
            public Vector3 Rest;
            public Renderer[] Renderers;
            public bool Owned;

            /// <summary>Since it fell (s); negative while it holds.</summary>
            public float Fallen = -1f;
            public float Rattle;
            public Color Color;
        }

        Bolt[] _states;
        MaterialPropertyBlock _block;

        /// <summary>This player's bolt still holds.</summary>
        public bool Holds(int player) => player >= 0 && player < States.Length && States[player].Owned && States[player].Fallen < 0f;

        Bolt[] States
        {
            get
            {
                if (_states == null)
                {
                    _block = new MaterialPropertyBlock();
                    _states = new Bolt[_bolts.Length];
                    for (int i = 0; i < _bolts.Length; i++)
                    {
                        _states[i] = new Bolt { Rest = _bolts[i].localPosition, Renderers = _bolts[i].GetComponentsInChildren<Renderer>(true) };
                    }
                }

                return _states;
            }
        }

        /// <param name="players">Who plays now.</param>
        /// <param name="done">Whether one of them has done their part.</param>
        public void Present(IReadOnlyList<int> players, Predicate<int> done, float deltaTime)
        {
            for (int i = 0; i < States.Length; i++)
            {
                Bolt bolt = States[i];
                bool plays = false;
                for (int k = 0; k < players.Count; k++)
                {
                    plays |= players[k] == i;
                }

                bool falls = bolt.Fallen >= 0f;
                if (!falls && plays && done(i))
                {
                    bolt.Owned = true;
                    bolt.Fallen = 0f;
                    Drop(i);
                    falls = true;
                }

                bolt.Owned = plays || falls;
                bolt.Fallen += falls ? deltaTime : 0f;
                bolt.Rattle = Mathf.Max(0f, bolt.Rattle - deltaTime);
                Stand(i, players.Count);
                Paint(bolt, i);
            }
        }

        /// <summary>All of them fell long ago, and are gone.</summary>
        public void BeGone()
        {
            for (int i = 0; i < States.Length; i++)
            {
                States[i].Owned = true;
                States[i].Fallen = FallTime + LieTime + ShrinkTime;
                _bolts[i].gameObject.SetActive(false);
            }
        }

        /// <summary>A good blow, but by somebody who has done theirs: what still holds rattles.</summary>
        public void Rattle()
        {
            foreach (Bolt bolt in States)
            {
                bolt.Rattle = bolt.Fallen < 0f ? RattleTime : 0f;
            }
        }

        void Drop(int player)
        {
            Vector3 at = _bolts[player].position;
            Color color = CloakColours.For(player);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 end = at + transform.right * (side * 0.8f);
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, end, -transform.forward + Vector3.up * 0.7f, color, Color.white, 12, 4.4f, 0.12f);
            }

            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, worldPos: at);
        }

        void Stand(int index, int players)
        {
            Bolt bolt = States[index];
            Transform one = _bolts[index];
            float gone = Mathf.Clamp01((bolt.Fallen - FallTime - LieTime) / ShrinkTime);
            one.gameObject.SetActive(bolt.Owned && gone < 1f);
            if (!one.gameObject.activeSelf)
            {
                return;
            }

            Vector3 rest = bolt.Rest;
            if (players == 1 && _bolts.Length > 1)
            {
                // A single one hangs in the middle.
                rest = (States[0].Rest + States[_bolts.Length - 1].Rest) * 0.5f;
            }

            float fall = Mathf.Clamp01(bolt.Fallen / FallTime);
            float shake = bolt.Rattle / RattleTime;
            float down = (_low + rest.y - States[_bolts.Length - 1].Rest.y) * fall * fall;
            one.localPosition = rest + new Vector3(0f, -down + 0.03f * shake * Mathf.Sin(shake * 45f), -0.55f * fall - 0.12f * index * fall);
            one.localRotation = Quaternion.Euler(-70f * fall, (index % 2 == 0 ? 9f : -13f) * fall, (index % 2 == 0 ? 14f : -10f) * Mathf.Sin(fall * Mathf.PI) + 4f * shake * Mathf.Sin(shake * 38f));
            one.localScale = Vector3.one * (1f - gone);
        }

        void Paint(Bolt bolt, int player)
        {
            Color color = CloakColours.For(player);
            if (!bolt.Owned || bolt.Color == color)
            {
                return;
            }

            bolt.Color = color;
            _block.SetColor(AlbedoId, Color.Lerp(color, Color.white, 0.1f));
            _block.SetColor(BaseColorId, color);
            _block.SetFloat(StrengthId, 1.9f);
            foreach (Renderer renderer in bolt.Renderers)
            {
                renderer.SetPropertyBlock(_block);
            }
        }
    }
}
