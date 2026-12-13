using CincoVertice.Common.Utils.Highlighting;

namespace CincoVertice.MyTools.Ui.Help.Services.Highlighting;

/// <summary>
///     The highlighter of a Markdown code block by the language named after its ``` (any case): JSON, C#, TypeScript
///     and JavaScript, shells and curl, PowerShell. Other languages, and none, show plain.
/// </summary>
public static class CodeBlockHighlighters
{
    private static readonly JsonCodeHighlighter Json = new();
    private static readonly CSharpCodeHighlighter CSharp = new();
    private static readonly TypeScriptCodeHighlighter TypeScript = new();
    private static readonly ShellCodeHighlighter Shell = new();
    private static readonly PowerShellCodeHighlighter PowerShell = new();

    /// <summary>The names each language goes by, as the guide lists them.</summary>
    public static IReadOnlyDictionary<string, ICodeHighlighter> ByName { get; } =
        new Dictionary<string, ICodeHighlighter>(StringComparer.OrdinalIgnoreCase)
        {
            ["json"] = Json,
            ["jsonc"] = Json,
            ["cs"] = CSharp,
            ["csharp"] = CSharp,
            ["c#"] = CSharp,
            ["ts"] = TypeScript,
            ["typescript"] = TypeScript,
            ["tsx"] = TypeScript,
            ["js"] = TypeScript,
            ["javascript"] = TypeScript,
            ["jsx"] = TypeScript,
            ["bash"] = Shell,
            ["sh"] = Shell,
            ["shell"] = Shell,
            ["zsh"] = Shell,
            ["curl"] = Shell,
            ["powershell"] = PowerShell,
            ["pwsh"] = PowerShell,
            ["ps1"] = PowerShell,
            ["ps"] = PowerShell,
        };

    /// <returns>Its highlighter; null for a language it doesn't know, which shows plain.</returns>
    public static ICodeHighlighter? For(string? language) =>
        language is not null && ByName.TryGetValue(language.Trim(), out ICodeHighlighter? highlighter)
            ? highlighter
            : null;
}
