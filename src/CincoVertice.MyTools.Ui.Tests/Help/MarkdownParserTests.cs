using System.Runtime.CompilerServices;
using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Help.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Help;

public class MarkdownParserTests
{
    [Fact]
    public void Headings_HaveTheirLevel_AndAnchorsAsGitHubMakesThem()
    {
        // Act
        MarkdownDocumentModel document = MarkdownParser.Parse(
            "# My Tools Guide\n\n## Start with `Windows`\n\n### Files (and updates)\n\n## Usage\n\n## Usage ##");

        // Assert
        Assert.Equal("My Tools Guide", document.Title);
        Assert.Equal([1, 2, 3, 2, 2], document.Blocks.Select(block => block.Level));
        Assert.Equal(
            ["my-tools-guide", "start-with-windows", "files-and-updates", "usage", "usage-1"],
            document.Blocks.Select(block => block.Anchor));
    }

    [Fact]
    public void AParagraph_IsItsLinesInOne_AndBreaksWhereALineEndsInTwoSpaces()
    {
        // Act
        MarkdownBlockModel block = Assert.Single(MarkdownParser.Parse("One\ntwo  \nthree").Blocks);

        // Assert
        Assert.Equal(MarkdownBlockKind.Paragraph, block.Kind);
        Assert.Equal("One two\nthree", block.PlainText);
    }

    [Fact]
    public void BlankLines_AreOneBreak_ButANotesPreviewKeepsEachPastTheFirst()
    {
        // Arrange
        const string Markdown = "\n\nOne\n\n\n\nTwo\n\n- a\n\n\n- b\n\n\n";

        // Act
        string[] standard = [.. MarkdownParser.Parse(Markdown).Blocks.Select(block => block.PlainText)];
        string[] kept = [.. MarkdownParser.ParseKeepingBlankLines(Markdown).Blocks.Select(block => block.PlainText)];

        // Assert
        Assert.Equal(["One", "Two", "a", "b"], standard);
        Assert.Equal(["One", " ", " ", "Two", "a", " ", "b"], kept);
    }

    [Fact]
    public void AnUnderlinedLine_IsAHeading()
    {
        // Act
        IReadOnlyList<MarkdownBlockModel> blocks = MarkdownParser.Parse("Title\n=====\n\nPart\n---").Blocks;

        // Assert
        Assert.Equal([(1, "Title"), (2, "Part")], blocks.Select(block => (block.Level, block.PlainText)));
        Assert.All(blocks, block => Assert.Equal(MarkdownBlockKind.Heading, block.Kind));
    }

    [Fact]
    public void Lists_InsideLists_HaveTheirDepth_AndBulletsOrNumbers()
    {
        // Act
        IReadOnlyList<MarkdownBlockModel> blocks = MarkdownParser.Parse(
            "- One\n  - Inside\n    more of it\n- Two\n\n1. First\n2) Second").Blocks;

        // Assert
        Assert.All(blocks, block => Assert.Equal(MarkdownBlockKind.ListItem, block.Kind));
        Assert.Equal(
            [
                (0, "•", "One"), (1, "◦", "Inside more of it"), (0, "•", "Two"), (0, "1.", "First"),
                (0, "2.", "Second"),
            ],
            blocks.Select(block => (block.Level, block.Marker, block.PlainText)));
    }

    [Fact]
    public void NumberedListsInsideNumberedOnes_CountInLetters_ThenRomanNumerals()
    {
        // Act
        IReadOnlyList<MarkdownBlockModel> blocks = MarkdownParser.Parse(
            "3. a\n   2. b\n      4. c\n         1. d\n- e\n  1. f").Blocks;

        // Assert
        Assert.Equal(["3.", "b.", "iv.", "1.", "•", "1."], blocks.Select(block => block.Marker));
    }

    [Theory]
    [InlineData("1", 1, "a")]
    [InlineData("26", 1, "z")]
    [InlineData("28", 1, "ab")]
    [InlineData("1994", 2, "mcmxciv")]
    [InlineData("4000", 2, "4000")]
    [InlineData("0", 1, "0")]
    [InlineData("07", 0, "07")]
    [InlineData("9", 3, "9")]
    public void ListNumbers_ByDepth(string number, int depth, string expected)
    {
        // Act and Assert
        Assert.Equal(expected, MarkdownListNumbers.Of(number, depth));
    }

    [Fact]
    public void AParagraphIndentedUnderAListItem_IsInIt_AndOneThatIsnt_EndsTheList()
    {
        // Act
        IReadOnlyList<MarkdownBlockModel> blocks = MarkdownParser.Parse(
            "1. Step\n\n   More about it.\n\n   ```\n   code\n   ```\n\nAfter.").Blocks;

        // Assert
        Assert.Equal(
            [
                (MarkdownBlockKind.ListItem, 0, "Step"),
                (MarkdownBlockKind.Paragraph, 1, "More about it."),
                (MarkdownBlockKind.CodeBlock, 1, "code"),
                (MarkdownBlockKind.Paragraph, 0, "After."),
            ],
            blocks.Select(block => (block.Kind, block.Level, block.PlainText)));
    }


    [Fact]
    public void CrossedOutAndMarked_AreStyles_AroundAWordOnly()
    {
        // Act
        IReadOnlyList<MarkdownInlineModel> pieces = MarkdownInlineParser.Parse(
            "~~old~~ ~one~ ==key **bold**== `~~code~~` a == b ~/x ~/y");

        // Assert
        Assert.Equal(
            [
                ("old", MarkdownInlineStyle.Strikethrough),
                (" ", MarkdownInlineStyle.None),
                ("one", MarkdownInlineStyle.Strikethrough),
                (" ", MarkdownInlineStyle.None),
                ("key ", MarkdownInlineStyle.Highlight),
                ("bold", MarkdownInlineStyle.Highlight | MarkdownInlineStyle.Bold),
                (" ", MarkdownInlineStyle.None),
                ("~~code~~", MarkdownInlineStyle.Code),
                (" a == b ~/x ~/y", MarkdownInlineStyle.None),
            ],
            pieces.Select(piece => (piece.Text, piece.Style)));
    }
    [Fact]
    public void ACodeBlock_KeepsItsLinesAsWritten_WithItsLanguage()
    {
        // Act
        MarkdownBlockModel block = Assert.Single(
            MarkdownParser.Parse("```mermaid\nflowchart TD\n    A --> B\n\n# not a heading\n```").Blocks);

        // Assert
        Assert.Equal(MarkdownBlockKind.CodeBlock, block.Kind);
        Assert.Equal("mermaid", block.Language);
        Assert.Equal("flowchart TD\n    A --> B\n\n# not a heading", block.PlainText);
        Assert.Equal(MarkdownInlineStyle.Code, Assert.Single(block.Inlines).Style);
    }

    [Fact]
    public void AnIndentedBlock_IsCode()
    {
        // Act
        IReadOnlyList<MarkdownBlockModel> blocks = MarkdownParser.Parse("Text.\n\n    x = 1\n      y\n\nMore.").Blocks;

        // Assert
        Assert.Equal(
            [
                (MarkdownBlockKind.Paragraph, "Text."),
                (MarkdownBlockKind.CodeBlock, "x = 1\n  y"),
                (MarkdownBlockKind.Paragraph, "More."),
            ],
            blocks.Select(block => (block.Kind, block.PlainText)));
    }

    [Fact]
    public void ATable_IsItsRowsOfCells_TheHeaderFirst()
    {
        // Act
        MarkdownBlockModel table = Assert.Single(MarkdownParser.Parse(
            "| Action | Shortcut |\n|---|:---:|\n| `Snip` | Ctrl+Alt+S |\n| `a \\| b` | **none** | extra |\n| short |")
            .Blocks);

        // Assert: every row as wide as the header
        Assert.Equal(MarkdownBlockKind.Table, table.Kind);
        Assert.Equal(
            [["Action", "Shortcut"], ["Snip", "Ctrl+Alt+S"], ["a | b", "none"], ["short", ""]],
            table.Rows!.Select(row => row.Select(cell => string.Concat(cell.Select(piece => piece.Text)))));
        Assert.Equal(MarkdownInlineStyle.Code, table.Rows![1][0][0].Style);
        Assert.Equal(MarkdownInlineStyle.Bold, table.Rows![2][1][0].Style);
    }

    [Fact]
    public void AQuote_HasBlocksOfAnyKind_AndRulesAreTheirOwn()
    {
        // Act
        IReadOnlyList<MarkdownBlockModel> blocks = MarkdownParser.Parse(
            "> Note:\n> read this\n>\n> - one\n> - two\n>\n> ```\n> code\n> ```\n\nAfter.\n\n---\n\n***").Blocks;

        // Assert
        Assert.Equal(
            [
                (MarkdownBlockKind.Paragraph, true, "Note: read this"),
                (MarkdownBlockKind.ListItem, true, "one"),
                (MarkdownBlockKind.ListItem, true, "two"),
                (MarkdownBlockKind.CodeBlock, true, "code"),
                (MarkdownBlockKind.Paragraph, false, "After."),
                (MarkdownBlockKind.Rule, false, ""),
                (MarkdownBlockKind.Rule, false, ""),
            ],
            blocks.Select(block => (block.Kind, block.IsQuoted, block.PlainText)));
    }

    [Fact]
    public void ReferenceLinks_GoWhereThePagesLinkListSays_AndTheListShowsNothing()
    {
        // Act: used before the list, by name, by label, alone; a name not in the list stays as written
        MarkdownDocumentModel document = MarkdownParser.Parse(
            "See [the hotkeys][keys], [Zones][], [zones] and [none].\n\n"
            + "[keys]: 02-hotkeys.md#how \"How\"\n[ZONES]: <13-window-zones.md>\n\n```\n[code]: not.md\n```");

        // Assert
        Assert.Equal(2, document.Blocks.Count);
        Assert.Equal(
            [
                ("See ", null),
                ("the hotkeys", "02-hotkeys.md#how"),
                (", ", null),
                ("Zones", "13-window-zones.md"),
                (", ", null),
                ("zones", "13-window-zones.md"),
                (" and [none].", null),
            ],
            document.Blocks[0].Inlines.Select(piece => (piece.Text, piece.Link)));
        Assert.Equal("[code]: not.md", document.Blocks[1].PlainText);
    }

    [Fact]
    public void TaskListItems_HaveABox_TickedWhenDone()
    {
        // Act
        IReadOnlyList<MarkdownBlockModel> blocks =
            MarkdownParser.Parse("- [ ] To do\n- [x] Done\n- [link](a.md)").Blocks;

        // Assert
        Assert.Equal(
            [("☐", "To do"), ("☑", "Done"), ("•", "link")],
            blocks.Select(block => (block.Marker, block.PlainText)));
    }

    [Fact]
    public void ATablesColumns_LineUpAsTheirDashesSay()
    {
        // Act
        MarkdownBlockModel table = Assert.Single(MarkdownParser.Parse("| a | b | c | d |\n|---|:---:|--:|:--|").Blocks);

        // Assert
        Assert.Equal(
            [MarkdownAlignment.Left, MarkdownAlignment.Center, MarkdownAlignment.Right, MarkdownAlignment.Left],
            table.Alignments);
    }

    [Fact]
    public void Inlines_HaveTheirStyles_AndLinks()
    {
        // Act
        IReadOnlyList<MarkdownInlineModel> inlines = MarkdownInlineParser.Parse(
            "Press **Ctrl+S** to *save*, see [the **hotkeys**](02-hotkeys.md#how) or `a*b*c`, ***both***.");

        // Assert
        Assert.Equal(
            [
                new MarkdownInlineModel("Press "),
                new MarkdownInlineModel("Ctrl+S", MarkdownInlineStyle.Bold),
                new MarkdownInlineModel(" to "),
                new MarkdownInlineModel("save", MarkdownInlineStyle.Italic),
                new MarkdownInlineModel(", see "),
                new MarkdownInlineModel("the ", Link: "02-hotkeys.md#how"),
                new MarkdownInlineModel("hotkeys", MarkdownInlineStyle.Bold, "02-hotkeys.md#how"),
                new MarkdownInlineModel(" or "),
                new MarkdownInlineModel("a*b*c", MarkdownInlineStyle.Code),
                new MarkdownInlineModel(", "),
                new MarkdownInlineModel("both", MarkdownInlineStyle.Bold | MarkdownInlineStyle.Italic),
                new MarkdownInlineModel("."),
            ],
            inlines);
    }

    [Theory]
    [InlineData("*a **b** c*", MarkdownInlineStyle.Italic)]
    [InlineData("**a *b* c**", MarkdownInlineStyle.Bold)]
    [InlineData("_a **b** c_", MarkdownInlineStyle.Italic)]
    public void Emphasis_InsideEmphasis_EndsAtItsOwnMarks(string markdown, MarkdownInlineStyle outer)
    {
        // Act
        IReadOnlyList<MarkdownInlineModel> inlines = MarkdownInlineParser.Parse(markdown);

        // Assert
        MarkdownInlineStyle both = MarkdownInlineStyle.Bold | MarkdownInlineStyle.Italic;
        Assert.Equal(
            [
                new MarkdownInlineModel("a ", outer),
                new MarkdownInlineModel("b", both),
                new MarkdownInlineModel(" c", outer),
            ],
            inlines);
    }

    [Fact]
    public void Emphasis_WhoseClosingMarksAreShared_EndsInsideFirst()
    {
        // Act
        IReadOnlyList<MarkdownInlineModel> inlines = MarkdownInlineParser.Parse("**a *b***");

        // Assert
        Assert.Equal(
            [
                new MarkdownInlineModel("a ", MarkdownInlineStyle.Bold),
                new MarkdownInlineModel("b", MarkdownInlineStyle.Bold | MarkdownInlineStyle.Italic),
            ],
            inlines);
    }

    [Theory]
    [InlineData("snake_case_name stays", "snake_case_name stays")]
    [InlineData("2 * 3 * 4", "2 * 3 * 4")]
    [InlineData(@"\*not italic\*", "*not italic*")]
    [InlineData("a<br>b", "a\nb")]
    [InlineData("Tom &amp; Jerry &lt;3", "Tom & Jerry <3")]
    [InlineData("<name> and [brackets]", "<name> and [brackets]")]
    [InlineData("**unclosed", "**unclosed")]
    public void Inlines_ThatArentMarkup_StayAsWritten(string markdown, string expected)
    {
        // Act
        IReadOnlyList<MarkdownInlineModel> inlines = MarkdownInlineParser.Parse(markdown);

        // Assert
        Assert.Equal(new MarkdownInlineModel(expected), Assert.Single(inlines));
    }

    [Fact]
    public void WebAddresses_AreLinks_WithoutThePunctuationAfterThem()
    {
        // Act
        IReadOnlyList<MarkdownInlineModel> inlines = MarkdownInlineParser.Parse(
            "See https://example.com/a. Or <https://example.org>.");

        // Assert
        Assert.Equal(
            [
                new MarkdownInlineModel("See "),
                new MarkdownInlineModel("https://example.com/a", Link: "https://example.com/a"),
                new MarkdownInlineModel(". Or "),
                new MarkdownInlineModel("https://example.org", Link: "https://example.org"),
                new MarkdownInlineModel("."),
            ],
            inlines);
    }

    [Theory]
    [InlineData(@"C:\MyTools\config\hotkeys.cfg", "02-hotkeys.md")]
    [InlineData(@"C:\MyTools\config\Recording.CFG", "04-snipping.md#recordingcfg")]
    [InlineData(@"C:\MyTools\config\scripts\GoogleSearch.mts", "08-scripts.md")]
    [InlineData(@"C:\MyTools\config\other.json", "07-config-editor.md")]
    [InlineData(null, "07-config-editor.md")]
    public void TheHelpTopicOfAFile_IsThePageAboutIt(string? path, string topic)
    {
        Assert.Equal(topic, HelpTopics.ForFile(path));
    }

    [Theory]
    [InlineData("02-hotkeys.md", "02-hotkeys.md", null, null)]
    [InlineData("02-hotkeys.md#default-hotkeys", "02-hotkeys.md", "default-hotkeys", null)]
    [InlineData("./13-window-zones.md#", "13-window-zones.md", null, null)]
    [InlineData("#usage", null, "usage", null)]
    [InlineData("My%20Page.md", "My Page.md", null, null)]
    [InlineData("https://example.com/#x", null, null, "https://example.com/#x")]
    public void Links_GoToAPage_AHeading_OrTheWeb(string target, string? page, string? anchor, string? url)
    {
        Assert.Equal(new HelpLinkModel(page, anchor, url), HelpLinkModel.Parse(target));
    }

    [Fact]
    public void EveryLinkOfTheUserGuide_AndEveryHelpTopic_GoesToAPageAndHeadingItHas()
    {
        // Arrange: the guide in the repository
        string folder = UserGuideFolder();
        Dictionary<string, MarkdownDocumentModel> pages = Directory.GetFiles(folder, "*.md").ToDictionary(
            path => Path.GetFileName(path),
            path => MarkdownParser.Parse(File.ReadAllText(path)),
            StringComparer.OrdinalIgnoreCase);
        List<string> broken = [];

        // Act: the guide's own links, and the pages F1 opens from each window
        IEnumerable<(string Name, string Target)> links = pages
            .SelectMany(page => LinksOf(page.Value).Select(target => (page.Key, target)))
            .Concat(HelpTopics.All.Select(topic => ("F1", topic)));

        foreach ((string name, string target) in links)
        {
            HelpLinkModel link = HelpLinkModel.Parse(target);

            if (link.Url is not null)
            {
                continue;
            }

            if (!pages.TryGetValue(link.Page ?? name, out MarkdownDocumentModel? linked)
                || link.Anchor is not null && linked.Blocks.All(block => block.Anchor != link.Anchor))
            {
                broken.Add($"{name}: {target}");
            }
        }

        // Assert
        Assert.NotEmpty(pages);
        Assert.Empty(broken);
    }

    [Fact]
    public void AnImage_IsOnePieceOfItsOwn_ItsDescriptionAsItsText_WithItsFile()
    {
        // Act
        MarkdownDocumentModel document = MarkdownParser.Parse(
            "Before ![The **calculator**](images/calc.png) after.\n\n| a |\n|---|\n| ![x](images/x.png) |");

        // Assert: found once, also in a table
        Assert.Equal(
            [
                new MarkdownInlineModel("Before "),
                new MarkdownInlineModel("The calculator", MarkdownInlineStyle.Italic, Image: "images/calc.png"),
                new MarkdownInlineModel(" after."),
            ],
            document.Blocks[0].Inlines);
        Assert.Equal(["images/calc.png", "images/x.png"], document.ImageLinks);
        Assert.Null(document.Images);
    }

    [Fact]
    public void EveryImageOfTheUserGuide_IsAFileInItsFolder()
    {
        // Arrange
        string folder = UserGuideFolder();

        // Act
        List<string> missing =
        [
            .. Directory.GetFiles(folder, "*.md")
                .SelectMany(path => MarkdownParser.Parse(File.ReadAllText(path)).ImageLinks
                    .Select(link => (Page: Path.GetFileName(path), Link: link)))
                .Where(image => !File.Exists(Path.Combine(folder, image.Link)))
                .Select(image => $"{image.Page}: {image.Link}"),
        ];

        // Assert
        Assert.Empty(missing);
    }

    private static IEnumerable<string> LinksOf(MarkdownDocumentModel document) =>
        document.Blocks
            .SelectMany(block =>
                block.Inlines.Concat(block.Rows?.SelectMany(row => row.SelectMany(cell => cell)) ?? []))
            .Select(inline => inline.Link)
            .OfType<string>();

    [Theory]
    [InlineData("*item\n")]
    [InlineData("_a ")]
    [InlineData("**a ")]
    [InlineData("*a _b ")]
    [InlineData("***a ")]
    public async Task Emphasis_ThatNeverCloses_StaysAsWritten_WithoutTakingLongerAtEachMark(string item)
    {
        // Arrange: at 30 of them it took over ten seconds, twice as long at each one more
        string text = string.Concat(Enumerable.Repeat(item, 500)).TrimEnd();

        // Act
        Task<MarkdownDocumentModel> parsing = Task.Run(() => MarkdownParser.Parse(text), TestContext.Current.CancellationToken);

        // Assert
        Assert.Same(parsing, await Task.WhenAny(parsing, Task.Delay(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)));
        Assert.All((await parsing).Blocks.SelectMany(block => block.Inlines), inline => Assert.Equal(default, inline.Style));
    }

    // Above this file, wherever the tests were built
    private static string UserGuideFolder([CallerFilePath] string source = "")
    {
        for (DirectoryInfo? folder = new FileInfo(source).Directory; folder is not null; folder = folder.Parent)
        {
            string guide = Path.Combine(folder.FullName, "docs", "user-guide");

            if (Directory.Exists(guide))
            {
                return guide;
            }
        }

        throw new DirectoryNotFoundException("docs\\user-guide isn't in any folder above the tests.");
    }
}
