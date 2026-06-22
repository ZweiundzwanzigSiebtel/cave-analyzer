using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Text;

namespace CleanCodeAnalyzer;


/// <summary>
/// Stellt einen Code‑Fix‑Provider bereit, der Klammern um eingerückte einzeilige Statements einfügt.
/// <remarks> 
/// Der Provider registriert eine Code‑Fix‑Aktion, die Klammern um das Statement hinzufügt und den Syntaxbaum entsprechend aktualisiert. 
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(BraceUsageCodeFixProvider)), Shared]
public class BraceUsageCodeFixProvider : CodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds => [DiagnosticDescriptors.IndentationWithoutBracesRule.Id];

    /// <ineritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics.First();

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Add braces",
                createChangedDocument: c => AddBracesAsync(context.Document, diagnostic.Location.SourceSpan, c),
                equivalenceKey: "AddBraces"),
            diagnostic);

        return Task.CompletedTask;
    }

    static async Task<Document> AddBracesAsync(Document document, TextSpan sourceSpan, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root == null) return document;

        var statement = FindStatement(root, sourceSpan);
        if (statement == null) return document;

        var block = SyntaxFactory.Block(statement.WithoutTrivia())
            .WithTriviaFrom(statement)
            .WithAdditionalAnnotations(Formatter.Annotation);

        var newRoot = root.ReplaceNode(statement, block);
        return document.WithSyntaxRoot(newRoot);
    }

    static StatementSyntax? FindStatement(SyntaxNode root, TextSpan sourceSpan)
    {
        var token = root.FindToken(sourceSpan.Start);

        var statement = token.Parent?
            .AncestorsAndSelf()
            .OfType<StatementSyntax>()
            .FirstOrDefault();

        return statement is BlockSyntax ? null : statement;
    }
}
