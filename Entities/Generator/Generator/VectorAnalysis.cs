using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Gubbins.Generator;

/// <summary>
/// The vector form of a kernel body: the elementwise expression the entity projection can run a whole
/// <see cref="System.Numerics.Vector{T}"/> at a time over one segment.
/// </summary>
/// <remarks>
/// <para>
/// The expression carries a marker where each column is read, and the projection resolves it to a load of its own,
/// because the columns are locals of that method.
/// </para>
/// <para>
/// A component that holds one primitive field is walked as a vector of that primitive, because the segment of such a
/// component is the segment of its field: the projection casts the span and steps it like a float span. That is what
/// lets <c>distance[i] = new Distance { Value = ... }</c> run a vector at a time at all, which a span of the
/// component type could not.
/// </para>
/// </remarks>
internal sealed class VectorPlan
{
    private const char OPEN = '\u0001';
    private const char CLOSE = '\u0002';
    private const char VALUE_OPEN = '\u0003';
    private const char VALUE_CLOSE = '\u0004';
    private const char SPLAT_OPEN = '\u0005';
    private const char SPLAT_CLOSE = '\u0006';

    public VectorPlan(int target, string element, string lane, int columns, int extras, IReadOnlyList<string> splats, string expression)
    {
        Target = target;
        Element = element;
        Lane = lane;
        Columns = columns;
        Extras = extras;
        Splats = splats;
        Expression = expression;
    }

    /// <summary>
    /// The index of the writable column the vector is copied back into.
    /// </summary>
    public int Target { get; }

    /// <summary>
    /// The component type of the columns, as the projection spells it.
    /// </summary>
    public string Element { get; }

    /// <summary>
    /// The type one lane of the vector holds, which is <see cref="Element"/> unless the component is one field of a
    /// primitive, in which case it is that primitive.
    /// </summary>
    public string Lane { get; }

    /// <summary>
    /// The number of columns of the kernel, which is one more than the highest column the expression reads.
    /// </summary>
    public int Columns { get; }

    /// <summary>
    /// The expression, with a marker where each column is read.
    /// </summary>
    public string Expression { get; }

    /// <summary>
    /// The number of values the kernel is given, which is the highest value the expression names, one more.
    /// </summary>
    public int Extras { get; }

    /// <summary>
    /// The operands that do not change from one element to the next, as the scalar expression each is built from.
    /// </summary>
    /// <remarks>
    /// The projection makes one vector of each of these before the loop and reads it inside. Broadcasting a value that
    /// is the same for every element is the point of it, and leaving that inside the loop asks the compiler to prove
    /// what the source already states.
    /// </remarks>
    public IReadOnlyList<string> Splats { get; }

    /// <summary>
    /// Whether the expression reads <paramref name="column"/>, which is what decides whether the projection has to name
    /// the span it steps over at all.
    /// </summary>
    /// <param name="column">The column index.</param>
    public bool Reads(int column) => Expression.Contains(Marker(column));

    /// <summary>
    /// Resolves every marker in the expression: a column to a load of it, a value to the way the projection reaches
    /// it, which is the parameter itself outside a chunk and the state inside one.
    /// </summary>
    /// <param name="load">Produces the load of one column.</param>
    /// <param name="value">Produces the value at one position.</param>
    /// <returns>The expression to emit.</returns>
    public string Emit(Func<int, string> load, Func<int, string> value)
    {
        var expression = Expression;

        for (var index = 0; index < Columns; index++)
        {
            expression = expression.Replace(Marker(index), load(index));
        }

        for (var index = 0; index < Extras; index++)
        {
            expression = expression.Replace(ValueMarker(index), value(index));
        }

        for (var index = 0; index < Splats.Count; index++)
        {
            expression = expression.Replace(SplatMarker(index), "__splat" + index);
        }

        return expression;
    }

    /// <summary>
    /// The text that stands for a column until it is resolved.
    /// </summary>
    /// <param name="index">The column index.</param>
    public static string Marker(int index) => OPEN + index.ToString() + CLOSE;

    /// <summary>
    /// The text that stands for a value until it is resolved.
    /// </summary>
    /// <param name="index">The value index.</param>
    public static string ValueMarker(int index) => VALUE_OPEN + index.ToString() + VALUE_CLOSE;

    /// <summary>
    /// The text that stands for a hoisted operand until the projection names it.
    /// </summary>
    /// <param name="index">The operand index.</param>
    public static string SplatMarker(int index) => SPLAT_OPEN + index.ToString() + SPLAT_CLOSE;
}

/// <summary>
/// Recognises the kernel bodies the entity projection can run a vector at a time: one assignment to one element of a
/// column, built only out of column reads, values, numeric literals and the operations a
/// <see cref="System.Numerics.Vector{T}"/> supports.
/// </summary>
/// <remarks>
/// <para>
/// Two shapes are recognized. A column of a primitive takes the primitive: <c>value[i] = value[i] * 2</c>. A column of
/// a component that holds a single primitive field takes that field, written either through the field or through a
/// constructor: <c>distance[i].Value += step</c> and <c>distance[i] = new Distance { Value = ... }</c> are the same
/// work, and both step a vector of the field's type.
/// </para>
/// <para>
/// The recognition is deliberately narrow. Anything it does not understand leaves the projection running the kernel
/// one element at a time, which is always correct, so a body only needs to be simple enough to be translated, never
/// rewritten to fit.
/// </para>
/// </remarks>
internal static class VectorAnalysis
{
    private const string VECTOR = "global::System.Numerics.Vector";

    public static VectorPlan? Analyze(MethodDeclarationSyntax declaration, SemanticModel model)
    {
        if (model.GetDeclaredSymbol(declaration) is not IMethodSymbol method) return null;
        if (Assignment(declaration) is not { } assignment) return null;
        if (Target(assignment.Left) is not { } target) return null;
        if (target.Expression is not IdentifierNameSyntax targetName) return null;

        var parameters = new Dictionary<string, IParameterSymbol>(StringComparer.Ordinal);
        foreach (var parameter in method.Parameters)
        {
            parameters[parameter.Name] = parameter;
        }

        if (!parameters.TryGetValue(targetName.Identifier.Text, out var targetParameter)) return null;
        if (targetParameter.RefKind != RefKind.None) return null;
        if (!IsWritable(targetParameter.Type)) return null;
        if (ElementType(targetParameter) is not { } element) return null;
        if (BackingOf(element) is not { } backing) return null;
        if (assignment.Left is MemberAccessExpressionSyntax written && written.Name.Identifier.Text != backing.Field) return null;

        var columns = Columns(method);
        if (!columns.TryGetValue(targetParameter.Name, out var targetIndex)) return null;

        var values = Values(method);
        var context = new Context(method, model, backing.Lane, parameters, columns, values, backing.Field, new List<string>());
        var division = false;
        string? body;

        if (assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
        {
            if (Value(assignment, backing) is not { } value) return null;

            body = Translate(value, context, ref division);
        }
        else
        {
            body = Translate(assignment, context, ref division);
        }

        if (body is null) return null;
        if (division && !IsReal(backing.Lane)) return null;

        return new VectorPlan(
            targetIndex,
            element.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            backing.Lane.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            columns.Count,
            values.Count,
            context.Splats,
            body);
    }

    /// <summary>
    /// The element the assignment writes: the element access itself, or the field of the component it names.
    /// </summary>
    /// <param name="left">The left side of the assignment.</param>
    private static ElementAccessExpressionSyntax? Target(ExpressionSyntax left) => left switch
    {
        ElementAccessExpressionSyntax access => access,
        MemberAccessExpressionSyntax member when member.Expression is ElementAccessExpressionSyntax access => access,
        _ => null
    };

    /// <summary>
    /// The expression the assignment writes, with the constructor of a component reduced to the expression its single
    /// field is initialized with.
    /// </summary>
    /// <param name="assignment">The assignment.</param>
    /// <param name="backing">The lane and field of the component.</param>
    private static ExpressionSyntax? Value(AssignmentExpressionSyntax assignment, Backing backing)
    {
        if (assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && assignment.Right is ObjectCreationExpressionSyntax creation)
        {
            if (creation.ArgumentList is { } arguments && arguments.Arguments.Count != 0) return null;
            if (creation.Initializer is not { } initializer) return null;
            if (initializer.Expressions.Count != 1) return null;
            if (initializer.Expressions[0] is not AssignmentExpressionSyntax field) return null;
            if (!field.IsKind(SyntaxKind.SimpleAssignmentExpression)) return null;
            if (field.Left is not IdentifierNameSyntax name || name.Identifier.Text != backing.Field) return null;

            return field.Right;
        }

        return assignment.Right;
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
            // A compound assignment states its operation in its own kind and keeps only the operand on its right, so
            // `value[i] *= factor` is read as the `value[i] * factor` it means rather than as `factor`.
            case AssignmentExpressionSyntax assignment when Compound(assignment.Kind()) is { } compound:
                {
                    if (compound == "/") division = true;

                    var left = Translate(assignment.Left, context, ref division);
                    var right = Translate(assignment.Right, context, ref division);
                    return left is null || right is null ? null : "(" + left + " " + compound + " " + right + ")";
                }

            case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.NumericLiteralExpression):
                return context.Splat(literal.Token.Text);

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

            case InvocationExpressionSyntax invocation:
                return Invoke(invocation, context, ref division);

            default:
                if (context.IsRead(node, out var column)) return VectorPlan.Marker(column);
                if (context.IsValue(node, out var value)) return context.Splat(value);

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

        return name == "Sqrt"
            ? context.IsReal ? VECTOR + ".SquareRoot(" + argument + ")" : null
            : VECTOR + ".Abs(" + argument + ")";
    }

    private static string? Operator(SyntaxKind kind) => kind switch
    {
        SyntaxKind.AddExpression => "+",
        SyntaxKind.SubtractExpression => "-",
        SyntaxKind.MultiplyExpression => "*",
        SyntaxKind.DivideExpression => "/",
        _ => null
    };

    /// <summary>
    /// The operation a compound assignment applies, as the operator that spells it.
    /// </summary>
    /// <param name="kind">The kind of the assignment.</param>
    private static string? Compound(SyntaxKind kind) => kind switch
    {
        SyntaxKind.AddAssignmentExpression => "+",
        SyntaxKind.SubtractAssignmentExpression => "-",
        SyntaxKind.MultiplyAssignmentExpression => "*",
        SyntaxKind.DivideAssignmentExpression => "/",
        _ => null
    };

    /// <summary>
    /// The type a column of <paramref name="element"/> steps over, and the field of the component that holds it.
    /// </summary>
    /// <param name="element">The component type of a column.</param>
    private static Backing? BackingOf(ITypeSymbol element)
    {
        if (IsVectorElement(element)) return new Backing(element, null);
        if (element is not INamedTypeSymbol named || named.TypeKind != TypeKind.Struct) return null;
        if (named.IsRefLikeType) return null;
        if (HasExplicitLayout(named)) return null;

        // A component says what it can be stepped as, in the two ways this library has always read it: SpanAs names one
        // member of a value type, SpanTo states that the whole component is one value of it. A component that declares
        // neither is bridged nowhere else in the library either, so it stays scalar here rather than being guessed at.
        foreach (var attribute in named.GetAttributes())
        {
            if (attribute.AttributeClass is not { } declaration) continue;
            if (declaration.ContainingNamespace.ToDisplayString() != "Gubbins.Span") continue;
            if (declaration.Name != "SpanAsAttribute") continue;

            var value = Bridged(attribute);
            if (value is null) continue;
            if (!IsVectorElement(value)) continue;

            var members = named.GetMembers()
                .OfType<IFieldSymbol>()
                .Where(field => !field.IsStatic && !field.IsImplicitlyDeclared && SymbolEqualityComparer.Default.Equals(field.Type, value))
                .ToArray();

            if (members.Length != 1) continue;

            return new Backing(value, members[0].Name);
        }

        // A SpanTo component is one whole value, so its lanes are the value's fields and a kernel writes them together:
        // no single lane is an expression the body reads, and `position[i].X` over a component per element is a stride a
        // vector cannot express. Such a component keeps the scalar path, which is always correct.
        return null;
    }

    /// <summary>
    /// The value type a bridge attribute declares, which is the type argument of the first operation interface it names.
    /// </summary>
    /// <param name="attribute">The bridge attribute.</param>
    private static ITypeSymbol? Bridged(AttributeData attribute)
    {
        if (attribute.ConstructorArguments.Length == 0) return null;

        var argument = attribute.ConstructorArguments[0];

        if (argument.Kind == TypedConstantKind.Array)
        {
            if (argument.Values.Length == 0) return null;

            argument = argument.Values[0];
        }

        if (argument.Value is not INamedTypeSymbol operation) return null;
        if (operation.TypeArguments.Length == 0) return null;

        return operation.TypeArguments[0];
    }

    private static bool HasExplicitLayout(INamedTypeSymbol type)
        => type.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.ToDisplayString() == "System.Runtime.InteropServices.StructLayoutAttribute" &&
            attribute.ConstructorArguments.Length > 0 &&
            attribute.ConstructorArguments[0].Value is int kind &&
            kind != 0);

    private static bool IsWritable(ITypeSymbol type) => type is INamedTypeSymbol named && named.OriginalDefinition.ToDisplayString() == "System.Span<T>";

    private static INamedTypeSymbol? ElementType(IParameterSymbol parameter) => parameter.Type is INamedTypeSymbol named ? ElementType(named) : null;

    private static INamedTypeSymbol? ElementType(INamedTypeSymbol named)
    {
        if (named.TypeArguments.Length != 1) return null;

        var definition = named.OriginalDefinition.ToDisplayString();
        if (definition != "System.Span<T>" && definition != "System.ReadOnlySpan<T>") return null;

        return named.TypeArguments[0] as INamedTypeSymbol;
    }

    /// <summary>
    /// The span parameters of the kernel by name, in the order the projection declares a segment of each.
    /// </summary>
    private static Dictionary<string, int> Columns(IMethodSymbol method)
    {
        var columns = new Dictionary<string, int>(StringComparer.Ordinal);

        for (var index = 1; index < method.Parameters.Length; index++)
        {
            var parameter = method.Parameters[index];
            if (parameter.Type is INamedTypeSymbol named && ElementType(named) is not null)
            {
                columns[parameter.Name] = index - 1;
            }
        }

        return columns;
    }

    /// <summary>
    /// The values the kernel is given by name, in the order the projection takes them.
    /// </summary>
    /// <param name="method">The kernel.</param>
    private static Dictionary<string, int> Values(IMethodSymbol method)
    {
        var values = new Dictionary<string, int>(StringComparer.Ordinal);
        var position = 0;

        for (var index = 1; index < method.Parameters.Length; index++)
        {
            var parameter = method.Parameters[index];
            if (parameter.Type is INamedTypeSymbol named && ElementType(named) is not null) continue;

            values[parameter.Name] = position++;
        }

        return values;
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

    /// <summary>
    /// The type a column steps over, and the field of the component it names when the component is one primitive.
    /// </summary>
    private readonly struct Backing
    {
        public Backing(ITypeSymbol lane, string? field)
        {
            Lane = lane;
            Field = field;
        }

        public ITypeSymbol Lane { get; }

        public string? Field { get; }
    }

    private sealed class Context
    {
        private readonly IMethodSymbol m_Method;
        private readonly SemanticModel m_Model;
        private readonly ITypeSymbol m_Lane;
        private readonly Dictionary<string, IParameterSymbol> m_Parameters;
        private readonly Dictionary<string, int> m_Columns;
        private readonly Dictionary<string, int> m_Values;
        private readonly string? m_Field;
        private readonly List<string> m_Splats;

        public Context(
            IMethodSymbol method,
            SemanticModel model,
            ITypeSymbol lane,
            Dictionary<string, IParameterSymbol> parameters,
            Dictionary<string, int> columns,
            Dictionary<string, int> values,
            string? field,
            List<string> splats)
        {
            m_Method = method;
            m_Model = model;
            m_Lane = lane;
            m_Parameters = parameters;
            m_Columns = columns;
            m_Values = values;
            m_Field = field;
            m_Splats = splats;

            Lane = lane.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            IsReal = lane.SpecialType is SpecialType.System_Single or SpecialType.System_Double;
        }

        public string Lane { get; }

        public bool IsReal { get; }

        /// <summary>
        /// The operands that do not change per element, one entry per distinct scalar expression.
        /// </summary>
        public IReadOnlyList<string> Splats => m_Splats;

        /// <summary>
        /// Records an operand that does not change per element and answers with the marker the expression refers to it
        /// by, so a value used twice is broadcast once.
        /// </summary>
        /// <param name="text">The scalar expression, with a marker where a value of the kernel stands.</param>
        public string Splat(string text)
        {
            for (var index = 0; index < m_Splats.Count; index++)
            {
                if (m_Splats[index] == text) return VectorPlan.SplatMarker(index);
            }

            m_Splats.Add(text);
            return VectorPlan.SplatMarker(m_Splats.Count - 1);
        }

        /// <summary>
        /// Whether the expression holds one lane of the columns once it is converted where it stands.
        /// </summary>
        /// <param name="node">The node to read.</param>
        public bool IsElement(ExpressionSyntax node)
        {
            var info = m_Model.GetTypeInfo(node);
            var type = info.ConvertedType ?? info.Type;

            return type is not null && SymbolEqualityComparer.Default.Equals(type, m_Lane);
        }

        /// <summary>
        /// Whether the node reads one element of a column, and which column it is.
        /// </summary>
        /// <param name="node">The node to read.</param>
        /// <param name="column">The column the node reads.</param>
        public bool IsRead(ExpressionSyntax node, out int column)
        {
            column = -1;

            ElementAccessExpressionSyntax? access;
            string? field = null;

            switch (node)
            {
                case ElementAccessExpressionSyntax element:
                    access = element;
                    break;

                case MemberAccessExpressionSyntax member when member.Expression is ElementAccessExpressionSyntax element:
                    access = element;
                    field = member.Name.Identifier.Text;
                    break;

                default:
                    return false;
            }

            if (field != m_Field) return false;
            if (access.Expression is not IdentifierNameSyntax name) return false;
            if (access.ArgumentList.Arguments.Count != 1) return false;
            if (access.ArgumentList.Arguments[0].Expression is not IdentifierNameSyntax subscript) return false;
            if (m_Method.Parameters.Length == 0) return false;
            if (m_Method.Parameters[0].Name != subscript.Identifier.Text) return false;
            if (!m_Columns.TryGetValue(name.Identifier.Text, out var position)) return false;

            column = position;
            return true;
        }

        /// <summary>
        /// Whether the node is a value the kernel is given: a parameter of the lane type, or a field of one, and what
        /// the expression reaches it with.
        /// </summary>
        /// <param name="node">The node to read.</param>
        /// <param name="text">The expression to emit in its place.</param>
        public bool IsValue(ExpressionSyntax node, out string text)
        {
            text = string.Empty;

            if (node is IdentifierNameSyntax identifier)
            {
                if (!m_Parameters.TryGetValue(identifier.Identifier.Text, out var parameter)) return false;
                if (parameter.RefKind is RefKind.Ref or RefKind.Out) return false;
                if (!SymbolEqualityComparer.Default.Equals(parameter.Type, m_Lane)) return false;
                if (!m_Values.TryGetValue(identifier.Identifier.Text, out var position)) return false;

                text = VectorPlan.ValueMarker(position);
                return true;
            }

            if (node is MemberAccessExpressionSyntax member && member.Expression is IdentifierNameSyntax owner)
            {
                if (!m_Parameters.TryGetValue(owner.Identifier.Text, out var parameter)) return false;
                if (parameter.RefKind is RefKind.Ref or RefKind.Out) return false;
                if (!m_Values.TryGetValue(owner.Identifier.Text, out var position)) return false;

                text = VectorPlan.ValueMarker(position) + "." + member.Name;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Whether <paramref name="name"/> is the receiver of a call that is translated to a vector operation.
        /// </summary>
        /// <param name="name">The name of the receiver.</param>
        public bool IsOwner(string name) => name is "Math" or "MathF";
    }
}