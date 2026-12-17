using CincoVertice.MyTools.Ui.Help.Services.Highlighting;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Notes;

/// <summary>Find, search, lists, tasks and links: what the notes' keys and clicks do to a text.</summary>
public sealed class NoteEditingTests
{
    // A text with | where the caret is, as the text and the caret
    private static (string Text, int Caret) At(string marked) => (marked.Replace("|", string.Empty), marked.IndexOf('|'));

    // A change applied, with | at the caret after it
    private static string Applied(string text, NoteTextChangeModel change) =>
        text.Remove(change.Start, change.Length).Insert(change.Start, change.Text).Insert(change.Caret, "|");

    [Fact]
    public void Find_IgnoresCase_UnlessAsked()
    {
        // Act and Assert
        Assert.Equal(
            [new NoteRangeModel(0, 3), new NoteRangeModel(8, 3)],
            NoteFind.Matches("Tea and tea", new NoteFindModel("tea", MatchCase: false)));
        Assert.Equal([new NoteRangeModel(8, 3)], NoteFind.Matches("Tea and tea", new NoteFindModel("tea", MatchCase: true)));
        Assert.Empty(NoteFind.Matches("Tea", new NoteFindModel(string.Empty, false)));
    }

    [Fact]
    public void Find_TakesCharactersAsTyped_NoPatterns()
    {
        // Act and Assert
        Assert.Equal([new NoteRangeModel(4, 3)], NoteFind.Matches("1+1=2.*", new NoteFindModel("2.*", false)));
        Assert.Equal(2, NoteFind.Matches("aaaa", new NoteFindModel("aa", false)).Count);
    }

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(5, 1, 2)]
    [InlineData(20, 1, 0)]
    [InlineData(5, -1, 1)]
    [InlineData(4, -1, 0)]
    [InlineData(0, -1, 2)]
    public void Step_GoesFromTheCaret_RoundTheEnds(int caret, int direction, int expected)
    {
        // Arrange: matches at 0, 4 and 8
        NoteRangeModel[] matches = [new(0, 2), new(4, 2), new(8, 2)];

        // Act and Assert
        Assert.Equal(expected, NoteFind.Step(matches, caret, direction));
    }

    [Fact]
    public void Search_ListsEachMatchWithItsLine()
    {
        // Arrange
        (string, string, string)[] notes =
        [
            ("a.md", "a", "first\nthe tent\n\nno tent here, tent"),
            ("b.md", "b", "nothing"),
            ("c.md", "c", "Tent"),
        ];

        // Act
        IReadOnlyList<NoteSearchHitModel> hits = NotesSearch.Find(notes, new NoteFindModel("tent", false));

        // Assert
        Assert.Equal(
            ["a:2:the tent", "a:4:no tent here, tent", "a:4:no tent here, tent", "c:1:Tent"],
            hits.Select(hit => $"{hit.Title}:{hit.Line}:{hit.LineText}"));
        Assert.Equal("tent", "first\nthe tent\n\nno tent here, tent".Substring(hits[2].Start, hits[2].Length));
    }

    [Fact]
    public void Search_CutsALongLine_AroundItsMatch()
    {
        // Arrange
        string line = new string('a', 300) + "needle" + new string('b', 300);

        // Act
        NoteSearchHitModel hit = NotesSearch.Find([("x.md", "x", line)], new NoteFindModel("needle", false)).Single();

        // Assert
        Assert.Contains("needle", hit.LineText, StringComparison.Ordinal);
        Assert.True(hit.LineText.Length <= NotesSearch.MaxLineText + 6, hit.LineText);
    }

    [Theory]
    [InlineData("- milk|", "- milk\n- |")]
    [InlineData("  * milk|", "  * milk\n  * |")]
    [InlineData("1. one|", "1. one\n2. |")]
    [InlineData("9) nine|", "9) nine\n10) |")]
    [InlineData("- [x] done|", "- [x] done\n- [ ] |")]
    [InlineData("- spl|it", "- spl\n- |it")]
    [InlineData("a\n- |", "a\n|")]
    [InlineData("- [ ] |", "|")]
    public void Enter_InAList_StartsTheNextItem_OrEndsTheList(string before, string after)
    {
        // Arrange
        (string text, int caret) = At(before);

        // Act
        NoteTextChangeModel? change = NoteLists.Enter(text, caret);

        // Assert
        Assert.NotNull(change);
        Assert.Equal(after, Applied(text, change));
    }

    [Theory]
    [InlineData("plain|")]
    [InlineData("|- item")]
    [InlineData("-|- not a list")]
    [InlineData("-item|")]
    public void Enter_OutsideAList_IsAPlainNewLine(string before)
    {
        // Arrange
        (string text, int caret) = At(before);

        // Act and Assert
        Assert.Null(NoteLists.Enter(text, caret));
    }

    [Theory]
    [InlineData("- [ ] buy", 3, true, "- [x] buy")]
    [InlineData("- [x] buy", 2, true, "- [ ] buy")]
    [InlineData("a\n  1. [X] b", 9, false, "a\n  1. [ ] b")]
    public void Toggle_TicksOrUnticks(string text, int index, bool onBox, string expected)
    {
        // Act
        NoteTextChangeModel? change = NoteTasks.Toggle(text, index, caret: 0, onBox);

        // Assert
        Assert.NotNull(change);
        Assert.Equal(expected, text.Remove(change.Start, change.Length).Insert(change.Start, change.Text));
        Assert.Equal(0, change.Caret);
    }

    [Theory]
    [InlineData("- [ ] buy", 7, true)]
    [InlineData("- buy", 3, false)]
    [InlineData("[ ] not in a list", 1, false)]
    public void Toggle_AwayFromATaskBox_IsNothing(string text, int index, bool onBox)
    {
        // Act and Assert
        Assert.Null(NoteTasks.Toggle(text, index, 0, onBox));
    }

    [Theory]
    [InlineData("see [the site](https://example.com) now", 6, "https://example.com")]
    [InlineData("see [the site](https://example.com) now", 20, "https://example.com")]
    [InlineData("![screenshot](images/a-1.png)", 0, "images/a-1.png")]
    [InlineData("go to www.example.com/a.", 10, "https://www.example.com/a")]
    [InlineData("[other note](Other%20note.md)", 3, "Other%20note.md")]
    public void TargetAt_ALink(string text, int index, string expected)
    {
        // Act and Assert
        Assert.Equal(expected, NoteLinks.TargetAt(text, index));
    }

    [Theory]
    [InlineData("see [the site](https://example.com) now", 1)]
    [InlineData("see [the site](https://example.com) now", 37)]
    [InlineData("[empty]()", 2)]
    [InlineData("", 0)]
    public void TargetAt_NoLink(string text, int index)
    {
        // Act and Assert
        Assert.Null(NoteLinks.TargetAt(text, index));
    }

    [Fact]
    public void Markdown_AnImage_IsALink_ItsBangAMark()
    {
        // Act
        IReadOnlyList<NoteSpanModel> spans = NoteMarkdown.Find("![shot](a.png)");

        // Assert
        Assert.Equal(
            [new NoteSpanModel(0, 2, NoteSpanKind.Markup), new NoteSpanModel(2, 4, NoteSpanKind.Link),
                new NoteSpanModel(6, 8, NoteSpanKind.Markup)],
            spans);
    }

    // A text with « » around the selection (or | at the caret), as the text and the selection
    private static (string Text, int Start, int Length) Selected(string marked)
    {
        if (marked.Contains('|', StringComparison.Ordinal))
        {
            (string text, int caret) = At(marked);

            return (text, caret, 0);
        }

        int start = marked.IndexOf('«');
        int end = marked.IndexOf('»') - 1;

        return (marked.Replace("«", string.Empty).Replace("»", string.Empty), start, end - start);
    }

    // A change applied, with | at the caret, or « » around the selection, after it
    private static string AppliedWithSelection(string text, NoteTextChangeModel change)
    {
        string changed = text.Remove(change.Start, change.Length).Insert(change.Start, change.Text);

        return change.SelectionLength == 0
            ? changed.Insert(change.Caret, "|")
            : changed.Insert(change.Caret + change.SelectionLength, "»").Insert(change.Caret, "«");
    }

    [Theory]
    [InlineData("1. Plan\n2. |Flights", "1. Plan\n   1. |Flights")]
    [InlineData("1. Plan\n2. |", "1. Plan\n   1. |")]
    [InlineData("1. Plan\n|2. Flights", "1. Plan\n   1. |Flights")]
    [InlineData("1. Plan\n   1. Hotel\n2. |Flights", "1. Plan\n   1. Hotel\n   2. |Flights")]
    [InlineData("1. A\n2. |B\n3. C\n4. D", "1. A\n   1. |B\n2. C\n3. D")]
    [InlineData("1. A\n2. |B\n   1. x\n3. C", "1. A\n   1. |B\n      1. x\n2. C")]
    [InlineData("- milk\n- |eggs", "- milk\n  - |eggs")]
    [InlineData("- [ ] a\n- |[ ] b", "- [ ] a\n  - |[ ] b")]
    [InlineData("10) A\n11) |B", "10) A\n    1) |B")]
    [InlineData("1. A\n«2. B\n3. C»", "1. A\n«   1. B\n   2. C»")]
    public void Tab_InAListItem_IndentsIt_UnderTheOneBefore(string before, string after)
    {
        // Arrange
        (string text, int start, int length) = Selected(before);

        // Act
        NoteTextChangeModel? change = NoteListLevels.Indent(text, start, length);

        // Assert
        Assert.NotNull(change);
        Assert.Equal(after, AppliedWithSelection(text, change));
    }

    [Theory]
    [InlineData("|1. First")]
    [InlineData("1. A\n2. B|")]
    [InlineData("1. A\n2. «B»")]
    [InlineData("plain|")]
    [InlineData("1. A\n\nParagraph\n- |b")]
    public void Tab_WhereNoItemCanGoIn_TypesATab(string before)
    {
        // Arrange
        (string text, int start, int length) = Selected(before);

        // Act and Assert
        Assert.Null(NoteListLevels.Indent(text, start, length));
    }

    [Theory]
    [InlineData("1. Plan\n   1. |Flights", "1. Plan\n2. |Flights")]
    [InlineData("1. Plan\n   1. Flig|hts", "1. Plan\n2. Flig|hts")]
    [InlineData("1. A\n   1. x\n   2. |y\n   3. z\n2. B", "1. A\n   1. x\n2. |y\n   1. z\n3. B")]
    [InlineData("1. A\n   1. |x\n      1. deep\n2. B", "1. A\n2. |x\n   1. deep\n3. B")]
    [InlineData("- a\n  - |b", "- a\n- |b")]
    [InlineData("1. A\n«   1. x\n   2. y»\n2. B", "1. A\n«2. x\n3. y»\n4. B")]
    public void ShiftTab_InANestedItem_OutdentsIt_BesideTheOneItWasUnder(string before, string after)
    {
        // Arrange
        (string text, int start, int length) = Selected(before);

        // Act
        NoteTextChangeModel? change = NoteListLevels.Outdent(text, start, length);

        // Assert
        Assert.NotNull(change);
        Assert.Equal(after, AppliedWithSelection(text, change));
    }

    [Theory]
    [InlineData("1. |A")]
    [InlineData("plain|")]
    public void ShiftTab_OnAnOuterItem_ChangesNothing(string before)
    {
        // Arrange
        (string text, int start, int length) = Selected(before);

        // Act and Assert
        Assert.Null(NoteListLevels.Outdent(text, start, length));
    }

    [Theory]
    [InlineData("|", "json", "```json\n|\n```")]
    [InlineData("Packing list|", "json", "Packing list\n```json\n|\n```")]
    [InlineData("before |after", "", "before \n```\n|\n```\nafter")]
    [InlineData("«echo hi»", "bash", "```bash\n«echo hi»\n```")]
    [InlineData("Run:\n«ls\ncd ..\n»done", "sh", "Run:\n```sh\n«ls\ncd ..»\n```\ndone")]
    [InlineData("Call «Get-Date» now", "powershell", "Call \n```powershell\n«Get-Date»\n```\n now")]
    public void CodeBlock_GoesOnLinesOfItsOwn_AroundTheSelection(string before, string language, string after)
    {
        // Arrange
        (string text, int start, int length) = Selected(before);

        // Act
        NoteTextChangeModel change = NoteCodeBlocks.Insert(text, start, length, language);

        // Assert
        Assert.Equal(after, AppliedWithSelection(text, change));
    }

    [Fact]
    public void CodeBlockLanguages_AreColored_ButPlainText()
    {
        Assert.All(
            NoteCodeBlocks.Languages.Where(language => language.Name.Length > 0),
            language => Assert.NotNull(CodeBlockHighlighters.For(language.Name)));
    }
}
