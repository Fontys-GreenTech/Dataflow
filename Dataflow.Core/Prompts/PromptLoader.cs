using System.IO;
using System.Reflection;

namespace Dataflow.Core.Prompts;

public static class PromptLoader
{
    private static readonly Assembly Assembly = typeof(PromptLoader).Assembly;

    public static string Load(string fileName)
    {
        var resourceName = $"Prompts.{fileName}";

        using var stream = Assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException(
                $"Embedded resource '{resourceName}' not found. " +
                $"Available: {string.Join(", ", Assembly.GetManifestResourceNames())}");

        using var reader = new StreamReader(stream); // UTF-8 by default
        return reader.ReadToEnd();
    }
}
