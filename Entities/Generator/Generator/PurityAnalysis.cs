using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Gubbins.Generator;

/// <summary>
/// Decides whether a kernel body only touches the columns it declares.
/// </summary>
/// <remarks>
/// <para>
/// Running a kernel over segments on several threads is only the same work as running it on one thread when the
/// elements are independent, and nothing else is shared. The body is the only thing that can tell us that, so this
/// reads it and refuses every construct that could reach state outside the columns: a write to anything but an
/// element of a column or a local, a call into a method that was not recognised as pure, a closure, or a value
/// passed by <see langword="ref"/>.
/// </para>
/// <para>
/// The answer is used one way only. A body that is refused keeps running on the calling thread, which is what every
/// kernel did before, so a kernel never needs to be written for the analysis; it only decides whether the speed-up
/// is available.
/// </para>
/// </remarks>
internal static class PurityAnalysis
{
    private static readonly string[] PURE_TYPES =
    {
        "System.Math",
        "System.MathF",
        "System.Numerics.Vector",
        "System.Numerics.Vector2",
        "System.Numerics.Vector3",
        "System.Numerics.Vector4",
        "System.Numerics.Quaternion",
        "System.Numerics.Matrix3x2",
        "System.Numerics.Matrix4x4"
    };

    /// <summary>
    /// Reads whether a kernel body only reads and writes what it is given.
    /// </summary>
    /// <param name="declaration">The kernel declaration.</param>
    /// <param name="model">The semantic model of the declaration.</param>
    /// <returns><see langword="true"/> when nothing outside the columns can be reached.</returns>
    public static bool IsPure(MethodDeclarationSyntax declaration, SemanticModel model)
    {
        if (model.GetDeclaredSymbol(declaration) is not IMethodSymbol method) return false;

        var columns = new HashSet<string>();
        foreach (var parameter in method.Parameters)
        {
            if (parameter.RefKind is RefKind.Ref or RefKind.Out) return false;
            if (IsSpan(parameter.Type)) columns.Add(parameter.Name);
        }

        if (declaration.Body is not { } body)
        {
            return declaration.ExpressionBody is not null && Walk(declaration.ExpressionBody.Expression, null, model, columns);
        }

        return Walk(body, body, model, columns);
    }

    private static bool Walk(SyntaxNode root, BlockSyntax? body, SemanticModel model, HashSet<string> columns)
    {
        var locals = new HashSet<string>(Locals(body));

        foreach (var node in root.DescendantNodesAndSelf())
        {
            switch (node)
            {
                case AssignmentExpressionSyntax assignment:
                    if (assignment.Parent is InitializerExpressionSyntax) continue;
                    if (!IsWritable(assignment.Left, locals, columns)) return false;
                    continue;

                case AnonymousFunctionExpressionSyntax:
                    return false;

                case LocalFunctionStatementSyntax:
                    return false;

                case AwaitExpressionSyntax:
                    return false;

                case YieldStatementSyntax:
                    return false;

                case InvocationExpressionSyntax invocation:
                    if (!IsPureInvocation(invocation, model)) return false;
                    continue;
            }
        }

        return true;
    }

    /// <summary>
    /// The names of the locals declared in a body, which are the only things beside a column element the body may
    /// write.
    /// </summary>
    private static IEnumerable<string> Locals(BlockSyntax? body)
    {
        if (body is null) yield break;

        foreach (var declaration in body.DescendantNodes().OfType<VariableDeclarationSyntax>())
        {
            foreach (var variable in declaration.Variables)
            {
                yield return variable.Identifier.Text;
            }
        }

        foreach (var single in body.DescendantNodes().OfType<SingleVariableDesignationSyntax>())
        {
            yield return single.Identifier.Text;
        }
    }

    /// <summary>
    /// Whether an assignment target is one this kernel owns: an element of a column, or a local.
    /// </summary>
    /// <remarks>
    /// A field of one element is part of that element, so <c>position[i].Value += step</c> writes the column exactly
    /// the way <c>position[i] = value</c> does. Refusing it made the most natural way to write a kernel the one that
    /// never got the chunked projection.
    /// </remarks>
    private static bool IsWritable(ExpressionSyntax target, HashSet<string> locals, HashSet<string> columns)
    {
        switch (target)
        {
            case ElementAccessExpressionSyntax element when element.Expression is IdentifierNameSyntax column:
                return columns.Contains(column.Identifier.Text);

            case IdentifierNameSyntax identifier:
                return locals.Contains(identifier.Identifier.Text);

            case MemberAccessExpressionSyntax member when member.Expression is IdentifierNameSyntax owner:
                return locals.Contains(owner.Identifier.Text);

            case MemberAccessExpressionSyntax member when member.Expression is ElementAccessExpressionSyntax element:
                return IsWritable(element, locals, columns);

            case ParenthesizedExpressionSyntax parenthesized:
                return IsWritable(parenthesized.Expression, locals, columns);

            default:
                return false;
        }
    }

    /// <summary>
    /// Whether a call is one whose result only depends on its arguments.
    /// </summary>
    private static bool IsPureInvocation(InvocationExpressionSyntax invocation, SemanticModel model)
    {
        if (model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method) return false;
        if (!method.IsStatic) return false;

        return PURE_TYPES.Contains(method.ContainingType?.ToDisplayString());
    }

    private static bool IsSpan(ITypeSymbol type) => type is INamedTypeSymbol named &&
        named.OriginalDefinition.ToDisplayString() is "System.Span<T>" or "System.ReadOnlySpan<T>";
}