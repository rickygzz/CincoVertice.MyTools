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
}
