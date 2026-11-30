using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Gubbins.Generator;

/// <summary>
/// Emits the span projection of every method marked with <c>[Kernel]</c>: an overload that takes the spans the
/// kernel declares and runs the body over the whole of the range.
/// </summary>
/// <remarks>
/// The kernel itself is ordinary C#, so this projection is a loop around a call to it. Keeping it generated rather
/// than hand written is what makes the kernel the single declaration of the work: the same body drives the span
/// projection here and, when the entity and device packages are referenced, theirs as well.
/// </remarks>
[Generator]
public sealed class KernelGenerator : ISourceGenerator
{
    private const string KERNEL_ATTRIBUTE_NAME = "KernelAttribute";
    private const string KERNEL_ATTRIBUTE_NAMESPACE = "Gubbins.Span";
    private const string FILE_SUFFIX = "Kernel.g.cs";

    private static readonly DiagnosticDescriptor NotStatic = new(
        id: "GUB3020",
        title: "A kernel is static",
        messageFormat: "The kernel '{0}' must be declared static",
        category: "Gubbins.Span",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor NotVoid = new(
        id: "GUB3021",
        title: "A kernel returns nothing",
        messageFormat: "The kernel '{0}' must return void",
        category: "Gubbins.Span",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ShapeInvalid = new(
        id: "GUB3022",
        title: "A kernel takes an index and at least one span",
        messageFormat: "The kernel '{0}' must take an int index first and at least one ReadOnlySpan<T> or Span<T> after it",
        category: "Gubbins.Span",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor NotPartial = new(
        id: "GUB3023",
        title: "The type that declares a kernel is partial",
        messageFormat: "The type '{0}' that declares the kernel '{1}' must be partial, because its span projection is emitted as a member of it",
        category: "Gubbins.Span",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor GenericNotSupported = new(
        id: "GUB3024",
        title: "A kernel is not generic",
        messageFormat: "The kernel '{0}' must not declare type parameters",
        category: "Gubbins.Span",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <inheritdoc/>
    public void Initialize(GeneratorInitializationContext context)
        => context.RegisterForSyntaxNotifications(() => new KernelReceiver());

    /// <inheritdoc/>
    public void Execute(GeneratorExecutionContext context)
    {
        if (context.SyntaxContextReceiver is not KernelReceiver receiver) return;

        var spans = new SpanTypes(
            context.Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1"),
            context.Compilation.GetTypeByMetadataName("System.Span`1"));

        if (spans.ReadOnly is null || spans.Writable is null) return;

        var files = new Dictionary<INamedTypeSymbol, Projection>(SymbolEqualityComparer.Default);

        foreach (var method in receiver.Methods.Distinct(SymbolEqualityComparer.Default).Cast<IMethodSymbol>())
        {
            var location = method.Locations.FirstOrDefault() ?? Location.None;
            if (!TryValidate(context, method, spans, location, out var kernel)) continue;

            var owner = method.ContainingType;
            if (!files.TryGetValue(owner, out var projection))
            {
                projection = new Projection();
                AppendHeader(projection.Source, owner, out var indent, out var closings);
                projection.Indent = indent;
                projection.Closings = closings;
                files.Add(owner, projection);
            }

            AppendProjection(projection, kernel, spans);
        }

        foreach (var file in files)
        {
            AppendFooter(file.Value);
            context.AddSource(HintName(file.Key) + "." + FILE_SUFFIX, file.Value.Source.ToString());
        }
    }

    private static string HintName(INamedTypeSymbol type)
    {
        var name = type.Name;
        for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType)
        {
            name = outer.Name + "." + name;
        }

        return name;
    }

    private static void AppendHeader(StringBuilder builder, INamedTypeSymbol type, out string indent, out int closings)
    {
        var chain = new List<INamedTypeSymbol>();
        for (var current = type; current is not null; current = current.ContainingType) chain.Insert(0, current);

        builder.AppendLine("// <auto-generated/>");
        indent = string.Empty;
        closings = 0;

        if (!type.ContainingNamespace.IsGlobalNamespace)
        {
            builder.AppendLine("namespace " + type.ContainingNamespace.ToDisplayString());
            builder.AppendLine("{");
            indent = "    ";
            closings++;
        }

        foreach (var current in chain)
        {
            var kind = current.TypeKind == TypeKind.Struct ? "struct" : current.IsRecord ? "record" : "class";
            var modifier = current.IsStatic ? "static partial " : "partial ";
            builder.AppendLine(indent + modifier + kind + " " + current.Name);
            builder.AppendLine(indent + "{");
            indent += "    ";
            closings++;
        }
    }

    private static void AppendFooter(Projection projection)
    {
        var builder = projection.Source;
        var indent = projection.Indent;
        for (var index = 0; index < projection.Closings; index++)
        {
            indent = indent.Substring(0, indent.Length - 4);
            builder.AppendLine(indent + "}");
        }
    }

    private static bool TryValidate(
        GeneratorExecutionContext context,
        IMethodSymbol method,
        SpanTypes spans,
        Location location,
        out Kernel kernel)
    {
        kernel = default;

        if (method.IsGenericMethod)
        {
            context.ReportDiagnostic(Diagnostic.Create(GenericNotSupported, location, method.Name));
            return false;
        }

        if (!method.IsStatic)
        {
            context.ReportDiagnostic(Diagnostic.Create(NotStatic, location, method.Name));
            return false;
        }

        if (!method.ReturnsVoid)
        {
            context.ReportDiagnostic(Diagnostic.Create(NotVoid, location, method.Name));
            return false;
        }

        var parameters = method.Parameters;
        if (parameters.Length < 2 || parameters[0].Type.SpecialType != SpecialType.System_Int32)
        {
            context.ReportDiagnostic(Diagnostic.Create(ShapeInvalid, location, method.Name));
            return false;
        }

        var columns = new List<Column>();
        var extras = new List<IParameterSymbol>();

        for (var index = 1; index < parameters.Length; index++)
        {
            var parameter = parameters[index];
            if (parameter.RefKind == RefKind.Out)
            {
                context.ReportDiagnostic(Diagnostic.Create(ShapeInvalid, location, method.Name));
                return false;
            }

            if (parameter.Type is INamedTypeSymbol named &&
                (SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, spans.ReadOnly) ||
                 SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, spans.Writable)))
            {
                if (named.TypeArguments.Length != 1)
                {
                    context.ReportDiagnostic(Diagnostic.Create(ShapeInvalid, location, method.Name));
                    return false;
                }

                columns.Add(new Column(parameter));
                continue;
            }

            extras.Add(parameter);
        }

        if (columns.Count == 0)
        {
            context.ReportDiagnostic(Diagnostic.Create(ShapeInvalid, location, method.Name));
            return false;
        }

        for (var type = method.ContainingType; type is not null; type = type.ContainingType)
        {
            if (!IsPartial(type))
            {
                context.ReportDiagnostic(Diagnostic.Create(NotPartial, location, type.ToDisplayString(), method.Name));
                return false;
            }
        }

        kernel = new Kernel(method, columns, extras);
        return true;
    }

    private static bool IsPartial(INamedTypeSymbol type)
        => type.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax())
            .OfType<TypeDeclarationSyntax>()
            .Any(declaration => declaration.Modifiers.Any(SyntaxKind.PartialKeyword));

    private static void AppendProjection(Projection projection, Kernel kernel, SpanTypes spans)
    {
        var builder = projection.Source;
        var indent = projection.Indent;
        var method = kernel.Method;

        builder.AppendLine(indent + "/// <summary>");
        builder.AppendLine(indent + "/// Runs <c>" + method.Name + "</c> over the whole of every span it takes, one element at a time.");
        builder.AppendLine(indent + "/// </summary>");
        foreach (var column in kernel.Columns)
        {
            builder.AppendLine(indent + "/// <param name=\"" + column.Parameter.Name + "\">The elements of the column.</param>");
        }

        foreach (var extra in kernel.Extras)
        {
            builder.AppendLine(indent + "/// <param name=\"" + extra.Name + "\">The value every element is computed with.</param>");
        }

        var declarations = new List<string>();
        foreach (var column in kernel.Columns)
        {
            declarations.Add(Declaration(column.Parameter, spans));
        }

        foreach (var extra in kernel.Extras)
        {
            declarations.Add(Declaration(extra, spans));
        }

        builder.AppendLine(indent + AccessibilityKeyword(method) + "static void " + method.Name + "(" + string.Join(", ", declarations) + ")");
        builder.AppendLine(indent + "{");

        var body = indent + "    ";
        builder.AppendLine(body + "var length = " + Length(kernel) + ";");
        builder.AppendLine(body + "for (var index = 0; index < length; index++)");
        builder.AppendLine(body + "{");

        var arguments = new List<string> { "index" };
        foreach (var column in kernel.Columns)
        {
            arguments.Add(column.Parameter.Name);
        }

        foreach (var extra in kernel.Extras)
        {
            var prefix = extra.RefKind == RefKind.In ? "in " : extra.RefKind == RefKind.Ref ? "ref " : string.Empty;
            arguments.Add(prefix + extra.Name);
        }

        builder.AppendLine(body + "    " + method.Name + "(" + string.Join(", ", arguments) + ");");
        builder.AppendLine(body + "}");
        builder.AppendLine(indent + "}");
        builder.AppendLine();
    }

    private static string Length(Kernel kernel)
    {
        var expression = kernel.Columns[0].Parameter.Name + ".Length";
        for (var index = 1; index < kernel.Columns.Count; index++)
        {
            var next = kernel.Columns[index].Parameter.Name + ".Length";
            expression = "global::System.Math.Min(" + expression + ", " + next + ")";
        }

        return expression;
    }

    private static string Declaration(IParameterSymbol parameter, SpanTypes spans)
    {
        if (parameter.Type is INamedTypeSymbol named &&
            (SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, spans.ReadOnly) ||
             SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, spans.Writable)))
        {
            var element = named.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var span = SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, spans.Writable)
                ? "global::System.Span"
                : "global::System.ReadOnlySpan";

            return span + "<" + element + "> " + parameter.Name;
        }

        var type = parameter.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var prefix = parameter.RefKind == RefKind.In ? "in " : parameter.RefKind == RefKind.Ref ? "ref " : string.Empty;
        return prefix + type + " " + parameter.Name;
    }

    private static string AccessibilityKeyword(IMethodSymbol method) => method.DeclaredAccessibility switch
    {
        Accessibility.Public => "public ",
        Accessibility.Internal => "internal ",
        Accessibility.Protected => "protected ",
        Accessibility.ProtectedOrInternal => "protected internal ",
        Accessibility.ProtectedAndInternal => "private protected ",
        _ => "private "
    };

    private sealed class Projection
    {
        public readonly StringBuilder Source = new();

        public string Indent { get; set; } = string.Empty;

        public int Closings { get; set; }
    }

    private readonly struct Column
    {
        public Column(IParameterSymbol parameter)
        {
            Parameter = parameter;
        }

        public IParameterSymbol Parameter { get; }
    }

    private readonly struct Kernel
    {
        public Kernel(IMethodSymbol method, List<Column> columns, List<IParameterSymbol> extras)
        {
            Method = method;
            Columns = columns;
            Extras = extras;
        }

        public IMethodSymbol Method { get; }

        public List<Column> Columns { get; }

        public List<IParameterSymbol> Extras { get; }
    }

    private readonly struct SpanTypes
    {
        public SpanTypes(INamedTypeSymbol? readOnly, INamedTypeSymbol? writable)
        {
            ReadOnly = readOnly;
            Writable = writable;
        }

        public INamedTypeSymbol? ReadOnly { get; }

        public INamedTypeSymbol? Writable { get; }
    }

    private sealed class KernelReceiver : ISyntaxContextReceiver
    {
        public List<IMethodSymbol> Methods { get; } = new();

        public void OnVisitSyntaxNode(GeneratorSyntaxContext context)
        {
            if (context.Node is not MethodDeclarationSyntax declaration) return;
            if (declaration.AttributeLists.Count == 0) return;

            if (context.SemanticModel.GetDeclaredSymbol(declaration) is not IMethodSymbol method) return;

            var hasKernel = method.GetAttributes().Any(attribute =>
                attribute.AttributeClass?.Name == KERNEL_ATTRIBUTE_NAME &&
                attribute.AttributeClass.ContainingNamespace.ToDisplayString() == KERNEL_ATTRIBUTE_NAMESPACE);

            if (hasKernel)
            {
                Methods.Add(method);
            }
        }
    }
}
