namespace CincoVertice.MyTools.Ui.Help.Services.Highlighting;

/// <summary>
///     PowerShell, in any case: comments (# and &lt;# #&gt;), strings and here-strings, variables ($x, $env:PATH),
///     cmdlets (Verb-Noun), parameters and operators (-Path, -eq), numbers, keywords.
/// </summary>
public sealed class PowerShellCodeHighlighter() : RegexCodeHighlighter(
    @"(?<comment><#[\s\S]*?(#>|\z)|#.*)"
    + @"|(?<text>@""[\s\S]*?(^""@|\z)|@'[\s\S]*?(^'@|\z)|""([^""`]|`[\s\S]|"""")*""?|'([^']|'')*'?)"
    + @"|(?<key>\$\{[^}\n]*\}?|\$[\w:]+|\$[$?^_])"
    + @"|(?<function>(?<![\w-])[A-Za-z]+-[A-Za-z]\w*)"
    + @"|(?<keyword>(?<![\w-])-[A-Za-z]\w*)"
    + @"|(?<number>\b0x[0-9a-fA-F]+\b|\b\d+(\.\d+)?([kKmMgGtTpP][bB])?\b)"
    + @"|(?<word>\b[A-Za-z_]\w*\b)",
    [
        "begin", "break", "catch", "class", "continue", "data", "do", "dynamicparam", "else", "elseif", "end", "enum",
        "exit", "filter", "finally", "for", "foreach", "function", "if", "in", "param", "process", "return", "switch",
        "throw", "trap", "try", "until", "using", "while",
    ],
    ignoreCase: true,
    callsAreFunctions: false);
