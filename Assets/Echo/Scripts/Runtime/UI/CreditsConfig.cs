using System;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>One line of the credits: what somebody did, and who. The same name may stand in many.</summary>
    [Serializable]
    public struct Credit
    {
        public string Role;
        public string[] Names;

        public Credit(string role, params string[] names)
        {
            Role = role;
            Names = names;
        }
    }

    /// <summary>Lines that belong together, under a heading. Without one they stand large at the top.</summary>
    [Serializable]
    public struct Department
    {
        public string Name;
        public Credit[] Credits;

        public Department(string name, params Credit[] credits)
        {
            Name = name;
            Credits = credits;
        }
    }

    /// <summary>A picture that comes and goes beside the names (<c>Resources/CreditsReel</c>, written by Art/Blender/Claude/CreditsReel/reel.py).</summary>
    [Serializable]
    public struct ReelPicture
    {
        public string Picture;

        [Tooltip("When it comes (s of the music).")]
        public float At;

        [Tooltip("Players stand in it: the light of their cloth lies in two pictures of its own.")]
        public bool Cloaks;

        [Tooltip("Only after this story page; empty: always.")]
        public string Ending;

        [Tooltip("There is one of its own for each player, for when only that one is left.")]
        public bool Alone;
    }

    /// <summary>What the credits after the last stage say (<c>Resources/Credits.asset</c>, decision D71).</summary>
    public sealed class CreditsConfig : ScriptableObject
    {
        [Tooltip("Who did what. Outside work only as docs/DECISIONS.md lists it as approved.")]
        public Department[] Departments =
        {
            new Department("",
                new Credit("Big Dog and Director", "Christopher Ojo")),
            new Department("Direction",
                new Credit("Original Concept", "Christopher Ojo"),
                new Credit("Creative Director", "Christopher Ojo"),
                new Credit("Executive Producer", "Christopher Ojo"),
                new Credit("Producer", "Christopher Ojo", "ChatGPT"),
                new Credit("Art Director", "ChatGPT"),
                new Credit("Technical Director", "Claude")),
            new Department("Design",
                new Credit("Lead Game Designer", "Claude"),
                new Credit("Combat Design", "Claude"),
                new Credit("Boss Design", "Claude"),
                new Credit("Level Design", "Claude"),
                new Credit("Puzzle Design", "Claude"),
                new Credit("Encounter Design", "Claude", "Gemini"),
                new Credit("Co-op Design", "Christopher Ojo", "Claude"),
                new Credit("Progression Design", "Gemini", "Claude"),
                new Credit("Additional Design", "Gemini", "ChatGPT")),
            new Department("Story",
                new Credit("Story", "Christopher Ojo", "ChatGPT"),
                new Credit("Writer", "ChatGPT"),
                new Credit("Storyboard Artist", "ChatGPT"),
                new Credit("Comic Pages", "Claude")),
            new Department("Art",
                new Credit("Concept Art", "ChatGPT"),
                new Credit("Splash Art", "ChatGPT"),
                new Credit("Lead Environment Artist", "Claude"),
                new Credit("Terrain Modeling", "Claude"),
                new Credit("Character Modeling", "Claude", "ChatGPT"),
                new Credit("Lighting and Shaders", "Claude", "Gemini"),
                new Credit("Visual Effects", "Claude", "Gemini"),
                new Credit("Interface Art", "Claude")),
            new Department("Animation",
                new Credit("Lead Animator", "Claude"),
                new Credit("Boss Animation", "Claude"),
                new Credit("Cinematics and Camera", "Claude")),
            new Department("Engineering",
                new Credit("Lead Programmer", "Claude"),
                new Credit("Gameplay Programming", "Claude", "Gemini"),
                new Credit("Enemy and Boss AI", "Claude"),
                new Credit("Tools and Level Building", "Claude"),
                new Credit("Performance", "Gemini", "Claude"),
                new Credit("Bug Fixing", "Gemini", "Claude")),
            new Department("Sound and Music",
                new Credit("Composer", "Claude"),
                new Credit("Sound Design", "Claude", "Gemini"),
                new Credit("Additional Music", "Gemini")),
            new Department("Quality",
                new Credit("Lead Playtester", "Christopher Ojo"),
                new Credit("Quality Assurance", "Gemini", "Claude"),
                new Credit("Art Review", "ChatGPT")),
            new Department("With work by",
                new Credit("Base Characters and Movements", "Quaternius"),
                new Credit("Made with", "Unity", "Blender")),
        };

        [Tooltip("The thanks at the end, large.")]
        public string Fans = "Thank you for playing";

        [Tooltip("And what stands under it.")]
        public string[] FansMore = { "For every fall, every parry", "and every time you helped each other up.", "This one was made for you." };

        [Header("Time (s of the music, Art/Audio/Claude/make_credits.py)")]
        [Tooltip("The game's name begins to go up.")]
        [Min(0f)] public float Stand = 2.4f;

        [Tooltip("The thanks have come up and stand. The page goes as fast as that takes.")]
        [Min(10f)] public float ThanksAt = 107.1f;

        [Tooltip("The end: the last note has died away.")]
        [Min(10f)] public float Length = 124f;

        [Tooltip("After an ending that begins its credits in the dark: where the page rests (s of the page, about the middle of the names) and a green shoot breaks through the name in its middle. Before it there is no music.")]
        [Min(5f)] public float ShootAt = 50.5f;

        [Header("Pictures")]
        [Tooltip("In the story's order; the first stands left, the next right.")]
        public ReelPicture[] Reel = Array.Empty<ReelPicture>();

        [Tooltip("The two who did it, over the thanks.")]
        public string Two = "two";

        [Tooltip("The story pages' material: it lays the cloth's light over a picture.")]
        public Material Paint;

        static CreditsConfig _loaded;

        /// <summary>Never null: without the asset the usual text is shown.</summary>
        public static CreditsConfig Load()
        {
            if (_loaded == null)
            {
                _loaded = Resources.Load<CreditsConfig>("Credits");
                if (_loaded == null)
                {
                    _loaded = CreateInstance<CreditsConfig>();
                }
            }

            return _loaded;
        }
    }
}
