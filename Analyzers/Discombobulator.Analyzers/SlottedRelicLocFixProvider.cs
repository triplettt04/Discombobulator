using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace Discombobulator.Analyzers;

/// <summary> Quick fix for DISC001: adds the missing keys to localization/eng/slotted_relics.json with placeholder text </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(SlottedRelicLocFixProvider)), Shared]
public sealed class SlottedRelicLocFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(SlottedRelicLoc.DiagnosticId);

    public override FixAllProvider? GetFixAllProvider() => null;

    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var project = context.Document.Project;
        var locDoc = project.AdditionalDocuments.FirstOrDefault(d => SlottedRelicLoc.IsLocFile(d.FilePath));
        if (locDoc == null)
            return Task.CompletedTask;

        foreach (var diagnostic in context.Diagnostics)
        {
            if (!diagnostic.Properties.TryGetValue(SlottedRelicLoc.MissingKeysProperty, out var keys) || keys == null)
                continue;
            diagnostic.Properties.TryGetValue(SlottedRelicLoc.ClassNameProperty, out var className);

            context.RegisterCodeFix(
                CodeAction.Create(
                    "Add localization to " + SlottedRelicLoc.LocFileName,
                    ct => AddKeys(project.Solution, locDoc.Id, keys.Split(';'), className ?? "", ct),
                    equivalenceKey: SlottedRelicLoc.DiagnosticId),
                diagnostic);
        }
        return Task.CompletedTask;
    }

    private static async Task<Solution> AddKeys(Solution solution, DocumentId locDocId, string[] keys,
        string className, CancellationToken ct)
    {
        var locDoc = solution.GetAdditionalDocument(locDocId);
        if (locDoc == null)
            return solution;

        var text = await locDoc.GetTextAsync(ct).ConfigureAwait(false);
        string json = text.ToString();
        var existing = SlottedRelicLoc.ReadKeys(json);

        var entries = keys.Where(k => !existing.Contains(k))
            .Select(k => "  \"" + SlottedRelicLoc.Escape(k) + "\": \"" +
                         SlottedRelicLoc.Escape(DefaultValue(k, className)) + "\"")
            .ToList();
        if (entries.Count == 0)
            return solution;

        string newline = json.Contains("\r\n") ? "\r\n" : "\n";
        int close = json.LastIndexOf('}');
        string updated;
        if (close < 0)
        {
            updated = "{" + newline + string.Join("," + newline, entries) + newline + "}" + newline;
        }
        else
        {
            // Insert before the closing brace, adding a comma after the last existing entry if there is one.
            string before = json.Substring(0, close).TrimEnd();
            var sb = new StringBuilder(before);
            if (!before.EndsWith("{"))
                sb.Append(',');
            sb.Append(newline).Append(string.Join("," + newline, entries)).Append(newline).Append(json.Substring(close));
            updated = sb.ToString();
        }

        return solution.WithAdditionalDocumentText(locDocId, SourceText.From(updated, text.Encoding ?? Encoding.UTF8));
    }

    private static string DefaultValue(string key, string className)
    {
        if (key.EndsWith(".title"))
        {
            string name = className.EndsWith("Slotted") ? className.Substring(0, className.Length - "Slotted".Length) : className;
            return SlottedRelicLoc.Spaced(name);
        }
        if (key.EndsWith(".description"))
            return "[gold]Siphon:[/gold] TODO";
        return "TODO";
    }
}