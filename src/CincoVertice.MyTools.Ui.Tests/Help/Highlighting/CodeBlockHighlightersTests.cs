using CincoVertice.Common.Utils.Highlighting;
using CincoVertice.MyTools.Ui.Help.Services.Highlighting;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Help.Highlighting;

public sealed class CodeBlockHighlightersTests
{
    // Each span as its kind and the text it covers
    private static IReadOnlyList<string> Spans(string language, string code) =>
        [.. CodeBlockHighlighters.For(language)!.Find(code).Select(span => $"{span.Kind}:{code.Substring(span.Start, span.Length)}")];

    [Theory]
    [InlineData("json")]
    [InlineData("JSON")]
    [InlineData("c#")]
    [InlineData("csharp")]
    [InlineData("ts")]
    [InlineData("javascript")]
    [InlineData("bash")]
    [InlineData("curl")]
    [InlineData("powershell")]
    [InlineData("ps1")]
    public void KnownLanguages_HaveAHighlighter(string language)
    {
        // Act and Assert
        Assert.NotNull(CodeBlockHighlighters.For(language));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("text")]
    [InlineData("mermaid")]
    public void OtherLanguages_ShowPlain(string? language)
    {
        // Act and Assert
        Assert.Null(CodeBlockHighlighters.For(language));
    }

    [Fact]
    public void Json_NamesStringsNumbersAndWords()
    {
        // Act and Assert
        Assert.Equal(
            ["Key:\"name\"", "Text:\"Ann\"", "Key:\"age\"", "Number:-3.5e2", "Key:\"ok\"", "Keyword:true",
             "Keyword:null", "Comment:// note"],
            Spans("json", "{ \"name\": \"Ann\", \"age\": -3.5e2, \"ok\": true, \"x\": [null] } // note")
                .Where(span => span != "Key:\"x\""));
    }

    [Fact]
    public void CSharp_KeywordsStringsCommentsNumbersAndCalls()
    {
        // Act
        IReadOnlyList<string> spans = Spans(
            "cs",
            "// greet\npublic static void Main() { var s = $\"hi {name}\"; Console.WriteLine(s, 42, @\"c:\\x\"); }");

        // Assert
        Assert.Equal(
            ["Comment:// greet", "Keyword:public", "Keyword:static", "Keyword:void", "Function:Main", "Keyword:var",
             "Text:$\"hi {name}\"", "Function:WriteLine", "Number:42", "Text:@\"c:\\x\""],
            spans);
    }

    [Fact]
    public void CSharp_ABlockCommentOverLines_IsOne()
    {
        // Act and Assert
        Assert.Equal(["Comment:/* a\nb */", "Keyword:int"], Spans("csharp", "/* a\nb */ int"));
    }

    [Fact]
    public void TypeScript_TemplatesKeywordsAndCalls()
    {
        // Act and Assert
        Assert.Equal(
            ["Keyword:const", "Text:`id ${n}`", "Function:fetch", "Text:'/api'", "Keyword:await"],
            Spans("ts", "const t = `id ${n}`; fetch('/api'); await x;"));
    }

    [Fact]
    public void Curl_CommandOptionsStringsAndVariables()
    {
        // Act
        IReadOnlyList<string> spans = Spans(
            "curl",
            "curl -X POST \"$API/items\" \\\n  -H 'Content-Type: application/json' \\\n  --data '{}' # create");

        // Assert
        Assert.Equal(
            ["Function:curl", "Keyword:-X", "Text:\"$API/items\"", "Keyword:-H", "Text:'Content-Type: application/json'",
             "Keyword:--data", "Text:'{}'", "Comment:# create"],
            spans);
    }

    [Fact]
    public void Bash_KeywordsVariablesAndCommands()
    {
        // Act and Assert
        Assert.Equal(
            ["Keyword:if", "Function:test", "Key:$1", "Keyword:then", "Function:echo", "Key:${name}", "Keyword:fi"],
            Spans("bash", "if test $1; then echo ${name}; fi"));
    }

    [Fact]
    public void Bash_AHashInsideAWord_IsNoComment()
    {
        // Act and Assert
        Assert.DoesNotContain(Spans("bash", "echo a#b"), span => span.StartsWith("Comment", StringComparison.Ordinal));
    }

    [Fact]
    public void PowerShell_CmdletsParametersVariablesAndKeywordsInAnyCase()
    {
        // Act
        IReadOnlyList<string> spans = Spans(
            "powershell",
            "<# list #>\nForEach ($f in Get-ChildItem -Path $env:TEMP) { if ($f.Length -gt 1KB) { 'big' } }");

        // Assert
        Assert.Equal(
            ["Comment:<# list #>", "Keyword:ForEach", "Key:$f", "Keyword:in", "Function:Get-ChildItem",
             "Keyword:-Path", "Key:$env:TEMP", "Keyword:if", "Key:$f", "Keyword:-gt", "Number:1KB", "Text:'big'"],
            spans);
    }

    [Theory]
    [InlineData("json", "{ \"a\": \"unclosed")]
    [InlineData("cs", "var s = \"unclosed /* and")]
    [InlineData("ts", "const t = `unclosed ${")]
    [InlineData("bash", "echo \"unclosed ${x")]
    [InlineData("powershell", "@\"\nunclosed")]
    public void BrokenCode_NeverThrows_AndKeepsTheSpansInOrder(string language, string code)
    {
        // Act
        IReadOnlyList<CodeSpan> spans = CodeBlockHighlighters.For(language)!.Find(code);

        // Assert
        Assert.NotEmpty(spans);
        Assert.All(spans.Zip(spans.Skip(1)), pair => Assert.True(pair.First.Start + pair.First.Length <= pair.Second.Start));
    }
}
