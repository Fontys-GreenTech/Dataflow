using System.Text.RegularExpressions;

namespace Dataflow.Core.Agents;

internal static partial class AgentReply
{
    /// <summary>Removes the markdown code fence some models put around their JSON, despite the prompt.</summary>
    public static string StripCodeFence(string content)
    {
        var match = CodeFence().Match(content);
        return match.Success ? match.Groups[1].Value : content;
    }

    [GeneratedRegex(@"^\s*```(?:json)?\s*(.*?)\s*```\s*$", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex CodeFence();
}
