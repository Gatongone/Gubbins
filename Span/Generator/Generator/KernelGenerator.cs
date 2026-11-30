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
/// kernel declares and runs the body over the whole of the range, and an overload that takes the same columns as
/// arrays and spreads the range over the worker pool.
/// </summary>
/// <remarks>
/// The kernel itself is ordinary C#, so this projection is a loop around a call to it. Keeping it generated rather
/// than hand written is what makes the kernel the single declaration of the work: the same body drives the span
/// projection here and, when the entity and device packages are referenced, theirs as well.
/// <para>
/// Two things are emitted on top of the plain loop, both of them only when they cannot change the result. A body
/// that is a single elementwise assignment is also emitted as a vector expression over <see cref="System.Numerics.Vector{T}"/>,
/// with the kernel itself running the elements the vectors do not cover. And the array overload hands the range to
/// <c>Gubbins.Span.ParallelRange</c>, because an array is contiguous memory every worker can reach; a span cannot
/// cross a thread boundary, so the span overload stays on the calling thread.
/// </para>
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
        var seen = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);

        foreach (var candidate in receiver.Candidates)
        {
            var method = candidate.Method;
            if (!seen.Add(method)) continue;

            var location = method.Locations.FirstOrDefault() ?? Location.None;
            if (!TryValidate(method, spans, location, context, out var kernel)) continue;

            var owner = method.ContainingType;
            if (!files.TryGetValue(owner, out var projection))
            {
                projection = new Projection();
                AppendHeader(projection.Source, owner, out var indent, out var closings);
                projection.Indent = indent;
                projection.Closings = closings;
                files.Add(owner, projection);
            }

            AppendProjection(projection, kernel, spans, candidate.Vector);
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
        IMethodSymbol method,
        SpanTypes spans,
        Location location,
        GeneratorExecutionContext context,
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

                columns.Add(new Column(parameter, SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, spans.Writable)));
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

    private static void AppendProjection(Projection projection, Kernel kernel, SpanTypes spans, VectorPlan? plan)
    {
        var builder = projection.Source;
        var indent = projection.Indent;

        AppendSpanProjection(builder, indent, kernel, spans, plan);

        if (plan is not null && TryGetChunkState(kernel, out var state))
        {
            AppendArrayProjection(builder, indent, kernel, state);
        }
    }

    private static void AppendSpanProjection(StringBuilder builder, string indent, Kernel kernel, SpanTypes spans, VectorPlan? plan)
    {
        var method = kernel.Method;
        var body = indent + "    ";

        builder.AppendLine(indent + "/// <summary>");
        builder.AppendLine(indent + "/// Runs <c>" + method.Name + "</c> over the whole of every span it takes.");
        builder.AppendLine(indent + "/// </summary>");
        builder.AppendLine(indent + "/// <remarks>");
        builder.AppendLine(indent + "/// A body that is a single elementwise assignment also runs one <see cref=\"global::System.Numerics.Vector{T}\"/>");
        builder.AppendLine(indent + "/// at a time, and <c>" + method.Name + "</c> itself runs the elements the vectors do not cover, so the");
        builder.AppendLine(indent + "/// result is the one the kernel defines. That block is emitted only for a target that has the");
        builder.AppendLine(indent + "/// vector load and store, so a projection never depends on a primitive the target lacks.");
        builder.AppendLine(indent + "/// </remarks>");
        AppendColumnParameterDocs(builder, indent, kernel, "The elements of the column.");

        builder.AppendLine(indent + AccessibilityKeyword(method) + "static void " + method.Name + "(" + string.Join(", ", Declarations(kernel, spans)) + ")");
        builder.AppendLine(indent + "{");
        builder.AppendLine(body + "var length = " + Length(kernel, ".Length") + ";");

        if (plan is null)
        {
            builder.AppendLine(body + "for (var index = 0; index < length; index++)");
            builder.AppendLine(body + "{");
            builder.AppendLine(body + "    " + method.Name + "(" + string.Join(", ", CallArguments(kernel, "index")) + ");");
            builder.AppendLine(body + "}");
            builder.AppendLine(indent + "}");
            builder.AppendLine();
            return;
        }

        builder.AppendLine(body + "var __index = 0;");
        builder.AppendLine();
        builder.AppendLine(body + "#if NET8_0_OR_GREATER");
        builder.AppendLine(body + "if (global::Gubbins.Span.SpanVectors.Accelerated)");
        builder.AppendLine(body + "{");
        builder.AppendLine(body + "    var __width = global::System.Numerics.Vector<" + plan.Element + ">.Count;");
        builder.AppendLine(body + "    var __end = length - length % __width;");
        builder.AppendLine();
        builder.AppendLine(body + "    for (; __index < __end; __index += __width)");
        builder.AppendLine(body + "    {");
        builder.AppendLine(body + "        global::System.Numerics.Vector.StoreUnsafe(");
        builder.AppendLine(body + "            " + plan.Expression + ",");
        builder.AppendLine(body + "            ref global::System.Runtime.InteropServices.MemoryMarshal.GetReference(" + plan.Target + "),");
        builder.AppendLine(body + "            (nuint)__index);");
        builder.AppendLine(body + "    }");
        builder.AppendLine(body + "}");
        builder.AppendLine(body + "#endif");
        builder.AppendLine();
        builder.AppendLine(body + "for (; __index < length; __index++)");
        builder.AppendLine(body + "{");
        builder.AppendLine(body + "    " + method.Name + "(" + string.Join(", ", CallArguments(kernel, "__index")) + ");");
        builder.AppendLine(body + "}");
        builder.AppendLine(indent + "}");
        builder.AppendLine();
    }

    private static void AppendArrayProjection(StringBuilder builder, string indent, Kernel kernel, ChunkState state)
    {
        var method = kernel.Method;
        var body = indent + "    ";

        builder.AppendLine(indent + "/// <summary>");
        builder.AppendLine(indent + "/// Runs <c>" + method.Name + "</c> over the whole of every array it takes, spreading a long range over");
        builder.AppendLine(indent + "/// the worker pool and leaving a short one on the calling thread.");
        builder.AppendLine(indent + "/// </summary>");
        builder.AppendLine(indent + "/// <remarks>");
        builder.AppendLine(indent + "/// This overload takes arrays rather than spans because a span is confined to the thread that made it.");
        builder.AppendLine(indent + "/// A chunk runs the span projection over its slice, so a chunk is vectorized the same way the whole");
        builder.AppendLine(indent + "/// range is; that is only the same work because this overload is emitted for a body that reads and");
        builder.AppendLine(indent + "/// writes the element at the index and nothing else.");
        builder.AppendLine(indent + "/// </remarks>");
        AppendColumnParameterDocs(builder, indent, kernel, "The elements of the column.");

        builder.AppendLine(indent + AccessibilityKeyword(method) + "static void " + method.Name + "(" + string.Join(", ", state.Parameters) + ")");
        builder.AppendLine(indent + "{");
        builder.AppendLine(body + "var length = " + Length(kernel, ".Length") + ";");
        builder.AppendLine();
        builder.AppendLine(body + "if (length >= global::Gubbins.Span.ParallelRange.CHUNKING_THRESHOLD)");
        builder.AppendLine(body + "{");
        builder.AppendLine(body + "    global::Gubbins.Span.ParallelRange.For(");
        builder.AppendLine(body + "        length,");
        builder.AppendLine(body + "        global::Gubbins.Span.ParallelRange.WorkersForBytes((long)length * " + Footprint(kernel) + "),");
        builder.AppendLine(body + "        new " + state.Name + "(" + string.Join(", ", state.Arguments) + "),");
        builder.AppendLine(body + "        static (start, count, state) =>");
        builder.AppendLine(body + "        {");
        builder.AppendLine(body + "            " + method.Name + "(" + string.Join(", ", SliceArguments(kernel)) + ");");
        builder.AppendLine(body + "        });");
        builder.AppendLine();
        builder.AppendLine(body + "    return;");
        builder.AppendLine(body + "}");
        builder.AppendLine();
        builder.AppendLine(body + method.Name + "(" + string.Join(", ", WholeArguments(kernel)) + ");");
        builder.AppendLine(indent + "}");
        builder.AppendLine();

        builder.AppendLine(indent + "private readonly struct " + state.Name);
        builder.AppendLine(indent + "{");
        foreach (var declaration in state.Fields)
        {
            builder.AppendLine(indent + "    public readonly " + declaration.Type + " " + declaration.Name + ";");
        }

        builder.AppendLine();
        builder.AppendLine(indent + "    public " + state.Name + "(" + string.Join(", ", state.Parameters) + ")");
        builder.AppendLine(indent + "    {");
        foreach (var declaration in state.Fields)
        {
            builder.AppendLine(indent + "        this." + declaration.Name + " = " + declaration.Name + ";");
        }

        builder.AppendLine(indent + "    }");
        builder.AppendLine(indent + "}");
        builder.AppendLine();
    }

    /// <summary>
    /// The arguments a chunk passes to the span projection: its slice of every column, and the values it shares
    /// with the other chunks.
    /// </summary>
    private static IEnumerable<string> SliceArguments(Kernel kernel)
    {
        foreach (var column in kernel.Columns)
        {
            yield return "global::System.MemoryExtensions.AsSpan(state." + column.Parameter.Name + ", start, count)";
        }

        foreach (var extra in kernel.Extras)
        {
            yield return ExtraArgument(extra, "state.");
        }
    }

    /// <summary>
    /// The arguments the range is handed to the span projection with when it is short enough to stay on the
    /// calling thread.
    /// </summary>
    private static IEnumerable<string> WholeArguments(Kernel kernel)
    {
        foreach (var column in kernel.Columns)
        {
            yield return "global::System.MemoryExtensions.AsSpan(" + column.Parameter.Name + ")";
        }

        foreach (var extra in kernel.Extras)
        {
            yield return ExtraArgument(extra, string.Empty);
        }
    }

    private static string ExtraArgument(IParameterSymbol extra, string prefix)
    {
        var modifier = extra.RefKind == RefKind.In ? "in " : extra.RefKind == RefKind.Ref ? "ref " : string.Empty;
        return modifier + prefix + extra.Name;
    }

    /// <summary>
    /// The bytes one element of every column costs, which is what decides how many workers are worth waking: an
    /// elementwise projection moves its whole working set on every pass, so its split has to follow the memory it
    /// touches rather than the number of elements.
    /// </summary>
    private static string Footprint(Kernel kernel)
    {
        var sizes = new List<string>();
        foreach (var column in kernel.Columns)
        {
            var element = column.Parameter.Type is INamedTypeSymbol named && named.TypeArguments.Length == 1
                ? Element(named)
                : "byte";

            sizes.Add("global::Gubbins.Unsafe.Native.GetStackSize<" + element + ">()");
        }

        return sizes.Count == 1 ? sizes[0] : "(" + string.Join(" + ", sizes) + ")";
    }

    private static void AppendColumnParameterDocs(StringBuilder builder, string indent, Kernel kernel, string columnDoc)
    {
        foreach (var column in kernel.Columns)
        {
            builder.AppendLine(indent + "/// <param name=\"" + column.Parameter.Name + "\">" + columnDoc + "</param>");
        }

        foreach (var extra in kernel.Extras)
        {
            builder.AppendLine(indent + "/// <param name=\"" + extra.Name + "\">The value every element is computed with.</param>");
        }
    }

    private static IEnumerable<string> CallArguments(Kernel kernel, string index, string prefix = "")
    {
        yield return index;

        foreach (var column in kernel.Columns)
        {
            yield return prefix + column.Parameter.Name;
        }

        foreach (var extra in kernel.Extras)
        {
            var modifier = extra.RefKind == RefKind.In ? "in " : extra.RefKind == RefKind.Ref ? "ref " : string.Empty;
            yield return modifier + prefix + extra.Name;
        }
    }

    private static IEnumerable<string> Declarations(Kernel kernel, SpanTypes spans)
    {
        foreach (var column in kernel.Columns)
        {
            yield return Declaration(column.Parameter, spans);
        }

        foreach (var extra in kernel.Extras)
        {
            yield return Declaration(extra, spans);
        }
    }

    private static string Length(Kernel kernel, string suffix)
    {
        var expression = kernel.Columns[0].Parameter.Name + suffix;
        for (var index = 1; index < kernel.Columns.Count; index++)
        {
            var next = kernel.Columns[index].Parameter.Name + suffix;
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
            return SpanName(named, spans) + "<" + Element(named) + "> " + parameter.Name;
        }

        var type = parameter.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var prefix = parameter.RefKind == RefKind.In ? "in " : parameter.RefKind == RefKind.Ref ? "ref " : string.Empty;
        return prefix + type + " " + parameter.Name;
    }

    private static string SpanName(INamedTypeSymbol named, SpanTypes spans)
        => SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, spans.Writable)
            ? "global::System.Span"
            : "global::System.ReadOnlySpan";

    private static string Element(INamedTypeSymbol named) => named.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    private static string AccessibilityKeyword(IMethodSymbol method) => method.DeclaredAccessibility switch
    {
        Accessibility.Public => "public ",
        Accessibility.Internal => "internal ",
        Accessibility.Protected => "protected ",
        Accessibility.ProtectedOrInternal => "protected internal ",
        Accessibility.ProtectedAndInternal => "private protected ",
        _ => "private "
    };

    /// <summary>
    /// Works out the array overload of a kernel: the parameter list, the state the chunks share, and the fields
    /// that state is made of. A kernel is spread over the pool only when every value it takes can live in that
    /// state, which rules out a by-reference value and a value that may not be stored on another thread.
    /// </summary>
    private static bool TryGetChunkState(Kernel kernel, out ChunkState state)
    {
        state = default;
        var parameters = new List<string>();
        var arguments = new List<string>();
        var fields = new List<ChunkField>();

        foreach (var column in kernel.Columns)
        {
            if (column.Parameter.Type is not INamedTypeSymbol named || named.TypeArguments.Length != 1) return false;

            var element = Element(named);
            parameters.Add(element + "[] " + column.Parameter.Name);
            arguments.Add(column.Parameter.Name);
            fields.Add(new ChunkField(element + "[]", column.Parameter.Name));
        }

        foreach (var extra in kernel.Extras)
        {
            if (extra.RefKind == RefKind.Ref) return false;
            if (extra.Type.IsRefLikeType) return false;
            if (extra.Type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer) return false;

            var type = extra.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            parameters.Add(type + " " + extra.Name);
            arguments.Add(extra.Name);
            fields.Add(new ChunkField(type, extra.Name));
        }

        state = new ChunkState(
            "__" + kernel.Method.Name + "_" + StableSuffix(kernel.Method) + "Chunks",
            parameters,
            arguments,
            fields);

        return true;
    }

    /// <summary>
    /// A deterministic suffix derived from the kernel signature, so two overloads of the same name do not emit the
    /// same type.
    /// </summary>
    private static string StableSuffix(IMethodSymbol method)
    {
        var signature = new StringBuilder(method.Name);
        foreach (var parameter in method.Parameters)
        {
            signature.Append('|');
            signature.Append(parameter.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
        }

        const uint OFFSET_BASIS = 2166136261;
        const uint PRIME = 16777619;

        var hash = OFFSET_BASIS;
        foreach (var character in signature.ToString())
        {
            hash = (hash ^ character) * PRIME;
        }

        return hash.ToString("x8");
    }

    private sealed class Projection
    {
        public readonly StringBuilder Source = new();

        public string Indent { get; set; } = string.Empty;

        public int Closings { get; set; }
    }

    private readonly struct Column
    {
        public Column(IParameterSymbol parameter, bool writable)
        {
            Parameter = parameter;
            Writable = writable;
        }

        public IParameterSymbol Parameter { get; }

        public bool Writable { get; }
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

    private readonly struct ChunkField
    {
        public ChunkField(string type, string name)
        {
            Type = type;
            Name = name;
        }

        public string Type { get; }

        public string Name { get; }
    }

    private readonly struct ChunkState
    {
        public ChunkState(string name, List<string> parameters, List<string> arguments, List<ChunkField> fields)
        {
            Name = name;
            Parameters = parameters;
            Arguments = arguments;
            Fields = fields;
        }

        public string Name { get; }

        public List<string> Parameters { get; }

        public List<string> Arguments { get; }

        public List<ChunkField> Fields { get; }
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
        public List<KernelCandidate> Candidates { get; } = new();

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
                Candidates.Add(new KernelCandidate(method, VectorAnalysis.Analyze(declaration, context.SemanticModel)));
            }
        }
    }

    private sealed class KernelCandidate
    {
        public KernelCandidate(IMethodSymbol method, VectorPlan? vector)
        {
            Method = method;
            Vector = vector;
        }

        public IMethodSymbol Method { get; }

        public VectorPlan? Vector { get; }
    }
}