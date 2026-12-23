namespace Echo.UI
{
    /// <summary>Somebody who shares a <see cref="Caption"/> with others: takes it only when it is free or for news, and clears only its own words.</summary>
    public sealed class CaptionVoice
    {
        readonly Caption _caption;
        string _said = "";

        public CaptionVoice(Caption caption)
        {
            _caption = caption;
        }

        /// <param name="words">What it wants to say now; nothing if it has nothing to say.</param>
        /// <param name="news">These words may take the strip from somebody else.</param>
        public void Say(string words, bool news = false)
        {
            if (words == _said && (words.Length == 0 || _caption.Shown == words))
            {
                return;
            }

            bool ours = _said.Length > 0 && _caption.Shown == _said;
            if (words.Length == 0 ? ours : ours || _caption.Shown.Length == 0 || news && _said != words)
            {
                _caption.Show(words);
                _said = words;
            }
            else if (words.Length == 0)
            {
                _said = "";
            }
        }
    }
}
