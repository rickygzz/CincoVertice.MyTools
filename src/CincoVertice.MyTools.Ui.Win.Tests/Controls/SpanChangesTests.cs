using CincoVertice.Common.Ui.Win.Controls.Rtf.Core;
using CincoVertice.Common.Utils.Highlighting;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Controls;

public class SpanChangesTests
{
    private static readonly CodeSpan[] Before =
    [
        new(0, 3, CodeSpanKind.Keyword),
        new(4, 5, CodeSpanKind.Text),
        new(12, 2, CodeSpanKind.Number),
    ];

    private static (int Prefix, int Suffix) Of(IReadOnlyList<CodeSpan> now, int shift) =>
        SpanChanges.Of(Before, now, span => span with { Start = span.Start + shift });

    [Fact]
    public void TypingInsideOneSpan_LeavesTheOthersTheSame_ThoseAfterItMoved()
    {
        // Act: two letters typed in the string, which grew by two; the number after it moved by two
        (int prefix, int suffix) = Of(
            [new(0, 3, CodeSpanKind.Keyword), new(4, 7, CodeSpanKind.Text), new(14, 2, CodeSpanKind.Number)],
            shift: 2);

        // Assert
        Assert.Equal((1, 1), (prefix, suffix));
    }

    [Fact]
    public void TheSameSpans_AreAllTheSame_CountedOnceOnly()
    {
        // Act
        (int prefix, int suffix) = Of(Before, shift: 0);

        // Assert: all at the start, none left for the end, so nothing is colored twice
        Assert.Equal((3, 0), (prefix, suffix));
    }

    [Fact]
    public void ASpanAddedAtTheEnd_IsTheOnlyChange_AndWithNoneBefore_AllAre()
    {
        // Act
        (int, int) added = Of([.. Before, new(16, 1, CodeSpanKind.Comment)], shift: 0);
        (int, int) fromNothing = SpanChanges.Of([], Before, span => span);

        // Assert
        Assert.Equal((3, 0), added);
        Assert.Equal((0, 0), fromNothing);
    }
}
