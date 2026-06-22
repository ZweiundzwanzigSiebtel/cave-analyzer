using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CleanCodeAnalyzer;

/// <summary>
/// Analysiert Memberdeklarationen und meldet Diagnosen, wenn einzeilige Statements innerhalb eines if/while/... Blocks 
/// nur eingerückt und nicht mit Klammern versehen sind.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class BraceUsageAnalyzer : DiagnosticAnalyzer
{
    static readonly DiagnosticDescriptor Rule = DiagnosticDescriptors.IndentationWithoutBracesRule;
    
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(
            Analyze,
            SyntaxKind.IfStatement,
            SyntaxKind.ElseClause,
            SyntaxKind.WhileStatement,
            SyntaxKind.ForStatement,
            SyntaxKind.ForEachStatement);
    }

    static void Analyze(SyntaxNodeAnalysisContext context)
    {
        StatementSyntax statement;
        SyntaxToken headerToken;

        switch (context.Node)
        {
            case IfStatementSyntax ifStatement:
            {
                statement = ifStatement.Statement;
                headerToken = ifStatement.CloseParenToken;
                break;
            }
            case ElseClauseSyntax elseClause when !(elseClause.Statement is IfStatementSyntax):
            {
                statement = elseClause.Statement;
                headerToken = elseClause.ElseKeyword;
                break;
            }
            case WhileStatementSyntax whileStatement:
            {
                statement = whileStatement.Statement;
                headerToken = whileStatement.CloseParenToken;
                break;
            }
            case ForStatementSyntax forStatement:
            {
                statement = forStatement.Statement;
                headerToken = forStatement.CloseParenToken;
                break;
            }
            case ForEachStatementSyntax forEachStatement:
            {
                statement = forEachStatement.Statement;
                headerToken = forEachStatement.CloseParenToken;
                break;
            }
            default: return;
        }

        if (statement is BlockSyntax) return;

        var headerLine = headerToken.GetLocation().GetLineSpan().StartLinePosition.Line;
        var statementSpan = statement.GetLocation().GetLineSpan();

        if (statement is ReturnStatementSyntax
            && statementSpan.StartLinePosition.Line == headerLine
            && statementSpan.EndLinePosition.Line == headerLine)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, statement.GetLocation()));
    }
}
