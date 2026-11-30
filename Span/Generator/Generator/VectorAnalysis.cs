using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Gubbins.Generator;

/// <summary>
/// The vector form of a kernel body: the elementwise expression the projection can run a whole
/// <see cref="System.Numerics.Vector{T}"/> at a time.
/// </summary>
internal sealed class VectorPlan
{
    public VectorPlan(string target, string element, string expression)
    {
        Target = target;
        Element = element;
        Expression = expression;
    }

    /// <summary>
    /// The writable span parameter the vector is copied back into.
    /// </summary>
    public string Target { get; }

    /// <summary>
    /// The element type every operand of the expression has, as the projection spells it.
    /// </summary>
    public string Element { get; }

    /// <summary>
    /// The vector expression, built out of <c>Vector&lt;T&gt;</c> operands over slices of the columns.
    /// </summary>
    public string Expression { get; }
}

/// <summary>
/// Recognises the kernel bodies that can run a vector at a time: one assignment to <c>target[index]</c> whose
/// right side is built only out of column reads, values, numeric literals and the operations a
/// <see cref="System.Numerics.Vector{T}"/> supports.
/// </summary>
/// <remarks>
/// The recognition is deliberately narrow. Anything it does not understand leaves the projection running the
/// kernel one element at a time, which is always correct, so a body only needs to be simple enough to be
/// translated, never rewritten to fit. Every operation that is translated is exact for its element type, which is
/// why division over integers and the transcendental functions are not translated.
/// </remarks>
internal static class VectorAnalysis
{
    private const string VECTOR = "global::System.Numerics.Vector";
    private const string INDEX = "__index";
    private const string WIDTH = "__width";

    public static VectorPlan? Analyze(MethodDeclarationSyntax declaration, SemanticModel model)
    {
        if (model.GetDeclaredSymbol(declaration) is not IMethodSymbol method) return null;

        if (Assignment(declaration) is not { } assignment) return null;
        if (assignment.Left is not ElementAccessExpressionSyntax target) return null;
        if (target.Expression is not IdentifierNameSyntax targetName) return null;
        if (target.ArgumentList.Arguments.Count != 1) return null;
        if (target.ArgumentList.Arguments[0].Expression is not IdentifierNameSyntax subscript) return null;
        if (method.Parameters.Length == 0 || method.Parameters[0].Name != subscript.Identifier.Text) return null;

        var parameters = new Dictionary<string, IParameterSymbol>(StringComparer.Ordinal);
        foreach (var parameter in method.Parameters)
        {
            parameters[parameter.Name] = parameter;
        }

        if (!parameters.TryGetValue(targetName.Identifier.Text, out var targetParameter)) return null;
        if (ElementType(targetParameter) is not { } element) return null;
        if (!IsVectorElement(element)) return null;

        var context = new Context(method, model, element, parameters);

        string body;
        var division = false;

        switch (assignment.Kind())
        {
            case SyntaxKind.SimpleAssignmentExpression:
                if (Translate(assignment.Right, context, ref division) is not { } right) return null;
                body = right;
                break;

            case SyntaxKind.AddAssignmentExpression:
            case SyntaxKind.SubtractAssignmentExpression:
            case SyntaxKind.MultiplyAssignmentExpression:
            case SyntaxKind.DivideAssignmentExpression:
                if (Translate(assignment.Left, context, ref division) is not { } left) return null;
                if (Translate(assignment.Right, context, ref division) is not { } value) return null;

                var operation = assignment.Kind() switch
                {
                    SyntaxKind.AddAssignmentExpression      => "+",
                    SyntaxKind.SubtractAssignmentExpression => "-",
                    SyntaxKind.MultiplyAssignmentExpression => "*",
                    _                                       => "/"
                };

                body = "(" + left + " " + operation + " " + value + ")";
                break;

            default:
                return null;
        }

        if (division && !IsReal(element)) return null;

        return new VectorPlan(targetName.Identifier.Text, context.Element, body);
    }

    private static AssignmentExpressionSyntax? Assignment(MethodDeclarationSyntax declaration)
    {
        if (declaration.ExpressionBody is { } expression && declaration.Body is null)
        {
            return expression.Expression as AssignmentExpressionSyntax;
        }

        if (declaration.Body is not { } block) return null;
        if (block.Statements.Count != 1) return null;
        if (block.Statements[0] is not ExpressionStatementSyntax statement) return null;

        return statement.Expression as AssignmentExpressionSyntax;
    }

    private static string? Translate(ExpressionSyntax node, Context context, ref bool division)
    {
        if (!context.IsElement(node)) return null;

        switch (node)
        {
            case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.NumericLiteralExpression):
                return Wrap(context, literal.Token.Text);

            case ParenthesizedExpressionSyntax parenthesized:
                return Translate(parenthesized.Expression, context, ref division) is { } inner ? "(" + inner + ")" : null;

            case BinaryExpressionSyntax binary when Operator(binary.Kind()) is { } operation:
            {
                if (binary.Kind() == SyntaxKind.DivideExpression) division = true;

                var left = Translate(binary.Left, context, ref division);
                var right = Translate(binary.Right, context, ref division);
                return left is null || right is null ? null : "(" + left + " " + operation + " " + right + ")";
            }

            case PrefixUnaryExpressionSyntax unary when unary.IsKind(SyntaxKind.UnaryMinusExpression):
                return Translate(unary.Operand, context, ref division) is { } negated ? "(-" + negated + ")" : null;

            case PrefixUnaryExpressionSyntax unary when unary.IsKind(SyntaxKind.UnaryPlusExpression):
                return Translate(unary.Operand, context, ref division);

            case ElementAccessExpressionSyntax access when access.Expression is IdentifierNameSyntax column &&
                                                            access.ArgumentList.Arguments.Count == 1 &&
                                                            access.ArgumentList.Arguments[0].Expression is IdentifierNameSyntax subscript &&
                                                            context.IsColumn(column.Identifier.Text, subscript.Identifier.Text):
                return "global::System.Numerics.Vector.LoadUnsafe(ref global::System.Runtime.InteropServices.MemoryMarshal.GetReference(" +
                       column.Identifier.Text + "), (nuint)" + INDEX + ")";

            case InvocationExpressionSyntax invocation:
                return Invoke(invocation, context, ref division);

            case IdentifierNameSyntax identifier when context.IsValue(identifier.Identifier.Text):
                return Wrap(context, identifier.Identifier.Text);

            case MemberAccessExpressionSyntax member when member.Expression is IdentifierNameSyntax owner &&
                                                           context.IsValue(owner.Identifier.Text):
                return Wrap(context, member.ToString());

            default:
                return null;
        }
    }

    private static string? Invoke(InvocationExpressionSyntax invocation, Context context, ref bool division)
    {
        if (invocation.Expression is not MemberAccessExpressionSyntax member) return null;
        if (member.Expression is not IdentifierNameSyntax owner) return null;
        if (invocation.ArgumentList.Arguments.Count != 1) return null;

        var name = member.Name.Identifier.Text;
        if (name != "Sqrt" && name != "Abs") return null;
        if (!context.IsOwner(owner.Identifier.Text)) return null;

        var argument = Translate(invocation.ArgumentList.Arguments[0].Expression, context, ref division);
        if (argument is null) return null;

        if (name == "Sqrt")
        {
            return context.IsReal ? VECTOR + ".SquareRoot(" + argument + ")" : null;
        }

        return VECTOR + ".Abs(" + argument + ")";
    }

    private static string? Operator(SyntaxKind kind) => kind switch
    {
        SyntaxKind.AddExpression      => "+",
        SyntaxKind.SubtractExpression => "-",
        SyntaxKind.MultiplyExpression => "*",
        SyntaxKind.DivideExpression   => "/",
        _                             => null
    };

    private static string Wrap(Context context, string value) => "new " + VECTOR + "<" + context.Element + ">(" + value + ")";

    private static INamedTypeSymbol? ElementType(IParameterSymbol parameter)
    {
        if (parameter.Type is not INamedTypeSymbol named) return null;
        if (named.TypeArguments.Length != 1) return null;

        var definition = named.OriginalDefinition.ToDisplayString();
        if (definition != "System.Span<T>" && definition != "System.ReadOnlySpan<T>") return null;

        return named.TypeArguments[0] as INamedTypeSymbol;
    }

    private static bool IsVectorElement(ITypeSymbol element) => element.SpecialType is
        SpecialType.System_Single or
        SpecialType.System_Double or
        SpecialType.System_Int32 or
        SpecialType.System_UInt32 or
        SpecialType.System_Int64 or
        SpecialType.System_UInt64 or
        SpecialType.System_Int16 or
        SpecialType.System_UInt16 or
        SpecialType.System_Byte or
        SpecialType.System_SByte;

    private static bool IsReal(ITypeSymbol element) => element.SpecialType is SpecialType.System_Single or SpecialType.System_Double;

    private sealed class Context
    {
        private readonly IMethodSymbol m_Method;
        private readonly SemanticModel m_Model;
        private readonly ITypeSymbol m_Element;
        private readonly Dictionary<string, IParameterSymbol> m_Parameters;

        public Context(IMethodSymbol method, SemanticModel model, ITypeSymbol element, Dictionary<string, IParameterSymbol> parameters)
        {
            m_Method     = method;
            m_Model      = model;
            m_Element    = element;
            m_Parameters = parameters;

            Element = element.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            IsReal  = VectorAnalysis.IsReal(element);
        }

        public string Element { get; }

        public bool IsReal { get; }

        /// <summary>
        /// Whether the expression holds one element of the column type once it is converted where it stands.
        /// </summary>
        public bool IsElement(ExpressionSyntax node)
        {
            var info = m_Model.GetTypeInfo(node);
            var type = info.ConvertedType ?? info.Type;

            return type is not null && SymbolEqualityComparer.Default.Equals(type, m_Element);
        }

        /// <summary>
        /// Whether <paramref name="name"/> is a span parameter and <paramref name="subscript"/> is the element index.
        /// </summary>
        public bool IsColumn(string name, string subscript)
        {
            if (m_Method.Parameters.Length == 0) return false;
            if (m_Method.Parameters[0].Name != subscript) return false;
            if (!m_Parameters.TryGetValue(name, out var parameter)) return false;
            if (ElementType(parameter) is not { } column) return false;

            return SymbolEqualityComparer.Default.Equals(column, m_Element);
        }

        /// <summary>
        /// Whether <paramref name="name"/> is something a whole element can be read from: a value parameter, or a
        /// value this type holds that every caller sees the same way.
        /// </summary>
        public bool IsValue(string name)
        {
            if (!m_Parameters.TryGetValue(name, out var parameter)) return false;
            if (parameter.RefKind is RefKind.Ref or RefKind.Out) return false;

            return SymbolEqualityComparer.Default.Equals(parameter.Type, m_Element);
        }

        /// <summary>
        /// Whether <paramref name="name"/> is the receiver of a call that is translated to a vector operation.
        /// </summary>
        public bool IsOwner(string name) => name is "Math" or "MathF";
    }
}
