namespace Magpie.Core.Storage;

/// <summary>
/// Design FC1: the text of the search box as words, each with its place in the text, split by the rules of
/// <see cref="SearchQuery.Tokenize"/> — so a filter chip can take exactly its own word out and leave the rest as typed.
/// </summary>
public static class SearchWords
{
    /// <param name="Start">Where the word starts in the text.</param>
    /// <param name="Length">Its length, quotes included.</param>
    /// <param name="Key">"from", "is", … in lower case; empty for a plain word or a quoted phrase.</param>
    /// <param name="Value">What follows the colon, without quotes; the word itself when there is no key.</param>
    public sealed record Word(int Start, int Length, string Key, string Value, bool Phrase);

    public static List<Word> Split(string? text)
    {
        var words = new List<Word>();
        var s = text ?? "";
        var i = 0;
        while (i < s.Length)
        {
            if (char.IsWhiteSpace(s[i])) { i++; continue; }
            var start = i;
            if (s[i] == '"')
            {
                var end = s.IndexOf('"', i + 1);
                if (end < 0) end = s.Length - 1;
                words.Add(new Word(start, end - start + 1, "", s.Substring(start + 1, Math.Max(0, Math.Min(end, s.Length) - start - 1)).Trim('"').Trim(), true));
                i = end + 1;
                continue;
            }
            var value = new System.Text.StringBuilder();
            while (i < s.Length && !char.IsWhiteSpace(s[i]))
            {
                if (s[i] == '"')
                {
                    // key:"two words" stays one word; a quote elsewhere ends this word (the phrase is the next one).
                    if (value.Length == 0 || value[^1] != ':') break;
                    var end = s.IndexOf('"', i + 1);
                    if (end < 0) end = s.Length;
                    value.Append(s, i + 1, end - i - 1);
                    i = Math.Min(end + 1, s.Length);
                    break;
                }
                value.Append(s[i++]);
            }
            var whole = value.ToString();
            var colon = whole.IndexOf(':');
            words.Add(colon > 0 && colon < whole.Length - 1
                ? new Word(start, i - start, whole[..colon].ToLowerInvariant(), whole[(colon + 1)..].Trim('"'), false)
                : new Word(start, i - start, "", whole, false));
        }
        return words;
    }

    /// <summary>The text without these words. The gap a word leaves is closed; nothing else moves.</summary>
    public static string Without(string? text, IEnumerable<Word> words)
    {
        var s = text ?? "";
        foreach (var w in words.OrderByDescending(w => w.Start))
        {
            int from = w.Start, to = w.Start + w.Length;
            // One of the two gaps goes with the word: the one after it, or at the end of the text the one before.
            if (to < s.Length && char.IsWhiteSpace(s[to])) to++;
            else if (to >= s.Length) while (from > 0 && char.IsWhiteSpace(s[from - 1])) from--;
            s = s.Remove(from, to - from);
        }
        return s;
    }

    /// <summary>A key and its value as they are typed: quotes around a value with a space in it.</summary>
    public static string Write(string key, string value) =>
        key + ":" + (value.Any(char.IsWhiteSpace) ? "\"" + value.Replace("\"", "") + "\"" : value.Replace("\"", ""));
}
