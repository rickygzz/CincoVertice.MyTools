namespace CincoVertice.MyTools.Ui.Help.Services.Highlighting;

/// <summary>JSON, comments too (as in settings files): names, strings, numbers, true, false and null.</summary>
public sealed class JsonCodeHighlighter() : RegexCodeHighlighter(
    @"(?<comment>//.*|/\*[\s\S]*?(\*/|\z))"
    + @"|(?<key>""([^""\\\n]|\\.)*""(?=\s*:))"
    + @"|(?<text>""([^""\\\n]|\\.)*""?)"
    + @"|(?<number>-?\b\d+(\.\d+)?([eE][+-]?\d+)?\b)"
    + @"|(?<word>\b[A-Za-z_]\w*\b)",
    ["true", "false", "null"],
    callsAreFunctions: false);
