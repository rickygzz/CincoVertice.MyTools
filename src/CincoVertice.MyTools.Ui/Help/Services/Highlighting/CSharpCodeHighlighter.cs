namespace CincoVertice.MyTools.Ui.Help.Services.Highlighting;

/// <summary>C#: comments, strings of every kind (raw, verbatim, interpolated), characters, numbers, keywords, calls.</summary>
public sealed class CSharpCodeHighlighter() : RegexCodeHighlighter(
    @"(?<comment>//.*|/\*[\s\S]*?(\*/|\z))"
    + @"|(?<text>\$*""""""[\s\S]*?(""""""|\z)|(\$@|@\$|@)""([^""]|"""")*""?|\$?""([^""\\\n]|\\.)*""?|'([^'\\\n]|\\.)*'?)"
    + @"|(?<number>\b0[xXbB][0-9a-fA-F_]+[uUlL]*\b|\b\d[\d_]*(\.\d+)?([eE][+-]?\d+)?[fFdDmMuUlL]*\b)"
    + @"|(?<word>@?\b[A-Za-z_]\w*\b)",
    [
        "abstract", "as", "async", "await", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
        "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "dynamic", "else", "enum",
        "event", "explicit", "extern", "false", "file", "finally", "fixed", "float", "for", "foreach", "get", "goto",
        "if", "implicit", "in", "init", "int", "interface", "internal", "is", "lock", "long", "nameof", "namespace",
        "new", "nint", "not", "null", "object", "operator", "or", "and", "out", "override", "params", "partial",
        "private", "protected", "public", "readonly", "record", "ref", "required", "return", "sbyte", "sealed", "set",
        "short", "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try",
        "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "value", "var", "virtual", "void",
        "volatile", "when", "where", "while", "with", "yield",
    ]);
