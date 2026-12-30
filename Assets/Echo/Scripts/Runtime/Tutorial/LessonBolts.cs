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
    /// their own fall; it rattles under blows that are not for it. The scene has some; whatever the party has too few of is made here.
    /// The more there are, the closer they sit, about the same middle.
    /// </summary>
    public sealed class LessonBolts : MonoBehaviour
    {
        const float FallTime = 0.5f;
        const float LieTime = 1.4f;
        const float ShrinkTime = 0.3f;
        const float RattleTime = 0.35f;

        /// <summary>From one to the next with three and with four players, as a share of the room between two.</summary>
        const float ThreeApart = 0.9f, FourApart = 0.8f;

        static readonly int AlbedoId = Shader.PropertyToID("_Albedo");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int StrengthId = Shader.PropertyToID("_Strength");

        [Tooltip("One for each player, the first player's on top.")]
        [SerializeField] Transform[] _bolts = new Transform[0];

        [Tooltip("How far the lowest one falls (m).")]
        [SerializeField] float _low = 0.6f;

        sealed class Bolt
        {
            public Transform Body;
            public Vector3 Rest;
            public Renderer[] Renderers;
            public bool Owned;

            /// <summary>Since it fell (s); negative while it holds.</summary>
            public float Fallen = -1f;
            public float Rattle;
            public Color Color;
        }

        /// <summary>Where the lower of two sits, and from there to the upper one.</summary>
        Vector3 _lower, _apart;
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
                    int built = _bolts.Length;
                    _states = new Bolt[built > 0 ? Mathf.Max(built, PlayerDeviceRoster.MaxPlayers) : 0];
                    _lower = built > 0 ? _bolts[built - 1].localPosition : Vector3.zero;
                    _apart = built > 1 ? _bolts[built - 2].localPosition - _lower : Vector3.up * 0.4f;
                    for (int i = 0; i < _states.Length; i++)
                    {
                        Transform body = i < built ? _bolts[i] : Instantiate(_bolts[built - 1], _bolts[built - 1].parent);
                        _states[i] = new Bolt { Body = body, Rest = _lower, Renderers = body.GetComponentsInChildren<Renderer>(true) };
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
                int row = 0;
                for (int k = 0; k < players.Count; k++)
                {
                    plays |= players[k] == i;
                    row += players[k] < i ? 1 : 0;
                }

                bool falls = bolt.Fallen >= 0f;
                if (!falls)
                {
                    bolt.Rest = RestOf(row, players.Count);
                }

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
                Stand(i);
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
                States[i].Body.gameObject.SetActive(false);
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
            Vector3 at = States[player].Body.position;
            Color color = CloakColours.For(player);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 end = at + transform.right * (side * 0.8f);
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, end, -transform.forward + Vector3.up * 0.7f, color, Color.white, 12, 4.4f, 0.12f);
            }

            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, worldPos: at);
        }

        /// <summary>The first player's on top. A single one hangs in the middle.</summary>
        Vector3 RestOf(int row, int players)
        {
            float apart = players <= 2 ? 1f : players == 3 ? ThreeApart : FourApart;
            return _lower + _apart * (0.5f + ((players - 1) * 0.5f - row) * apart);
        }

        void Stand(int index)
        {
            Bolt bolt = States[index];
            Transform one = bolt.Body;
            float gone = Mathf.Clamp01((bolt.Fallen - FallTime - LieTime) / ShrinkTime);
            one.gameObject.SetActive(bolt.Owned && gone < 1f);
            if (!one.gameObject.activeSelf)
            {
                return;
            }

            Vector3 rest = bolt.Rest;
            float fall = Mathf.Clamp01(bolt.Fallen / FallTime);
            float shake = bolt.Rattle / RattleTime;
            float down = (_low + rest.y - _lower.y) * fall * fall;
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
