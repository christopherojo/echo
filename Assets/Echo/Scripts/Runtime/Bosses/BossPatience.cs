using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// How much a boss puts up with: blows, or somebody who stays too close. Of one or two it is one sum. With more who stand
    /// each has their own as well, and the sum grows with them: together they would use it up twice as fast, and the boss would
    /// answer instead of being open, though none of them does more to it than one of two.
    /// </summary>
    public sealed class BossPatience
    {
        readonly List<int> _ids = new List<int>(4);
        readonly List<float> _own = new List<float>(4);
        readonly List<bool> _at = new List<bool>(4);
        float _sum;

        /// <summary>So many are on their feet.</summary>
        public int Standing { get; set; }

        /// <summary>A blow of somebody's.</summary>
        /// <param name="by">Whose it was; -1 if nobody knows.</param>
        public void Add(int by, float damage)
        {
            _sum += damage;
            _own[PlaceOf(by)] += damage;
        }

        /// <summary>Whether somebody is where it minds, at this moment; to be said before each <see cref="Tick"/>, which counts the time.</summary>
        public void See(int id, bool there) => _at[PlaceOf(id)] = there;

        /// <summary>Time goes on: up for whoever is there, down again for the others.</summary>
        /// <param name="minds">It counts at all just now; if not, it only goes down.</param>
        public void Tick(float dt, bool minds)
        {
            bool anybody = false;
            for (int i = 0; i < _ids.Count; i++)
            {
                anybody |= _at[i];
                _own[i] = Step(_own[i], _at[i] && minds, dt);
                _at[i] = false;
            }

            _sum = Step(_sum, anybody && minds, dt);
        }

        static float Step(float so, bool up, float dt) => up ? so + dt : Mathf.Max(0f, so - dt);

        /// <summary>It has had enough: of one of them, or of all together.</summary>
        /// <param name="most">So much of one, or of two together.</param>
        public bool IsOver(float most) => _sum >= most * Mathf.Max(1f, Standing * 0.5f) || Standing > 2 && Most() >= most;

        /// <summary>With three or more who stand: of whom it has had the most, and has to go for first. -1 for nobody more than another.</summary>
        public int Who
        {
            get
            {
                int place = Standing > 2 && Most() > 0f ? _own.IndexOf(Most()) : -1;
                return place < 0 ? -1 : _ids[place];
            }
        }

        public void Clear()
        {
            _sum = 0f;
            _ids.Clear();
            _own.Clear();
            _at.Clear();
        }

        float Most()
        {
            float most = 0f;
            foreach (float own in _own)
            {
                most = Mathf.Max(most, own);
            }

            return most;
        }

        int PlaceOf(int id)
        {
            int place = _ids.IndexOf(id);
            if (place < 0)
            {
                place = _ids.Count;
                _ids.Add(id);
                _own.Add(0f);
                _at.Add(false);
            }

            return place;
        }
    }
}
