namespace CincoVertice.MyTools.Ui.Help.Services.Highlighting;

/// <summary>
///     Bash and other shells, and curl commands: comments, strings, variables ($x, ${x}), the command at the start of
///     each, its options (-X, --header), keywords.
/// </summary>
public sealed class ShellCodeHighlighter() : RegexCodeHighlighter(
    @"(?<comment>(?<![^\s;])#.*)"
    + @"|(?<text>'[^']*'?|""([^""\\]|\\[\s\S])*""?)"
    + @"|(?<key>\$\{[^}\n]*\}?|\$[A-Za-z_]\w*|\$[0-9#?@*$!-])"
    + @"|(?<keyword>(?<![^\s])--?[A-Za-z][\w-]*)"
    + @"|(?<function>(?<=^[ \t]*|[|;&(][ \t]*|\b(sudo|then|do|else|time|exec|if|elif|while|until)[ \t]+)[A-Za-z_.\/][\w.\/-]*)"
    + @"|(?<number>(?<![\w.:\/-])\d+(?![\w.:\/-]))"
    + @"|(?<word>\b[A-Za-z_]\w*\b)",
    [
        "if", "then", "else", "elif", "fi", "for", "while", "until", "do", "done", "case", "esac", "in", "function",
        "return", "export", "local", "readonly", "declare", "select", "time", "break", "continue", "exit", "source",
        "alias", "unset", "shift", "sudo", "exec",
    ],
    callsAreFunctions: false);
