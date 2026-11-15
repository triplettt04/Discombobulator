using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Discombobulator.Analyzers;

/// <summary> Error when a slotted relic has no title/description in localization/eng/slotted_relics.json. </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SlottedRelicLocAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        SlottedRelicLoc.DiagnosticId,
        title: "Slotted relic must have localization",
        messageFormat: "Slotted relic '{0}' is missing localization in " + SlottedRelicLoc.LocFileName + ": {1}",
        category: "Localization",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Every slotted relic needs a .title and .description entry in localization/" +
                     SlottedRelicLoc.Language + "/" + SlottedRelicLoc.LocFileName + ".");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(start =>
        {
            var file = start.Options.AdditionalFiles.FirstOrDefault(f => SlottedRelicLoc.IsLocFile(f.Path));
            string json = file?.GetText(start.CancellationToken)?.ToString() ?? "";
            var keys = SlottedRelicLoc.ReadKeys(json);

            start.RegisterSymbolAction(ctx => Check(ctx, keys), SymbolKind.NamedType);
        });
    }

    private static void Check(SymbolAnalysisContext ctx, HashSet<string> keys)
    {
        var type = (INamedTypeSymbol)ctx.Symbol;
        if (!SlottedRelicLoc.IsSlottedRelic(type))
            return;

        var missing = SlottedRelicLoc.RequiredKeys(SlottedRelicLoc.ModelId(type)).Where(k => !keys.Contains(k)).ToList();
        if (missing.Count == 0)
            return;

        var properties = ImmutableDictionary<string, string?>.Empty
            .Add(SlottedRelicLoc.MissingKeysProperty, string.Join(";", missing))
            .Add(SlottedRelicLoc.ClassNameProperty, type.Name);

        foreach (var location in type.Locations.Where(l => l.IsInSource))
            ctx.ReportDiagnostic(Diagnostic.Create(Rule, location, properties, type.Name, string.Join(", ", missing)));
    }
}