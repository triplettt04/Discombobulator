using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;

namespace Discombobulator.Analyzers;

internal static class SlottedRelicLoc
{
    public const string DiagnosticId = "DISC001";

    /// <summary> Base class whose concrete subclasses need localization. </summary>
    public const string SlottedRelicBaseType = "Discombobulator.DiscombobulatorCode.SlottedRelics.DiscombobulatorSlottedRelic";

    /// <summary> Must match DiscombobulatorSlottedRelic.LocTable. </summary>
    public const string LocFileName = "slotted_relics.json";

    /// <summary> Language whose file is checked and edited. </summary>
    public const string Language = "eng";

    public const string MissingKeysProperty = "MissingKeys";
    public const string ClassNameProperty = "ClassName";

    private static readonly Regex TopLevelKey = new("^\\s*\"((?:[^\"\\\\]|\\\\.)*)\"\\s*:", RegexOptions.Multiline);

    public static bool IsSlottedRelic(INamedTypeSymbol type)
    {
        if (type.TypeKind != TypeKind.Class || type.IsAbstract)
            return false;
        for (var t = type.BaseType; t != null; t = t.BaseType)
        {
            if (t.ToDisplayString() == SlottedRelicBaseType)
                return true;
        }
        return false;
    }
    
    public static string ModelId(INamedTypeSymbol type)
    {
        string ns = type.ContainingNamespace?.ToDisplayString() ?? "";
        string root = ns.Split('.')[0];
        return root.ToUpperInvariant() + "-" + Slugify(type.Name);
    }

    public static string Slugify(string name)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            bool boundary = i > 0 && char.IsUpper(c) &&
                            (char.IsLower(name[i - 1]) || char.IsDigit(name[i - 1]) ||
                             (i + 1 < name.Length && char.IsLower(name[i + 1]) && char.IsUpper(name[i - 1])));
            if (boundary)
                sb.Append('_');
            sb.Append(char.ToUpperInvariant(c));
        }
        return sb.ToString();
    }

    public static string Spaced(string name) =>
        string.Join(" ", Slugify(name).Split('_')
            .Where(w => w.Length > 0)
            .Select(w => w[0] + w.Substring(1).ToLowerInvariant()));

    public static string[] RequiredKeys(string modelId) => [modelId + ".title", modelId + ".description"];

    public static bool IsLocFile(string? path)
    {
        if (path == null)
            return false;
        string p = path.Replace('\\', '/');
        return p.EndsWith("/localization/" + Language + "/" + LocFileName, StringComparison.OrdinalIgnoreCase);
    }

    public static HashSet<string> ReadKeys(string json) =>
        new(TopLevelKey.Matches(json).Cast<Match>().Select(m => m.Groups[1].Value));

    public static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
}