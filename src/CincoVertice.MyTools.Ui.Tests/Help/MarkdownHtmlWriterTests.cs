using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Help.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Help;

public sealed class MarkdownHtmlWriterTests
{
    private static string BodyOf(string markdown, IReadOnlyDictionary<string, byte[]>? images = null)
    {
        string html = MarkdownHtmlWriter.Write(
            MarkdownParser.ParseKeepingBlankLines(markdown) with { Images = images },
            "Title");
        int start = html.IndexOf("<main>", StringComparison.Ordinal) + "<main>".Length;

        return html[start..html.IndexOf("</main>", StringComparison.Ordinal)].Trim();
    }

    [Fact]
    public void Page_IsWholeHtml_WithItsTitleEscaped()
    {
        // Act
        string html = MarkdownHtmlWriter.Write(MarkdownParser.Parse("text"), "Tea & <cakes>");

        // Assert
        Assert.StartsWith("<!DOCTYPE html>", html, StringComparison.Ordinal);
        Assert.Contains("<meta charset=\"utf-8\">", html, StringComparison.Ordinal);
        Assert.Contains("<title>Tea &amp; &lt;cakes&gt;</title>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Headings_HaveTheirLevel_AndAnchor()
    {
        // Act
        string body = BodyOf("# Weekend trip\n\n## Packing list");

        // Assert
        Assert.Contains("<h1 id=\"weekend-trip\">Weekend trip</h1>", body, StringComparison.Ordinal);
        Assert.Contains("<h2 id=\"packing-list\">Packing list</h2>", body, StringComparison.Ordinal);
    }

    [Fact]
    public void Inlines_AreStyled_AndTextEscaped()
    {
        // Act
        string body = BodyOf("**bold** *it* `a<b` ~~gone~~ ==marked== [map](https://example.com/?a=1&b=2)");

        // Assert
        Assert.Equal(
            "<p><strong>bold</strong> <em>it</em> <code>a&lt;b</code> <del>gone</del> <mark>marked</mark> "
            + "<a href=\"https://example.com/?a=1&amp;b=2\">map</a></p>",
            body);
    }

    [Fact]
    public void ScriptLinks_GoNowhere()
    {
        // Act
        string body = BodyOf("[click](javascript:alert(1)) [too](VBScript:x)");

        // Assert
        Assert.DoesNotContain("script:", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("<a href=\"#\">click</a>", body, StringComparison.Ordinal);
    }

    [Fact]
    public void Tasks_AreBoxes_AndOtherItemsKeepTheirMarker()
    {
        // Act
        string body = BodyOf("- [ ] tickets\n- [x] hotel\n- snacks\n1. first");

        // Assert
        Assert.Contains("<input type=\"checkbox\" disabled>tickets", body, StringComparison.Ordinal);
        Assert.Contains("<input type=\"checkbox\" disabled checked>hotel", body, StringComparison.Ordinal);
        Assert.Contains("<span class=\"marker\">•</span>snacks", body, StringComparison.Ordinal);
        Assert.Contains("<span class=\"marker\">1.</span>first", body, StringComparison.Ordinal);
    }

    [Fact]
    public void CodeBlocks_AreColored_InTheirLanguage()
    {
        // Act
        string body = BodyOf("```json\n{\"name\": 1}\n```");

        // Assert
        Assert.Contains("<pre><code class=\"language-json\">", body, StringComparison.Ordinal);
        Assert.Contains("<span class=\"number\">1</span>", body, StringComparison.Ordinal);
        string page = MarkdownHtmlWriter.Write(MarkdownParser.Parse("x"), "x");
        Assert.Contains(".number { color: #098658; }", page, StringComparison.Ordinal);
        Assert.Contains("&quot;name&quot;", body, StringComparison.Ordinal);
    }

    [Fact]
    public void Tables_HaveAHeader_AndTheirAlignment()
    {
        // Act
        string body = BodyOf("| Day | Cost |\n|:---|---:|\n| Sat | 20 |");

        // Assert
        Assert.Contains("<tr><th>Day</th><th style=\"text-align: right\">Cost</th></tr>", body, StringComparison.Ordinal);
        Assert.Contains("<tr><td>Sat</td><td style=\"text-align: right\">20</td></tr>", body, StringComparison.Ordinal);
    }

    [Fact]
    public void Quotes_AreBlockquotes()
    {
        // Act
        string body = BodyOf("> Bring a coat\n\nafter");

        // Assert
        Assert.StartsWith("<blockquote>\n<p>Bring a coat</p>\n</blockquote>", body.ReplaceLineEndings("\n"), StringComparison.Ordinal);
    }

    [Fact]
    public void Pictures_AreInside_AsDataLinks_OrLinkedWhenNotRead()
    {
        // Arrange
        Dictionary<string, byte[]> images = new() { ["a.jpg"] = [0xFF, 0xD8, 0xFF] };

        // Act
        string body = BodyOf("![coast](a.jpg) ![hills](b.png)", images);

        // Assert
        Assert.Contains("<img src=\"data:image/jpeg;base64,/9j/\" alt=\"coast\">", body, StringComparison.Ordinal);
        Assert.Contains("<img src=\"b.png\" alt=\"hills\">", body, StringComparison.Ordinal);
    }
}
