using System.Reflection;

namespace Gubbins.Graphic.Artifacts;

/// <summary>
/// The build step that turns the kernels a program declares into the artifacts the backends load.
/// </summary>
/// <remarks>
/// <para>
/// The source generator translated every kernel while the program compiled and left the artifact of each backend in a
/// constant of the assembly. This tool reads those constants from the assembly without running it and writes them beside
/// the program, so the runtime only reads files and the build needs nothing installed.
/// </para>
/// <para>
/// The assembly is read with a metadata context rather than loaded: the program being built is not one this tool can
/// execute, and a kernel artifact must not depend on the program being runnable here.
/// </para>
/// </remarks>
internal static class Program
{
    /// <summary>
    /// The switch that names the assembly the kernels were compiled into.
    /// </summary>
    private const string ASSEMBLY = "--assembly";

    /// <summary>
    /// The switch that names the directory the artifacts are written to.
    /// </summary>
    private const string OUTPUT = "--output";

    /// <summary>
    /// The type the generator puts the constants of every kernel in.
    /// </summary>
    private const string REGISTRY = "Gubbins.Graphic.Generated.__GubbinsKernels";

    /// <summary>
    /// One artifact, as the constant it is read from and the extension it is written with.
    /// </summary>
    private static readonly (string Constant, string Extension)[] ARTIFACTS =
    [
        ("Hlsl", ".hlsl"),
        ("Glsl", ".comp"),
        ("Metal", ".metal"),
        ("SpirV", ".spv"),
        ("Ptx", ".ptx")
    ];

    /// <summary>
    /// Reads the kernels of an assembly and writes their artifacts.
    /// </summary>
    /// <param name="arguments">The switches and their values.</param>
    /// <returns><see langword="0"/> when every kernel was written.</returns>
    private static int Main(string[] arguments)
    {
        string? assembly = null;
        string? output = null;

        for (var index = 0; index < arguments.Length; index++)
        {
            switch (arguments[index])
            {
                case ASSEMBLY when index + 1 < arguments.Length:
                    assembly = arguments[++index];
                    break;

                case OUTPUT when index + 1 < arguments.Length:
                    output = arguments[++index];
                    break;

                default:
                    return Usage($"'{arguments[index]}' is not a switch this tool knows.");
            }
        }

        if (assembly is null || output is null)
        {
            return Usage("An assembly and an output directory are required.");
        }

        if (!File.Exists(assembly))
        {
            Console.Error.WriteLine($"The assembly '{assembly}' was not found.");
            return 2;
        }

        var directory = Path.GetDirectoryName(Path.GetFullPath(assembly))!;
        var paths = new List<string> { Path.GetFullPath(assembly) };

        paths.AddRange(((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator));
        paths.AddRange(Directory.GetFiles(directory, "*.dll"));

        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths.Distinct(StringComparer.OrdinalIgnoreCase)));
        var image = context.LoadFromAssemblyPath(Path.GetFullPath(assembly));
        var registry = image.GetType(REGISTRY);

        if (registry is null)
        {
            Console.WriteLine("No kernel was declared by this assembly.");
            return 0;
        }

        Directory.CreateDirectory(output);

        // The directory is the build's own: an artifact a previous build wrote is deleted, so that one this build no
        // longer produces cannot be loaded in its place.
        foreach (var stale in Directory.GetFiles(output))
        {
            File.Delete(stale);
        }

        var failures = 0;

        foreach (var kernel in registry.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
        {
            var name = Constant(kernel, "Name");

            if (name is null)
            {
                failures++;
                continue;
            }

            foreach (var (constant, extension) in ARTIFACTS)
            {
                var artifact = Constant(kernel, constant);

                if (artifact is null)
                {
                    continue;
                }

                var path = Path.Combine(output, name + extension);

                if (extension == ".spv")
                {
                    File.WriteAllBytes(path, Convert.FromBase64String(artifact));
                }
                else if (artifact.Length > 0)
                {
                    File.WriteAllText(path, artifact);
                }
                else
                {
                    continue;
                }

                Console.WriteLine($"{name}: {Path.GetFileName(path)}");
            }
        }

        return failures == 0 ? 0 : 1;
    }

    /// <summary>
    /// Reads a constant of a generated kernel entry.
    /// </summary>
    /// <param name="kernel">The generated entry.</param>
    /// <param name="name">The name of the field.</param>
    /// <returns>The value, or <see langword="null"/> when the field is not there.</returns>
    private static string? Constant(Type kernel, string name)
        => kernel.GetField(name, BindingFlags.NonPublic | BindingFlags.Static)?.GetRawConstantValue() as string;

    /// <summary>
    /// Writes the command line and returns the code for a usage error.
    /// </summary>
    /// <param name="message">What was wrong.</param>
    /// <returns>The exit code.</returns>
    private static int Usage(string message)
    {
        Console.Error.WriteLine(message);
        Console.Error.WriteLine($"usage: {ASSEMBLY} <path> {OUTPUT} <directory>");

        return 2;
    }
}