using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

public sealed class NoteMarkdownTests
{
    // Each span as its kind and the text it covers
    private static IReadOnlyList<string> Spans(string text) =>
        [.. NoteMarkdown.Find(text).Select(span => $"{span.Kind}:{text.Substring(span.Start, span.Length)}")];

    [Theory]
    [InlineData("# One", "Markup:# ", "Heading1:One")]
    [InlineData("## Two", "Markup:## ", "Heading2:Two")]
    [InlineData("#### Four", "Markup:#### ", "Heading3:Four")]
    public void Headings(string text, params string[] expected)
    {
        // Act and Assert
        Assert.Equal(expected, Spans(text));
    }

    [Fact]
    public void HashWithoutASpace_IsNoHeading()
    {
        // Act and Assert
        Assert.Empty(Spans("#hashtag"));
    }

    [Fact]
    public void BoldItalicAndCode_TheirMarksFaint()
    {
        // Act
        IReadOnlyList<string> spans = Spans("a **b** *c* `d`");

        // Assert
        Assert.Equal(
            ["Markup:**", "Bold:b", "Markup:**", "Markup:*", "Italic:c", "Markup:*", "Code:`d`"],
            spans);
    }


    [Theory]
    [InlineData("a ~~b c~~", "Markup:~~", "Strikethrough:b c", "Markup:~~")]
    [InlineData("~done~", "Markup:~", "Strikethrough:done", "Markup:~")]
    [InlineData("a ==b== c", "Markup:==", "Highlight:b", "Markup:==")]
    public void CrossedOutAndMarked_TheirMarksFaint(string text, params string[] expected)
    {
        // Act and Assert
        Assert.Equal(expected, Spans(text));
    }

    [Theory]
    [InlineData("if a == b")]
    [InlineData("cd ~/notes and ~/images")]
    [InlineData("from ~5 to ~10 minutes")]
    [InlineData("~~ not ~~")]
    public void TildesAndEqualsSigns_NotAroundAWord_StayPlain(string text)
    {
        // Act and Assert
        Assert.Empty(Spans(text));
    }

    [Fact]
    public void ACodeBlock_OfALanguageItKnows_IsInItsColors_LineByLine()
    {
        // Act
        IReadOnlyList<string> spans = Spans("```json\n{ \"a\": 1,\n  \"b\": \"x\" }\n```\nafter **bold**");

        // Assert: the code between the colors is plain code, no span over a line break
        Assert.Equal(
            [
                "Code:```json", "CodePlain:{ ", "CodeKey:\"a\"", "CodePlain:: ", "CodeNumber:1", "CodePlain:,",
                "CodePlain:  ", "CodeKey:\"b\"", "CodePlain:: ", "CodeString:\"x\"", "CodePlain: }", "Code:```",
                "Markup:**", "Bold:bold", "Markup:**",
            ],
            spans);
    }

    [Fact]
    public void ACodeBlock_StillBeingTyped_IsColoredToTheEnd()
    {
        // Act and Assert
        Assert.Equal(
            ["Code:```powershell", "CodeFunction:Get-Date", "CodePlain: ", "CodeKeyword:-Format"],
            Spans("```powershell\nGet-Date -Format"));
    }

    [Fact]
    public void ACodeBlock_OfAnotherLanguage_IsPlainCode()
    {
        // Act and Assert
        Assert.Equal(["Code:```text", "Code:if x", "Code:```"], Spans("```text\nif x\n```"));
    }
    [Fact]
    public void NothingInsideCode_Counts()
    {
        // Act and Assert
        Assert.Equal(["Code:`**not bold**`"], Spans("`**not bold**`"));
    }

    [Fact]
    public void UnderscoresInsideAWord_AreNoItalic()
    {
        // Act and Assert
        Assert.Empty(Spans("snake_case_name"));
        Assert.Equal(["Markup:_", "Italic:yes", "Markup:_"], Spans("_yes_"));
    }

    [Fact]
    public void Links_AndBareAddresses()
    {
        // Act and Assert
        Assert.Equal(
            ["Markup:[", "Link:site", "Markup:](https://example.com)", "Link:https://example.com/a"],
            Spans("[site](https://example.com) or https://example.com/a."));
    }

    [Fact]
    public void ListsAndTasks_TheirIndentPlain()
    {
        // Act and Assert
        Assert.Equal(["ListMarker:- "], Spans("- one"));
        Assert.Equal(["ListMarker:1. "], Spans("1. one"));
        Assert.Equal(["ListMarker:- [x] "], Spans("  - [x] done"));
    }

    [Fact]
    public void RulesAndQuotes()
    {
        // Act and Assert
        Assert.Equal(["Markup:---"], Spans("---"));
        Assert.Equal(["Markup:* * *"], Spans("* * *"));
        Assert.Equal(["Markup:> ", "Quote:said"], Spans("> said"));
    }

    [Fact]
    public void FencedCode_ToTheSameMark_NothingInsideCounting()
    {
        // Arrange
        string text = "```\n# not a heading\n~~~\n```\n# heading";

        // Act
        IReadOnlyList<string> spans = Spans(text);

        // Assert
        Assert.Equal(
            ["Code:```", "Code:# not a heading", "Code:~~~", "Code:```", "Markup:# ", "Heading1:heading"],
            spans);
    }

    [Fact]
    public void SpansAreInOrder_AndNeverOverlap()
    {
        // Arrange
        string text = "# T **b**\n- [link](x) *i* `c` http://a.b\n> q **b**\n__u__";

        // Act
        IReadOnlyList<NoteSpanModel> spans = NoteMarkdown.Find(text);

        // Assert
        for (int i = 1; i < spans.Count; i++)
        {
            Assert.True(spans[i].Start >= spans[i - 1].Start + spans[i - 1].Length, $"Span {i} overlaps");
        }

        Assert.All(spans, span => Assert.True(span.Length > 0 && span.Start + span.Length <= text.Length));
    }
}
