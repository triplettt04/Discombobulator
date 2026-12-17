using System.Text;
using System.Text.RegularExpressions;
using MegaCrit.Sts2.Core.HoverTips;

namespace Discombobulator.DiscombobulatorCode.Relics;

/// <summary>
/// Green text for what an upgrade changes, like card upgrade previews. Base-game relic descriptions don't mark their
/// numbers for highlighting (and some upgrades change the wording), so this compares the two finished texts instead.
/// </summary>
public static partial class UpgradePreviewText
{
    private const string Open = "[green]";
    private const string Close = "[/green]";

    // An icon, a tag, whitespace, a number, a word, or one symbol. Languages written without spaces go by character.
    [GeneratedRegex(@"(?<icon>\[img[^\]]*\].*?\[/img\])|(?<tag>\[[^\]]*\])|(?<space>\s+)|\d+(?:[.,]\d+)*" +
                    @"|[\p{L}\p{M}-[\u0E00-\u0E7F\u3040-\u30FF\u3400-\u9FFF]]+|.", RegexOptions.Singleline)]
    private static partial Regex TokenRegex();

    // The game applies colour tags from the inside out, so these would paint over green text inside them. [gold] isn't
    // here: it leaves green alone.
    private static readonly HashSet<string> OverridingTags = ["aqua", "blue", "orange", "pink", "purple", "red", "yellow"];

    [GeneratedRegex(@"^\[(?<close>/)?(?<name>\w+)")]
    private static partial Regex TagNameRegex();

    private enum Kind { Text, Icon, Tag, Space }

    private readonly record struct Token(string Text, Kind Kind)
    {
        public bool IsCompared => Kind is Kind.Text or Kind.Icon;
    }

    /// <summary>
    /// <paramref name="after"/> with what's different from <paramref name="before"/> in green, then
    /// <paramref name="extraLine"/> (all green) on its own line.
    /// </summary>
    public static IHoverTip Highlight(IHoverTip before, IHoverTip after, string? extraLine = null)
    {
        if (before is not HoverTip beforeTip || after is not HoverTip afterTip)
            return after;

        afterTip.Description = Highlight(beforeTip.Description, afterTip.Description);
        if (extraLine != null)
            afterTip.Description += "\n" + Highlight("", extraLine);
        return afterTip;
    }

    public static string Highlight(string before, string after)
    {
        if (before == after)
            return after;

        var tokens = Tokenize(after);
        var changed = Changed(
            Tokenize(before).Where(t => t.IsCompared).ToList(),
            tokens.Where(t => t.IsCompared).ToList());

        var result = new StringBuilder();
        var space = new StringBuilder();
        var openTags = new List<(string Name, string Text)>();
        bool isOpen = false;
        bool steppedOut = false;
        int compared = 0;
        foreach (var token in tokens)
        {
            if (token.Kind == Kind.Space)
            {
                space.Append(token.Text);
                continue;
            }

            bool green = token.IsCompared && changed[compared++] && token.Kind == Kind.Text;
            if (isOpen && !green)
                EndGreen();
            result.Append(space);
            space.Clear();
            if (green && !isOpen)
                StartGreen();
            result.Append(token.Text);
            if (token.Kind == Kind.Tag)
                TrackTag(token.Text);
        }
        if (isOpen)
            EndGreen();
        result.Append(space);

        // Stepping out of a tag around a lone number leaves empty pairs.
        foreach (var tag in OverridingTags)
            result.Replace($"[{tag}][/{tag}]", "");
        return result.ToString();

        void StartGreen()
        {
            isOpen = true;
            steppedOut = openTags.Any(t => OverridingTags.Contains(t.Name));
            if (steppedOut)
                foreach (var tag in Enumerable.Reverse(openTags))
                    result.Append($"[/{tag.Name}]");
            result.Append(Open);
        }

        void EndGreen()
        {
            isOpen = false;
            result.Append(Close);
            if (steppedOut)
                foreach (var tag in openTags)
                    result.Append(tag.Text);
        }

        void TrackTag(string text)
        {
            var match = TagNameRegex().Match(text);
            string name = match.Groups["name"].Value;
            if (!match.Success || name is "lb" or "rb" or "br")
                return;
            if (!match.Groups["close"].Success)
                openTags.Add((name, text));
            else if (openTags.FindLastIndex(t => t.Name == name) is var i and >= 0)
                openTags.RemoveAt(i);
        }
    }

    private static List<Token> Tokenize(string text) => TokenRegex().Matches(text)
        .Select(m => new Token(m.Value,
            m.Groups["icon"].Success ? Kind.Icon
            : m.Groups["tag"].Success ? Kind.Tag
            : m.Groups["space"].Success ? Kind.Space
            : Kind.Text))
        .ToList();

    /// <summary> Which tokens of <paramref name="after"/> aren't in the longest common subsequence with <paramref name="before"/>. </summary>
    private static bool[] Changed(List<Token> before, List<Token> after)
    {
        var common = new int[before.Count + 1, after.Count + 1];
        for (int i = before.Count - 1; i >= 0; i--)
        for (int j = after.Count - 1; j >= 0; j--)
            common[i, j] = before[i] == after[j]
                ? common[i + 1, j + 1] + 1
                : Math.Max(common[i + 1, j], common[i, j + 1]);

        var changed = new bool[after.Count];
        int b = 0, a = 0;
        while (a < after.Count)
        {
            int oldStart = b, newStart = a;
            while (b < before.Count && a < after.Count && before[b] != after[a])
            {
                if (common[b + 1, a] >= common[b, a + 1])
                    b++;
                else
                    a++;
            }
            if (b == before.Count)
                a = after.Count;

            // "1 card" -> "2 cards": only the number counts as changed.
            bool paired = b - oldStart == a - newStart;
            for (int k = newStart; k < a; k++)
                changed[k] = !paired || !IsPluralOf(before[oldStart + k - newStart].Text, after[k].Text);

            b++;
            a++;
        }
        return changed;
    }

    private static bool IsPluralOf(string x, string y)
    {
        var (shorter, longer) = x.Length <= y.Length ? (x, y) : (y, x);
        return shorter.Length > 2 && longer.Length - shorter.Length <= 2 &&
               longer.StartsWith(shorter, StringComparison.Ordinal) && longer.EndsWith('s') && longer.All(char.IsLetter);
    }
}
