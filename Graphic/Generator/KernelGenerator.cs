using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Gubbins.Graphic.Kernels;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Gubbins.Graphic.Generator;

/// <summary>
/// Reads the methods marked <c>[GpuKernel]</c> and generates the typed entry point beside each of them, so that a kernel
/// is called the way any other method of the code base is.
/// </summary>
/// <remarks>
/// <para>
/// The generator is also the place the subset is checked: it translates every kernel while the program compiles, so a
/// construct the device cannot run is an error in the editor rather than a message from a build step that runs after it.
/// The translation is kept in the generated source as a constant, which the artifact build reads and hands to the
/// shading language compiler.
/// </para>
/// <para>
/// A kernel is declared in a partial type, because the entry point is a member of that type: <c>Motion.RunIntegrate(gpu,
/// source, target)</c> sits beside <c>Motion.Integrate</c>, which is the method it dispatches. Each kernel gets its own
/// entry point, named after it, so a type may declare several kernels over the same buffers.
/// </para>
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class KernelGenerator : IIncrementalGenerator
{
    /// <summary>
    /// The metadata name of the attribute that marks a kernel.
    /// </summary>
    private const string KERNEL_ATTRIBUTE = "Gubbins.Graphic.GpuKernelAttribute";

    /// <summary>
    /// The metadata name of the portable kernel attribute, which declares a body the central processor runs and that
    /// may also be translated for the device when it fits the subset.
    /// </summary>
    private const string PORTABLE_KERNEL_ATTRIBUTE = "Gubbins.Span.PassAttribute";

    /// <summary>
    /// The name of the file the generated source is added under.
    /// </summary>
    private const string HINT_NAME = "Gubbins.Kernels.g.cs";

    /// <summary>
    /// The descriptor of the error a kernel declared in a type that is not partial is reported with.
    /// </summary>
    private static readonly DiagnosticDescriptor NotPartial = new(
        "GUBBINS001",
        "A kernel is declared in a partial type",
        "The type '{0}' that declares the kernel '{1}' is not partial: the generated entry point is a member of it, so every type that holds the kernel is declared partial.",
        "Gubbins.Graphic",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    /// The descriptor of the error a kernel outside the subset is reported with.
    /// </summary>
    private static readonly DiagnosticDescriptor OutsideSubset = new(
        "GUBBINS002",
        "A kernel is inside the subset the device can run",
        "The kernel '{0}' cannot be translated: {1}",
        "Gubbins.Graphic",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    /// The descriptor of the error a kernel of a shape the generated entry point does not cover is reported with.
    /// </summary>
    private static readonly DiagnosticDescriptor UnsupportedShape = new(
        "GUBBINS003",
        "A kernel takes one read only buffer and one writable buffer",
        "The kernel '{0}' does not take exactly one ReadOnlySpan<T> and one Span<T>: {1}",
        "Gubbins.Graphic",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var declared = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                KERNEL_ATTRIBUTE,
                static (node, _) => node is MethodDeclarationSyntax,
                static (syntax, _) => new KernelCandidate((IMethodSymbol) syntax.TargetSymbol, true));

        // A portable kernel is one body the central processor always runs; a device projection is a bonus, so a shape
        // or a statement outside the subset is not an error here. It simply gets no entry point.
        var portable = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                PORTABLE_KERNEL_ATTRIBUTE,
                static (node, _) => node is MethodDeclarationSyntax,
                static (syntax, _) => new KernelCandidate((IMethodSymbol) syntax.TargetSymbol, false));

        var kernels = declared.Collect()
            .Combine(portable.Collect())
            .Select(static (pair, _) => Merge(pair.Left, pair.Right));

        context.RegisterSourceOutput(
            context.CompilationProvider.Combine(kernels),
            static (production, pair) => Emit(production, pair.Left, pair.Right));
    }

    /// <summary>
    /// Combines the two declarations of a kernel, keeping one candidate per method and preferring the one that asked
    /// for a device projection explicitly.
    /// </summary>
    /// <param name="declared">The kernels marked with the device attribute.</param>
    /// <param name="portable">The kernels marked with the portable attribute.</param>
    /// <returns>One candidate per method.</returns>
    private static ImmutableArray<KernelCandidate> Merge(ImmutableArray<KernelCandidate> declared, ImmutableArray<KernelCandidate> portable)
    {
        if (portable.IsDefaultOrEmpty)
        {
            return declared.IsDefault ? ImmutableArray<KernelCandidate>.Empty : declared;
        }

        var builder = ImmutableArray.CreateBuilder<KernelCandidate>(declared.Length + portable.Length);
        builder.AddRange(declared);

        foreach (var candidate in portable)
        {
            var alreadyDeclared = false;
            foreach (var existing in declared)
            {
                if (SymbolEqualityComparer.Default.Equals(existing.Method, candidate.Method))
                {
                    alreadyDeclared = true;
                    break;
                }
            }

            if (!alreadyDeclared)
            {
                builder.Add(candidate);
            }
        }

        return builder.ToImmutable();
    }

    /// <summary>
    /// One kernel the compilation declares, and whether it asked for a device projection explicitly.
    /// </summary>
    private readonly struct KernelCandidate
    {
        public KernelCandidate(IMethodSymbol method, bool strict)
        {
            Method = method;
            Strict = strict;
        }

        /// <summary>
        /// Gets the method that declares the kernel.
        /// </summary>
        public IMethodSymbol Method { get; }

        /// <summary>
        /// Gets whether a shape outside the subset is an error rather than a reason to skip the projection.
        /// </summary>
        public bool Strict { get; }
    }

    /// <summary>
    /// Generates the entry points of every kernel the compilation declares.
    /// </summary>
    /// <param name="context">The production context.</param>
    /// <param name="compilation">The compilation the kernels were resolved in.</param>
    /// <param name="kernels">The methods marked as kernels.</param>
    private static void Emit(SourceProductionContext context, Compilation compilation, ImmutableArray<KernelCandidate> kernels)
    {
        if (kernels.IsDefaultOrEmpty)
        {
            return;
        }

        var source = new StringBuilder();
        var registry = new StringBuilder();

        source.AppendLine("// <auto-generated/>");
        source.AppendLine("#nullable enable");

        registry.AppendLine("namespace Gubbins.Graphic.Generated");
        registry.AppendLine("{");
        registry.AppendLine("    internal static class __GubbinsKernels");
        registry.AppendLine("    {");

        var index = 0;

        foreach (var candidate in kernels.OrderBy(candidate => candidate.Method.ToDisplayString(), StringComparer.Ordinal))
        {
            var kernel = candidate.Method;

            if (!Validate(context, kernel, candidate.Strict))
            {
                continue;
            }

            if (!TryTranslate(context, compilation, kernel, candidate.Strict, out var program, out var threads))
            {
                continue;
            }

            var name = NameOf(kernel);

            WriteEntryPoint(source, kernel, name, threads);
            WriteRegistry(registry, index++, name, program, threads);
        }

        registry.AppendLine("    }");
        registry.AppendLine("}");

        source.Append(registry);

        context.AddSource(HINT_NAME, SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>
    /// Checks that the kernel is declared where an entry point can be generated and has the shape the generated call
    /// takes.
    /// </summary>
    /// <param name="context">The production context.</param>
    /// <param name="kernel">The kernel.</param>
    /// <returns><see langword="true"/> when the kernel can be generated.</returns>
    private static bool Validate(SourceProductionContext context, IMethodSymbol kernel, bool strict)
    {
        var location = kernel.Locations.FirstOrDefault();

        for (var type = kernel.ContainingType; type is not null; type = type.ContainingType)
        {
            if (!IsPartial(type))
            {
                if (strict) context.ReportDiagnostic(Diagnostic.Create(NotPartial, location, type.ToDisplayString(), kernel.Name));
                return false;
            }
        }

        if (kernel.ContainingType.TypeKind != TypeKind.Class || kernel.ContainingType.IsGenericType)
        {
            if (strict) context.ReportDiagnostic(Diagnostic.Create(
                UnsupportedShape,
                location,
                kernel.ToDisplayString(),
                "the type that declares it is a non generic class."));
            return false;
        }

        var buffers = kernel.Parameters.Where(parameter => parameter.Type is INamedTypeSymbol { Arity: 1 } named && (named.Name == "ReadOnlySpan" || named.Name == "Span")).ToList();

        // The entry point binds the buffers in the order the kernel declares them and the kernel writes the last one:
        // everything before it is read.
        if (buffers.Count == 0 || buffers[buffers.Count - 1].Type is not INamedTypeSymbol { Name: "Span" })
        {
            if (strict) context.ReportDiagnostic(Diagnostic.Create(
                UnsupportedShape,
                location,
                kernel.ToDisplayString(),
                "the entry point binds the buffers in the order the kernel declares them, so the writable Span<T> is the last buffer."));
            return false;
        }

        for (var index = 0; index < buffers.Count - 1; index++)
        {
            if (buffers[index].Type is not INamedTypeSymbol { Name: "ReadOnlySpan" })
            {
                if (strict) context.ReportDiagnostic(Diagnostic.Create(
                    UnsupportedShape,
                    location,
                    kernel.ToDisplayString(),
                    "every buffer before the writable one is read only, so only the last span is a Span<T>."));
                return false;
            }
        }

        // A kernel may also take one structure as a value, which the caller fills in and the entry point uploads for it.
        var values = kernel.Parameters.Where(parameter => !buffers.Contains(parameter) && parameter.Type.SpecialType != SpecialType.System_Int32).ToList();

        if (values.Count > 1 ||
            (values.Count == 1 &&
             (values[0].Type is not INamedTypeSymbol { TypeKind: TypeKind.Struct } ||
              values[0].RefKind is not (RefKind.None or RefKind.In) ||
              !SymbolEqualityComparer.Default.Equals(values[0], kernel.Parameters[kernel.Parameters.Length - 1]))))
        {
            if (strict) context.ReportDiagnostic(Diagnostic.Create(
                UnsupportedShape,
                location,
                kernel.ToDisplayString(),
                "the structure a kernel takes as one value is the last parameter, declared as [Component] and passed by value or in."));
            return false;
        }

        return true;
    }

    /// <summary>
    /// Translates one kernel, reporting the refusal the translator gave.
    /// </summary>
    /// <param name="context">The production context.</param>
    /// <param name="compilation">The compilation the kernel was resolved in.</param>
    /// <param name="kernel">The kernel.</param>
    /// <param name="program">When the method returns, the kernel as every backend reads it.</param>
    /// <param name="threads">When the method returns, the threads in a group.</param>
    /// <returns><see langword="true"/> when the kernel was translated.</returns>
    private static bool TryTranslate(SourceProductionContext context, Compilation compilation, IMethodSymbol kernel, bool strict, out KernelProgram program, out int threads)
    {
        program = null!;
        threads = 64;

        try
        {
            program = KernelTranspiler.Transpile(compilation, kernel);
            threads = KernelTranspiler.ThreadsPerGroup(kernel);
            return true;
        }
        catch (KernelTranslationException exception)
        {
            if (strict) context.ReportDiagnostic(Diagnostic.Create(OutsideSubset, kernel.Locations.FirstOrDefault(), kernel.ToDisplayString(), exception.Message));
            return false;
        }
    }

    /// <summary>
    /// Writes the entry point of one kernel into its type.
    /// </summary>
    /// <param name="source">The source being built.</param>
    /// <param name="kernel">The kernel.</param>
    /// <param name="name">The name the artifact is built under.</param>
    /// <param name="threads">The threads in a group.</param>
    private static void WriteEntryPoint(StringBuilder source, IMethodSymbol kernel, string name, int threads)
    {
        var declaredBuffers = kernel.Parameters.Where(IsBuffer).ToList();

        if (declaredBuffers.Count > 2)
        {
            WriteManyEntryPoint(source, kernel, name, threads, declaredBuffers);
            return;
        }
        var type = kernel.ContainingType;
        var declared = new List<INamedTypeSymbol>();

        for (var current = type; current is not null; current = current.ContainingType)
        {
            declared.Insert(0, current);
        }

        var indent = 0;

        if (!type.ContainingNamespace.IsGlobalNamespace)
        {
            source.AppendLine($"namespace {type.ContainingNamespace.ToDisplayString()}");
            source.AppendLine("{");
            indent = 4;
        }

        foreach (var current in declared)
        {
            source.AppendLine($"{new string(' ', indent)}{Modifiers(current)} partial {Kind(current)} {current.Name}");
            source.AppendLine($"{new string(' ', indent)}{{");
            indent += 4;
        }

        var padding = new string(' ', indent);
        var entry = kernel.Name;

        var sourceParameter = kernel.Parameters.First(parameter => parameter.Type is INamedTypeSymbol { Name: "ReadOnlySpan" });
        var targetParameter = kernel.Parameters.First(parameter => parameter.Type is INamedTypeSymbol { Name: "Span" });
        var sourceElement = ((INamedTypeSymbol) sourceParameter.Type).TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var targetElement = ((INamedTypeSymbol) targetParameter.Type).TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        // A kernel may read one type and write another, and the buffers entry point says so; the span one stages both
        // through blocks of one element type, so it is only written when the two agree.
        var element = sourceElement;
        var sameElement = sourceElement == targetElement;
        var literal = SymbolDisplay.FormatLiteral(name, true);
        var hasValue = kernel.Parameters.Any(parameter => !IsBuffer(parameter) && parameter.Type.SpecialType != SpecialType.System_Int32);

        var value = hasValue ? kernel.Parameters.First(parameter => !IsBuffer(parameter) && parameter.Type.SpecialType != SpecialType.System_Int32) : null;

        // A kernel that takes a structure can only be dispatched with one, so the entry points that would leave it out are
        // not written for it: the shader reads the structure as one value and has no other way to be given it.
        if (value is null)
        {
            WritePlainEntryPoints(source, sourceParameter, targetParameter, sourceElement, targetElement, sameElement, literal, threads, padding, entry);
        }
        else
        {
            WriteValueEntryPoints(source, kernel, value, sourceParameter, targetParameter, sourceElement, targetElement, sameElement, literal, threads, padding, entry);
        }

        for (var current = declared.Count - 1; current >= 0; current--)
        {
            indent -= 4;
            source.AppendLine($"{new string(' ', indent)}}}");
        }

        if (!type.ContainingNamespace.IsGlobalNamespace)
        {
            source.AppendLine("}");
        }
    }

    /// <summary>
    /// Writes the entry points of a kernel of one input and one output, over the buffers this layer owns and over the
    /// spans it stages through them.
    /// </summary>
    /// <param name="source">The source being built.</param>
    /// <param name="sourceParameter">The parameter the kernel reads.</param>
    /// <param name="targetParameter">The parameter the kernel writes.</param>
    /// <param name="element">The type of one element of the buffers.</param>
    /// <param name="literal">The kernel name, as a literal.</param>
    /// <param name="threads">The threads in a group.</param>
    /// <param name="padding">The indentation of the type the entry point is written into.</param>
    /// <param name="entry">The name of the kernel, which the entry point is named after.</param>
    private static void WritePlainEntryPoints(StringBuilder source, IParameterSymbol sourceParameter, IParameterSymbol targetParameter, string sourceElement, string targetElement, bool sameElement, string literal, int threads, string padding, string entry)
    {
        source.AppendLine();
        source.AppendLine($"{padding}/// <summary>");
        source.AppendLine($"{padding}/// Runs the kernel over the buffers this layer owns, and waits for it to finish.");
        source.AppendLine($"{padding}/// </summary>");
        source.AppendLine($"{padding}/// <param name=\"gpu\">The layer the kernel runs on.</param>");
        source.AppendLine($"{padding}/// <param name=\"{sourceParameter.Name}\">The buffer the kernel reads.</param>");
        source.AppendLine($"{padding}/// <param name=\"{targetParameter.Name}\">The buffer the kernel writes.</param>");
        source.AppendLine($"{padding}public static void Run{entry}(global::Gubbins.Graphic.Gpu gpu, global::Gubbins.Graphic.GpuBuffer<{sourceElement}> {sourceParameter.Name}, global::Gubbins.Graphic.GpuBuffer<{targetElement}> {targetParameter.Name})");
        source.AppendLine($"{padding}{{");
        source.AppendLine($"{padding}    if (gpu is null)");
        source.AppendLine($"{padding}    {{");
        source.AppendLine($"{padding}        throw new global::System.ArgumentNullException(nameof(gpu));");
        source.AppendLine($"{padding}    }}");
        source.AppendLine();
        source.AppendLine($"{padding}    gpu.LoadKernel({literal}, {threads}, {Shape(false)}).Run({sourceParameter.Name}, {targetParameter.Name});");
        source.AppendLine($"{padding}}}");
        if (!sameElement)
        {
            return;
        }

        source.AppendLine();
        source.AppendLine($"{padding}/// <summary>");
        source.AppendLine($"{padding}/// Runs the kernel over spans, staging them through the blocks of this kernel, and waits for it to finish.");
        source.AppendLine($"{padding}/// </summary>");
        source.AppendLine($"{padding}/// <param name=\"gpu\">The layer the kernel runs on.</param>");
        source.AppendLine($"{padding}/// <param name=\"{sourceParameter.Name}\">The values the kernel reads.</param>");
        source.AppendLine($"{padding}/// <param name=\"{targetParameter.Name}\">The span the kernel writes.</param>");
        source.AppendLine($"{padding}public static void Run{entry}(global::Gubbins.Graphic.Gpu gpu, global::System.ReadOnlySpan<{sourceElement}> {sourceParameter.Name}, global::System.Span<{targetElement}> {targetParameter.Name})");
        source.AppendLine($"{padding}{{");
        source.AppendLine($"{padding}    if (gpu is null)");
        source.AppendLine($"{padding}    {{");
        source.AppendLine($"{padding}        throw new global::System.ArgumentNullException(nameof(gpu));");
        source.AppendLine($"{padding}    }}");
        source.AppendLine();
        source.AppendLine($"{padding}    gpu.LoadKernel({literal}, {threads}, {Shape(false)}).Run<{sourceElement}>({sourceParameter.Name}, {targetParameter.Name});");
        source.AppendLine($"{padding}}}");
    }

    /// <summary>
    /// Writes the entry points of a kernel that also takes a structure as one value.
    /// </summary>
    /// <param name="source">The source being built.</param>
    /// <param name="kernel">The kernel.</param>
    /// <param name="value">The structure it takes.</param>
    /// <param name="sourceParameter">The parameter the kernel reads.</param>
    /// <param name="targetParameter">The parameter the kernel writes.</param>
    /// <param name="element">The type of one element of the buffers.</param>
    /// <param name="literal">The kernel name, as a literal.</param>
    /// <param name="threads">The threads in a group.</param>
    /// <param name="padding">The indentation of the type the entry point is written into.</param>
    /// <param name="entry">The name of the kernel, which the entry point is named after.</param>
    private static void WriteValueEntryPoints(StringBuilder source, IMethodSymbol kernel, IParameterSymbol value, IParameterSymbol sourceParameter, IParameterSymbol targetParameter, string sourceElement, string targetElement, bool sameElement, string literal, int threads, string padding, string entry)
    {
        var type = value.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var name = value.Name;

        source.AppendLine();
        source.AppendLine($"{padding}/// <summary>");
        source.AppendLine($"{padding}/// Runs the kernel over the buffers this layer owns and the structure it takes, and waits for it to finish.");
        source.AppendLine($"{padding}/// </summary>");
        source.AppendLine($"{padding}/// <param name=\"gpu\">The layer the kernel runs on.</param>");
        source.AppendLine($"{padding}/// <param name=\"{sourceParameter.Name}\">The buffer the kernel reads.</param>");
        source.AppendLine($"{padding}/// <param name=\"{targetParameter.Name}\">The buffer the kernel writes.</param>");
        source.AppendLine($"{padding}/// <param name=\"{name}\">The structure the kernel takes as one value.</param>");
        source.AppendLine($"{padding}public static void Run{entry}(global::Gubbins.Graphic.Gpu gpu, global::Gubbins.Graphic.GpuBuffer<{sourceElement}> {sourceParameter.Name}, global::Gubbins.Graphic.GpuBuffer<{targetElement}> {targetParameter.Name}, in {type} {name})");
        source.AppendLine($"{padding}{{");
        source.AppendLine($"{padding}    if (gpu is null)");
        source.AppendLine($"{padding}    {{");
        source.AppendLine($"{padding}        throw new global::System.ArgumentNullException(nameof(gpu));");
        source.AppendLine($"{padding}    }}");
        source.AppendLine();
        source.AppendLine($"{padding}    gpu.LoadKernel({literal}, {threads}, {Shape(true)}).Run({sourceParameter.Name}, {targetParameter.Name}, in {name});");
        source.AppendLine($"{padding}}}");
        source.AppendLine();
        if (!sameElement)
        {
            return;
        }

        source.AppendLine($"{padding}/// <summary>");
        source.AppendLine($"{padding}/// Runs the kernel over spans and the structure it takes, staging the buffers through this layer, and waits.");
        source.AppendLine($"{padding}/// </summary>");
        source.AppendLine($"{padding}/// <param name=\"gpu\">The layer the kernel runs on.</param>");
        source.AppendLine($"{padding}/// <param name=\"{sourceParameter.Name}\">The values the kernel reads.</param>");
        source.AppendLine($"{padding}/// <param name=\"{targetParameter.Name}\">The span the kernel writes.</param>");
        source.AppendLine($"{padding}/// <param name=\"{name}\">The structure the kernel takes as one value.</param>");
        source.AppendLine($"{padding}public static void Run{entry}(global::Gubbins.Graphic.Gpu gpu, global::System.ReadOnlySpan<{sourceElement}> {sourceParameter.Name}, global::System.Span<{targetElement}> {targetParameter.Name}, in {type} {name})");
        source.AppendLine($"{padding}{{");
        source.AppendLine($"{padding}    if (gpu is null)");
        source.AppendLine($"{padding}    {{");
        source.AppendLine($"{padding}        throw new global::System.ArgumentNullException(nameof(gpu));");
        source.AppendLine($"{padding}    }}");
        source.AppendLine();
        source.AppendLine($"{padding}    var kernel = gpu.LoadKernel({literal}, {threads}, {Shape(true)});");
        source.AppendLine($"{padding}    kernel.Run<{sourceElement}, {type}>({sourceParameter.Name}, {targetParameter.Name}, in {name});");
        source.AppendLine($"{padding}}}");
    }

    /// <summary>
    /// Reports whether a parameter of a kernel is one of its buffers.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns><see langword="true"/> when it is a span.</returns>
    private static bool IsBuffer(IParameterSymbol parameter)
        => parameter.Type is INamedTypeSymbol { Arity: 1 } named && (named.Name == "ReadOnlySpan" || named.Name == "Span");

    /// <summary>
    /// Writes the entry point of a kernel that declares more than the two buffers every backend binds.
    /// </summary>
    /// <param name="source">The source being built.</param>
    /// <param name="kernel">The kernel.</param>
    /// <param name="name">The name the artifact is built under.</param>
    /// <param name="threads">The threads in a group.</param>
    /// <param name="buffers">The buffers the kernel declares, in order, the writable one last.</param>
    private static void WriteManyEntryPoint(StringBuilder source, IMethodSymbol kernel, string name, int threads, List<IParameterSymbol> buffers)
    {
        var type = kernel.ContainingType;
        var declared = new List<INamedTypeSymbol>();

        for (var current = type; current is not null; current = current.ContainingType)
        {
            declared.Insert(0, current);
        }

        var indent = 0;

        if (!type.ContainingNamespace.IsGlobalNamespace)
        {
            source.AppendLine($"namespace {type.ContainingNamespace.ToDisplayString()}");
            source.AppendLine("{");
            indent = 4;
        }

        foreach (var current in declared)
        {
            source.AppendLine($"{new string(' ', indent)}{Modifiers(current)} partial {Kind(current)} {current.Name}");
            source.AppendLine($"{new string(' ', indent)}{{");
            indent += 4;
        }

        var padding = new string(' ', indent);
        var entry = kernel.Name;
        var literal = SymbolDisplay.FormatLiteral(name, true);
        var value = kernel.Parameters.FirstOrDefault(parameter => !IsBuffer(parameter) && parameter.Type.SpecialType != SpecialType.System_Int32);
        var shape = "new global::Gubbins.Graphic.KernelShape(" + buffers.Count + ", " + (value is null ? "false" : "true") + ")";

        var signature = new StringBuilder("global::Gubbins.Graphic.Gpu gpu");

        foreach (var buffer in buffers)
        {
            var element = ((INamedTypeSymbol) buffer.Type).TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            signature.Append(", global::Gubbins.Graphic.GpuBuffer<").Append(element).Append("> ").Append(buffer.Name);
        }

        if (value is not null)
        {
            signature.Append(", in ").Append(value.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)).Append(' ').Append(value.Name);
        }

        source.AppendLine();
        source.AppendLine($"{padding}/// <summary>");
        source.AppendLine($"{padding}/// Runs the kernel over the buffers it declares, in the order it declares them, and waits for it to finish.");
        source.AppendLine($"{padding}/// </summary>");
        source.AppendLine($"{padding}/// <param name=\"gpu\">The layer the kernel runs on.</param>");

        foreach (var buffer in buffers)
        {
            source.AppendLine($"{padding}/// <param name=\"{buffer.Name}\">One of the buffers the kernel binds.</param>");
        }

        if (value is not null)
        {
            source.AppendLine($"{padding}/// <param name=\"{value.Name}\">The value every element is computed with.</param>");
        }

        source.AppendLine($"{padding}public static void Run{entry}({signature})");
        source.AppendLine($"{padding}{{");
        source.AppendLine($"{padding}    if (gpu is null)");
        source.AppendLine($"{padding}    {{");
        source.AppendLine($"{padding}        throw new global::System.ArgumentNullException(nameof(gpu));");
        source.AppendLine($"{padding}    }}");
        source.AppendLine();

        // The array a dispatch binds is taken once for the kernel rather than on every call of the entry point, which is
        // what a frame calls; the blocks it holds are the kernel's own.
        var array = "__" + entry + "Buffers";
        var elementType = ((INamedTypeSymbol) buffers[0].Type).TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        for (var index = 0; index < buffers.Count; index++)
        {
            source.AppendLine($"{padding}    {array}[{index}] = {buffers[index].Name};");
        }

        var call = value is not null
            ? $"Run<{value.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}>({array}, in {value.Name})"
            : $"Run({array})";

        source.AppendLine($"{padding}    gpu.LoadKernel({literal}, {threads}, {shape}).{call};");
        source.AppendLine($"{padding}}}");
        source.AppendLine();
        source.AppendLine($"{padding}private static readonly global::Gubbins.Graphic.GpuBuffer[] {array} = new global::Gubbins.Graphic.GpuBuffer[{buffers.Count}];");

        for (var current = declared.Count - 1; current >= 0; current--)
        {
            indent -= 4;
            source.AppendLine($"{new string(' ', indent)}}}");
        }

        if (!type.ContainingNamespace.IsGlobalNamespace)
        {
            source.AppendLine("}");
        }
    }

    /// <summary>
    /// Writes the constants of one kernel into the registry the artifact build reads.
    /// </summary>
    /// <param name="registry">The registry being built.</param>
    /// <param name="index">The position of the kernel, which makes the type name unique.</param>
    /// <param name="name">The name the artifact is built under.</param>
    /// <param name="program">The kernel as every backend reads it.</param>
    /// <param name="threads">The threads in a group.</param>
    private static void WriteRegistry(StringBuilder registry, int index, string name, KernelProgram program, int threads)
    {
        registry.AppendLine($"        internal static class Kernel{index}");
        registry.AppendLine("        {");
        registry.AppendLine($"            internal const string Name = {SymbolDisplay.FormatLiteral(name, true)};");
        registry.AppendLine($"            internal const int Threads = {threads};");
        registry.AppendLine($"            internal const string Hlsl = {SymbolDisplay.FormatLiteral(new KernelHlsl().Emit(program), true)};");
        registry.AppendLine($"            internal const string Glsl = {SymbolDisplay.FormatLiteral(new KernelGlsl().Emit(program), true)};");
        registry.AppendLine($"            internal const string Metal = {SymbolDisplay.FormatLiteral(new KernelMetal().Emit(program), true)};");
        registry.AppendLine($"            internal const string Ptx = {SymbolDisplay.FormatLiteral(new KernelPtx().Emit(program), true)};");
        registry.AppendLine($"            internal const string SpirV = {SymbolDisplay.FormatLiteral(Convert.ToBase64String(new KernelSpirV().Emit(program)), true)};");
        registry.AppendLine("        }");
        registry.AppendLine();
    }

    /// <summary>
    /// Reads the name the artifact of a kernel is built under.
    /// </summary>
    /// <param name="kernel">The kernel.</param>
    /// <returns>The fully qualified type name and the method name, separated by dots.</returns>
    /// <summary>
    /// Writes the shape a kernel binds, so the backend builds the layout the shader reads.
    /// </summary>
    /// <param name="hasParameters">Whether the kernel takes a structure as one value.</param>
    /// <returns>The expression the entry point passes.</returns>
    private static string Shape(bool hasParameters)
        => "new global::Gubbins.Graphic.KernelShape(2, " + (hasParameters ? "true" : "false") + ")";

    private static string NameOf(IMethodSymbol kernel)
        => kernel.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", string.Empty) + "." + kernel.Name;

    /// <summary>
    /// Reports whether a type is declared partial.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when one of its declarations says so.</returns>
    private static bool IsPartial(INamedTypeSymbol type)
        => type.DeclaringSyntaxReferences.Any(reference =>
            reference.GetSyntax() is TypeDeclarationSyntax declaration &&
            declaration.Modifiers.Any(SyntaxKind.PartialKeyword));

    /// <summary>
    /// Writes the modifiers a partial declaration of a type has to repeat.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The modifiers.</returns>
    private static string Modifiers(INamedTypeSymbol type)
    {
        var modifiers = new StringBuilder(type.DeclaredAccessibility switch
        {
            Accessibility.Public => "public",
            Accessibility.Internal => "internal",
            Accessibility.Private => "private",
            Accessibility.Protected => "protected",
            Accessibility.ProtectedOrInternal => "protected internal",
            Accessibility.ProtectedAndInternal => "private protected",
            _ => "internal",
        });

        if (type.IsStatic)
        {
            modifiers.Append(" static");
        }
        else
        {
            if (type.IsAbstract)
            {
                modifiers.Append(" abstract");
            }

            if (type.IsSealed)
            {
                modifiers.Append(" sealed");
            }
        }

        return modifiers.ToString();
    }

    /// <summary>
    /// Writes the kind of a type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The keyword.</returns>
    private static string Kind(INamedTypeSymbol type)
        => type.TypeKind == TypeKind.Struct ? "struct" : "class";
}