namespace CincoVertice.MyTools.Ui.Help.Services.Highlighting;

/// <summary>TypeScript and JavaScript: comments, strings and templates, numbers, keywords, calls.</summary>
public sealed class TypeScriptCodeHighlighter() : RegexCodeHighlighter(
    @"(?<comment>//.*|/\*[\s\S]*?(\*/|\z))"
    + @"|(?<text>`([^`\\]|\\[\s\S])*`?|""([^""\\\n]|\\.)*""?|'([^'\\\n]|\\.)*'?)"
    + @"|(?<number>\b0[xXbBoO][0-9a-fA-F_]+n?\b|\b\d[\d_]*(\.\d+)?([eE][+-]?\d+)?n?\b)"
    + @"|(?<word>\b[A-Za-z_$][\w$]*\b)",
    [
        "abstract", "any", "as", "async", "await", "bigint", "boolean", "break", "case", "catch", "class", "const",
        "constructor", "continue", "debugger", "declare", "default", "delete", "do", "else", "enum", "export",
        "extends", "false", "finally", "for", "from", "function", "get", "if", "implements", "import", "in", "infer",
        "instanceof", "interface", "is", "keyof", "let", "module", "namespace", "never", "new", "null", "number",
        "object", "of", "private", "protected", "public", "readonly", "return", "satisfies", "set", "static",
        "string", "super", "switch", "symbol", "this", "throw", "true", "try", "type", "typeof", "undefined",
        "unknown", "var", "void", "while", "with", "yield",
    ]);
